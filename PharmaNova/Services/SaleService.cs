using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.ViewModels;

namespace PharmaNova.Services
{
    public interface ISaleService
    {
        Task<SaleOutcome> CompleteAsync(SaleRequest request, string username);
    }

    public class SaleService : ISaleService
    {
        private const int MaxQuantityPerLine = 100000;

        private readonly ApplicationDbContext _db;
        private readonly ISettingService _settings;

        public SaleService(ApplicationDbContext db, ISettingService settings)
        {
            _db = db;
            _settings = settings;
        }

        public async Task<SaleOutcome> CompleteAsync(SaleRequest request, string username)
        {
            if (request.Items == null || request.Items.Count == 0)
                return SaleOutcome.Fail("Add at least one medicine to the cart.");

            var lines = request.Items
                .Where(i => i.Quantity > 0)
                .GroupBy(i => i.MedicineId)
                .Select(g => new SaleLineRequest { MedicineId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .ToList();

            if (lines.Count == 0)
                return SaleOutcome.Fail("Quantity must be at least 1.");

            if (lines.Any(l => l.Quantity > MaxQuantityPerLine))
                return SaleOutcome.Fail("Quantity is too large.");

            var shop = await _settings.GetAsync();

            var method = await _db.PaymentMethods
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PaymentMethodId && p.IsActive);

            if (method == null)
                return SaleOutcome.Fail("Please select an active payment method.");

            var medicineIds = lines.Select(l => l.MedicineId).ToList();

            var medicines = await _db.Medicines
                .AsNoTracking()
                .Include(m => m.Unit)
                .Where(m => medicineIds.Contains(m.Id))
                .ToListAsync();

            foreach (var line in lines)
            {
                var medicine = medicines.FirstOrDefault(m => m.Id == line.MedicineId);

                if (medicine == null)
                    return SaleOutcome.Fail("A medicine in the cart no longer exists.");

                if (!medicine.IsActive)
                    return SaleOutcome.Fail($"{LabelOf(medicine)} is disabled and cannot be sold.");
            }

            var today = DateOnly.FromDateTime(DateTime.Now);

            await using var transaction = await _db.Database.BeginTransactionAsync();

            var batches = await _db.StockBatches
                .AsNoTracking()
                .Where(b => medicineIds.Contains(b.MedicineId) && b.Quantity > 0 && b.ExpiryDate >= today)
                .OrderBy(b => b.ExpiryDate)
                .ThenBy(b => b.Id)
                .ToListAsync();

            var plan = new List<(SaleItem Item, StockBatch Batch, int Quantity)>();
            var items = new List<SaleItem>();

            foreach (var line in lines)
            {
                var medicine = medicines.First(m => m.Id == line.MedicineId);
                var available = batches.Where(b => b.MedicineId == medicine.Id).ToList();
                var total = available.Sum(b => b.Quantity);

                if (total < line.Quantity)
                    return SaleOutcome.Fail($"Not enough stock for {LabelOf(medicine)}. Available: {total}.");

                var item = new SaleItem
                {
                    MedicineId = medicine.Id,
                    ItemName = LabelOf(medicine),
                    UnitName = medicine.Unit?.Name,
                    UnitPrice = medicine.SellingPrice,
                    Quantity = line.Quantity,
                    LineTotal = Round(medicine.SellingPrice * line.Quantity)
                };
                items.Add(item);

                var remaining = line.Quantity;
                foreach (var batch in available)
                {
                    if (remaining == 0)
                        break;

                    var take = Math.Min(batch.Quantity, remaining);
                    plan.Add((item, batch, take));
                    remaining -= take;
                }
            }

            var subTotal = items.Sum(i => i.LineTotal);
            var discount = Round(request.DiscountAmount);

            if (discount < 0)
                return SaleOutcome.Fail("Discount cannot be negative.");

            if (discount > subTotal)
                return SaleOutcome.Fail("Discount cannot be more than the subtotal.");

            var taxable = subTotal - discount;
            var vatPercent = shop.DefaultVatPercent;
            var vatAmount = Round(taxable * vatPercent / 100m);
            var grandTotal = taxable + vatAmount;
            var paid = Round(request.AmountPaid);

            if (paid < grandTotal)
                return SaleOutcome.Fail("The amount received is less than the total payable.");

            var sequence = await _db.Database
                .SqlQuery<long>($"SELECT nextval('invoice_seq') AS \"Value\"")
                .SingleAsync();

            var invoiceNumber = shop.InvoicePrefix.Trim() + sequence.ToString().PadLeft(Math.Max(1, shop.InvoiceNumberLength), '0');
            var now = DateTime.UtcNow;
            var movements = new List<StockMovement>();

            foreach (var (item, batch, take) in plan)
            {
                var batchId = batch.Id;
                var quantity = take;

                var affected = await _db.StockBatches
                    .Where(b => b.Id == batchId && b.Quantity >= quantity)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(b => b.Quantity, b => b.Quantity - quantity)
                        .SetProperty(b => b.UpdatedAt, (DateTime?)now)
                        .SetProperty(b => b.UpdatedBy, username));

                if (affected == 0)
                {
                    await transaction.RollbackAsync();
                    return SaleOutcome.Fail("Stock changed while the sale was being completed. Please review the cart and try again.");
                }

                var balance = await _db.StockBatches
                    .AsNoTracking()
                    .Where(b => b.Id == batchId)
                    .Select(b => b.Quantity)
                    .SingleAsync();

                item.Batches.Add(new SaleItemBatch
                {
                    StockBatchId = batchId,
                    Quantity = quantity,
                    PurchasePrice = batch.PurchasePrice
                });

                movements.Add(new StockMovement
                {
                    MedicineId = item.MedicineId,
                    StockBatchId = batchId,
                    MovementType = StockMovementTypes.Sale,
                    QuantityChange = -quantity,
                    BalanceAfter = balance,
                    Reference = invoiceNumber,
                    CreatedAt = now,
                    CreatedBy = username
                });
            }

            var sale = new Sale
            {
                InvoiceNumber = invoiceNumber,
                SaleDate = now,
                CustomerName = Clean(request.CustomerName, 100),
                CustomerPhone = Clean(request.CustomerPhone, 20),
                SubTotal = subTotal,
                DiscountAmount = discount,
                VatPercent = vatPercent,
                VatAmount = vatAmount,
                GrandTotal = grandTotal,
                AmountPaid = paid,
                ChangeAmount = paid - grandTotal,
                PaymentMethodId = method.Id,
                PaymentReference = Clean(request.PaymentReference, 100),
                Note = Clean(request.Note, 250),
                CreatedBy = username,
                Items = items
            };

            _db.Sales.Add(sale);
            _db.StockMovements.AddRange(movements);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new SaleOutcome
            {
                Success = true,
                SaleId = sale.Id,
                InvoiceNumber = sale.InvoiceNumber
            };
        }

        private static string LabelOf(Medicine medicine)
        {
            return string.IsNullOrWhiteSpace(medicine.Strength) ? medicine.Name : medicine.Name + " " + medicine.Strength;
        }

        private static decimal Round(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        private static string? Clean(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();
            return trimmed.Length > maxLength ? trimmed.Substring(0, maxLength) : trimmed;
        }
    }
}
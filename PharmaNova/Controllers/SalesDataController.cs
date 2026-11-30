using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class SalesDataController : DataControllerBase
    {
        private readonly ApplicationDbContext _db;

        public SalesDataController(ApplicationDbContext db, IExportService export, ISettingService settings)
            : base(export, settings)
        {
            _db = db;
        }

        [HttpGet]
        [HasPermission("SalesHistory", "View")]
        public async Task<IActionResult> Sales(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
        {
            return await PageResult(SalesQuery(search, sortField, sortDir), page, size);
        }

        [HttpGet]
        [HasPermission("SalesHistory", "View")]
        public async Task<IActionResult> ExportSales(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
        {
            var rows = await SalesQuery(search, sortField, sortDir).Take(ExportLimit).ToListAsync();

            var table = await NewTableAsync(
                "Sales History",
                new[] { "#", "Invoice", "Date", "Customer", "Lines", "Total", "Payment", "Sold By" },
                search,
                tz);

            var number = 0;
            foreach (var r in rows)
            {
                table.Rows.Add(new[]
                {
                    (++number).ToString(), r.InvoiceNumber, FormatTime(r.SaleDate, tz), Dash(r.CustomerName),
                    r.ItemCount.ToString(), Money(r.GrandTotal), r.PaymentMethodName, r.CreatedBy
                });
            }

            return BuildFile(table, format, tz);
        }

        [HttpGet]
        [HasPermission("StockHistory", "View")]
        public async Task<IActionResult> StockMovements(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
        {
            return await PageResult(MovementsQuery(search, sortField, sortDir), page, size);
        }

        [HttpGet]
        [HasPermission("StockHistory", "View")]
        public async Task<IActionResult> ExportStockMovements(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
        {
            var rows = await MovementsQuery(search, sortField, sortDir).Take(ExportLimit).ToListAsync();

            var table = await NewTableAsync(
                "Stock History",
                new[] { "#", "Date", "Medicine", "Batch No", "Type", "Change", "Balance", "Reference", "By" },
                search,
                tz);

            var number = 0;
            foreach (var r in rows)
            {
                var name = string.IsNullOrWhiteSpace(r.Strength) ? r.MedicineName : r.MedicineName + " " + r.Strength;
                var change = r.QuantityChange > 0 ? "+" + r.QuantityChange : r.QuantityChange.ToString();

                table.Rows.Add(new[]
                {
                    (++number).ToString(), FormatTime(r.CreatedAt, tz), name, r.BatchNumber, r.MovementType,
                    change, r.BalanceAfter.ToString(), Dash(r.Reference), Dash(r.CreatedBy)
                });
            }

            return BuildFile(table, format, tz);
        }

        private IQueryable<GridSaleRow> SalesQuery(string? search, string? sortField, string? sortDir)
        {
            var query = _db.Sales.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();

                if (TryDateRange(text, out var from, out var to))
                {
                    query = query.Where(s => s.SaleDate >= from && s.SaleDate < to);
                }
                else
                {
                    var term = text.ToLower();
                    query = query.Where(s =>
                        s.InvoiceNumber.ToLower().Contains(term) ||
                        (s.CustomerName != null && s.CustomerName.ToLower().Contains(term)) ||
                        (s.CustomerPhone != null && s.CustomerPhone.Contains(term)) ||
                        s.CreatedBy.ToLower().Contains(term));
                }
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "invoiceNumber" => Order(query, s => s.InvoiceNumber, desc, s => s.Id),
                "customerName" => Order(query, s => s.CustomerName, desc, s => s.Id),
                "itemCount" => Order(query, s => s.Items.Count, desc, s => s.Id),
                "grandTotal" => Order(query, s => s.GrandTotal, desc, s => s.Id),
                "paymentMethodName" => Order(query, s => s.PaymentMethod!.Name, desc, s => s.Id),
                "createdBy" => Order(query, s => s.CreatedBy, desc, s => s.Id),
                _ => Order(query, s => s.SaleDate, desc, s => s.Id)
            };

            return query.Select(s => new GridSaleRow
            {
                Id = s.Id,
                InvoiceNumber = s.InvoiceNumber,
                SaleDate = s.SaleDate,
                CustomerName = s.CustomerName,
                ItemCount = s.Items.Count,
                GrandTotal = s.GrandTotal,
                PaymentMethodName = s.PaymentMethod != null ? s.PaymentMethod.Name : string.Empty,
                CreatedBy = s.CreatedBy
            });
        }

        private IQueryable<GridMovementRow> MovementsQuery(string? search, string? sortField, string? sortDir)
        {
            var query = _db.StockMovements.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim();

                if (TryDateRange(text, out var from, out var to))
                {
                    query = query.Where(m => m.CreatedAt >= from && m.CreatedAt < to);
                }
                else
                {
                    var term = text.ToLower();
                    query = query.Where(m =>
                        m.Medicine!.Name.ToLower().Contains(term) ||
                        m.StockBatch!.BatchNumber.ToLower().Contains(term) ||
                        m.MovementType.ToLower().Contains(term) ||
                        (m.Reference != null && m.Reference.ToLower().Contains(term)));
                }
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "medicineName" => Order(query, m => m.Medicine!.Name, desc, m => m.Id),
                "batchNumber" => Order(query, m => m.StockBatch!.BatchNumber, desc, m => m.Id),
                "movementType" => Order(query, m => m.MovementType, desc, m => m.Id),
                "quantityChange" => Order(query, m => m.QuantityChange, desc, m => m.Id),
                "balanceAfter" => Order(query, m => m.BalanceAfter, desc, m => m.Id),
                "reference" => Order(query, m => m.Reference, desc, m => m.Id),
                "createdBy" => Order(query, m => m.CreatedBy, desc, m => m.Id),
                _ => Order(query, m => m.CreatedAt, desc, m => m.Id)
            };

            return query.Select(m => new GridMovementRow
            {
                Id = m.Id,
                CreatedAt = m.CreatedAt,
                MedicineName = m.Medicine!.Name,
                Strength = m.Medicine.Strength,
                BatchNumber = m.StockBatch!.BatchNumber,
                MovementType = m.MovementType,
                QuantityChange = m.QuantityChange,
                BalanceAfter = m.BalanceAfter,
                Reference = m.Reference,
                CreatedBy = m.CreatedBy
            });
        }

        private static bool TryDateRange(string text, out DateTime from, out DateTime to)
        {
            from = default;
            to = default;

            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            {
                var start = DateTime.SpecifyKind(day.Date, DateTimeKind.Local);
                from = start.ToUniversalTime();
                to = start.AddDays(1).ToUniversalTime();
                return true;
            }

            if (DateTime.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            {
                var start = DateTime.SpecifyKind(new DateTime(month.Year, month.Month, 1), DateTimeKind.Local);
                from = start.ToUniversalTime();
                to = start.AddMonths(1).ToUniversalTime();
                return true;
            }

            return false;
        }
    }
}
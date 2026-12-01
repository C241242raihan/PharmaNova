using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class BarcodesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ISettingService _settings;

        public BarcodesController(ApplicationDbContext db, ISettingService settings)
        {
            _db = db;
            _settings = settings;
        }

        [HttpGet]
        [HasPermission("Barcodes", "View")]
        public async Task<IActionResult> Index(
            int? medicineId,
            int? batchId,
            int quantity = 12,
            bool showPrice = true,
            bool showExpiry = true,
            bool showBatch = true)
        {
            quantity = Math.Clamp(quantity, 1, 120);
            var shop = await _settings.GetAsync();
            var today = DateOnly.FromDateTime(DateTime.Now);

            var medicines = await _db.Medicines
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.Name)
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.Strength,
                    m.Barcode,
                    m.SellingPrice,
                    GenericName = m.Generic != null ? m.Generic.Name : null
                })
                .ToListAsync();

            var selectedMed = medicineId.HasValue
                ? medicines.FirstOrDefault(m => m.Id == medicineId.Value)
                : medicines.FirstOrDefault();

            var batches = new List<BarcodeBatchOption>();
            if (selectedMed != null)
            {
                var rawBatches = await _db.StockBatches
                    .AsNoTracking()
                    .Where(b => b.MedicineId == selectedMed.Id && b.Quantity > 0)
                    .OrderBy(b => b.ExpiryDate)
                    .ToListAsync();

                batches = rawBatches.Select(b => new BarcodeBatchOption
                {
                    Id = b.Id,
                    BatchNumber = b.BatchNumber,
                    ExpiryText = b.ExpiryDate.ToString("MMM yyyy"),
                    AvailableQuantity = b.Quantity,
                    Label = $"{b.BatchNumber} (Exp: {b.ExpiryDate:dd MMM yyyy} | Qty: {b.Quantity}{(b.ExpiryDate < today ? " - EXPIRED" : "")})"
                }).ToList();
            }

            var selectedBatch = batchId.HasValue
                ? batches.FirstOrDefault(b => b.Id == batchId.Value)
                : batches.FirstOrDefault();

            BarcodeLabelData? label = null;
            if (selectedMed != null)
            {
                var medLabel = string.IsNullOrWhiteSpace(selectedMed.Strength)
                    ? selectedMed.Name
                    : $"{selectedMed.Name} {selectedMed.Strength}";

                var barcodeCode = !string.IsNullOrWhiteSpace(selectedMed.Barcode)
                    ? selectedMed.Barcode.Trim()
                    : $"PN{selectedMed.Id:000000}";

                label = new BarcodeLabelData
                {
                    MedicineId = selectedMed.Id,
                    ShopName = shop.ShopName,
                    MedicineLabel = medLabel,
                    GenericName = selectedMed.GenericName,
                    BarcodeValue = barcodeCode,
                    BatchNumber = selectedBatch?.BatchNumber,
                    ExpiryDateText = selectedBatch?.ExpiryText,
                    PriceText = $"{shop.CurrencySymbol}{selectedMed.SellingPrice:N2}",
                    Quantity = quantity,
                    ShowPrice = showPrice,
                    ShowExpiry = showExpiry,
                    ShowBatch = showBatch
                };
            }

            var model = new BarcodeStudioViewModel
            {
                ShopName = shop.ShopName,
                Currency = shop.CurrencySymbol,
                SelectedMedicineId = selectedMed?.Id,
                SelectedBatchId = selectedBatch?.Id,
                Quantity = quantity,
                ShowPrice = showPrice,
                ShowExpiry = showExpiry,
                ShowBatch = showBatch,
                Medicines = medicines.Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{(string.IsNullOrWhiteSpace(m.Strength) ? m.Name : $"{m.Name} {m.Strength}")} [{(string.IsNullOrWhiteSpace(m.Barcode) ? $"Auto: PN{m.Id:000000}" : m.Barcode)}]",
                    Selected = selectedMed != null && m.Id == selectedMed.Id
                }).ToList(),
                Batches = batches,
                PreviewLabel = label
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Barcodes", "View")]
        public async Task<IActionResult> AssignBarcode(int medicineId)
        {
            var med = await _db.Medicines.FirstOrDefaultAsync(m => m.Id == medicineId);
            if (med == null)
            {
                TempData["Error"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(med.Barcode))
            {
                med.Barcode = $"PN{med.Id:000000}";
                med.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Barcode '{med.Barcode}' saved permanently to {med.Name}. You can now scan it directly in POS!";
            }
            else
            {
                TempData["Success"] = $"{med.Name} already has barcode '{med.Barcode}'.";
            }

            return RedirectToAction(nameof(Index), new { medicineId });
        }
    }
}
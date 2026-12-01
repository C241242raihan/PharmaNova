using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class StockBatchesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public StockBatchesController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HasPermission("StockBatches", "View")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [HasPermission("StockBatches", "Add")]
        public async Task<IActionResult> Create(int? medicineId = null)
        {
            var model = new StockBatchFormViewModel();

            if (medicineId.HasValue && medicineId.Value > 0)
            {
                var med = await _db.Medicines
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == medicineId.Value && m.IsActive);

                if (med != null)
                {
                    model.MedicineId = med.Id;
                    model.MedicineName = LabelOf(med);
                }
            }

            return View("Form", model);
        }

        [HttpGet]
        [HasPermission("StockBatches", "Add")]
        public async Task<IActionResult> PackInfo(int id)
        {
            var med = await _db.Medicines
                .AsNoTracking()
                .Include(m => m.Unit)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (med == null)
                return NotFound();

            return Json(new
            {
                id = med.Id,
                name = LabelOf(med),
                unitName = med.Unit?.Name ?? "Piece",
                unitsPerStrip = Math.Max(1, med.UnitsPerStrip),
                stripsPerBox = Math.Max(1, med.StripsPerBox),
                sellingPrice = med.SellingPrice
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("StockBatches", "Add")]
        public async Task<IActionResult> Create(StockBatchFormViewModel model)
        {
            var batchNumber = (model.BatchNumber ?? string.Empty).Trim();
            Medicine? medicine = null;

            if (model.MedicineId.HasValue)
            {
                medicine = await _db.Medicines.AsNoTracking().FirstOrDefaultAsync(m => m.Id == model.MedicineId.Value);
                if (medicine == null || !medicine.IsActive)
                    ModelState.AddModelError(nameof(model.MedicineId), "Please select an active medicine.");
            }

            if (model.ExpiryDate.HasValue && model.ExpiryDate.Value < Today())
                ModelState.AddModelError(nameof(model.ExpiryDate), "Expiry date cannot be in the past.");

            if (medicine != null && batchNumber.Length > 0)
            {
                var medicineId = medicine.Id;
                var exists = await _db.StockBatches.AnyAsync(b =>
                    b.MedicineId == medicineId && b.BatchNumber.ToLower() == batchNumber.ToLower());

                if (exists)
                    ModelState.AddModelError(nameof(model.BatchNumber), "This batch number already exists for the selected medicine.");
            }

            if (!ModelState.IsValid)
            {
                model.MedicineName = medicine == null ? string.Empty : LabelOf(medicine);
                return View("Form", model);
            }

            var batch = new StockBatch
            {
                MedicineId = medicine!.Id,
                BatchNumber = batchNumber,
                ExpiryDate = model.ExpiryDate!.Value,
                PurchasePrice = model.PurchasePrice!.Value,
                InitialQuantity = model.Quantity!.Value,
                Quantity = model.Quantity.Value,
                Source = "Opening",
                CreatedBy = CurrentUsername()
            };

            _db.StockBatches.Add(batch);

            _db.StockMovements.Add(new StockMovement
            {
                MedicineId = medicine.Id,
                StockBatch = batch,
                MovementType = StockMovementTypes.Opening,
                QuantityChange = batch.InitialQuantity,
                BalanceAfter = batch.Quantity,
                Reference = batch.BatchNumber,
                CreatedBy = CurrentUsername()
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Stock batch added ({batch.Quantity} base units).";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [HasPermission("StockBatches", "Edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var batch = await _db.StockBatches
                .AsNoTracking()
                .Include(b => b.Medicine)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (batch == null)
                return NotFound();

            return View("Form", new StockBatchFormViewModel
            {
                Id = batch.Id,
                MedicineId = batch.MedicineId,
                MedicineName = LabelOf(batch.Medicine!),
                BatchNumber = batch.BatchNumber,
                ExpiryDate = batch.ExpiryDate,
                PurchasePrice = batch.PurchasePrice,
                CurrentQuantity = batch.Quantity,
                InitialQuantity = batch.InitialQuantity
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("StockBatches", "Edit")]
        public async Task<IActionResult> Edit(StockBatchFormViewModel model)
        {
            var batch = await _db.StockBatches
                .Include(b => b.Medicine)
                .FirstOrDefaultAsync(b => b.Id == model.Id);

            if (batch == null)
                return NotFound();

            ModelState.Remove(nameof(model.Quantity));
            ModelState.Remove(nameof(model.MedicineId));

            model.MedicineId = batch.MedicineId;
            model.MedicineName = LabelOf(batch.Medicine!);
            model.CurrentQuantity = batch.Quantity;
            model.InitialQuantity = batch.InitialQuantity;

            var batchNumber = (model.BatchNumber ?? string.Empty).Trim();

            if (batchNumber.Length > 0)
            {
                var exists = await _db.StockBatches.AnyAsync(b =>
                    b.Id != batch.Id &&
                    b.MedicineId == batch.MedicineId &&
                    b.BatchNumber.ToLower() == batchNumber.ToLower());

                if (exists)
                    ModelState.AddModelError(nameof(model.BatchNumber), "This batch number already exists for this medicine.");
            }

            if (!ModelState.IsValid)
                return View("Form", model);

            batch.BatchNumber = batchNumber;
            batch.ExpiryDate = model.ExpiryDate!.Value;
            batch.PurchasePrice = model.PurchasePrice!.Value;
            batch.UpdatedAt = DateTime.UtcNow;
            batch.UpdatedBy = CurrentUsername();
            await _db.SaveChangesAsync();

            TempData["Success"] = "Stock batch updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("StockBatches", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var batch = await _db.StockBatches.FirstOrDefaultAsync(b => b.Id == id);
            if (batch == null)
                return NotFound();

            if (batch.Quantity != batch.InitialQuantity)
            {
                TempData["Error"] = "This batch has already been sold or adjusted and cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _db.StockBatches.Remove(batch);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Stock batch deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This batch is linked to other records and cannot be deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        private static DateOnly Today()
        {
            return DateOnly.FromDateTime(DateTime.Now);
        }

        private static string LabelOf(Medicine medicine)
        {
            return string.IsNullOrWhiteSpace(medicine.Strength) ? medicine.Name : medicine.Name + " " + medicine.Strength;
        }

        private string CurrentUsername()
        {
            return User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        }
    }
}
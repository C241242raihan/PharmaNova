using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class MedicinesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAiAssistantService _ai;
        private readonly ILogger<MedicinesController> _logger;

        public MedicinesController(
            ApplicationDbContext db,
            IAiAssistantService ai,
            ILogger<MedicinesController> logger)
        {
            _db = db;
            _ai = ai;
            _logger = logger;
        }

        [HasPermission("Medicines", "View")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [HasPermission("Medicines", "Add")]
        public async Task<IActionResult> Create()
        {
            var model = new MedicineFormViewModel();
            await LoadListsAsync(model);
            return View("Form", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Medicines", "Add")]
        public async Task<IActionResult> Create(MedicineFormViewModel model, bool saveAndStock = false)
        {
            await ValidateAsync(model, null);

            if (ModelState.IsValid)
            {
                var medicine = new Medicine { CreatedBy = CurrentUsername() };
                Apply(medicine, model);
                _db.Medicines.Add(medicine);

                if (await TrySaveAsync())
                {
                    if (saveAndStock)
                    {
                        TempData["Success"] = $"{medicine.Name} saved. Now enter its opening stock batch.";
                        return RedirectToAction("Create", "StockBatches", new { medicineId = medicine.Id });
                    }

                    TempData["Success"] = "Medicine created successfully.";
                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadListsAsync(model);
            return View("Form", model);
        }

        [HttpGet]
        [HasPermission("Medicines", "Edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var medicine = await _db.Medicines.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (medicine == null)
                return NotFound();

            var model = new MedicineFormViewModel
            {
                Id = medicine.Id,
                Name = medicine.Name,
                Strength = medicine.Strength,
                GenericId = medicine.GenericId,
                ManufacturerId = medicine.ManufacturerId,
                CategoryId = medicine.CategoryId,
                MedicineTypeId = medicine.MedicineTypeId,
                UnitId = medicine.UnitId,
                SellingPrice = medicine.SellingPrice,
                UnitsPerStrip = medicine.UnitsPerStrip <= 0 ? 1 : medicine.UnitsPerStrip,
                StripsPerBox = medicine.StripsPerBox <= 0 ? 1 : medicine.StripsPerBox,
                Barcode = medicine.Barcode,
                IsActive = medicine.IsActive
            };

            await LoadListsAsync(model);
            return View("Form", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Medicines", "Edit")]
        public async Task<IActionResult> Edit(MedicineFormViewModel model)
        {
            var medicine = await _db.Medicines.FirstOrDefaultAsync(m => m.Id == model.Id);
            if (medicine == null)
                return NotFound();

            await ValidateAsync(model, medicine);

            if (ModelState.IsValid)
            {
                Apply(medicine, model);
                medicine.UpdatedAt = DateTime.UtcNow;
                medicine.UpdatedBy = CurrentUsername();

                if (await TrySaveAsync())
                {
                    TempData["Success"] = $"Medicine updated (Strip: {medicine.UnitsPerStrip}, Box: {medicine.StripsPerBox}).";
                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadListsAsync(model);
            return View("Form", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Medicines", "Edit")]
        public async Task<IActionResult> Toggle(int id)
        {
            var medicine = await _db.Medicines.FirstOrDefaultAsync(m => m.Id == id);
            if (medicine == null)
                return NotFound();

            medicine.IsActive = !medicine.IsActive;
            medicine.UpdatedAt = DateTime.UtcNow;
            medicine.UpdatedBy = CurrentUsername();
            await _db.SaveChangesAsync();

            TempData["Success"] = medicine.IsActive ? "Medicine enabled successfully." : "Medicine disabled successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Medicines", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var medicine = await _db.Medicines.FirstOrDefaultAsync(m => m.Id == id);
            if (medicine == null)
                return NotFound();

            try
            {
                _db.Medicines.Remove(medicine);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Medicine deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This medicine has stock or sales records and cannot be deleted. Disable it instead.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AutoFill([FromBody] MedicineAutoFillRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
                return Json(new { success = false, error = "Please enter the medicine name first." });

            var categories = await _db.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(cancellationToken);
            var types = await _db.MedicineTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync(cancellationToken);
            var units = await _db.Units.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync(cancellationToken);

            var suggestion = await _ai.SuggestMedicineDetailsAsync(
                request.Name,
                request.Strength,
                categories.Select(c => c.Name).ToList(),
                types.Select(t => t.Name).ToList(),
                units.Select(u => u.Name).ToList(),
                cancellationToken);

            if (!suggestion.Success)
                return Json(new { success = false, error = suggestion.Error });

            var user = CurrentUsername();
            int? genericId = null;
            string? genericText = null;

            if (!string.IsNullOrWhiteSpace(suggestion.GenericName))
            {
                var gName = suggestion.GenericName.Trim();
                var existingGeneric = await _db.Generics.FirstOrDefaultAsync(g => g.Name.ToLower() == gName.ToLower(), cancellationToken);
                if (existingGeneric == null)
                {
                    existingGeneric = new Generic { Name = gName, CreatedBy = string.IsNullOrWhiteSpace(user) ? "ai" : user };
                    _db.Generics.Add(existingGeneric);
                    await _db.SaveChangesAsync(cancellationToken);
                }
                genericId = existingGeneric.Id;
                genericText = existingGeneric.Name;
            }

            int? manufacturerId = null;
            string? manufacturerText = null;

            if (!string.IsNullOrWhiteSpace(suggestion.ManufacturerName))
            {
                var mName = suggestion.ManufacturerName.Trim();
                var existingMaker = await _db.Manufacturers.FirstOrDefaultAsync(m => m.Name.ToLower() == mName.ToLower(), cancellationToken);
                if (existingMaker == null)
                {
                    existingMaker = new Manufacturer { Name = mName, CreatedBy = string.IsNullOrWhiteSpace(user) ? "ai" : user };
                    _db.Manufacturers.Add(existingMaker);
                    await _db.SaveChangesAsync(cancellationToken);
                }
                manufacturerId = existingMaker.Id;
                manufacturerText = existingMaker.Name;
            }

            var categoryId = MatchLookupId(categories.Select(c => (c.Id, c.Name)), suggestion.CategoryName);
            var typeId = MatchLookupId(types.Select(t => (t.Id, t.Name)), suggestion.MedicineTypeName);
            var unitId = MatchLookupId(units.Select(u => (u.Id, u.Name)), suggestion.UnitName);

            return Json(new
            {
                success = true,
                strength = suggestion.Strength,
                genericId,
                genericName = genericText,
                manufacturerId,
                manufacturerName = manufacturerText,
                categoryId,
                medicineTypeId = typeId,
                unitId,
                unitsPerStrip = suggestion.UnitsPerStrip,
                stripsPerBox = suggestion.StripsPerBox
            });
        }

        private static int? MatchLookupId(IEnumerable<(int Id, string Name)> items, string? target)
        {
            if (string.IsNullOrWhiteSpace(target))
                return null;

            var clean = target.Trim();
            var list = items.ToList();

            var exact = list.FirstOrDefault(x => string.Equals(x.Name, clean, StringComparison.OrdinalIgnoreCase));
            if (exact.Id != 0)
                return exact.Id;

            var partial = list.FirstOrDefault(x =>
                x.Name.Contains(clean, StringComparison.OrdinalIgnoreCase) ||
                clean.Contains(x.Name, StringComparison.OrdinalIgnoreCase));

            return partial.Id != 0 ? partial.Id : null;
        }

        private async Task ValidateAsync(MedicineFormViewModel model, Medicine? existing)
        {
            var id = existing?.Id ?? 0;
            var name = (model.Name ?? string.Empty).Trim();
            var strength = (model.Strength ?? string.Empty).Trim();
            var barcode = (model.Barcode ?? string.Empty).Trim();

            if (name.Length > 0 && model.MedicineTypeId.HasValue)
            {
                var typeId = model.MedicineTypeId.Value;
                var duplicate = await _db.Medicines.AnyAsync(m =>
                    m.Id != id &&
                    m.MedicineTypeId == typeId &&
                    m.Name.ToLower() == name.ToLower() &&
                    (m.Strength ?? string.Empty).ToLower() == strength.ToLower());

                if (duplicate)
                    ModelState.AddModelError(nameof(model.Name), "A medicine with the same name, strength and type already exists.");
            }

            if (barcode.Length > 0 && await _db.Medicines.AnyAsync(m => m.Id != id && m.Barcode == barcode))
                ModelState.AddModelError(nameof(model.Barcode), "This barcode is already used by another medicine.");

            if (model.CategoryId.HasValue)
            {
                var categoryId = model.CategoryId.Value;
                var keep = existing?.CategoryId ?? 0;
                if (!await _db.Categories.AnyAsync(c => c.Id == categoryId && (c.IsActive || c.Id == keep)))
                    ModelState.AddModelError(nameof(model.CategoryId), "Please select an active category.");
            }

            if (model.MedicineTypeId.HasValue)
            {
                var typeId = model.MedicineTypeId.Value;
                var keep = existing?.MedicineTypeId ?? 0;
                if (!await _db.MedicineTypes.AnyAsync(t => t.Id == typeId && (t.IsActive || t.Id == keep)))
                    ModelState.AddModelError(nameof(model.MedicineTypeId), "Please select an active medicine type.");
            }

            if (model.UnitId.HasValue)
            {
                var unitId = model.UnitId.Value;
                var keep = existing?.UnitId ?? 0;
                if (!await _db.Units.AnyAsync(u => u.Id == unitId && (u.IsActive || u.Id == keep)))
                    ModelState.AddModelError(nameof(model.UnitId), "Please select an active unit.");
            }

            if (model.GenericId.HasValue)
            {
                var genericId = model.GenericId.Value;
                var keep = existing?.GenericId ?? 0;
                if (!await _db.Generics.AnyAsync(g => g.Id == genericId && (g.IsActive || g.Id == keep)))
                    ModelState.AddModelError(nameof(model.GenericId), "Please select an active generic name.");
            }

            if (model.ManufacturerId.HasValue)
            {
                var manufacturerId = model.ManufacturerId.Value;
                var keep = existing?.ManufacturerId ?? 0;
                if (!await _db.Manufacturers.AnyAsync(f => f.Id == manufacturerId && (f.IsActive || f.Id == keep)))
                    ModelState.AddModelError(nameof(model.ManufacturerId), "Please select an active manufacturer.");
            }
        }

        private static void Apply(Medicine medicine, MedicineFormViewModel model)
        {
            medicine.Name = model.Name.Trim();
            medicine.Strength = Clean(model.Strength);
            medicine.Barcode = Clean(model.Barcode);
            medicine.SellingPrice = model.SellingPrice!.Value;
            medicine.UnitsPerStrip = model.UnitsPerStrip < 1 ? 1 : model.UnitsPerStrip;
            medicine.StripsPerBox = model.StripsPerBox < 1 ? 1 : model.StripsPerBox;
            medicine.IsActive = model.IsActive;
            medicine.CategoryId = model.CategoryId!.Value;
            medicine.MedicineTypeId = model.MedicineTypeId!.Value;
            medicine.UnitId = model.UnitId!.Value;
            medicine.GenericId = model.GenericId;
            medicine.ManufacturerId = model.ManufacturerId;
        }

        private async Task<bool> TrySaveAsync()
        {
            try
            {
                await _db.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to save medicine.");
                ModelState.AddModelError(string.Empty, "The medicine could not be saved: " + (ex.InnerException?.Message ?? ex.Message));
                return false;
            }
        }

        private async Task LoadListsAsync(MedicineFormViewModel model)
        {
            model.Categories = await _db.Categories
                .AsNoTracking()
                .Where(c => c.IsActive || c.Id == model.CategoryId)
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.IsActive ? c.Name : c.Name + " (Disabled)" })
                .ToListAsync();

            model.Types = await _db.MedicineTypes
                .AsNoTracking()
                .Where(t => t.IsActive || t.Id == model.MedicineTypeId)
                .OrderBy(t => t.Name)
                .Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.IsActive ? t.Name : t.Name + " (Disabled)" })
                .ToListAsync();

            model.Units = await _db.Units
                .AsNoTracking()
                .Where(u => u.IsActive || u.Id == model.UnitId)
                .OrderBy(u => u.Name)
                .Select(u => new SelectListItem { Value = u.Id.ToString(), Text = u.IsActive ? u.Name : u.Name + " (Disabled)" })
                .ToListAsync();

            model.Generics = await _db.Generics
                .AsNoTracking()
                .Where(g => g.IsActive || g.Id == model.GenericId)
                .OrderBy(g => g.Name)
                .Select(g => new SelectListItem { Value = g.Id.ToString(), Text = g.IsActive ? g.Name : g.Name + " (Disabled)" })
                .ToListAsync();

            model.Manufacturers = await _db.Manufacturers
                .AsNoTracking()
                .Where(f => f.IsActive || f.Id == model.ManufacturerId)
                .OrderBy(f => f.Name)
                .Select(f => new SelectListItem { Value = f.Id.ToString(), Text = f.IsActive ? f.Name : f.Name + " (Disabled)" })
                .ToListAsync();
        }

        private string CurrentUsername()
        {
            return User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public CategoriesController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HasPermission("Categories", "View")]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var query = _db.Categories.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c => c.Name.ToLower().Contains(term));
            }

            var model = new PagedResult<CategoryListItem>
            {
                Search = search?.Trim(),
                TotalCount = await query.CountAsync()
            };
            model.Page = Math.Clamp(page, 1, model.TotalPages);

            model.Items = await query
                .OrderBy(c => c.Name)
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(c => new CategoryListItem
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .ToListAsync();

            return View(model);
        }

        [HttpGet]
        [HasPermission("Categories", "View")]
        public async Task<IActionResult> GridData([FromQuery] GridRequest request)
        {
            var query = _db.Categories.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLower();
                query = query.Where(c => c.Name.ToLower().Contains(term));
            }

            var desc = request.IsDesc;
            IOrderedQueryable<Category> ordered = (request.SortField ?? string.Empty).ToLower() switch
            {
                "description" => desc ? query.OrderByDescending(c => c.Description) : query.OrderBy(c => c.Description),
                "isactive" => desc ? query.OrderByDescending(c => c.IsActive) : query.OrderBy(c => c.IsActive),
                _ => desc ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name)
            };

            var result = await ordered
                .ThenBy(c => c.Id)
                .Select(c => new CategoryListItem
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .ToGridResultAsync(request);

            return Json(result);
        }

        [HttpGet]
        [HasPermission("Categories", "Add")]
        public IActionResult Create()
        {
            return View("Form", new CategoryFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Categories", "Add")]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View("Form", model);

            var name = model.Name.Trim();

            if (await _db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower()))
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
                return View("Form", model);
            }

            _db.Categories.Add(new Category
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                IsActive = model.IsActive,
                CreatedBy = CurrentUsername()
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = "Category created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [HasPermission("Categories", "Edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (category == null)
                return NotFound();

            return View("Form", new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Categories", "Edit")]
        public async Task<IActionResult> Edit(CategoryFormViewModel model)
        {
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == model.Id);
            if (category == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View("Form", model);

            var name = model.Name.Trim();

            if (await _db.Categories.AnyAsync(c => c.Id != category.Id && c.Name.ToLower() == name.ToLower()))
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
                return View("Form", model);
            }

            category.Name = name;
            category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            category.IsActive = model.IsActive;
            category.UpdatedAt = DateTime.UtcNow;
            category.UpdatedBy = CurrentUsername();
            await _db.SaveChangesAsync();

            TempData["Success"] = "Category updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Categories", "Edit")]
        public async Task<IActionResult> Toggle(int id)
        {
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null)
                return NotFound();

            category.IsActive = !category.IsActive;
            category.UpdatedAt = DateTime.UtcNow;
            category.UpdatedBy = CurrentUsername();
            await _db.SaveChangesAsync();

            TempData["Success"] = category.IsActive ? "Category enabled successfully." : "Category disabled successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Categories", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null)
                return NotFound();

            try
            {
                _db.Categories.Remove(category);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Category deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This category is used by other records and cannot be deleted. Disable the category instead.";
            }

            return RedirectToAction(nameof(Index));
        }

        private string CurrentUsername()
        {
            return User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        }
    }
}

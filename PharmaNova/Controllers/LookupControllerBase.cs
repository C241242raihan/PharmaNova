
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public abstract class LookupControllerBase<T> : Controller where T : LookupBase, new()
    {
        protected readonly ApplicationDbContext Db;

        protected LookupControllerBase(ApplicationDbContext db)
        {
            Db = db;
        }

        protected abstract string MenuCode { get; }
        protected abstract string Plural { get; }
        protected abstract string Singular { get; }
        protected abstract string Subtitle { get; }

        private DbSet<T> Items => Db.Set<T>();

        private void Prepare()
        {
            ViewData["Title"] = Plural;
            ViewData["Plural"] = Plural;
            ViewData["Singular"] = Singular;
            ViewData["Subtitle"] = Subtitle;
            ViewData["MenuCode"] = MenuCode;
        }

        private string CurrentUsername()
        {
            return User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        }

        protected async Task<IActionResult> IndexCore(string? search, int page)
        {
            var query = Items.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(x => x.Name.ToLower().Contains(term));
            }

            var model = new PagedResult<LookupListItem>
            {
                Search = search?.Trim(),
                TotalCount = await query.CountAsync()
            };
            model.Page = Math.Clamp(page, 1, model.TotalPages);

            model.Items = await query
                .OrderBy(x => x.Name)
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(x => new LookupListItem
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    IsActive = x.IsActive
                })
                .ToListAsync();

            Prepare();
            return View("LookupIndex", model);
        }

        protected async Task<IActionResult> GridDataCore(GridRequest request)
        {
            var query = Items.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLower();
                query = query.Where(x => x.Name.ToLower().Contains(term));
            }

            var desc = request.IsDesc;
            IOrderedQueryable<T> ordered = (request.SortField ?? string.Empty).ToLower() switch
            {
                "description" => desc ? query.OrderByDescending(x => x.Description) : query.OrderBy(x => x.Description),
                "isactive" => desc ? query.OrderByDescending(x => x.IsActive) : query.OrderBy(x => x.IsActive),
                _ => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name)
            };

            var result = await ordered
                .ThenBy(x => x.Id)
                .Select(x => new LookupListItem
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    IsActive = x.IsActive
                })
                .ToGridResultAsync(request);

            return Json(result);
        }

        protected IActionResult CreateGetCore()
        {
            Prepare();
            return View("LookupForm", new LookupFormViewModel());
        }

        protected async Task<IActionResult> CreatePostCore(LookupFormViewModel model)
        {
            Prepare();

            if (!ModelState.IsValid)
                return View("LookupForm", model);

            var name = model.Name.Trim();

            if (await Items.AnyAsync(x => x.Name.ToLower() == name.ToLower()))
            {
                ModelState.AddModelError(nameof(model.Name), $"A {Singular.ToLower()} with this name already exists.");
                return View("LookupForm", model);
            }

            Items.Add(new T
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                IsActive = model.IsActive,
                CreatedBy = CurrentUsername()
            });
            await Db.SaveChangesAsync();

            TempData["Success"] = $"{Singular} created successfully.";
            return RedirectToAction("Index");
        }

        protected async Task<IActionResult> EditGetCore(int id)
        {
            var item = await Items.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (item == null)
                return NotFound();

            Prepare();
            return View("LookupForm", new LookupFormViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                IsActive = item.IsActive
            });
        }

        protected async Task<IActionResult> EditPostCore(LookupFormViewModel model)
        {
            var item = await Items.FirstOrDefaultAsync(x => x.Id == model.Id);
            if (item == null)
                return NotFound();

            Prepare();

            if (!ModelState.IsValid)
                return View("LookupForm", model);

            var name = model.Name.Trim();

            if (await Items.AnyAsync(x => x.Id != item.Id && x.Name.ToLower() == name.ToLower()))
            {
                ModelState.AddModelError(nameof(model.Name), $"A {Singular.ToLower()} with this name already exists.");
                return View("LookupForm", model);
            }

            item.Name = name;
            item.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            item.IsActive = model.IsActive;
            item.UpdatedAt = DateTime.UtcNow;
            item.UpdatedBy = CurrentUsername();
            await Db.SaveChangesAsync();

            TempData["Success"] = $"{Singular} updated successfully.";
            return RedirectToAction("Index");
        }

        protected async Task<IActionResult> ToggleCore(int id)
        {
            var item = await Items.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null)
                return NotFound();

            item.IsActive = !item.IsActive;
            item.UpdatedAt = DateTime.UtcNow;
            item.UpdatedBy = CurrentUsername();
            await Db.SaveChangesAsync();

            TempData["Success"] = item.IsActive
                ? $"{Singular} enabled successfully."
                : $"{Singular} disabled successfully.";
            return RedirectToAction("Index");
        }

        protected async Task<IActionResult> DeleteCore(int id)
        {
            var item = await Items.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null)
                return NotFound();

            try
            {
                Items.Remove(item);
                await Db.SaveChangesAsync();
                TempData["Success"] = $"{Singular} deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"This {Singular.ToLower()} is used by other records and cannot be deleted. Disable it instead.";
            }

            return RedirectToAction("Index");
        }
    }
}

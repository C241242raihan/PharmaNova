
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public RolesController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HasPermission("Roles", "View")]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var query = _db.UserRoles.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(r => r.RoleName.ToLower().Contains(term));
            }

            var model = new PagedResult<RoleListItem>
            {
                Search = search?.Trim(),
                TotalCount = await query.CountAsync()
            };

            model.Page = Math.Clamp(page, 1, model.TotalPages);

            model.Items = await query
                .OrderBy(r => r.RoleName)
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(r => new RoleListItem
                {
                    Id = r.Id,
                    RoleName = r.RoleName,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    IsSystem = r.IsSystem,
                    UserCount = r.Users.Count
                })
                .ToListAsync();

            return View(model);
        }

        [HttpGet]
        [HasPermission("Roles", "View")]
        public async Task<IActionResult> GridData([FromQuery] GridRequest request)
        {
            var query = _db.UserRoles.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLower();
                query = query.Where(r => r.RoleName.ToLower().Contains(term));
            }

            var desc = request.IsDesc;

            IOrderedQueryable<UserRole> ordered = (request.SortField ?? string.Empty).ToLower() switch
            {
                "description" => desc ? query.OrderByDescending(r => r.Description) : query.OrderBy(r => r.Description),
                "usercount" => desc ? query.OrderByDescending(r => r.Users.Count) : query.OrderBy(r => r.Users.Count),
                "isactive" => desc ? query.OrderByDescending(r => r.IsActive) : query.OrderBy(r => r.IsActive),
                "issystem" => desc ? query.OrderByDescending(r => r.IsSystem) : query.OrderBy(r => r.IsSystem),
                _ => desc ? query.OrderByDescending(r => r.RoleName) : query.OrderBy(r => r.RoleName)
            };

            var result = await ordered
                .ThenBy(r => r.Id)
                .Select(r => new RoleListItem
                {
                    Id = r.Id,
                    RoleName = r.RoleName,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    IsSystem = r.IsSystem,
                    UserCount = r.Users.Count
                })
                .ToGridResultAsync(request);

            return Json(result);
        }

        [HttpGet]
        [HasPermission("Roles", "Add")]
        public IActionResult Create()
        {
            return View("Form", new RoleFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Roles", "Add")]
        public async Task<IActionResult> Create(RoleFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View("Form", model);

            var name = model.RoleName.Trim();

            if (await _db.UserRoles.AnyAsync(r => r.RoleName.ToLower() == name.ToLower()))
            {
                ModelState.AddModelError(nameof(model.RoleName), "A role with this name already exists.");
                return View("Form", model);
            }

            _db.UserRoles.Add(new UserRole
            {
                RoleName = name,
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                IsActive = model.IsActive
            });

            await _db.SaveChangesAsync();

            TempData["Success"] = "Role created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [HasPermission("Roles", "Edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var role = await _db.UserRoles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (role == null)
                return NotFound();

            return View("Form", new RoleFormViewModel
            {
                Id = role.Id,
                RoleName = role.RoleName,
                Description = role.Description,
                IsActive = role.IsActive,
                IsSystem = role.IsSystem
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Roles", "Edit")]
        public async Task<IActionResult> Edit(RoleFormViewModel model)
        {
            var role = await _db.UserRoles.FirstOrDefaultAsync(r => r.Id == model.Id);
            if (role == null)
                return NotFound();

            model.IsSystem = role.IsSystem;

            if (!ModelState.IsValid)
                return View("Form", model);

            var name = model.RoleName.Trim();

            if (!role.IsSystem &&
                await _db.UserRoles.AnyAsync(r => r.Id != role.Id && r.RoleName.ToLower() == name.ToLower()))
            {
                ModelState.AddModelError(nameof(model.RoleName), "A role with this name already exists.");
                return View("Form", model);
            }

            if (!role.IsSystem)
            {
                role.RoleName = name;
                role.IsActive = model.IsActive;
            }

            role.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

            await _db.SaveChangesAsync();

            TempData["Success"] = "Role updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Roles", "Edit")]
        public async Task<IActionResult> Toggle(int id)
        {
            var role = await _db.UserRoles.FirstOrDefaultAsync(r => r.Id == id);
            if (role == null)
                return NotFound();

            if (role.IsSystem)
            {
                TempData["Error"] = "A system role cannot be disabled.";
                return RedirectToAction(nameof(Index));
            }

            role.IsActive = !role.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = role.IsActive ? "Role enabled successfully." : "Role disabled successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Roles", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var role = await _db.UserRoles.FirstOrDefaultAsync(r => r.Id == id);
            if (role == null)
                return NotFound();

            if (role.IsSystem)
            {
                TempData["Error"] = "A system role cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            var userCount = await _db.UserInfos.CountAsync(u => u.UserRoleId == role.Id);

            if (userCount > 0)
            {
                TempData["Error"] = $"This role is assigned to {userCount} user(s) and cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _db.UserRoles.Remove(role);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Role deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}

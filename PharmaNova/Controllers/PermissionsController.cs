using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class PermissionsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public PermissionsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HasPermission("Permissions", "View")]
        public async Task<IActionResult> Index(int? roleId)
        {
            var roles = await _db.UserRoles.AsNoTracking().OrderBy(r => r.RoleName).ToListAsync();

            var selected = roles.FirstOrDefault(r => r.Id == roleId)
                ?? roles.FirstOrDefault(r => !r.IsSystem)
                ?? roles.First();

            return View(await BuildAsync(selected, roles));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Permissions", "Edit")]
        public async Task<IActionResult> Save(PermissionsViewModel model)
        {
            var role = await _db.UserRoles.FirstOrDefaultAsync(r => r.Id == model.RoleId);
            if (role == null)
                return NotFound();

            if (role.IsSystem)
            {
                TempData["Error"] = "The Admin role always has full access and cannot be modified.";
                return RedirectToAction(nameof(Index), new { roleId = role.Id });
            }

            var menus = await _db.Menus.Where(m => m.IsActive).ToListAsync();
            var existing = await _db.RolePermissions.Where(p => p.UserRoleId == role.Id).ToListAsync();

            foreach (var item in model.Items)
            {
                var menu = menus.FirstOrDefault(m => m.Id == item.MenuId);
                if (menu == null)
                    continue;

                var canView = item.CanView || item.CanAdd || item.CanEdit || item.CanDelete;
                var row = existing.FirstOrDefault(p => p.MenuId == menu.Id);

                if (row == null)
                {
                    if (!canView)
                        continue;

                    row = new RolePermission { UserRoleId = role.Id, MenuId = menu.Id };
                    _db.RolePermissions.Add(row);
                }

                row.CanView = canView;
                row.CanAdd = item.CanAdd;
                row.CanEdit = item.CanEdit;
                row.CanDelete = item.CanDelete;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = "Permissions saved successfully.";
            return RedirectToAction(nameof(Index), new { roleId = role.Id });
        }

        private async Task<PermissionsViewModel> BuildAsync(UserRole role, List<UserRole> roles)
        {
            var menus = await _db.Menus
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.SortOrder)
                .ToListAsync();

            var existing = await _db.RolePermissions
                .AsNoTracking()
                .Where(p => p.UserRoleId == role.Id)
                .ToListAsync();

            var model = new PermissionsViewModel
            {
                RoleId = role.Id,
                RoleName = role.RoleName,
                IsSystem = role.IsSystem,
                Roles = roles.Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = r.IsActive ? r.RoleName : r.RoleName + " (Disabled)",
                    Selected = r.Id == role.Id
                }).ToList()
            };

            foreach (var menu in menus)
            {
                var row = existing.FirstOrDefault(p => p.MenuId == menu.Id);

                model.Items.Add(new PermissionRowViewModel
                {
                    MenuId = menu.Id,
                    Title = menu.Title,
                    CanView = role.IsSystem || (row?.CanView ?? false),
                    CanAdd = role.IsSystem || (row?.CanAdd ?? false),
                    CanEdit = role.IsSystem || (row?.CanEdit ?? false),
                    CanDelete = role.IsSystem || (row?.CanDelete ?? false)
                });
            }

            return model;
        }
    }
}
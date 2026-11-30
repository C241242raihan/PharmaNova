
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly PasswordHasher<UserInfo> _hasher = new();

        public UsersController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HasPermission("Users", "View")]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var query = _db.UserInfos.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(u =>
                    u.FullName.ToLower().Contains(term) ||
                    u.Username.ToLower().Contains(term) ||
                    (u.Email != null && u.Email.ToLower().Contains(term)));
            }

            var model = new PagedResult<UserListItem>
            {
                Search = search?.Trim(),
                TotalCount = await query.CountAsync()
            };

            model.Page = Math.Clamp(page, 1, model.TotalPages);

            model.Items = await query
                .OrderBy(u => u.FullName)
                .Skip((model.Page - 1) * model.PageSize)
                .Take(model.PageSize)
                .Select(u => new UserListItem
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Username = u.Username,
                    Email = u.Email,
                    RoleName = u.UserRole != null ? u.UserRole.RoleName : string.Empty,
                    IsActive = u.IsActive,
                    LastLoginAt = u.LastLoginAt
                })
                .ToListAsync();

            return View(model);
        }

        [HttpGet]
        [HasPermission("Users", "View")]
        public async Task<IActionResult> GridData([FromQuery] GridRequest request)
        {
            var query = _db.UserInfos.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim().ToLower();
                query = query.Where(u =>
                    u.FullName.ToLower().Contains(term) ||
                    u.Username.ToLower().Contains(term) ||
                    (u.Email != null && u.Email.ToLower().Contains(term)));
            }

            var desc = request.IsDesc;

            IOrderedQueryable<UserInfo> ordered = (request.SortField ?? string.Empty).ToLower() switch
            {
                "username" => desc ? query.OrderByDescending(u => u.Username) : query.OrderBy(u => u.Username),
                "email" => desc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
                "rolename" => desc ? query.OrderByDescending(u => u.UserRole!.RoleName) : query.OrderBy(u => u.UserRole!.RoleName),
                "isactive" => desc ? query.OrderByDescending(u => u.IsActive) : query.OrderBy(u => u.IsActive),
                "lastloginat" => desc ? query.OrderByDescending(u => u.LastLoginAt) : query.OrderBy(u => u.LastLoginAt),
                _ => desc ? query.OrderByDescending(u => u.FullName) : query.OrderBy(u => u.FullName)
            };

            var result = await ordered
                .ThenBy(u => u.Id)
                .Select(u => new UserListItem
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Username = u.Username,
                    Email = u.Email,
                    RoleName = u.UserRole != null ? u.UserRole.RoleName : string.Empty,
                    IsActive = u.IsActive,
                    LastLoginAt = u.LastLoginAt
                })
                .ToGridResultAsync(request);

            return Json(result);
        }

        [HttpGet]
        [HasPermission("Users", "Add")]
        public async Task<IActionResult> Create()
        {
            var model = new UserFormViewModel();
            await LoadRolesAsync(model);
            return View("Form", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Users", "Add")]
        public async Task<IActionResult> Create(UserFormViewModel model)
        {
            var username = (model.Username ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Password is required.");

            if (!string.IsNullOrEmpty(username) &&
                await _db.UserInfos.AnyAsync(u => u.Username.ToLower() == username.ToLower()))
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");

            if (model.UserRoleId.HasValue)
            {
                var role = await _db.UserRoles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == model.UserRoleId.Value);
                if (role == null || !role.IsActive)
                    ModelState.AddModelError(nameof(model.UserRoleId), "Please select an active role.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRolesAsync(model);
                return View("Form", model);
            }

            var company = await _db.Companies.FirstAsync();

            var user = new UserInfo
            {
                FullName = model.FullName.Trim(),
                Username = username,
                Email = Clean(model.Email),
                Phone = Clean(model.Phone),
                CompanyId = company.Id,
                UserRoleId = model.UserRoleId!.Value,
                IsActive = model.IsActive
            };

            user.PasswordHash = _hasher.HashPassword(user, model.Password!);

            _db.UserInfos.Add(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = "User created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [HasPermission("Users", "Edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _db.UserInfos.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
                return NotFound();

            var model = new UserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                Phone = user.Phone,
                UserRoleId = user.UserRoleId,
                IsActive = user.IsActive
            };

            await LoadRolesAsync(model);
            return View("Form", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Users", "Edit")]
        public async Task<IActionResult> Edit(UserFormViewModel model)
        {
            var user = await _db.UserInfos.Include(u => u.UserRole).FirstOrDefaultAsync(u => u.Id == model.Id);
            if (user == null)
                return NotFound();

            var username = (model.Username ?? string.Empty).Trim();

            if (!string.IsNullOrEmpty(username) &&
                await _db.UserInfos.AnyAsync(u => u.Id != user.Id && u.Username.ToLower() == username.ToLower()))
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");

            var roleChanged = model.UserRoleId.HasValue && model.UserRoleId.Value != user.UserRoleId;

            if (roleChanged)
            {
                var newRole = await _db.UserRoles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == model.UserRoleId!.Value);
                if (newRole == null || !newRole.IsActive)
                    ModelState.AddModelError(nameof(model.UserRoleId), "Please select an active role.");
            }

            if (roleChanged || !model.IsActive)
            {
                if (user.Id == CurrentUserId())
                    ModelState.AddModelError(string.Empty, "You cannot change your own role or disable your own account.");
                else if (await IsLastActiveSystemUserAsync(user))
                    ModelState.AddModelError(string.Empty, "At least one active administrator is required.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRolesAsync(model);
                return View("Form", model);
            }

            user.FullName = model.FullName.Trim();
            user.Username = username;
            user.Email = Clean(model.Email);
            user.Phone = Clean(model.Phone);
            user.UserRoleId = model.UserRoleId!.Value;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrWhiteSpace(model.Password))
                user.PasswordHash = _hasher.HashPassword(user, model.Password);

            await _db.SaveChangesAsync();

            TempData["Success"] = "User updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Users", "Edit")]
        public async Task<IActionResult> Toggle(int id)
        {
            var user = await _db.UserInfos.Include(u => u.UserRole).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
                return NotFound();

            if (user.Id == CurrentUserId())
            {
                TempData["Error"] = "You cannot disable your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (user.IsActive && await IsLastActiveSystemUserAsync(user))
            {
                TempData["Error"] = "At least one active administrator is required.";
                return RedirectToAction(nameof(Index));
            }

            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = user.IsActive ? "User enabled successfully." : "User disabled successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Users", "Delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _db.UserInfos.Include(u => u.UserRole).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
                return NotFound();

            if (user.Id == CurrentUserId())
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (await IsLastActiveSystemUserAsync(user))
            {
                TempData["Error"] = "At least one active administrator is required.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _db.UserInfos.Remove(user);
                await _db.SaveChangesAsync();
                TempData["Success"] = "User deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "This user is linked to other records and cannot be deleted. Disable the account instead.";
            }

            return RedirectToAction(nameof(Index));
        }

        private int CurrentUserId()
        {
            return int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
        }

        private async Task<bool> IsLastActiveSystemUserAsync(UserInfo user)
        {
            if (user.UserRole == null || !user.UserRole.IsSystem || !user.IsActive)
                return false;

            return !await _db.UserInfos.AnyAsync(u =>
                u.Id != user.Id &&
                u.IsActive &&
                u.UserRole != null &&
                u.UserRole.IsSystem);
        }

        private async Task LoadRolesAsync(UserFormViewModel model)
        {
            model.Roles = await _db.UserRoles
                .AsNoTracking()
                .Where(r => r.IsActive || r.Id == model.UserRoleId)
                .OrderBy(r => r.RoleName)
                .Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = r.IsActive ? r.RoleName : r.RoleName + " (Disabled)"
                })
                .ToListAsync();
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}

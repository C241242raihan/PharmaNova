using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;

namespace PharmaNova.Services
{
    public class MenuPermission
    {
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class UserAccess
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public bool IsActive { get; set; }
        public Dictionary<string, MenuPermission> Permissions { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<Menu> VisibleMenus { get; } = new();
    }

    public interface IPermissionService
    {
        Task<UserAccess?> GetAccessAsync(int userId);
        Task<UserAccess?> GetCurrentAsync();
        Task<bool> HasAsync(string menuCode, string action);
    }

    public class PermissionService : IPermissionService
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly Dictionary<int, UserAccess?> _cache = new();

        public PermissionService(ApplicationDbContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<UserAccess?> GetAccessAsync(int userId)
        {
            if (_cache.TryGetValue(userId, out var cached))
                return cached;

            var user = await _db.UserInfos
                .AsNoTracking()
                .Include(u => u.UserRole)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null || user.UserRole == null)
            {
                _cache[userId] = null;
                return null;
            }

            var access = new UserAccess
            {
                UserId = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                RoleId = user.UserRole.Id,
                RoleName = user.UserRole.RoleName,
                IsSystem = user.UserRole.IsSystem,
                IsActive = user.IsActive && user.UserRole.IsActive
            };

            var menus = await _db.Menus
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.SortOrder)
                .ToListAsync();

            var rows = await _db.RolePermissions
                .AsNoTracking()
                .Where(p => p.UserRoleId == user.UserRoleId)
                .ToListAsync();

            foreach (var menu in menus)
            {
                var row = rows.FirstOrDefault(r => r.MenuId == menu.Id);

                var permission = access.IsSystem
                    ? new MenuPermission { CanView = true, CanAdd = true, CanEdit = true, CanDelete = true }
                    : new MenuPermission
                    {
                        CanView = row?.CanView ?? false,
                        CanAdd = row?.CanAdd ?? false,
                        CanEdit = row?.CanEdit ?? false,
                        CanDelete = row?.CanDelete ?? false
                    };

                access.Permissions[menu.Code] = permission;

                if (permission.CanView)
                    access.VisibleMenus.Add(menu);
            }

            _cache[userId] = access;
            return access;
        }

        public async Task<UserAccess?> GetCurrentAsync()
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(value, out var userId))
                return null;

            return await GetAccessAsync(userId);
        }

        public async Task<bool> HasAsync(string menuCode, string action)
        {
            var access = await GetCurrentAsync();

            if (access == null || !access.IsActive)
                return false;

            if (!access.Permissions.TryGetValue(menuCode, out var permission))
                return false;

            return action.ToLowerInvariant() switch
            {
                "view" => permission.CanView,
                "add" => permission.CanAdd,
                "edit" => permission.CanEdit,
                "delete" => permission.CanDelete,
                _ => false
            };
        }
    }
}
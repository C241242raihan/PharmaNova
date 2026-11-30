using System.Globalization;
using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class GridDataController : Controller
    {
        private const int ExportLimit = 10000;
        private const int PreviewLimit = 100;

        private readonly ApplicationDbContext _db;
        private readonly IExportService _export;
        private readonly ISettingService _settings;

        public GridDataController(ApplicationDbContext db, IExportService export, ISettingService settings)
        {
            _db = db;
            _export = export;
            _settings = settings;
        }

        [HttpGet]
        [HasPermission("Users", "View")]
        public async Task<IActionResult> Users(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(UsersQuery(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("Users", "View")]
        public async Task<IActionResult> ExportUsers(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
        {
            var rows = await UsersQuery(search, sortField, sortDir).Take(ExportLimit).ToListAsync();
            var table = await NewTableAsync("Users", new[] { "#", "Full Name", "Username", "Email", "Role", "Status", "Last Login" }, search, tz);

            var number = 0;
            foreach (var r in rows)
            {
                table.Rows.Add(new[]
                {
                    (++number).ToString(), r.FullName, r.Username, Dash(r.Email), r.RoleName,
                    StatusText(r.IsActive), LocalTime(r.LastLoginAt, tz)
                });
            }

            return BuildFile(table, format, tz);
        }

        [HttpGet]
        [HasPermission("Roles", "View")]
        public async Task<IActionResult> Roles(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(RolesQuery(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("Roles", "View")]
        public async Task<IActionResult> ExportRoles(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
        {
            var rows = await RolesQuery(search, sortField, sortDir).Take(ExportLimit).ToListAsync();
            var table = await NewTableAsync("Roles", new[] { "#", "Role Name", "Description", "Users", "Status" }, search, tz);

            var number = 0;
            foreach (var r in rows)
            {
                table.Rows.Add(new[]
                {
                    (++number).ToString(), r.IsSystem ? r.RoleName + " (System)" : r.RoleName,
                    Dash(r.Description), r.UserCount.ToString(), StatusText(r.IsActive)
                });
            }

            return BuildFile(table, format, tz);
        }

        [HttpGet]
        [HasPermission("Categories", "View")]
        public async Task<IActionResult> Categories(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(CategoriesQuery(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("Categories", "View")]
        public Task<IActionResult> ExportCategories(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
            => ExportLookup("Categories", CategoriesQuery(search, sortField, sortDir), format, search, tz);

        [HttpGet]
        [HasPermission("MedicineTypes", "View")]
        public async Task<IActionResult> MedicineTypes(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(LookupQuery<MedicineType>(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("MedicineTypes", "View")]
        public Task<IActionResult> ExportMedicineTypes(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
            => ExportLookup("Medicine Types", LookupQuery<MedicineType>(search, sortField, sortDir), format, search, tz);

        [HttpGet]
        [HasPermission("Units", "View")]
        public async Task<IActionResult> Units(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(LookupQuery<Unit>(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("Units", "View")]
        public Task<IActionResult> ExportUnits(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
            => ExportLookup("Units", LookupQuery<Unit>(search, sortField, sortDir), format, search, tz);

        [HttpGet]
        [HasPermission("Generics", "View")]
        public async Task<IActionResult> Generics(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(LookupQuery<Generic>(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("Generics", "View")]
        public Task<IActionResult> ExportGenerics(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
            => ExportLookup("Generics", LookupQuery<Generic>(search, sortField, sortDir), format, search, tz);

        [HttpGet]
        [HasPermission("Manufacturers", "View")]
        public async Task<IActionResult> Manufacturers(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(LookupQuery<Manufacturer>(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("Manufacturers", "View")]
        public Task<IActionResult> ExportManufacturers(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
            => ExportLookup("Manufacturers", LookupQuery<Manufacturer>(search, sortField, sortDir), format, search, tz);

        [HttpGet]
        [HasPermission("PaymentMethods", "View")]
        public async Task<IActionResult> PaymentMethods(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
            => await PageResult(LookupQuery<PaymentMethod>(search, sortField, sortDir), page, size);

        [HttpGet]
        [HasPermission("PaymentMethods", "View")]
        public Task<IActionResult> ExportPaymentMethods(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
            => ExportLookup("Payment Methods", LookupQuery<PaymentMethod>(search, sortField, sortDir), format, search, tz);

        private IQueryable<GridUserRow> UsersQuery(string? search, string? sortField, string? sortDir)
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

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "username" => Order(query, u => u.Username, desc, u => u.Id),
                "email" => Order(query, u => u.Email, desc, u => u.Id),
                "roleName" => Order(query, u => u.UserRole!.RoleName, desc, u => u.Id),
                "isActive" => Order(query, u => u.IsActive, desc, u => u.Id),
                "lastLoginAt" => Order(query, u => u.LastLoginAt, desc, u => u.Id),
                _ => Order(query, u => u.FullName, desc, u => u.Id)
            };

            var currentId = CurrentUserId();

            return query.Select(u => new GridUserRow
            {
                Id = u.Id,
                FullName = u.FullName,
                Username = u.Username,
                Email = u.Email,
                RoleName = u.UserRole != null ? u.UserRole.RoleName : string.Empty,
                IsActive = u.IsActive,
                LastLoginAt = u.LastLoginAt,
                IsSelf = u.Id == currentId
            });
        }

        private IQueryable<GridRoleRow> RolesQuery(string? search, string? sortField, string? sortDir)
        {
            var query = _db.UserRoles.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(r => r.RoleName.ToLower().Contains(term));
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "description" => Order(query, r => r.Description, desc, r => r.Id),
                "userCount" => Order(query, r => r.Users.Count, desc, r => r.Id),
                "isActive" => Order(query, r => r.IsActive, desc, r => r.Id),
                _ => Order(query, r => r.RoleName, desc, r => r.Id)
            };

            return query.Select(r => new GridRoleRow
            {
                Id = r.Id,
                RoleName = r.RoleName,
                Description = r.Description,
                UserCount = r.Users.Count,
                IsActive = r.IsActive,
                IsSystem = r.IsSystem
            });
        }

        private IQueryable<GridLookupRow> CategoriesQuery(string? search, string? sortField, string? sortDir)
        {
            var query = _db.Categories.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c => c.Name.ToLower().Contains(term));
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "description" => Order(query, c => c.Description, desc, c => c.Id),
                "isActive" => Order(query, c => c.IsActive, desc, c => c.Id),
                _ => Order(query, c => c.Name, desc, c => c.Id)
            };

            return query.Select(c => new GridLookupRow
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive
            });
        }

        private IQueryable<GridLookupRow> LookupQuery<T>(string? search, string? sortField, string? sortDir)
            where T : LookupBase
        {
            var query = _db.Set<T>().AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(x => x.Name.ToLower().Contains(term));
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "description" => Order(query, x => x.Description, desc, x => x.Id),
                "isActive" => Order(query, x => x.IsActive, desc, x => x.Id),
                _ => Order(query, x => x.Name, desc, x => x.Id)
            };

            return query.Select(x => new GridLookupRow
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                IsActive = x.IsActive
            });
        }

        private async Task<IActionResult> ExportLookup(string title, IQueryable<GridLookupRow> query, string format, string? search, int tz)
        {
            var rows = await query.Take(ExportLimit).ToListAsync();
            var table = await NewTableAsync(title, new[] { "#", "Name", "Description", "Status" }, search, tz);

            var number = 0;
            foreach (var r in rows)
                table.Rows.Add(new[] { (++number).ToString(), r.Name, Dash(r.Description), StatusText(r.IsActive) });

            return BuildFile(table, format, tz);
        }

        private async Task<ExportTable> NewTableAsync(string title, string[] headers, string? search, int tz)
        {
            var shop = await _settings.GetAsync();

            return new ExportTable
            {
                Title = title,
                ShopName = shop.ShopName,
                GeneratedBy = User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty,
                GeneratedAt = FormatTime(DateTime.UtcNow, tz),
                Filter = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                Headers = headers.ToList()
            };
        }

        private IActionResult BuildFile(ExportTable table, string format, int tz)
        {
            if (string.Equals(format, "preview", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new
                {
                    title = table.Title,
                    shopName = table.ShopName,
                    generatedBy = table.GeneratedBy,
                    generatedAt = table.GeneratedAt,
                    filter = table.Filter,
                    headers = table.Headers,
                    rows = table.Rows.Take(PreviewLimit).ToList(),
                    total = table.Rows.Count
                });
            }

            if (string.Equals(format, "pdfview", StringComparison.OrdinalIgnoreCase))
                return File(_export.ToPdf(table), "application/pdf");

            var stamp = LocalNow(tz).ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture);
            var baseName = table.Title.Replace(' ', '_') + "_" + stamp;

            if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
                return File(_export.ToPdf(table), "application/pdf", baseName + ".pdf");

            return File(
                _export.ToExcel(table),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                baseName + ".xlsx");
        }

        private async Task<IActionResult> PageResult<T>(IQueryable<T> query, int page, int size)
        {
            size = Math.Clamp(size, 1, 100);

            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, lastPage);

            var data = await query
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync();

            return Json(new { last_page = lastPage, last_row = total, data });
        }

        private static IQueryable<T> Order<T, TKey>(IQueryable<T> query, Expression<Func<T, TKey>> key, bool desc, Expression<Func<T, int>> id)
        {
            var ordered = desc ? query.OrderByDescending(key) : query.OrderBy(key);
            return ordered.ThenBy(id);
        }

        private static bool IsDesc(string? sortDir)
        {
            return string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        }

        private static DateTime LocalNow(int tz)
        {
            return DateTime.UtcNow.AddMinutes(-Math.Clamp(tz, -840, 840));
        }

        private static string FormatTime(DateTime utc, int tz)
        {
            var local = DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddMinutes(-Math.Clamp(tz, -840, 840));
            return local.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture);
        }

        private static string LocalTime(DateTime? utc, int tz)
        {
            return utc.HasValue ? FormatTime(utc.Value, tz) : "Never";
        }

        private static string Dash(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? "-" : value;
        }

        private static string StatusText(bool isActive)
        {
            return isActive ? "Active" : "Disabled";
        }

        private int CurrentUserId()
        {
            return int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
        }
    }
}
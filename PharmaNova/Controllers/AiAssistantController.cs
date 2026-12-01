using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class AiAssistantController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ISettingService _settings;
        private readonly IPermissionService _permissions;
        private readonly IAiAssistantService _aiAssistant;

        public AiAssistantController(
            ApplicationDbContext db,
            ISettingService settings,
            IPermissionService permissions,
            IAiAssistantService aiAssistant)
        {
            _db = db;
            _settings = settings;
            _permissions = permissions;
            _aiAssistant = aiAssistant;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await _permissions.HasAsync("AiAssistant", "View"))
            {
                return Forbid();
            }

            var shop = await _settings.GetAsync();
            var access = await _permissions.GetCurrentAsync();
            var localToday = DateTime.Now.Date;
            var todayDateOnly = DateOnly.FromDateTime(localToday);
            var expiryLimitDate = todayDateOnly.AddDays(shop.ExpiryAlertDays);

            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTomorrowStart = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();

            var isAdmin = await IsAdminUserAsync(access);

            var medicines = await _db.Medicines
                .AsNoTracking()
                .Where(m => m.IsActive)
                .Select(m => new
                {
                    m.Id,
                    ValidStock = m.Batches
                        .Where(b => b.Quantity > 0 && b.ExpiryDate >= todayDateOnly)
                        .Sum(b => (int?)b.Quantity) ?? 0
                })
                .ToListAsync();

            var expiringCount = await _db.StockBatches
                .AsNoTracking()
                .CountAsync(b => b.Quantity > 0 && b.Medicine != null && b.Medicine.IsActive && b.ExpiryDate <= expiryLimitDate);

            var salesQuery = _db.Sales
                .AsNoTracking()
                .Where(s => s.SaleDate >= utcTodayStart && s.SaleDate < utcTomorrowStart);

            if (!isAdmin)
            {
                var currentUsername = access?.Username ?? User.Identity?.Name ?? string.Empty;
                salesQuery = salesQuery.Where(s => s.CreatedBy == currentUsername);
            }

            var todaySales = await salesQuery
                .Select(s => s.GrandTotal)
                .ToListAsync();

            var model = new AiAssistantPageViewModel
            {
                ShopName = shop.ShopName,
                Currency = shop.CurrencySymbol,
                IsApiKeyConfigured = _aiAssistant.IsConfigured(),
                ActiveMedicines = medicines.Count,
                LowStockCount = medicines.Count(m => m.ValidStock <= shop.LowStockLimit),
                ExpiringSoonCount = expiringCount,
                TodaySalesAmount = todaySales.Sum(),
                TodayInvoiceCount = todaySales.Count
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask([FromBody] AiChatRequest request, CancellationToken cancellationToken)
        {
            if (!await _permissions.HasAsync("AiAssistant", "View"))
            {
                return StatusCode(403, new AiChatResponse
                {
                    Success = false,
                    Error = "You do not have permission to access AI Copilot."
                });
            }

            var access = await _permissions.GetCurrentAsync();
            var userName = access?.FullName ?? User.Identity?.Name ?? "Staff";
            var usernameKey = access?.Username ?? User.Identity?.Name ?? string.Empty;
            var roleName = access?.RoleName ?? "User";
            var isAdmin = await IsAdminUserAsync(access);

            var result = await _aiAssistant.AskAsync(
                request?.Message ?? string.Empty,
                request?.History,
                userName,
                usernameKey,
                roleName,
                isAdmin,
                cancellationToken);

            return Json(result);
        }

        private async Task<bool> IsAdminUserAsync(dynamic? access)
        {
            if (access == null) return false;
            if (access.IsSystem) return true;
            string roleName = access.RoleName ?? string.Empty;
            if (roleName.Contains("Admin", StringComparison.OrdinalIgnoreCase)) return true;

            return await _permissions.HasAsync("Settings", "View")
                || await _permissions.HasAsync("Users", "View")
                || await _permissions.HasAsync("Roles", "View");
        }
    }
}
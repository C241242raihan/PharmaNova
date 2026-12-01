using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ISettingService _settings;
        private readonly IPermissionService _permissions;

        public HomeController(
            ApplicationDbContext db,
            ISettingService settings,
            IPermissionService permissions)
        {
            _db = db;
            _settings = settings;
            _permissions = permissions;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var shop = await _settings.GetAsync();
            var access = await _permissions.GetCurrentAsync();

            var localNow = DateTime.Now;
            var localToday = localNow.Date;
            var todayDateOnly = DateOnly.FromDateTime(localToday);
            var expiryLimitDate = todayDateOnly.AddDays(shop.ExpiryAlertDays);

            // Convert local day boundaries to UTC for PostgreSQL timestamptz queries
            var utcTodayStart = DateTime.SpecifyKind(localToday, DateTimeKind.Local).ToUniversalTime();
            var utcTomorrowStart = DateTime.SpecifyKind(localToday.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            var utcSevenDaysStart = DateTime.SpecifyKind(localToday.AddDays(-6), DateTimeKind.Local).ToUniversalTime();

            var isAdminLike = access != null && (
                access.IsSystem ||
                access.RoleName.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                await _permissions.HasAsync("Settings", "View") ||
                await _permissions.HasAsync("Users", "View") ||
                await _permissions.HasAsync("Roles", "View"));

            var model = new DashboardViewModel
            {
                Currency = shop.CurrencySymbol,
                LowStockLimit = shop.LowStockLimit,
                ExpiryAlertDays = shop.ExpiryAlertDays,
                IsCashierView = !isAdminLike,
                CanSell = await _permissions.HasAsync("Sales", "View"),
                CanViewMedicines = await _permissions.HasAsync("Medicines", "View"),
                CanViewStockBatches = await _permissions.HasAsync("StockBatches", "View"),
                CanViewSalesHistory = await _permissions.HasAsync("SalesHistory", "View"),
                CanViewSettings = await _permissions.HasAsync("Settings", "View"),
                CanViewCategories = await _permissions.HasAsync("Categories", "View")
            };

            // 1. Medicines and low-stock summary (active medicines and non-expired batches only)
            var medicinesData = await _db.Medicines
                .AsNoTracking()
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.Strength,
                    m.IsActive,
                    CategoryName = m.Category != null ? m.Category.Name : "Uncategorized",
                    UnitName = m.Unit != null ? m.Unit.Name : null,
                    ValidStock = m.Batches
                        .Where(b => b.Quantity > 0 && b.ExpiryDate >= todayDateOnly)
                        .Sum(b => (int?)b.Quantity) ?? 0
                })
                .ToListAsync();

            model.TotalMedicines = medicinesData.Count;
            model.ActiveMedicines = medicinesData.Count(m => m.IsActive);

            var lowStockList = medicinesData
                .Where(m => m.IsActive && m.ValidStock <= shop.LowStockLimit)
                .OrderBy(m => m.ValidStock)
                .ThenBy(m => m.Name)
                .ToList();

            model.LowStockCount = lowStockList.Count;
            model.OutOfStockCount = lowStockList.Count(m => m.ValidStock == 0);

            model.LowStockItems = lowStockList
                .Take(8)
                .Select(m => new LowStockAlertItem
                {
                    MedicineId = m.Id,
                    MedicineName = string.IsNullOrWhiteSpace(m.Strength) ? m.Name : $"{m.Name} {m.Strength}",
                    CategoryName = m.CategoryName,
                    UnitName = m.UnitName,
                    CurrentStock = m.ValidStock
                })
                .ToList();

            // 2. Expired and expiring-soon batches
            var expiryBatches = await _db.StockBatches
                .AsNoTracking()
                .Where(b => b.Quantity > 0 && b.Medicine != null && b.Medicine.IsActive && b.ExpiryDate <= expiryLimitDate)
                .OrderBy(b => b.ExpiryDate)
                .ThenBy(b => b.Id)
                .Select(b => new
                {
                    b.Id,
                    MedicineName = b.Medicine!.Name,
                    Strength = b.Medicine.Strength,
                    b.BatchNumber,
                    b.ExpiryDate,
                    b.Quantity
                })
                .ToListAsync();

            model.ExpiredBatchCount = expiryBatches.Count(b => b.ExpiryDate < todayDateOnly);
            model.ExpiringSoonCount = expiryBatches.Count(b => b.ExpiryDate >= todayDateOnly);

            model.ExpiringItems = expiryBatches
                .Take(8)
                .Select(b => new ExpiryAlertItem
                {
                    BatchId = b.Id,
                    MedicineName = string.IsNullOrWhiteSpace(b.Strength) ? b.MedicineName : $"{b.MedicineName} {b.Strength}",
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    DaysLeft = b.ExpiryDate.DayNumber - todayDateOnly.DayNumber
                })
                .ToList();

            // 3. Sales summary (Cashiers only see their own sales, never store-wide totals)
            var currentUsername = access?.Username ?? string.Empty;

            var salesQuery = _db.Sales
                .AsNoTracking()
                .Where(s => s.SaleDate >= utcSevenDaysStart && s.SaleDate < utcTomorrowStart);

            if (model.IsCashierView)
            {
                salesQuery = salesQuery.Where(s => s.CreatedBy == currentUsername);
            }

            var recentSales = await salesQuery
                .Select(s => new
                {
                    s.Id,
                    s.InvoiceNumber,
                    s.SaleDate,
                    s.CustomerName,
                    s.GrandTotal,
                    s.CreatedBy,
                    PaymentMethodName = s.PaymentMethod != null ? s.PaymentMethod.Name : "Cash"
                })
                .ToListAsync();

            var todaySales = recentSales
                .Where(s => s.SaleDate >= utcTodayStart && s.SaleDate < utcTomorrowStart)
                .ToList();

            if (model.IsCashierView)
            {
                model.MyTodaySalesAmount = todaySales.Sum(s => s.GrandTotal);
                model.MyTodayInvoiceCount = todaySales.Count;
                model.TodaySalesAmount = 0m;
                model.TodayInvoiceCount = 0;
            }
            else
            {
                model.TodaySalesAmount = todaySales.Sum(s => s.GrandTotal);
                model.TodayInvoiceCount = todaySales.Count;
            }

            model.TodayRecentSales = todaySales
                .OrderByDescending(s => s.SaleDate)
                .Take(8)
                .Select(s => new RecentSaleItem
                {
                    Id = s.Id,
                    InvoiceNumber = s.InvoiceNumber,
                    TimeLabel = s.SaleDate.ToLocalTime().ToString("hh:mm tt"),
                    CustomerLabel = string.IsNullOrWhiteSpace(s.CustomerName) ? "Walk-in" : s.CustomerName,
                    PaymentMethod = s.PaymentMethodName,
                    GrandTotal = s.GrandTotal
                })
                .ToList();

            if (!model.IsCashierView)
            {
                var salesByLocalDate = recentSales
                    .GroupBy(s => s.SaleDate.ToLocalTime().Date)
                    .ToDictionary(
                        g => g.Key,
                        g => new { Total = g.Sum(x => x.GrandTotal), Count = g.Count() });

                for (var i = 0; i < 7; i++)
                {
                    var day = localToday.AddDays(i - 6);
                    salesByLocalDate.TryGetValue(day, out var stat);

                    model.Last7DaysSales.Add(new DailySalesPoint
                    {
                        DayLabel = day.ToString("ddd"),
                        DateLabel = day.ToString("dd MMM"),
                        TotalAmount = stat?.Total ?? 0m,
                        InvoiceCount = stat?.Count ?? 0
                    });
                }
            }

            // 4. Setup checklist status
            model.HasShopDetails = !string.IsNullOrWhiteSpace(shop.ShopName);
            model.HasCategories = await _db.Categories.AsNoTracking().AnyAsync();
            model.HasMedicines = model.TotalMedicines > 0;
            model.HasStockBatches = await _db.StockBatches.AsNoTracking().AnyAsync();
            model.HasSales = await _db.Sales.AsNoTracking().AnyAsync();

            return View(model);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
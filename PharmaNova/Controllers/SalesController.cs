using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class SalesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ISaleService _sales;
        private readonly ISettingService _settings;
        private readonly IPermissionService _permissions;

        public SalesController(
            ApplicationDbContext db,
            ISaleService sales,
            ISettingService settings,
            IPermissionService permissions)
        {
            _db = db;
            _sales = sales;
            _settings = settings;
            _permissions = permissions;
        }

        [HasPermission("Sales", "Add")]
        public async Task<IActionResult> Index()
        {
            var shop = await _settings.GetAsync();

            var model = new PosViewModel
            {
                Currency = shop.CurrencySymbol,
                VatPercent = shop.DefaultVatPercent,
                PaymentMethods = await _db.PaymentMethods
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Name)
                    .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Name })
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        [HasPermission("Sales", "Add")]
        public async Task<IActionResult> Search(string? term)
        {
            var tokens = (term ?? string.Empty)
                .Trim()
                .ToLower()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (tokens.Length == 0)
                return Json(Array.Empty<object>());

            var today = DateOnly.FromDateTime(DateTime.Now);
            var query = _db.Medicines.AsNoTracking().Where(m => m.IsActive);

            foreach (var tok in tokens)
            {
                var t = tok;
                query = query.Where(m =>
                    m.Name.ToLower().Contains(t) ||
                    (m.Strength != null && m.Strength.ToLower().Contains(t)) ||
                    (m.Barcode != null && m.Barcode.ToLower().Contains(t)) ||
                    (m.Generic != null && m.Generic.Name.ToLower().Contains(t)));
            }

            var rows = await query
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Strength)
                .Take(15)
                .Select(m => new
                {
                    id = m.Id,
                    name = m.Name,
                    strength = m.Strength,
                    barcode = m.Barcode,
                    typeName = m.MedicineType != null ? m.MedicineType.Name : string.Empty,
                    unitName = m.Unit != null ? m.Unit.Name : string.Empty,
                    genericName = m.Generic != null ? m.Generic.Name : null,
                    price = m.SellingPrice,
                    unitsPerStrip = m.UnitsPerStrip,
                    stripsPerBox = m.StripsPerBox,
                    stock = m.Batches.Where(b => b.ExpiryDate >= today).Sum(b => b.Quantity)
                })
                .ToListAsync();

            return Json(rows);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Sales", "Add")]
        public async Task<IActionResult> Complete([FromBody] SaleRequest request)
        {
            if (request == null)
                return Json(new { success = false, error = "Invalid request." });

            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
            var outcome = await _sales.CompleteAsync(request, username);

            if (!outcome.Success)
                return Json(new { success = false, error = outcome.Error });

            return Json(new
            {
                success = true,
                saleId = outcome.SaleId,
                invoiceNumber = outcome.InvoiceNumber,
                invoiceUrl = Url.Action(nameof(Invoice), new { id = outcome.SaleId, fresh = true })
            });
        }

        [HttpGet]
        public async Task<IActionResult> Invoice(int id, bool fresh = false)
        {
            var canSell = await _permissions.HasAsync("Sales", "Add");
            var canViewHistory = await _permissions.HasAsync("SalesHistory", "View");

            if (!canSell && !canViewHistory)
                return Forbid();

            var sale = await _db.Sales
                .AsNoTracking()
                .Include(s => s.PaymentMethod)
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
                return NotFound();

            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;

            if (!canViewHistory && !string.Equals(sale.CreatedBy, username, StringComparison.OrdinalIgnoreCase))
                return Forbid();

            sale.Items = sale.Items.OrderBy(i => i.Id).ToList();

            ViewData["Title"] = "Invoice " + sale.InvoiceNumber;

            return View(new InvoiceViewModel
            {
                Sale = sale,
                Shop = await _settings.GetAsync(),
                LocalDate = sale.SaleDate.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture),
                Fresh = fresh,
                CanSell = canSell,
                CanViewHistory = canViewHistory
            });
        }
    }
}
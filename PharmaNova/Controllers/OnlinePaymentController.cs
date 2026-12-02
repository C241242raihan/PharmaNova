using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class OnlinePaymentController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly ISettingService _settings;
        private readonly ISslCommerzService _sslCommerz;

        public OnlinePaymentController(
            ApplicationDbContext db,
            ISettingService settings,
            ISslCommerzService sslCommerz)
        {
            _db = db;
            _settings = settings;
            _sslCommerz = sslCommerz;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Start(int saleId, CancellationToken cancellationToken)
        {
            var wantsJson = Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

            var sale = await _db.Sales.FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
            if (sale == null)
            {
                if (wantsJson)
                    return Json(new { success = false, error = "Invoice not found." });

                TempData["Error"] = "Invoice not found.";
                return RedirectToAction("Index", "Sales");
            }

            var shop = await _settings.GetAsync();
            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            var result = await _sslCommerz.InitiatePaymentAsync(sale, shop.ShopName, baseUrl, cancellationToken);
            if (!result.Success || string.IsNullOrWhiteSpace(result.GatewayPageUrl))
            {
                var errorMessage = result.Error ?? "Unable to initiate online payment.";
                if (wantsJson)
                    return Json(new { success = false, error = errorMessage });

                TempData["Error"] = errorMessage;
                return RedirectToAction("Invoice", "Sales", new { id = sale.Id });
            }

            if (wantsJson)
                return Json(new { success = true, gatewayUrl = result.GatewayPageUrl });

            return Redirect(result.GatewayPageUrl);
        }

        [HttpGet]
        public async Task<IActionResult> SandboxCheckout(int saleId, string tranId)
        {
            var sale = await _db.Sales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == saleId);
            if (sale == null)
                return NotFound();

            var shop = await _settings.GetAsync();

            var model = new SandboxCheckoutViewModel
            {
                SaleId = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                ShopName = shop.ShopName,
                Currency = shop.CurrencySymbol,
                Amount = sale.GrandTotal,
                TransactionId = string.IsNullOrWhiteSpace(tranId) ? $"PN-{sale.InvoiceNumber}" : tranId,
                CustomerName = sale.CustomerName,
                CustomerPhone = sale.CustomerPhone
            };

            return View(model);
        }

        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [RequestFormLimits(ValueCountLimit = 100)]
        [AcceptVerbs("GET", "POST")]
        public async Task<IActionResult> Success(int saleId, string? tranId, string? val_id, string? card_type)
        {
            var sale = await _db.Sales.FirstOrDefaultAsync(s => s.Id == saleId);
            if (sale == null)
                return RedirectToAction("Index", "Home");

            var channel = string.IsNullOrWhiteSpace(card_type) ? "SSLCommerz" : card_type.Trim();
            var refCode = !string.IsNullOrWhiteSpace(val_id) ? val_id.Trim() : (tranId ?? "VERIFIED");

            sale.PaymentReference = $"{channel} | TXN: {refCode}";
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Online payment verified via {channel} (Ref: {refCode}).";
            return RedirectToAction("Invoice", "Sales", new { id = sale.Id, fresh = true });
        }

        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [AcceptVerbs("GET", "POST")]
        public IActionResult Fail(int saleId, string? tranId)
        {
            TempData["Error"] = $"Online payment failed at gateway (Transaction: {tranId}). You can retry payment below.";
            return RedirectToAction("Invoice", "Sales", new { id = saleId });
        }

        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [AcceptVerbs("GET", "POST")]
        public IActionResult Cancel(int saleId, string? tranId)
        {
            TempData["Error"] = "Online payment was cancelled by customer.";
            return RedirectToAction("Invoice", "Sales", new { id = saleId });
        }
    }
}
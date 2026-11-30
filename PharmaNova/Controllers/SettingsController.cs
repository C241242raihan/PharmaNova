using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class SettingsController : Controller
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxQrFileBytes = 2 * 1024 * 1024; // 2 MB

        private readonly ISettingService _settings;
        private readonly IWebHostEnvironment _env;

        public SettingsController(ISettingService settings, IWebHostEnvironment env)
        {
            _settings = settings;
            _env = env;
        }

        [HttpGet]
        [HasPermission("Settings", "View")]
        public async Task<IActionResult> Index()
        {
            var setting = await _settings.GetAsync();

            return View(new SettingFormViewModel
            {
                ShopName = setting.ShopName,
                Address = setting.Address,
                Phone = setting.Phone,
                Email = setting.Email,
                CurrencySymbol = setting.CurrencySymbol,
                LowStockLimit = setting.LowStockLimit,
                ExpiryAlertDays = setting.ExpiryAlertDays,
                DefaultVatPercent = setting.DefaultVatPercent,
                InvoicePrefix = setting.InvoicePrefix,
                InvoiceNumberLength = setting.InvoiceNumberLength,
                InvoiceHeader = setting.InvoiceHeader,
                InvoiceFooter = setting.InvoiceFooter,
                BkashNumber = setting.BkashNumber,
                NagadNumber = setting.NagadNumber,
                PaymentQrPath = setting.PaymentQrPath,
                UpdatedAt = setting.UpdatedAt,
                UpdatedBy = setting.UpdatedBy
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Settings", "Edit")]
        public async Task<IActionResult> Save(SettingFormViewModel model)
        {
            var existing = await _settings.GetAsync();

            if (model.PaymentQrFile != null && model.PaymentQrFile.Length > 0)
            {
                var ext = Path.GetExtension(model.PaymentQrFile.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError(nameof(model.PaymentQrFile), "Only JPG, PNG or WEBP images are allowed.");
                }
                else if (model.PaymentQrFile.Length > MaxQrFileBytes)
                {
                    ModelState.AddModelError(nameof(model.PaymentQrFile), "QR image size cannot exceed 2 MB.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.PaymentQrPath = existing.PaymentQrPath;
                return View("Index", model);
            }

            var qrPath = existing.PaymentQrPath;

            if (model.RemovePaymentQr && !string.IsNullOrWhiteSpace(qrPath))
            {
                DeletePhysicalFile(qrPath);
                qrPath = null;
            }

            if (model.PaymentQrFile != null && model.PaymentQrFile.Length > 0)
            {
                if (!string.IsNullOrWhiteSpace(qrPath))
                {
                    DeletePhysicalFile(qrPath);
                }

                var ext = Path.GetExtension(model.PaymentQrFile.FileName).ToLowerInvariant();
                var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "payment");
                Directory.CreateDirectory(uploadDir);

                var fileName = $"payment-qr-{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(uploadDir, fileName);

                await using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await model.PaymentQrFile.CopyToAsync(stream);
                }

                qrPath = $"/uploads/payment/{fileName}";
            }

            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;

            await _settings.SaveAsync(new ShopSetting
            {
                ShopName = model.ShopName.Trim(),
                Address = Clean(model.Address),
                Phone = Clean(model.Phone),
                Email = Clean(model.Email),
                CurrencySymbol = model.CurrencySymbol.Trim(),
                LowStockLimit = model.LowStockLimit,
                ExpiryAlertDays = model.ExpiryAlertDays,
                DefaultVatPercent = model.DefaultVatPercent,
                InvoicePrefix = model.InvoicePrefix.Trim().ToUpperInvariant(),
                InvoiceNumberLength = model.InvoiceNumberLength,
                InvoiceHeader = Clean(model.InvoiceHeader),
                InvoiceFooter = Clean(model.InvoiceFooter),
                BkashNumber = Clean(model.BkashNumber),
                NagadNumber = Clean(model.NagadNumber),
                PaymentQrPath = qrPath
            }, username);

            TempData["Success"] = "Settings saved successfully.";
            return RedirectToAction(nameof(Index));
        }

        private void DeletePhysicalFile(string relativePath)
        {
            var trimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_env.WebRootPath, trimmed);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
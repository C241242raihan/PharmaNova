using System.Globalization;
using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Services;

namespace PharmaNova.Controllers
{
    public abstract class DataControllerBase : Controller
    {
        protected const int ExportLimit = 10000;
        protected const int PreviewLimit = 100;

        private readonly IExportService _export;

        protected DataControllerBase(IExportService export, ISettingService settings)
        {
            _export = export;
            Settings = settings;
        }

        protected ISettingService Settings { get; }

        protected async Task<IActionResult> PageResult<T>(IQueryable<T> query, int page, int size)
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

        protected static IQueryable<T> Order<T, TKey>(IQueryable<T> query, Expression<Func<T, TKey>> key, bool desc, Expression<Func<T, int>> id)
        {
            var ordered = desc ? query.OrderByDescending(key) : query.OrderBy(key);
            return ordered.ThenBy(id);
        }

        protected static bool IsDesc(string? sortDir)
        {
            return string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        }

        protected async Task<ExportTable> NewTableAsync(string title, string[] headers, string? search, int tz)
        {
            var shop = await Settings.GetAsync();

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

        protected IActionResult BuildFile(ExportTable table, string format, int tz)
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

        protected static DateTime LocalNow(int tz)
        {
            return DateTime.UtcNow.AddMinutes(-Math.Clamp(tz, -840, 840));
        }

        protected static string FormatTime(DateTime utc, int tz)
        {
            var local = DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddMinutes(-Math.Clamp(tz, -840, 840));
            return local.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture);
        }

        protected static string LocalTime(DateTime? utc, int tz)
        {
            return utc.HasValue ? FormatTime(utc.Value, tz) : "Never";
        }

        protected static string Dash(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? "-" : value;
        }

        protected static string StatusText(bool isActive)
        {
            return isActive ? "Active" : "Disabled";
        }

        protected static string Money(decimal value)
        {
            return value.ToString("N2", CultureInfo.InvariantCulture);
        }
    }
}
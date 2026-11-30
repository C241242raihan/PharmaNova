using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Models;

namespace PharmaNova.Services
{
    public interface ISettingService
    {
        Task<ShopSetting> GetAsync();
        Task SaveAsync(ShopSetting input, string username);
    }

    public class SettingService : ISettingService
    {
        private readonly ApplicationDbContext _db;

        public SettingService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<ShopSetting> GetAsync()
        {
            var setting = await _db.ShopSettings
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync();

            if (setting != null)
                return setting;

            var created = new ShopSetting();
            _db.ShopSettings.Add(created);
            await _db.SaveChangesAsync();
            return created;
        }

        public async Task SaveAsync(ShopSetting input, string username)
        {
            var existing = await _db.ShopSettings
                .OrderBy(s => s.Id)
                .FirstOrDefaultAsync();

            if (existing == null)
            {
                existing = new ShopSetting();
                _db.ShopSettings.Add(existing);
            }

            existing.ShopName = input.ShopName;
            existing.Address = input.Address;
            existing.Phone = input.Phone;
            existing.Email = input.Email;
            existing.CurrencySymbol = input.CurrencySymbol;
            existing.LowStockLimit = input.LowStockLimit;
            existing.ExpiryAlertDays = input.ExpiryAlertDays;
            existing.DefaultVatPercent = input.DefaultVatPercent;
            existing.InvoicePrefix = input.InvoicePrefix;
            existing.InvoiceNumberLength = input.InvoiceNumberLength;
            existing.InvoiceHeader = input.InvoiceHeader;
            existing.InvoiceFooter = input.InvoiceFooter;
            existing.BkashNumber = input.BkashNumber;
            existing.NagadNumber = input.NagadNumber;
            existing.PaymentQrPath = input.PaymentQrPath;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = string.IsNullOrWhiteSpace(username) ? null : username.Trim();

            await _db.SaveChangesAsync();
        }
    }
}
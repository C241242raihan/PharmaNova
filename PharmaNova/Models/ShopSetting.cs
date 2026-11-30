using System.ComponentModel.DataAnnotations;

namespace PharmaNova.Models
{
    public class ShopSetting
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string ShopName { get; set; } = "PharmaNova Pharmacy";

        [MaxLength(250)]
        public string? Address { get; set; }

        [MaxLength(20)]
        public string? Phone { get; set; }

        [MaxLength(100)]
        public string? Email { get; set; }

        [Required, MaxLength(5)]
        public string CurrencySymbol { get; set; } = "৳";

        public int LowStockLimit { get; set; } = 10;

        public int ExpiryAlertDays { get; set; } = 90;

        public decimal DefaultVatPercent { get; set; }

        [Required, MaxLength(10)]
        public string InvoicePrefix { get; set; } = "INV";

        public int InvoiceNumberLength { get; set; } = 6;

        [MaxLength(300)]
        public string? InvoiceHeader { get; set; }

        [MaxLength(300)]
        public string? InvoiceFooter { get; set; }

        [MaxLength(30)]
        public string? BkashNumber { get; set; }

        [MaxLength(30)]
        public string? NagadNumber { get; set; }

        [MaxLength(250)]
        public string? PaymentQrPath { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? UpdatedBy { get; set; }
    }
}
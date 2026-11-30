using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PharmaNova.ViewModels
{
    public class SettingFormViewModel
    {
        [Required(ErrorMessage = "Shop name is required")]
        [StringLength(150, ErrorMessage = "Shop name cannot exceed 150 characters")]
        [Display(Name = "Shop Name")]
        public string ShopName { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "Address cannot exceed 250 characters")]
        public string? Address { get; set; }

        [StringLength(20, ErrorMessage = "Phone cannot exceed 20 characters")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Currency symbol is required")]
        [StringLength(5, ErrorMessage = "Currency symbol cannot exceed 5 characters")]
        [Display(Name = "Currency Symbol")]
        public string CurrencySymbol { get; set; } = string.Empty;

        [Range(0, 100000, ErrorMessage = "Low stock limit must be between 0 and 100000")]
        [Display(Name = "Low Stock Limit")]
        public int LowStockLimit { get; set; }

        [Range(1, 365, ErrorMessage = "Expiry alert days must be between 1 and 365")]
        [Display(Name = "Expiry Alert Days")]
        public int ExpiryAlertDays { get; set; }

        [Range(0, 100, ErrorMessage = "VAT must be between 0 and 100")]
        [Display(Name = "Default VAT (%)")]
        public decimal DefaultVatPercent { get; set; }

        [Required(ErrorMessage = "Invoice prefix is required")]
        [StringLength(10, ErrorMessage = "Invoice prefix cannot exceed 10 characters")]
        [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "Prefix can contain only letters, numbers and hyphens")]
        [Display(Name = "Invoice Prefix")]
        public string InvoicePrefix { get; set; } = string.Empty;

        [Range(3, 10, ErrorMessage = "Number length must be between 3 and 10")]
        [Display(Name = "Invoice Number Length")]
        public int InvoiceNumberLength { get; set; }

        [StringLength(300, ErrorMessage = "Invoice header cannot exceed 300 characters")]
        [Display(Name = "Invoice Header")]
        public string? InvoiceHeader { get; set; }

        [StringLength(300, ErrorMessage = "Invoice footer cannot exceed 300 characters")]
        [Display(Name = "Invoice Footer")]
        public string? InvoiceFooter { get; set; }

        [StringLength(30, ErrorMessage = "bKash number cannot exceed 30 characters")]
        [Display(Name = "bKash Number")]
        public string? BkashNumber { get; set; }

        [StringLength(30, ErrorMessage = "Nagad number cannot exceed 30 characters")]
        [Display(Name = "Nagad Number")]
        public string? NagadNumber { get; set; }

        [Display(Name = "Current Payment QR")]
        public string? PaymentQrPath { get; set; }

        [Display(Name = "Upload Payment QR Code (JPG/PNG)")]
        public IFormFile? PaymentQrFile { get; set; }

        [Display(Name = "Remove current QR image")]
        public bool RemovePaymentQr { get; set; }

        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmaNova.Models;

namespace PharmaNova.ViewModels
{
    public class SaleLineRequest
    {
        public int MedicineId { get; set; }
        public int Quantity { get; set; }
        public int PackSize { get; set; } = 1;
        public string? UnitLabel { get; set; }
    }

    public class SaleRequest
    {
        public List<SaleLineRequest> Items { get; set; } = new();
        public decimal DiscountAmount { get; set; }
        public int PaymentMethodId { get; set; }
        public string? PaymentReference { get; set; }
        public decimal AmountPaid { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? Note { get; set; }
    }

    public class SaleOutcome
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public int SaleId { get; set; }
        public string? InvoiceNumber { get; set; }

        public static SaleOutcome Fail(string error) => new() { Success = false, Error = error };
    }

    public class PosViewModel
    {
        public string Currency { get; set; } = string.Empty;
        public decimal VatPercent { get; set; }
        public List<SelectListItem> PaymentMethods { get; set; } = new();
    }

    public class InvoiceViewModel
    {
        public Sale Sale { get; set; } = new();
        public ShopSetting Shop { get; set; } = new();
        public string LocalDate { get; set; } = string.Empty;
        public bool Fresh { get; set; }
        public bool CanSell { get; set; }
        public bool CanViewHistory { get; set; }
    }

    public class GridSaleRow
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime SaleDate { get; set; }
        public string? CustomerName { get; set; }
        public int ItemCount { get; set; }
        public decimal GrandTotal { get; set; }
        public string PaymentMethodName { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class GridMovementRow
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public string? Strength { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public string MovementType { get; set; } = string.Empty;
        public int QuantityChange { get; set; }
        public int BalanceAfter { get; set; }
        public string? Reference { get; set; }
        public string? CreatedBy { get; set; }
    }
}
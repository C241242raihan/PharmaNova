using System.ComponentModel.DataAnnotations;

namespace PharmaNova.Models
{
    public class PaymentMethod : LookupBase
    {
    }

    public class Sale
    {
        public int Id { get; set; }

        [Required, MaxLength(30)]
        public string InvoiceNumber { get; set; } = string.Empty;

        public DateTime SaleDate { get; set; } = DateTime.UtcNow;

        [MaxLength(100)]
        public string? CustomerName { get; set; }

        [MaxLength(20)]
        public string? CustomerPhone { get; set; }

        public decimal SubTotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal VatPercent { get; set; }

        public decimal VatAmount { get; set; }

        public decimal GrandTotal { get; set; }

        public decimal AmountPaid { get; set; }

        public decimal ChangeAmount { get; set; }

        public int PaymentMethodId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }

        [MaxLength(100)]
        public string? PaymentReference { get; set; }

        [MaxLength(250)]
        public string? Note { get; set; }

        [MaxLength(50)]
        public string CreatedBy { get; set; } = string.Empty;

        public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
    }

    public class SaleItem
    {
        public int Id { get; set; }

        public int SaleId { get; set; }
        public Sale? Sale { get; set; }

        public int MedicineId { get; set; }
        public Medicine? Medicine { get; set; }

        [Required, MaxLength(250)]
        public string ItemName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? UnitName { get; set; }

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public decimal LineTotal { get; set; }

        public ICollection<SaleItemBatch> Batches { get; set; } = new List<SaleItemBatch>();
    }

    public class SaleItemBatch
    {
        public int Id { get; set; }

        public int SaleItemId { get; set; }
        public SaleItem? SaleItem { get; set; }

        public int StockBatchId { get; set; }
        public StockBatch? StockBatch { get; set; }

        public int Quantity { get; set; }

        public decimal PurchasePrice { get; set; }
    }

    public static class StockMovementTypes
    {
        public const string Opening = "Opening";
        public const string Sale = "Sale";
        public const string Purchase = "Purchase";
        public const string Return = "Return";
        public const string Adjustment = "Adjustment";
    }

    public class StockMovement
    {
        public int Id { get; set; }

        public int MedicineId { get; set; }
        public Medicine? Medicine { get; set; }

        public int StockBatchId { get; set; }
        public StockBatch? StockBatch { get; set; }

        [Required, MaxLength(30)]
        public string MovementType { get; set; } = string.Empty;

        public int QuantityChange { get; set; }

        public int BalanceAfter { get; set; }

        [MaxLength(50)]
        public string? Reference { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? CreatedBy { get; set; }
    }
}
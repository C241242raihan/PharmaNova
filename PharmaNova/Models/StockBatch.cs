using System.ComponentModel.DataAnnotations;

namespace PharmaNova.Models
{
    public class StockBatch
    {
        public int Id { get; set; }

        public int MedicineId { get; set; }
        public Medicine? Medicine { get; set; }

        [Required, MaxLength(50)]
        public string BatchNumber { get; set; } = string.Empty;

        public DateOnly ExpiryDate { get; set; }

        public decimal PurchasePrice { get; set; }

        public int InitialQuantity { get; set; }

        public int Quantity { get; set; }

        [MaxLength(30)]
        public string Source { get; set; } = "Opening";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [MaxLength(50)]
        public string? UpdatedBy { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace PharmaNova.Models
{
    public class Medicine
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Strength { get; set; }

        [MaxLength(50)]
        public string? Barcode { get; set; }

        public decimal SellingPrice { get; set; }

        [Range(1, 1000)]
        public int UnitsPerStrip { get; set; } = 1;

        [Range(1, 1000)]
        public int StripsPerBox { get; set; } = 1;

        public bool IsActive { get; set; } = true;

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public int MedicineTypeId { get; set; }
        public MedicineType? MedicineType { get; set; }

        public int UnitId { get; set; }
        public Unit? Unit { get; set; }

        public int? GenericId { get; set; }
        public Generic? Generic { get; set; }

        public int? ManufacturerId { get; set; }
        public Manufacturer? Manufacturer { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [MaxLength(50)]
        public string? UpdatedBy { get; set; }

        public ICollection<StockBatch> Batches { get; set; } = new List<StockBatch>();
    }
}
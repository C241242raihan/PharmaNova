using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PharmaNova.ViewModels
{
    public class MedicineFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Medicine name is required")]
        [StringLength(150, ErrorMessage = "Medicine name cannot exceed 150 characters")]
        [Display(Name = "Medicine Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Strength cannot exceed 50 characters")]
        public string? Strength { get; set; }

        [Display(Name = "Generic Name")]
        public int? GenericId { get; set; }

        [Display(Name = "Manufacturer")]
        public int? ManufacturerId { get; set; }

        [Required(ErrorMessage = "Please select a category")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Please select a medicine type")]
        [Display(Name = "Medicine Type")]
        public int? MedicineTypeId { get; set; }

        [Required(ErrorMessage = "Please select a unit")]
        [Display(Name = "Unit")]
        public int? UnitId { get; set; }

        [Required(ErrorMessage = "Selling price is required")]
        [Range(0.01, 99999999.99, ErrorMessage = "Selling price must be greater than 0")]
        [Display(Name = "Selling Price")]
        public decimal? SellingPrice { get; set; }

        [Display(Name = "Units per Strip")]
        [Range(1, 1000, ErrorMessage = "Units per strip must be between 1 and 1000")]
        public int UnitsPerStrip { get; set; } = 1;

        [Display(Name = "Strips per Box")]
        [Range(1, 1000, ErrorMessage = "Strips per box must be between 1 and 1000")]
        public int StripsPerBox { get; set; } = 1;

        [StringLength(50, ErrorMessage = "Barcode cannot exceed 50 characters")]
        public string? Barcode { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Types { get; set; } = new();
        public List<SelectListItem> Units { get; set; } = new();
        public List<SelectListItem> Generics { get; set; } = new();
        public List<SelectListItem> Manufacturers { get; set; } = new();
    }

    public class StockBatchFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select a medicine")]
        [Display(Name = "Medicine")]
        public int? MedicineId { get; set; }

        public string? MedicineName { get; set; }

        [Required(ErrorMessage = "Batch number is required")]
        [StringLength(50, ErrorMessage = "Batch number cannot exceed 50 characters")]
        [Display(Name = "Batch Number")]
        public string BatchNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required")]
        [DataType(DataType.Date)]
        [Display(Name = "Expiry Date")]
        public DateOnly? ExpiryDate { get; set; }

        [Required(ErrorMessage = "Purchase price is required")]
        [Range(0, 99999999.99, ErrorMessage = "Purchase price cannot be negative")]
        [Display(Name = "Purchase Price (per unit)")]
        public decimal? PurchasePrice { get; set; }

        [Required(ErrorMessage = "Quantity is required")]
        [Range(1, 1000000, ErrorMessage = "Quantity must be at least 1")]
        public int? Quantity { get; set; }

        public int CurrentQuantity { get; set; }
        public int InitialQuantity { get; set; }
    }

    public class GridMedicineRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Strength { get; set; }
        public string? Barcode { get; set; }
        public string? GenericName { get; set; }
        public string? ManufacturerName { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public string UnitName { get; set; } = string.Empty;
        public decimal SellingPrice { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; }

        [JsonIgnore]
        public int LowStockLimit { get; set; }

        public string StockStatus => Stock <= 0 ? "out" : Stock <= LowStockLimit ? "low" : "ok";
    }

    public class GridStockRow
    {
        public int Id { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public string? Strength { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateOnly ExpiryDate { get; set; }
        public int Quantity { get; set; }
        public int InitialQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public string Source { get; set; } = string.Empty;

        [JsonIgnore]
        public DateOnly Today { get; set; }

        [JsonIgnore]
        public int AlertDays { get; set; }

        public int DaysLeft => ExpiryDate.DayNumber - Today.DayNumber;

        public string Status => Quantity <= 0 ? "empty" : DaysLeft < 0 ? "expired" : DaysLeft <= AlertDays ? "expiring" : "ok";
    }
}
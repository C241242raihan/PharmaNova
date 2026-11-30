using System.ComponentModel.DataAnnotations;

namespace PharmaNova.Models
{
    public abstract class LookupBase
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [MaxLength(50)]
        public string? UpdatedBy { get; set; }
    }

    public class MedicineType : LookupBase
    {
    }

    public class Unit : LookupBase
    {
    }

    public class Generic : LookupBase
    {
    }

    public class Manufacturer : LookupBase
    {
    }
}
using System.ComponentModel.DataAnnotations;

namespace PharmaNova.Models
{
    public class UserRole
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Role name is required")]
        [MaxLength(50, ErrorMessage = "Role name cannot exceed 50 characters")]
        [Display(Name = "Role Name")]
        public string RoleName { get; set; } = string.Empty;

        [MaxLength(200, ErrorMessage = "Description cannot exceed 200 characters")]
        public string? Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public bool IsSystem { get; set; }

        public ICollection<UserInfo> Users { get; set; } = new List<UserInfo>();
    }
}
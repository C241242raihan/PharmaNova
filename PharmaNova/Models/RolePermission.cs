namespace PharmaNova.Models
{
    public class RolePermission
    {
        public int Id { get; set; }

        public int UserRoleId { get; set; }
        public UserRole? UserRole { get; set; }

        public int MenuId { get; set; }
        public Menu? Menu { get; set; }

        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }
}
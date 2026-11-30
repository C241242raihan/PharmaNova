using Microsoft.AspNetCore.Mvc.Rendering;

namespace PharmaNova.ViewModels
{
    public class PermissionRowViewModel
    {
        public int MenuId { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class PermissionsViewModel
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public List<SelectListItem> Roles { get; set; } = new();
        public List<PermissionRowViewModel> Items { get; set; } = new();
    }
}
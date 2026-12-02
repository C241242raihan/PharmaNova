using System.ComponentModel.DataAnnotations;

namespace PharmaNova.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Admin username is required.")]
        [Display(Name = "Admin Username")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Master recovery key is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Master Recovery Key")]
        public string RecoveryKey { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your new password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
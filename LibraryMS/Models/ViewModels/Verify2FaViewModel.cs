using System.ComponentModel.DataAnnotations;

namespace LibraryMS.Models.ViewModels
{
    public class Verify2FaViewModel
    {
        [Required(ErrorMessage = "Code is required")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Code must be 6 digits")]
        [Display(Name = "Authenticator Code")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "Use Recovery Code Instead")]
        public bool UseRecoveryCode { get; set; } = false;

        [StringLength(8, MinimumLength = 8, ErrorMessage = "Recovery code must be 8 characters")]
        [Display(Name = "Recovery Code")]
        public string? RecoveryCode { get; set; }

        [Display(Name = "Remember this device for 30 days")]
        public bool RememberMachine { get; set; } = false;
    }
}

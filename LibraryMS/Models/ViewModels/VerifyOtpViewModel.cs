using System.ComponentModel.DataAnnotations;

namespace LibraryMS.Models.ViewModels
{
    public class VerifyOtpViewModel
    {
        [Required(ErrorMessage = "OTP code is required")]
        [RegularExpression("^[0-9]{6}$", ErrorMessage = "OTP must be exactly 6 digits")]
        public string Code { get; set; } = string.Empty;
    }
}

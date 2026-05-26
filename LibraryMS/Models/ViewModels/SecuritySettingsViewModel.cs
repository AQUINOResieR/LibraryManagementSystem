namespace LibraryMS.Models.ViewModels
{
    public class SecuritySettingsViewModel
    {
        public bool IsTwoFactorEnabled { get; set; }
        public int RecoveryCodesCount { get; set; }
        public DateTime? TwoFactorEnabledDate { get; set; }
    }
}

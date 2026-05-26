namespace LibraryMS.Models.ViewModels
{
    public class RecoveryCodesViewModel
    {
        public List<string> RecoveryCodes { get; set; } = new List<string>();
        public bool HasRecoveryCodeWarning { get; set; } = true;
    }
}

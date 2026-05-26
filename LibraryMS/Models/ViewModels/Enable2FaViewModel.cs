namespace LibraryMS.Models.ViewModels
{
    public class Enable2FaViewModel
    {
        public string QRCodeDataUrl { get; set; } = string.Empty;
        public string SharedKey { get; set; } = string.Empty;
        public string AuthenticatorUri { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}

namespace LibraryMS.Models.ViewModels
{
    public class MemberListItemViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int ActiveLoans { get; set; }
        public bool CanDelete { get; set; }
    }
}

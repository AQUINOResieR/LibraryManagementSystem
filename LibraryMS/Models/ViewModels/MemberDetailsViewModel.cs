using LibraryMS.Models;

namespace LibraryMS.Models.ViewModels
{
    public class MemberDetailsViewModel
    {
        public ApplicationUser User { get; set; } = new();
        public string Role { get; set; } = string.Empty;
        public List<BorrowRecord> BorrowHistory { get; set; } = new();
    }
}

using LibraryMS.Models;

namespace LibraryMS.Models.ViewModels
{
    public class BorrowsIndexViewModel
    {
        public List<BorrowRecord> Records { get; set; } = new();
        public string? StatusFilter { get; set; }
    }
}

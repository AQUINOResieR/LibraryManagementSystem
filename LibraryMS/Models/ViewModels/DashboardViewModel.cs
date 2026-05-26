namespace LibraryMS.Models.ViewModels
{
    public class DashboardViewModel
    {
        // Admin/Librarian Stats
        public int TotalBooks { get; set; }
        public int AvailableBooks { get; set; }
        public int ActiveBorrows { get; set; }
        public int OverdueBooks { get; set; }
        public int TotalMembers { get; set; }

        // Member Info
        public List<BorrowRecord> MyActiveBorrows { get; set; } = new List<BorrowRecord>();
        public List<BorrowRecord> MyBorrowHistory { get; set; } = new List<BorrowRecord>();

        // Recent Activity
        public List<BorrowRecord> RecentBorrows { get; set; } = new List<BorrowRecord>();

        // User Role
        public string? UserRole { get; set; }
    }
}

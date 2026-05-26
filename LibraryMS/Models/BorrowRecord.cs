using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryMS.Models
{
    public enum BorrowStatus
    {
        Pending = 0,
        Borrowed = 1,
        Returned = 2,
        Overdue = 3
    }

    public class BorrowRecord
    {
        public int Id { get; set; }

        [ForeignKey("Book")]
        public int BookId { get; set; }
        public Book? Book { get; set; }

        [ForeignKey("User")]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public DateTime BorrowDate { get; set; } = DateTime.UtcNow;

        [Required(ErrorMessage = "Due date is required")]
        public DateTime DueDate { get; set; }

        public DateTime? ReturnDate { get; set; }

        [Required(ErrorMessage = "Status is required")]
        public BorrowStatus Status { get; set; } = BorrowStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Helper property to check if overdue
        [NotMapped]
        public bool IsOverdue
        {
            get { return Status == BorrowStatus.Borrowed && DateTime.UtcNow > DueDate; }
        }

        // Helper property to get days remaining
        [NotMapped]
        public int DaysRemaining
        {
            get
            {
                if (Status != BorrowStatus.Borrowed) return 0;
                return (int)(DueDate - DateTime.UtcNow).TotalDays;
            }
        }
    }
}

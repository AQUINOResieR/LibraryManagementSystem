using System.ComponentModel.DataAnnotations;

namespace LibraryMS.Models.ViewModels
{
    public class BorrowRequestViewModel
    {
        public int BookId { get; set; }
        public string? BookTitle { get; set; }
        public string? BookAuthor { get; set; }
        public int AvailableCopies { get; set; }

        [Display(Name = "Request Note (Optional)")]
        [StringLength(500)]
        public string? Note { get; set; }

        public DateTime DueDate { get; set; } = DateTime.UtcNow.AddDays(14);
    }
}

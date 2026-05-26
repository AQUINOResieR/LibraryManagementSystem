using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryMS.Models
{
    public class Book
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Author is required")]
        [StringLength(100, ErrorMessage = "Author cannot exceed 100 characters")]
        public string Author { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "ISBN cannot exceed 20 characters")]
        public string? ISBN { get; set; }

        [Required(ErrorMessage = "Genre is required")]
        [StringLength(50, ErrorMessage = "Genre cannot exceed 50 characters")]
        public string Genre { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Publisher cannot exceed 100 characters")]
        public string? Publisher { get; set; }

        [Range(1000, 2100, ErrorMessage = "Year must be between 1000 and 2100")]
        public int? Year { get; set; }

        [Range(0, 10000, ErrorMessage = "Total copies must be between 0 and 10000")]
        public int TotalCopies { get; set; } = 1;

        [Range(0, 10000, ErrorMessage = "Available copies must be between 0 and 10000")]
        public int AvailableCopies { get; set; } = 1;

        [Url(ErrorMessage = "Invalid URL format")]
        public string? CoverImageUrl { get; set; }

        [NotMapped]
        public double AverageRating { get; set; }

        [NotMapped]
        public int RatingCount { get; set; }

        [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public ICollection<BorrowRecord> BorrowRecords { get; set; } = new List<BorrowRecord>();
        public ICollection<BookRating> BookRatings { get; set; } = new List<BookRating>();
    }
}

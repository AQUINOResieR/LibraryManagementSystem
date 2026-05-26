using LibraryMS.Models;

namespace LibraryMS.Models.ViewModels
{
    public class BookDetailsViewModel
    {
        public Book Book { get; set; } = new();
        public double AverageRating { get; set; }
        public int RatingCount { get; set; }
        public int? CurrentUserRating { get; set; }
        public bool CanRate { get; set; }
    }
}

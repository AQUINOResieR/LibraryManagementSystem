using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LibraryMS.Models.ViewModels
{
    public class BookUpsertViewModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Author is required")]
        [StringLength(100)]
        public string Author { get; set; } = string.Empty;

        [StringLength(20)]
        public string? ISBN { get; set; }

        [Required(ErrorMessage = "Genre is required")]
        [StringLength(50)]
        public string Genre { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Publisher { get; set; }

        [Range(1000, 2100)]
        public int? Year { get; set; }

        [Range(1, 10000)]
        public int TotalCopies { get; set; } = 1;

        [StringLength(1000)]
        public string? Description { get; set; }

        public string? ExistingCoverImageUrl { get; set; }

        public IFormFile? CoverImageFile { get; set; }
    }
}

using LibraryMS.Models;

namespace LibraryMS.Models.ViewModels
{
    public class BooksIndexViewModel
    {
        public List<Book> Books { get; set; } = new();
        public string? Search { get; set; }
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; }
        public int PageSize { get; set; } = 8;
        
        // Sorting properties
        public string SortBy { get; set; } = "title"; // title, author, or genre
        public string Order { get; set; } = "asc";    // asc or desc
    }
}

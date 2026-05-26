using LibraryMS.Data;
using LibraryMS.Filters;
using LibraryMS.Models;
using LibraryMS.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LibraryMS.Controllers
{
    public class BooksController : Controller
    {
        private static readonly string[] AllowedCoverExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private const long MaxCoverFileSize = 2 * 1024 * 1024;
        private const string PlaceholderCoverPath = "/uploads/books/placeholder-book.svg";

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public BooksController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? search, string sortBy = "title", string order = "asc", int page = 1)
        {
            const int pageSize = 8;
            var query = _context.Books.AsNoTracking();

            // Apply search filtering
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(b =>
                    b.Title.Contains(search) ||
                    b.Author.Contains(search) ||
                    b.Genre.Contains(search));
            }

            // Validate sort parameters (default to title/asc if invalid)
            if (!new[] { "title", "author", "genre" }.Contains(sortBy?.ToLower()))
                sortBy = "title";
            if (!new[] { "asc", "desc" }.Contains(order?.ToLower()))
                order = "asc";

            // Get total count before applying sort/pagination
            var totalCount = await query.CountAsync();

            // Apply sorting using LINQ OrderBy or OrderByDescending based on parameters
            IQueryable<Book> sortedQuery = sortBy.ToLower() switch
            {
                "author" => order.ToLower() == "desc"
                    ? query.OrderByDescending(b => b.Author)
                    : query.OrderBy(b => b.Author),
                "genre" => order.ToLower() == "desc"
                    ? query.OrderByDescending(b => b.Genre)
                    : query.OrderBy(b => b.Genre),
                _ => order.ToLower() == "desc"  // default to title
                    ? query.OrderByDescending(b => b.Title)
                    : query.OrderBy(b => b.Title)
            };

            // Apply pagination after sorting
            var books = await sortedQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            await PopulateRatingStatsAsync(books);

            var model = new BooksIndexViewModel
            {
                Books = books,
                Search = search,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                SortBy = sortBy.ToLower(),
                Order = order.ToLower()
            };

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var book = await _context.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
            if (book == null)
            {
                return NotFound();
            }

            await PopulateRatingStatsAsync(new List<Book> { book });

            int? currentUserRating = null;
            var canRate = User.Identity?.IsAuthenticated == true && User.IsInRole("Member");
            if (canRate)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    currentUserRating = await _context.BookRatings
                        .Where(r => r.BookId == id && r.UserId == user.Id)
                        .Select(r => (int?)r.RatingValue)
                        .FirstOrDefaultAsync();
                }
            }

            var model = new BookDetailsViewModel
            {
                Book = book,
                AverageRating = book.AverageRating,
                RatingCount = book.RatingCount,
                CurrentUserRating = currentUserRating,
                CanRate = canRate
            };

            return View(model);
        }

        /// <summary>
        /// API endpoint for live search suggestions. Returns top 5 books matching the query
        /// across Title, Author, ISBN, and Genre fields. Called via JavaScript fetch API with debouncing.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> SearchSuggestions(string? q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            {
                return Json(new List<object>());
            }

            // Query books by Title, Author, ISBN, or Genre with case-insensitive Contains()
            var results = await _context.Books
                .AsNoTracking()
                .Where(b =>
                    b.Title.Contains(q) ||
                    b.Author.Contains(q) ||
                    b.ISBN.Contains(q) ||
                    b.Genre.Contains(q))
                .Take(5)
                .Select(b => new
                {
                    bookId = b.Id,
                    title = b.Title,
                    author = b.Author,
                    coverImageUrl = b.CoverImageUrl
                })
                .ToListAsync();

            return Json(results);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Librarian")]
        [OtpAuthorize]
        public IActionResult Create()
        {
            return View(new BookUpsertViewModel());
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Librarian")]
        [OtpAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookUpsertViewModel model)
        {
            ValidateCoverImage(model.CoverImageFile);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var coverImagePath = await SaveCoverImageAsync(model.CoverImageFile);
            var book = new Book
            {
                Title = model.Title,
                Author = model.Author,
                ISBN = model.ISBN,
                Genre = model.Genre,
                Publisher = model.Publisher,
                Year = model.Year,
                TotalCopies = model.TotalCopies,
                AvailableCopies = model.TotalCopies,
                CoverImageUrl = coverImagePath,
                Description = model.Description,
                CreatedAt = DateTime.UtcNow
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Book created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Librarian")]
        [OtpAuthorize]
        public async Task<IActionResult> Edit(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            var model = new BookUpsertViewModel
            {
                Id = book.Id,
                Title = book.Title,
                Author = book.Author,
                ISBN = book.ISBN,
                Genre = book.Genre,
                Publisher = book.Publisher,
                Year = book.Year,
                TotalCopies = book.TotalCopies,
                Description = book.Description,
                ExistingCoverImageUrl = book.CoverImageUrl
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Librarian")]
        [OtpAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BookUpsertViewModel model)
        {
            if (model.Id != id)
            {
                return BadRequest();
            }

            ValidateCoverImage(model.CoverImageFile);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var book = await _context.Books.FindAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            var borrowedCount = book.TotalCopies - book.AvailableCopies;
            if (model.TotalCopies < borrowedCount)
            {
                ModelState.AddModelError(nameof(model.TotalCopies), "Total copies cannot be less than currently borrowed copies.");
                return View(model);
            }

            book.Title = model.Title;
            book.Author = model.Author;
            book.ISBN = model.ISBN;
            book.Genre = model.Genre;
            book.Publisher = model.Publisher;
            book.Year = model.Year;
            book.TotalCopies = model.TotalCopies;
            book.AvailableCopies = model.TotalCopies - borrowedCount;
            book.Description = model.Description;
            book.UpdatedAt = DateTime.UtcNow;

            if (model.CoverImageFile != null)
            {
                book.CoverImageUrl = await SaveCoverImageAsync(model.CoverImageFile, book.CoverImageUrl);
            }
            else if (string.IsNullOrWhiteSpace(book.CoverImageUrl))
            {
                book.CoverImageUrl = PlaceholderCoverPath;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Book updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Librarian")]
        [OtpAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var book = await _context.Books.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
            if (book == null)
            {
                return NotFound();
            }

            var hasActiveBorrow = book.BorrowRecords.Any(br => br.Status == BorrowStatus.Borrowed || br.Status == BorrowStatus.Overdue || br.Status == BorrowStatus.Pending);
            if (hasActiveBorrow)
            {
                TempData["Error"] = "Cannot delete a book with active borrow records.";
                return RedirectToAction(nameof(Index));
            }

            DeleteCoverImageIfLocal(book.CoverImageUrl);
            _context.Books.Remove(book);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Book deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Member")]
        [OtpAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestBorrow(int id)
        {
            var book = await _context.Books.FindAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            if (book.AvailableCopies <= 0)
            {
                TempData["Error"] = "No available copies for this book.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var alreadyRequested = await _context.BorrowRecords.AnyAsync(br =>
                br.BookId == id &&
                br.UserId == user.Id &&
                (br.Status == BorrowStatus.Pending || br.Status == BorrowStatus.Borrowed || br.Status == BorrowStatus.Overdue));

            if (alreadyRequested)
            {
                TempData["Error"] = "You already have an active request or loan for this book.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var record = new BorrowRecord
            {
                BookId = id,
                UserId = user.Id,
                BorrowDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(14),
                Status = BorrowStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.BorrowRecords.Add(record);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Borrow request submitted. Waiting for approval.";
            return RedirectToAction("MyBorrows", "Borrows");
        }

        [HttpPost]
        [Authorize(Roles = "Member")]
        [OtpAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rate(int id, int ratingValue)
        {
            if (ratingValue < 1 || ratingValue > 5)
            {
                TempData["Error"] = "Ratings must be between 1 and 5 stars.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var book = await _context.Books.FindAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var existingRating = await _context.BookRatings.FirstOrDefaultAsync(r => r.BookId == id && r.UserId == user.Id);
            if (existingRating == null)
            {
                _context.BookRatings.Add(new BookRating
                {
                    BookId = id,
                    UserId = user.Id,
                    RatingValue = ratingValue,
                    RatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existingRating.RatingValue = ratingValue;
                existingRating.RatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Your rating has been saved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private void ValidateCoverImage(IFormFile? coverImageFile)
        {
            if (coverImageFile == null)
            {
                return;
            }

            var extension = Path.GetExtension(coverImageFile.FileName).ToLowerInvariant();
            if (!AllowedCoverExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(BookUpsertViewModel.CoverImageFile), "Only JPG, PNG, and WEBP files are allowed.");
            }

            if (coverImageFile.Length > MaxCoverFileSize)
            {
                ModelState.AddModelError(nameof(BookUpsertViewModel.CoverImageFile), "File size must be 2 MB or less.");
            }
        }

        private async Task<string> SaveCoverImageAsync(IFormFile? coverImageFile, string? existingRelativePath = null)
        {
            if (coverImageFile == null)
            {
                return string.IsNullOrWhiteSpace(existingRelativePath) ? PlaceholderCoverPath : existingRelativePath!;
            }

            DeleteCoverImageIfLocal(existingRelativePath);

            var uploadFolder = Path.Combine(_environment.WebRootPath, "uploads", "books");
            Directory.CreateDirectory(uploadFolder);

            var extension = Path.GetExtension(coverImageFile.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var physicalPath = Path.Combine(uploadFolder, fileName);
            await using var stream = new FileStream(physicalPath, FileMode.Create);
            await coverImageFile.CopyToAsync(stream);

            return $"/uploads/books/{fileName}";
        }

        private void DeleteCoverImageIfLocal(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || relativePath == PlaceholderCoverPath)
            {
                return;
            }

            if (!relativePath.StartsWith("/uploads/books/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var physicalPath = Path.Combine(_environment.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }
        }

        private async Task PopulateRatingStatsAsync(List<Book> books)
        {
            var bookIds = books.Select(b => b.Id).ToList();
            if (bookIds.Count == 0)
            {
                return;
            }

            var stats = await _context.BookRatings
                .Where(r => bookIds.Contains(r.BookId))
                .GroupBy(r => r.BookId)
                .Select(g => new
                {
                    BookId = g.Key,
                    Average = g.Average(x => x.RatingValue),
                    Count = g.Count()
                })
                .ToListAsync();

            var lookup = stats.ToDictionary(x => x.BookId);
            foreach (var book in books)
            {
                if (lookup.TryGetValue(book.Id, out var stat))
                {
                    book.AverageRating = stat.Average;
                    book.RatingCount = stat.Count;
                }
                else
                {
                    book.AverageRating = 0;
                    book.RatingCount = 0;
                }
            }
        }
    }
}

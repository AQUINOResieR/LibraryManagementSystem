using LibraryMS.Data;
using LibraryMS.Filters;
using LibraryMS.Models;
using LibraryMS.Models.ViewModels;
using LibraryMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Controllers
{
    [Authorize]
    [OtpAuthorize]
    public class BorrowsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly OverdueService _overdueService;

        public BorrowsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, OverdueService overdueService)
        {
            _context = context;
            _userManager = userManager;
            _overdueService = overdueService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Librarian")]
        public async Task<IActionResult> Index(string? status)
        {
            await _overdueService.CheckAndUpdateOverdueAsync();

            var query = _context.BorrowRecords
                .Include(br => br.Book)
                .Include(br => br.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BorrowStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(br => br.Status == parsedStatus);
            }

            var model = new BorrowsIndexViewModel
            {
                StatusFilter = status,
                Records = await query.OrderByDescending(br => br.CreatedAt).ToListAsync()
            };

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Member")]
        public async Task<IActionResult> MyBorrows()
        {
            await _overdueService.CheckAndUpdateOverdueAsync();

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var model = new BorrowsIndexViewModel
            {
                Records = await _context.BorrowRecords
                    .Include(br => br.Book)
                    .Where(br => br.UserId == user.Id)
                    .OrderByDescending(br => br.CreatedAt)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Librarian")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var record = await _context.BorrowRecords
                .Include(br => br.Book)
                .FirstOrDefaultAsync(br => br.Id == id);

            if (record == null || record.Book == null)
            {
                return NotFound();
            }

            if (record.Status != BorrowStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be approved.";
                return RedirectToAction(nameof(Index));
            }

            if (record.Book.AvailableCopies <= 0)
            {
                TempData["Error"] = "No available copies left for this title.";
                return RedirectToAction(nameof(Index));
            }

            record.Status = BorrowStatus.Borrowed;
            record.BorrowDate = DateTime.UtcNow;
            record.DueDate = DateTime.UtcNow.AddDays(14);
            record.UpdatedAt = DateTime.UtcNow;
            record.Book.AvailableCopies -= 1;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Borrow request approved.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Librarian")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReturned(int id)
        {
            var record = await _context.BorrowRecords
                .Include(br => br.Book)
                .FirstOrDefaultAsync(br => br.Id == id);

            if (record == null || record.Book == null)
            {
                return NotFound();
            }

            if (record.Status != BorrowStatus.Borrowed && record.Status != BorrowStatus.Overdue)
            {
                TempData["Error"] = "Only borrowed or overdue books can be marked returned.";
                return RedirectToAction(nameof(Index));
            }

            record.Status = BorrowStatus.Returned;
            record.ReturnDate = DateTime.UtcNow;
            record.UpdatedAt = DateTime.UtcNow;
            record.Book.AvailableCopies += 1;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Book marked as returned.";
            return RedirectToAction(nameof(Index));
        }
    }
}

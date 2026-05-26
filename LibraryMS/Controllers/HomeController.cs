using System.Diagnostics;
using LibraryMS.Data;
using LibraryMS.Filters;
using LibraryMS.Models;
using LibraryMS.Models.ViewModels;
using LibraryMS.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly OverdueService _overdueService;

    public HomeController(
        ILogger<HomeController> logger,
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        OverdueService overdueService)
    {
        _logger = logger;
        _context = context;
        _userManager = userManager;
        _overdueService = overdueService;
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Dashboard));
        }

        return View();
    }

    [Authorize]
    [OtpAuthorize]
    public async Task<IActionResult> Dashboard()
    {
        await _overdueService.CheckAndUpdateOverdueAsync();

        var model = new DashboardViewModel();
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = await _userManager.GetRolesAsync(user);
        model.UserRole = roles.FirstOrDefault() ?? "Member";

        if (User.IsInRole("Admin") || User.IsInRole("Librarian"))
        {
            model.TotalBooks = await _context.Books.CountAsync();
            model.AvailableBooks = await _context.Books.SumAsync(b => b.AvailableCopies);
            model.ActiveBorrows = await _context.BorrowRecords.CountAsync(br => br.Status == BorrowStatus.Borrowed);
            model.OverdueBooks = await _context.BorrowRecords.CountAsync(br => br.Status == BorrowStatus.Overdue);
            model.TotalMembers = await _userManager.Users.CountAsync();
            model.RecentBorrows = await _context.BorrowRecords
                .Include(br => br.Book)
                .Include(br => br.User)
                .OrderByDescending(br => br.CreatedAt)
                .Take(10)
                .ToListAsync();
        }
        else
        {
            model.MyActiveBorrows = await _context.BorrowRecords
                .Include(br => br.Book)
                .Where(br => br.UserId == user.Id && (br.Status == BorrowStatus.Borrowed || br.Status == BorrowStatus.Overdue || br.Status == BorrowStatus.Pending))
                .OrderByDescending(br => br.CreatedAt)
                .ToListAsync();

            model.MyBorrowHistory = await _context.BorrowRecords
                .Include(br => br.Book)
                .Where(br => br.UserId == user.Id)
                .OrderByDescending(br => br.CreatedAt)
                .Take(20)
                .ToListAsync();
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

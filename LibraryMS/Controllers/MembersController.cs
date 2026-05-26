using LibraryMS.Data;
using LibraryMS.Filters;
using LibraryMS.Models;
using LibraryMS.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Controllers
{
    [Authorize(Roles = "Admin")]
    [OtpAuthorize]
    public class MembersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public MembersController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);
            var users = await _userManager.Users.OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ToListAsync();
            var model = new List<MemberListItemViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var role = roles.FirstOrDefault() ?? "Member";
                var activeLoans = await _context.BorrowRecords.CountAsync(br =>
                    br.UserId == user.Id &&
                    (br.Status == BorrowStatus.Borrowed || br.Status == BorrowStatus.Overdue));

                model.Add(new MemberListItemViewModel
                {
                    UserId = user.Id,
                    FullName = $"{user.FirstName} {user.LastName}".Trim(),
                    Email = user.Email ?? string.Empty,
                    Role = role,
                    ActiveLoans = activeLoans,
                    CanDelete = user.Id != currentUserId && role != "Admin"
                });
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var history = await _context.BorrowRecords
                .Include(br => br.Book)
                .Where(br => br.UserId == user.Id)
                .OrderByDescending(br => br.CreatedAt)
                .ToListAsync();

            var model = new MemberDetailsViewModel
            {
                User = user,
                Role = roles.FirstOrDefault() ?? "Member",
                BorrowHistory = history
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRole(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);
            var currentRole = roles.FirstOrDefault() ?? "Member";

            if (currentRole == "Admin")
            {
                TempData["Error"] = "Admin role cannot be changed here.";
                return RedirectToAction(nameof(Index));
            }

            if (currentRole == "Member")
            {
                await _userManager.RemoveFromRoleAsync(user, "Member");
                await _userManager.AddToRoleAsync(user, "Librarian");
                TempData["Success"] = "Member promoted to Librarian.";
            }
            else
            {
                await _userManager.RemoveFromRoleAsync(user, "Librarian");
                await _userManager.AddToRoleAsync(user, "Member");
                TempData["Success"] = "Librarian changed to Member.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (string.Equals(id, currentUserId, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Admin"))
            {
                TempData["Error"] = "Admin accounts cannot be deleted from this page.";
                return RedirectToAction(nameof(Index));
            }

            var hasActiveLoans = await _context.BorrowRecords.AnyAsync(br =>
                br.UserId == user.Id &&
                (br.Status == BorrowStatus.Borrowed || br.Status == BorrowStatus.Overdue));

            if (hasActiveLoans)
            {
                TempData["Error"] = "This account cannot be deleted while active loans exist.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Member account deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}

using LibraryMS.Data;
using LibraryMS.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Services
{
    public class OverdueService
    {
        private readonly ApplicationDbContext _context;

        public OverdueService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Checks all borrowed books and marks overdue ones as Overdue status
        /// </summary>
        public async Task CheckAndUpdateOverdueAsync()
        {
            var borrowedRecords = await _context.BorrowRecords
                .Where(br => br.Status == BorrowStatus.Borrowed && br.DueDate < DateTime.UtcNow)
                .ToListAsync();

            if (borrowedRecords.Count > 0)
            {
                foreach (var record in borrowedRecords)
                {
                    record.Status = BorrowStatus.Overdue;
                    record.UpdatedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Gets count of currently overdue books
        /// </summary>
        public async Task<int> GetOverdueCountAsync()
        {
            return await _context.BorrowRecords
                .CountAsync(br => br.Status == BorrowStatus.Borrowed && br.DueDate < DateTime.UtcNow);
        }

        /// <summary>
        /// Gets all overdue borrow records
        /// </summary>
        public async Task<List<BorrowRecord>> GetOverdueRecordsAsync()
        {
            return await _context.BorrowRecords
                .Include(br => br.Book)
                .Include(br => br.User)
                .Where(br => br.Status == BorrowStatus.Borrowed && br.DueDate < DateTime.UtcNow)
                .OrderByDescending(br => br.DueDate)
                .ToListAsync();
        }
    }
}

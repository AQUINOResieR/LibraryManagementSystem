using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Data
{
    public class ApplicationDbContext : IdentityDbContext<Models.ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Models.Book> Books { get; set; }
        public DbSet<Models.BorrowRecord> BorrowRecords { get; set; }
        public DbSet<Models.BookRating> BookRatings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Book entity
            modelBuilder.Entity<Models.Book>()
                .HasKey(b => b.Id);

            modelBuilder.Entity<Models.Book>()
                .HasMany(b => b.BorrowRecords)
                .WithOne(br => br.Book)
                .HasForeignKey(br => br.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure BorrowRecord entity
            modelBuilder.Entity<Models.BorrowRecord>()
                .HasKey(br => br.Id);

            modelBuilder.Entity<Models.BorrowRecord>()
                .HasOne(br => br.Book)
                .WithMany(b => b.BorrowRecords)
                .HasForeignKey(br => br.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Models.BorrowRecord>()
                .HasOne(br => br.User)
                .WithMany(u => u.BorrowRecords)
                .HasForeignKey(br => br.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Models.BookRating>()
                .HasKey(r => r.RatingId);

            modelBuilder.Entity<Models.BookRating>()
                .HasOne(r => r.Book)
                .WithMany(b => b.BookRatings)
                .HasForeignKey(r => r.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Models.BookRating>()
                .HasOne(r => r.User)
                .WithMany(u => u.BookRatings)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Models.BookRating>()
                .HasIndex(r => new { r.BookId, r.UserId })
                .IsUnique();

            // Configure ApplicationUser entity
            modelBuilder.Entity<Models.ApplicationUser>()
                .HasMany(u => u.BorrowRecords)
                .WithOne(br => br.User)
                .HasForeignKey(br => br.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Models.ApplicationUser>()
                .HasMany(u => u.BookRatings)
                .WithOne(r => r.User)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

using LibraryMS.Data;
using LibraryMS.Models;
using LibraryMS.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configure Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// Configure Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Enhanced Password Policy: 8 chars minimum with uppercase, lowercase, digit, and special character requirements
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireDigit = true;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.RequireUniqueEmail = true;

    // SignIn settings
    options.SignIn.RequireConfirmedEmail = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<CustomIdentityErrorDescriber>()
    .AddPasswordValidator<CustomPasswordValidator>();

// Add services
builder.Services.AddScoped<OverdueService>();
builder.Services.AddScoped<OtpService>();

// Session-backed OTP state is kept server-side in-memory for local development.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "LibraryMS.Session";
});

// Add MVC Controllers and Views
builder.Services.AddControllersWithViews();

// Configure cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
    options.Cookie.Name = "LibraryMS.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

var app = builder.Build();

// Apply migrations and seed data on startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    // Apply migrations
    context.Database.Migrate();

    // Seed roles
    var roles = new[] { "Admin", "Librarian", "Member" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    // Seed default admin user
    var adminEmail = "admin@library.local";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FirstName = "Admin",
            LastName = "User",
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(admin, "AdminPassword123!");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }
    else
    {
        // Keep the seeded admin account usable in local development even after failed login attempts.
        await userManager.SetLockoutEndDateAsync(adminUser, null);
        await userManager.ResetAccessFailedCountAsync(adminUser);
    }

    // Seed sample books
    if (!context.Books.Any())
    {
        var books = new[]
        {
            new Book
            {
                Title = "The Great Gatsby",
                Author = "F. Scott Fitzgerald",
                ISBN = "978-0743273565",
                Genre = "Fiction",
                Publisher = "Scribner",
                Year = 1925,
                TotalCopies = 5,
                AvailableCopies = 5,
                Description = "A classic American novel set in the Jazz Age.",
                CreatedAt = DateTime.UtcNow
            },
            new Book
            {
                Title = "To Kill a Mockingbird",
                Author = "Harper Lee",
                ISBN = "978-0061120084",
                Genre = "Fiction",
                Publisher = "J.B. Lippincott",
                Year = 1960,
                TotalCopies = 4,
                AvailableCopies = 4,
                Description = "An American classic about racial injustice and childhood innocence.",
                CreatedAt = DateTime.UtcNow
            },
            new Book
            {
                Title = "1984",
                Author = "George Orwell",
                ISBN = "978-0451524935",
                Genre = "Science Fiction",
                Publisher = "Secker & Warburg",
                Year = 1949,
                TotalCopies = 3,
                AvailableCopies = 3,
                Description = "A dystopian novel about totalitarianism and surveillance.",
                CreatedAt = DateTime.UtcNow
            },
            new Book
            {
                Title = "Pride and Prejudice",
                Author = "Jane Austen",
                ISBN = "978-0141439518",
                Genre = "Romance",
                Publisher = "Penguin Classics",
                Year = 1813,
                TotalCopies = 6,
                AvailableCopies = 6,
                Description = "A romantic novel of manners and marriage in Georgian England.",
                CreatedAt = DateTime.UtcNow
            },
            new Book
            {
                Title = "The Catcher in the Rye",
                Author = "J.D. Salinger",
                ISBN = "978-0316769174",
                Genre = "Fiction",
                Publisher = "Little, Brown and Company",
                Year = 1951,
                TotalCopies = 3,
                AvailableCopies = 3,
                Description = "A coming-of-age novel narrated by the teenage Holden Caulfield.",
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Books.AddRange(books);
        await context.SaveChangesAsync();
    }
}

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

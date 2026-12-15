using MED.Data;
using MED.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace MED
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // MVC services
            builder.Services.AddControllersWithViews();

            // SQLite database configuration
            var dataDirectory = Path.Combine(
                builder.Environment.ContentRootPath,
                "App_Data");

            Directory.CreateDirectory(dataDirectory);

            var connectionString =
                builder.Configuration.GetConnectionString(
                    "MedConnection")
                ?? throw new InvalidOperationException(
                    "MedConnection is not configured.");

            var sqliteConnection =
                new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
                    connectionString);

            sqliteConnection.DataSource = Path.GetFullPath(
                sqliteConnection.DataSource,
                builder.Environment.ContentRootPath);

            // Create a separate DbContext for each store operation.
            builder.Services.AddDbContextFactory<MedDbContext>(
                options => options.UseSqlite(
                    sqliteConnection.ToString()));

            // SQLite-backed data access service.
            builder.Services.AddSingleton<MedStore>();

            // Cookie authentication
            builder.Services
                .AddAuthentication(
                    CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Home/Index";

                    options.Cookie.HttpOnly = true;

                    options.Cookie.SameSite = SameSiteMode.Lax;

                    options.Cookie.Name = ".MED.SQLite.Auth";

                    options.ExpireTimeSpan =
                        TimeSpan.FromHours(2);
                });

            builder.Services.AddAuthorization();

            var app = builder.Build();

            // Development database initialization
            if (app.Environment.IsDevelopment())
            {
                using var scope = app.Services.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<MedDbContext>();

                await db.Database.MigrateAsync();

                var initialPassword =
                    app.Configuration[
                        "SeedUsers:InitialPassword"];

                if (!string.IsNullOrWhiteSpace(initialPassword))
                {
                    await MedDbSeeder.SeedUsersAsync(
                        db,
                        initialPassword);
                }

                var employeeCount = await db.Users
                    .CountAsync(u => u.Role == "Employee");

                var customerCount = await db.Users
                    .CountAsync(u => u.Role == "Customer");

                var noticeCount = await db.Notices
                    .CountAsync();

                app.Logger.LogInformation(
                    "SQLite user accounts: {Employees} Employees, " +
                    "{Customers} Customers.",
                    employeeCount,
                    customerCount);

                app.Logger.LogInformation(
                    "SQLite medical notices: {Notices}.",
                    noticeCount);
            }

            // HTTP request pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();

            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
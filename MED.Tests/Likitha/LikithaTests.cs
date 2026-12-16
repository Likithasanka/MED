using System;
using System.Linq;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using MED.Controllers;
using MED.Data;
using MED.Models;
using MED.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MED.Tests.Likitha;

// Independent SQLite test database.
internal sealed class LikithaTestDatabase : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<MedDbContext> options;

    public const string Password = "TestOnly123!";

    public MedStore Store { get; }

    public LikithaTestDatabase(bool migrate = false)
    {
        connection = new SqliteConnection(
            "Data Source=:memory:;Foreign Keys=True");

        connection.Open();

        options = new DbContextOptionsBuilder<MedDbContext>()
            .UseSqlite(connection)
            .Options;

        using var db = CreateContext();

        if (migrate)
        {
            db.Database.Migrate();
        }
        else
        {
            db.Database.EnsureCreated();
        }

        Store = new MedStore(
            new TestContextFactory(options));
    }

    public MedDbContext CreateContext()
    {
        return new MedDbContext(options);
    }

    public async Task SeedUsersAsync()
    {
        using var db = CreateContext();

        await MedDbSeeder.SeedUsersAsync(db, Password);
    }

    public void SeedNotices()
    {
        using var db = CreateContext();

        db.Notices.AddRange(
            new Notice
            {
                Id = 1,
                Title = "Infusion Pump Recall",
                Device = "Infusion Pump",
                Type = "Recall",
                Description = "Pump safety notification",
                RecallNumber = "TEST-001",
                FirmName = "Test Manufacturer",
                RecallClass = 1,
                Date = new DateTime(2026, 1, 1)
            },
            new Notice
            {
                Id = 2,
                Title = "Patient Monitor Safety Notice",
                Device = "Patient Monitor",
                Type = "Safety",
                Description = "Monitor safety notification",
                RecallNumber = "TEST-002",
                FirmName = "Other Manufacturer",
                RecallClass = 2,
                Date = new DateTime(2026, 1, 2)
            },
            new Notice
            {
                Id = 3,
                Title = "100% Safety Test",
                Device = "Test Device",
                Type = "Recall",
                Description = "Test_Code",
                RecallNumber = "TEST-003",
                FirmName = "Test Manufacturer",
                RecallClass = 3,
                Date = new DateTime(2026, 1, 3)
            });

        db.SaveChanges();
    }

    public void Dispose()
    {
        connection.Dispose();
    }

    private sealed class TestContextFactory
        : IDbContextFactory<MedDbContext>
    {
        private readonly DbContextOptions<MedDbContext> options;

        public TestContextFactory(
            DbContextOptions<MedDbContext> options)
        {
            this.options = options;
        }

        public MedDbContext CreateDbContext()
        {
            return new MedDbContext(options);
        }
    }
}

// Authentication test service.
internal sealed class TestAuthenticationService
    : IAuthenticationService
{
    public ClaimsPrincipal? Principal { get; private set; }

    public string? Scheme { get; private set; }

    public bool SignedOut { get; private set; }

    public Task<AuthenticateResult> AuthenticateAsync(
        HttpContext context, string? scheme)
    {
        return Task.FromResult(
            AuthenticateResult.NoResult());
    }

    public Task ChallengeAsync(
        HttpContext context,
        string? scheme,
        AuthenticationProperties? properties)
    {
        return Task.CompletedTask;
    }

    public Task ForbidAsync(
        HttpContext context,
        string? scheme,
        AuthenticationProperties? properties)
    {
        return Task.CompletedTask;
    }

    public Task SignInAsync(
        HttpContext context,
        string? scheme,
        ClaimsPrincipal principal,
        AuthenticationProperties? properties)
    {
        Principal = principal;
        Scheme = scheme;

        context.User = principal;

        return Task.CompletedTask;
    }

    public Task SignOutAsync(
        HttpContext context,
        string? scheme,
        AuthenticationProperties? properties)
    {
        SignedOut = true;
        Principal = null;

        context.User = new ClaimsPrincipal(
            new ClaimsIdentity());

        return Task.CompletedTask;
    }
}

internal sealed class LoginTestSession : IDisposable
{
    private readonly ServiceProvider services;

    public AccountController Controller { get; }

    public TestAuthenticationService Authentication { get; }

    public LoginTestSession(LikithaTestDatabase database)
    {
        Authentication = new TestAuthenticationService();

        services = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(Authentication)
            .BuildServiceProvider();

        Controller = new AccountController(database.Store);

        Controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                RequestServices = services
            },
            RouteData = new Microsoft.AspNetCore.Routing.RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor()
        };

        Controller.Url =
            new Microsoft.AspNetCore.Mvc.Routing.UrlHelper(
                Controller.ControllerContext);

        Controller.TempData =
            new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(
                Controller.HttpContext,
                new TestTempDataProvider());
    }

    public void Dispose()
    {
        services.Dispose();
    }

    private sealed class TestTempDataProvider
        : Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(
            HttpContext context)
        {
            return new Dictionary<string, object>();
        }

        public void SaveTempData(
            HttpContext context,
            IDictionary<string, object> values)
        {
        }
    }
}
// LOGIN AND AUTHENTICATION TESTS
public class AccountControllerTests
{
    // LUT01 - Valid employee authentication.
    [Fact]
    public async Task LUT01_EmployeeLogin_Succeeds()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        var result = await session.Controller.Login(
            "likitha@med.local",
            LikithaTestDatabase.Password,
            "Employee");

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Notices", redirect.ControllerName);

        Assert.Equal(
            "Employee",
            session.Authentication.Principal!
                .FindFirstValue(ClaimTypes.Role));

        Assert.Equal(
            CookieAuthenticationDefaults.AuthenticationScheme,
            session.Authentication.Scheme);

        Assert.True(
            session.Authentication.Principal!
                .Identity!.IsAuthenticated);
    }

    // LUT02 - Valid customer authentication.
    [Fact]
    public async Task LUT02_CustomerLogin_Succeeds()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        var result = await session.Controller.Login(
            "kasun@med.local",
            LikithaTestDatabase.Password,
            "Customer");

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Customer", redirect.ControllerName);

        Assert.Equal(
            "Customer",
            session.Authentication.Principal!
                .FindFirstValue(ClaimTypes.Role));
    }

    // LUT03 - Reject incorrect and empty passwords.
    [Fact]
    public async Task LUT03_InvalidPassword_IsRejected()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        foreach (var password in new[] { "WrongPassword!", "" })
        {
            var result = await session.Controller.Login(
                "likitha@med.local",
                password,
                "Employee");

            Assert.IsType<ViewResult>(result);

            Assert.Equal(
                "Invalid login details or user type.",
                session.Controller.ViewData["Error"]);

            Assert.Null(session.Authentication.Principal);
        }
    }

    // LUT04 - Reject unregistered email addresses.
    [Fact]
    public async Task LUT04_UnknownEmail_IsRejected()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        var result = await session.Controller.Login(
            "unknown@example.test",
            LikithaTestDatabase.Password,
            "Employee");

        Assert.IsType<ViewResult>(result);
        Assert.Null(session.Authentication.Principal);
    }

    // LUT05 - Reject mismatched user roles.
    [Fact]
    public async Task LUT05_IncorrectRole_IsRejected()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        var result = await session.Controller.Login(
            "likitha@med.local",
            LikithaTestDatabase.Password,
            "Customer");

        Assert.IsType<ViewResult>(result);
        Assert.Null(session.Authentication.Principal);
    }

    // LUT06 - Handle email case and whitespace.
    [Fact]
    public async Task LUT06_EmailNormalization_Succeeds()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        var result = await session.Controller.Login(
            "  LIKITHA@MED.LOCAL  ",
            LikithaTestDatabase.Password,
            "Employee");

        Assert.IsType<RedirectToActionResult>(result);

        Assert.NotNull(session.Authentication.Principal);
    }

    // LUT07 - Sign out the authenticated user.
    [Fact]
    public async Task LUT07_Logout_Succeeds()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var session = new LoginTestSession(database);

        await session.Controller.Login(
            "likitha@med.local",
            LikithaTestDatabase.Password,
            "Employee");

        var result = await session.Controller.Logout();

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Home", redirect.ControllerName);
        Assert.Equal("Index", redirect.ActionName);
        Assert.True(session.Authentication.SignedOut);
        Assert.Null(session.Authentication.Principal);
    }
}

// MEDICAL NOTICE SEARCH TESTS
public class NoticeSearchTests
{
    private static async Task<List<Notice>> Search(
        NoticesController controller,
        string? keyword = null,
        string? type = null,
        string? device = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? sort = "newest",
        int? recallClass = null,
        string? manufacturer = null,
        int page = 1)
    {
        var result = await controller.Index(
            keyword,
            type,
            device,
            startDate,
            endDate,
            sort,
            recallClass,
            manufacturer,
            page);

        var view = Assert.IsType<ViewResult>(result);

        return Assert.IsType<List<Notice>>(view.Model);
    }

    // LUT08 - Case-insensitive keyword searching.
    [Fact]
    public async Task LUT08_KeywordSearch_ReturnsMatchingNotice()
    {
        using var database = new LikithaTestDatabase();

        database.SeedNotices();

        using var db = database.CreateContext();

        var controller = new NoticesController(db);

        var results = await Search(
            controller,
            keyword: "  PUMP  ");

        Assert.Equal(1, Assert.Single(results).Id);

        var recallResults = await Search(
            controller,
            keyword: "TEST-002");

        Assert.Equal(2, Assert.Single(recallResults).Id);
    }

    // LUT09 - Handle no matching results.
    [Fact]
    public async Task LUT09_UnknownKeyword_ReturnsNoResults()
    {
        using var database = new LikithaTestDatabase();

        database.SeedNotices();

        using var db = database.CreateContext();

        var controller = new NoticesController(db);

        var results = await Search(
            controller,
            keyword: "NONEXISTENTDEVICE9999");

        Assert.Empty(results);

        Assert.Equal(
            0,
            controller.ViewData["TotalCount"]);
    }

    // LUT10 - Apply combined notice filters.
    [Fact]
    public async Task LUT10_CombinedFilters_ReturnExpectedNotice()
    {
        using var database = new LikithaTestDatabase();

        database.SeedNotices();

        using var db = database.CreateContext();

        var controller = new NoticesController(db);

        var results = await Search(
            controller,
            type: "recall",
            device: "infusion pump",
            recallClass: 1,
            manufacturer: "test manufacturer",
            startDate: new DateTime(2026, 1, 1),
            endDate: new DateTime(2026, 1, 1));

        Assert.Equal(1, Assert.Single(results).Id);
    }

    // LUT11 - Treat SQL wildcard characters literally.
    [Fact]
    public async Task LUT11_Wildcards_AreTreatedLiterally()
    {
        using var database = new LikithaTestDatabase();

        database.SeedNotices();

        using var db = database.CreateContext();

        var controller = new NoticesController(db);

        var percentResults = await Search(
            controller,
            keyword: "%");

        Assert.Equal(
            3,
            Assert.Single(percentResults).Id);

        var underscoreResults = await Search(
            controller,
            keyword: "_");

        Assert.Equal(
            3,
            Assert.Single(underscoreResults).Id);
    }

    // LUT12 - Confirm pagination and sorting.
    [Fact]
    public async Task LUT12_PaginationAndSorting_AreCorrect()
    {
        using var database = new LikithaTestDatabase();

        using var db = database.CreateContext();

        for (int i = 1; i <= 25; i++)
        {
            db.Notices.Add(new Notice
            {
                Id = i,
                Title = $"Test Notice {i}",
                Device = "Test Device",
                Type = "Recall",
                Description = "Pagination test",
                Date = new DateTime(2026, 1, 1).AddDays(i)
            });
        }

        db.SaveChanges();

        var controller = new NoticesController(db);

        var firstPage = await Search(
            controller,
            page: 1);

        Assert.Equal(20, firstPage.Count);
        Assert.Equal(25, firstPage.First().Id);

        Assert.Equal(
            2,
            controller.ViewData["TotalPages"]);

        var secondPage = await Search(
            controller,
            page: 2);

        Assert.Equal(5, secondPage.Count);
        Assert.Equal(5, secondPage.First().Id);

        var oldest = await Search(
            controller,
            sort: "oldest");

        Assert.Equal(1, oldest.First().Id);
    }

    // LUT13 - Reject invalid search filter values.
    [Fact]
    public async Task LUT13_InvalidSearchFilters_AreRejected()
    {
        using var database = new LikithaTestDatabase();

        database.SeedNotices();

        using var db = database.CreateContext();

        var controller = new NoticesController(db);

        var invalidDates = await Search(
            controller,
            startDate: new DateTime(2026, 1, 3),
            endDate: new DateTime(2026, 1, 1));

        Assert.Empty(invalidDates);

        Assert.Equal(
            "Start date cannot be later than end date.",
            controller.ViewData["SearchError"]);

        var invalidClass = await Search(
            controller,
            recallClass: 9);

        Assert.Empty(invalidClass);

        Assert.Equal(
            "Please enter valid search filter values.",
            controller.ViewData["SearchError"]);
    }
}

// SQLITE DATABASE FOUNDATION TESTS
public class DatabaseFoundationTests
{
    // LUT14 - Apply actual EF Core database migrations.
    [Fact]
    public void LUT14_DatabaseMigration_CreatesSchema()
    {
        using var database =
            new LikithaTestDatabase(migrate: true);

        using var db = database.CreateContext();

        Assert.NotEmpty(
            db.Database.GetAppliedMigrations());

        Assert.Empty(db.Users.ToList());
        Assert.Empty(db.Notices.ToList());
        Assert.Empty(db.Findings.ToList());
        Assert.Empty(db.Reviews.ToList());
        Assert.Empty(db.ReviewNotices.ToList());
        Assert.Empty(db.NoticeComments.ToList());
        Assert.Empty(db.FindingShares.ToList());
        Assert.Empty(db.CustomerComments.ToList());
    }

    // LUT15 - Verify user seeding and password hashing.
    [Fact]
    public async Task LUT15_SeedUsers_StoresHashedPasswords()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var db = database.CreateContext();

        var users = db.Users.ToList();

        Assert.Equal(7, users.Count);

        Assert.Equal(
            5,
            users.Count(u => u.Role == "Employee"));

        Assert.Equal(
            2,
            users.Count(u => u.Role == "Customer"));

        var hasher = new PasswordHasher<MedUser>();

        Assert.All(users, user =>
        {
            Assert.NotEqual(
                LikithaTestDatabase.Password,
                user.PasswordHash);

            var result = hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                LikithaTestDatabase.Password);

            Assert.NotEqual(
                PasswordVerificationResult.Failed,
                result);
        });
    }

    // LUT16 - Prevent duplicate user seeding.
    [Fact]
    public async Task LUT16_RepeatedSeeding_PreventsDuplicates()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var db = database.CreateContext();

        var originalHash = db.Users
            .AsNoTracking()
            .Single(u => u.Email == "likitha@med.local")
            .PasswordHash;

        await MedDbSeeder.SeedUsersAsync(
            db,
            "AnotherTestPassword123!");

        using var check = database.CreateContext();

        Assert.Equal(7, check.Users.Count());

        Assert.Equal(
            originalHash,
            check.Users.Single(
                u => u.Email == "likitha@med.local")
                .PasswordHash);
    }

    // LUT17 - Enforce unique email constraints.
    [Fact]
    public async Task LUT17_DuplicateEmail_IsRejected()
    {
        using var database = new LikithaTestDatabase();

        await database.SeedUsersAsync();

        using var db = database.CreateContext();

        db.Users.Add(new MedUser
        {
            Name = "Duplicate Test User",
            Email = "LIKITHA@MED.LOCAL",
            Role = "Employee",
            PasswordHash = "test-only"
        });

        Assert.Throws<DbUpdateException>(
            () => db.SaveChanges());
    }

    // LUT18 - Enforce foreign key integrity.
    [Fact]
    public void LUT18_InvalidForeignKey_IsRejected()
    {
        using var database = new LikithaTestDatabase();

        using var db = database.CreateContext();

        db.Reviews.Add(new Review
        {
            Title = "Invalid Employee Review",
            EmployeeId = 99999
        });

        Assert.Throws<DbUpdateException>(
            () => db.SaveChanges());

        using var check = database.CreateContext();

        Assert.Empty(check.Reviews.ToList());
    }
}

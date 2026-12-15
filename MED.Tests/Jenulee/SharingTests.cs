
using MED.Controllers;
using MED.Data;
using MED.Models;
using MED.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Xunit;

namespace MED.Tests.Jenulee;

public class SharingTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly MedDbContext db;
    private readonly MedStore store;

    // Create an isolated SQLite database.
    public SharingTests()
    {
        connection = new SqliteConnection(
            "Data Source=:memory:");

        connection.Open();

        var options =
            new DbContextOptionsBuilder<MedDbContext>()
                .UseSqlite(connection)
                .Options;

        db = new MedDbContext(options);

        db.Database.EnsureCreated();

        store = new MedStore(
            new TestDbContextFactory(options));

        SeedTestData();
    }

    // Create synthetic employees, customers and findings.
    private void SeedTestData()
    {
        db.Users.AddRange(
            new MedUser
            {
                Id = 1,
                Name = "Test Employee One",
                Email = "employee1@test.local",
                PasswordHash = "test-only",
                Role = "Employee"
            },
            new MedUser
            {
                Id = 2,
                Name = "Test Employee Two",
                Email = "employee2@test.local",
                PasswordHash = "test-only",
                Role = "Employee"
            },
            new MedUser
            {
                Id = 3,
                Name = "Test Customer One",
                Email = "customer1@test.local",
                PasswordHash = "test-only",
                Role = "Customer"
            },
            new MedUser
            {
                Id = 4,
                Name = "Test Customer Two",
                Email = "customer2@test.local",
                PasswordHash = "test-only",
                Role = "Customer"
            });

        db.SaveChanges();

        db.Reviews.Add(new Review
        {
            Id = 1,
            EmployeeId = 1,
            Title = "Synthetic Risk Review",
            UpdatedAt = DateTime.UtcNow
        });

        db.SaveChanges();

        db.Findings.Add(new Finding
        {
            Id = 1,
            EmployeeId = 1,
            ReviewId = 1,
            Title = "Synthetic Test Finding",
            Summary = "Created for automated testing.",
            UpdatedAt = DateTime.UtcNow
        });

        db.SaveChanges();

        db.ChangeTracker.Clear();
    }

    // Simulate an authenticated employee.
    private SharingController CreateController(
        int employeeId)
    {
        var claims = new[]
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                employeeId.ToString()),

            new Claim(
                ClaimTypes.Name,
                $"Employee {employeeId}"),

            new Claim(
                ClaimTypes.Role,
                "Employee")
        };

        var identity = new ClaimsIdentity(
            claims,
            "TestAuthentication");

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };

        var controller = new SharingController(store)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },

            TempData = new TempDataDictionary(
                httpContext,
                new TestTempDataProvider())
        };

        return controller;
    }

    // JUT11 - Prevent duplicate customer sharing.
    [Fact]
    public async Task JUT11_DuplicateSharing_SavesOnlyOneRecord()
    {
        using var controller = CreateController(
            employeeId: 1);

        // First sharing request.
        var firstResult = controller.Share(
            findingId: 1,
            customerId: 3);

        var firstRedirect =
            Assert.IsType<RedirectToActionResult>(
                firstResult);

        Assert.Equal(
            "Index",
            firstRedirect.ActionName);

        Assert.Equal(
            "Finding shared successfully.",
            Assert.IsType<string>(
                controller.TempData["SharingSuccess"]));

        Assert.Equal(
            1,
            await db.FindingShares.CountAsync());

        // Submit the same sharing request again.
        controller.TempData.Clear();

        var secondResult = controller.Share(
            findingId: 1,
            customerId: 3);

        var secondRedirect =
            Assert.IsType<RedirectToActionResult>(
                secondResult);

        Assert.Equal(
            "Index",
            secondRedirect.ActionName);

        Assert.Equal(
            "This finding has already been shared " +
            "with the selected customer.",
            Assert.IsType<string>(
                controller.TempData["SharingError"]));

        // Verify that duplicate records were not created.
        var shares = await db.FindingShares
            .AsNoTracking()
            .ToListAsync();

        var share = Assert.Single(shares);

        Assert.Equal(1, share.FindingId);

        Assert.Equal(3, share.CustomerId);
    }

    // JUT12 - Prevent unauthorized finding access.
    [Fact]
    public async Task JUT12_UnauthorizedAccess_RejectsSharing()
    {
        // Employee 2 does not own Finding 1.
        using var controller = CreateController(
            employeeId: 2);

        // Attempt to open another employee's sharing page.
        var accessResult = controller.Index(
            findingId: 1);

        Assert.IsType<NotFoundResult>(
            accessResult);

        // Attempt to share another employee's finding.
        var shareResult = controller.Share(
            findingId: 1,
            customerId: 3);

        Assert.IsType<NotFoundResult>(
            shareResult);

        // Verify that unauthorized sharing created no records.
        Assert.Equal(
            0,
            await db.FindingShares.CountAsync());

        // Verify that the original finding remains unchanged.
        var finding = await db.Findings
            .AsNoTracking()
            .SingleAsync();

        Assert.Equal(1, finding.EmployeeId);

        Assert.Equal(
            "Synthetic Test Finding",
            finding.Title);
    }

    // Provide isolated DbContext instances to MedStore.
    private sealed class TestDbContextFactory
        : IDbContextFactory<MedDbContext>
    {
        private readonly DbContextOptions<MedDbContext>
            options;

        public TestDbContextFactory(
            DbContextOptions<MedDbContext> options)
        {
            this.options = options;
        }

        public MedDbContext CreateDbContext()
        {
            return new MedDbContext(options);
        }
    }

    // Provide temporary controller messages during testing.
    private sealed class TestTempDataProvider
        : ITempDataProvider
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

    // Release isolated testing resources.
    public void Dispose()
    {
        db.Dispose();

        connection.Dispose();
    }
}


using MED.Controllers;
using MED.Data;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MED.Tests.Jenulee;

public class NoticesControllerTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly MedDbContext db;
    private readonly NoticesController controller;

    // Create an isolated SQLite database for each test.
    public NoticesControllerTests()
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

        controller = new NoticesController(db);
    }

    // Generate synthetic medical device notices.
    private async Task SeedNoticesAsync(int count)
    {
        for (int i = 1; i <= count; i++)
        {
            db.Notices.Add(new Notice
            {
                Title = $"Test Medical Device {i}",

                Device = "Test Medical Device",

                Type = "Recall",

                Description =
                    $"Synthetic recall description {i}",

                Date = new DateTime(2026, 1, 1)
                    .AddDays(i),

                RecallNumber = $"Z-TEST-{i:D3}",

                RecallClass = ((i - 1) % 3) + 1,

                ProductCode = "TEST",

                FirmName = "Test Manufacturer",

                ProductDescription =
                    "Synthetic medical device for testing."
            });
        }

        await db.SaveChangesAsync();
    }

    // JUT07 - Search by recall number.
    [Fact]
    public async Task JUT07_RecallNumber_ReturnsMatchingNotice()
    {
        await SeedNoticesAsync(5);

        var result = await controller.Index(
            keyword: "Z-TEST-003",
            type: null,
            device: null,
            startDate: null,
            endDate: null,
            sortOrder: "newest",
            recallClass: null,
            manufacturer: null,
            page: 1);

        var view = Assert.IsType<ViewResult>(result);

        var notices =
            Assert.IsType<List<Notice>>(view.Model);

        var notice = Assert.Single(notices);

        Assert.Equal(
            "Z-TEST-003",
            notice.RecallNumber);

        Assert.Equal(
            "Test Medical Device 3",
            notice.Title);

        Assert.Equal(
            1,
            Assert.IsType<int>(
                controller.ViewData["TotalCount"]));
    }

    // JUT08 - Filter notices by recall class.
    [Fact]
    public async Task JUT08_RecallClass_ReturnsMatchingClass()
    {
        await SeedNoticesAsync(6);

        var result = await controller.Index(
            keyword: null,
            type: null,
            device: null,
            startDate: null,
            endDate: null,
            sortOrder: "newest",
            recallClass: 2,
            manufacturer: null,
            page: 1);

        var view = Assert.IsType<ViewResult>(result);

        var notices =
            Assert.IsType<List<Notice>>(view.Model);

        Assert.Equal(2, notices.Count);

        Assert.All(notices, notice =>
        {
            Assert.Equal(
                (int?)2,
                notice.RecallClass);
        });

        Assert.Equal(
            2,
            Assert.IsType<int>(
                controller.ViewData["TotalCount"]));
    }

    // JUT09 - Reject an invalid date range.
    [Fact]
    public async Task JUT09_InvalidDateRange_ReturnsValidationError()
    {
        await SeedNoticesAsync(5);

        var result = await controller.Index(
            keyword: null,
            type: null,
            device: null,
            startDate: new DateTime(2026, 12, 31),
            endDate: new DateTime(2026, 1, 1),
            sortOrder: "newest",
            recallClass: null,
            manufacturer: null,
            page: 1);

        var view = Assert.IsType<ViewResult>(result);

        var notices =
            Assert.IsType<List<Notice>>(view.Model);

        Assert.Empty(notices);

        Assert.Equal(
            "Start date cannot be later than end date.",
            Assert.IsType<string>(
                controller.ViewData["SearchError"]));

        Assert.Equal(
            0,
            Assert.IsType<int>(
                controller.ViewData["TotalCount"]));

        // Ensure validation does not delete existing records.
        Assert.Equal(
            5,
            await db.Notices.CountAsync());
    }

    // JUT10 - Verify pagination and sorting.
    [Fact]
    public async Task JUT10_Pagination_ReturnsCorrectPageSizes()
    {
        await SeedNoticesAsync(25);

        // Request the first page.
        var firstResult = await controller.Index(
            keyword: null,
            type: null,
            device: null,
            startDate: null,
            endDate: null,
            sortOrder: "newest",
            recallClass: null,
            manufacturer: null,
            page: 1);

        var firstView =
            Assert.IsType<ViewResult>(firstResult);

        var firstPage =
            Assert.IsType<List<Notice>>(firstView.Model);

        Assert.Equal(20, firstPage.Count);

        Assert.Equal(
            25,
            Assert.IsType<int>(
                controller.ViewData["TotalCount"]));

        Assert.Equal(
            2,
            Assert.IsType<int>(
                controller.ViewData["TotalPages"]));

        Assert.Equal(
            1,
            Assert.IsType<int>(
                controller.ViewData["Page"]));

        Assert.Equal(
            "Z-TEST-025",
            firstPage.First().RecallNumber);

        // Request the second page.
        var secondResult = await controller.Index(
            keyword: null,
            type: null,
            device: null,
            startDate: null,
            endDate: null,
            sortOrder: "newest",
            recallClass: null,
            manufacturer: null,
            page: 2);

        var secondView =
            Assert.IsType<ViewResult>(secondResult);

        var secondPage =
            Assert.IsType<List<Notice>>(secondView.Model);

        Assert.Equal(5, secondPage.Count);

        Assert.Equal(
            2,
            Assert.IsType<int>(
                controller.ViewData["Page"]));

        Assert.Equal(
            "Z-TEST-005",
            secondPage.First().RecallNumber);

        // Ensure pages do not contain duplicate records.
        var firstPageIds =
            firstPage.Select(n => n.Id);

        var secondPageIds =
            secondPage.Select(n => n.Id);

        Assert.Empty(
            firstPageIds.Intersect(secondPageIds));

        Assert.Equal(
            25,
            firstPage.Count + secondPage.Count);
    }

    // Release isolated testing resources.
    public void Dispose()
    {
        controller.Dispose();

        db.Dispose();

        connection.Dispose();
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using MED.Controllers;
using MED.Data;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using static MED.Tests.Kushmi.KushmiTestDatabase;

namespace MED.Tests.Kushmi;

public class FindingsControllerTests
{
    private static FindingsController CreateController(
        KushmiTestDatabase database,
        MedDbContext context,
        int employeeId = EmployeeId)
    {
        return SetUser(
            new FindingsController(database.Store, context),
            employeeId,
            "Employee");
    }

    // KUT01 - Create a valid finding.
    [Fact]
    public void KUT01_ValidFinding_CreatesSuccessfully()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        var result = controller.Create(
            ReviewId,
            "  Medical Device Finding  ",
            "  Safety risk identified.  ");

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Index", redirect.ActionName);

        using var check = database.CreateContext();

        var finding = Assert.Single(check.Findings.ToList());

        Assert.Equal(EmployeeId, finding.EmployeeId);
        Assert.Equal(ReviewId, finding.ReviewId);
        Assert.Equal("Medical Device Finding", finding.Title);
        Assert.Equal("Safety risk identified.", finding.Summary);

        Assert.Equal(
            "Finding created successfully.",
            controller.TempData["FindingSuccess"]);
    }

    // KUT02 - Reject an empty title.
    [Fact]
    public void KUT02_EmptyTitle_ReturnsBadRequest()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<BadRequestResult>(
            controller.Create(ReviewId, "", "Summary"));

        Assert.Empty(db.Findings.ToList());
    }

    // KUT03 - Reject a whitespace-only title.
    [Fact]
    public void KUT03_WhitespaceTitle_ReturnsBadRequest()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<BadRequestResult>(
            controller.Create(ReviewId, "   ", "Summary"));

        Assert.Empty(db.Findings.ToList());
    }

    // KUT04 - Accept a 120-character title.
    [Fact]
    public void KUT04_MaximumTitleLength_IsAccepted()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        var title = new string('A', 120);

        Assert.IsType<RedirectToActionResult>(
            controller.Create(ReviewId, title, "Summary"));

        using var check = database.CreateContext();

        Assert.Equal(
            120,
            Assert.Single(check.Findings.ToList()).Title.Length);
    }

    // KUT05 - Reject a title exceeding 120 characters.
    [Fact]
    public void KUT05_ExcessiveTitleLength_IsRejected()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<BadRequestResult>(
            controller.Create(
                ReviewId,
                new string('A', 121),
                "Summary"));

        Assert.Empty(db.Findings.ToList());
    }

    // KUT06 - Accept a 3000-character summary.
    [Fact]
    public void KUT06_MaximumSummaryLength_IsAccepted()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<RedirectToActionResult>(
            controller.Create(
                ReviewId,
                "Valid Finding",
                new string('S', 3000)));

        using var check = database.CreateContext();

        Assert.Equal(
            3000,
            Assert.Single(check.Findings.ToList()).Summary.Length);
    }

    // KUT07 - Reject an excessive summary.
    [Fact]
    public void KUT07_ExcessiveSummaryLength_IsRejected()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<BadRequestResult>(
            controller.Create(
                ReviewId,
                "Valid Finding",
                new string('S', 3001)));

        Assert.Empty(db.Findings.ToList());
    }

    // KUT08 - Protect another employee's review.
    [Fact]
    public void KUT08_UnauthorizedReview_CannotCreateFinding()
    {
        using var database = new KushmiTestDatabase();
        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<ViewResult>(
            controller.Create(ReviewId));

        Assert.IsType<NotFoundResult>(
            controller.Create(OtherReviewId));

        Assert.IsType<ForbidResult>(
            controller.Create(
                OtherReviewId,
                "Unauthorized Finding",
                "Test summary"));

        Assert.IsType<ForbidResult>(
            controller.Create(
                99999,
                "Invalid Review",
                "Test summary"));

        Assert.Empty(db.Findings.ToList());
    }

    // KUT09 - Display owned finding details.
    [Fact]
    public void KUT09_OwnedFinding_DisplaysDetails()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        var view = Assert.IsType<ViewResult>(
            controller.Details(21));

        var finding = Assert.IsType<Finding>(view.Model);

        Assert.Equal(21, finding.Id);
        Assert.Equal(EmployeeId, finding.EmployeeId);
    }

    // KUT10 - Protect unrelated or invalid findings.
    [Fact]
    public void KUT10_UnauthorizedFinding_ReturnsNotFound()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21, OtherEmployeeId);

        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        Assert.IsType<NotFoundResult>(
            controller.Details(21));

        Assert.IsType<NotFoundResult>(
            controller.Details(99999));
    }

    // KUT11 - Search by title and summary.
    [Fact]
    public async Task KUT11_Search_ReturnsOnlyOwnedMatches()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(
            21,
            title: "Infusion Pump Risk");

        database.SeedFinding(
            22,
            title: "Anesthesia Finding",
            summary: "Infusion pump safety concern");

        database.SeedFinding(
            23,
            OtherEmployeeId,
            "Infusion Pump Risk");

        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        var view = Assert.IsType<ViewResult>(
            await controller.Index("Infusion", "newest"));

        var findings =
            Assert.IsType<List<Finding>>(view.Model);

        Assert.Equal(2, findings.Count);

        Assert.All(findings, finding =>
            Assert.Equal(EmployeeId, finding.EmployeeId));

        Assert.Equal(
            2,
            Assert.IsType<int>(
                controller.ViewData["TotalFindings"]));

        var emptyView = Assert.IsType<ViewResult>(
            await controller.Index(
                "Nonexistent device",
                "newest"));

        Assert.Empty(
            Assert.IsType<List<Finding>>(emptyView.Model));
    }

    // KUT12 - Validate all finding sorting options.
    [Fact]
    public async Task KUT12_Sorting_ReturnsCorrectOrder()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(
            21,
            title: "Zebra Finding",
            updatedAt: new DateTime(2026, 1, 1));

        database.SeedFinding(
            22,
            title: "Alpha Finding",
            updatedAt: new DateTime(2026, 1, 2));

        using var db = database.CreateContext();

        var controller = CreateController(database, db);

        var newest = Assert.IsType<List<Finding>>(
            Assert.IsType<ViewResult>(
                await controller.Index(null, "newest")).Model);

        Assert.Equal(
            new[] { 22, 21 },
            newest.Select(f => f.Id).ToArray());

        var oldest = Assert.IsType<List<Finding>>(
            Assert.IsType<ViewResult>(
                await controller.Index(null, "oldest")).Model);

        Assert.Equal(
            new[] { 21, 22 },
            oldest.Select(f => f.Id).ToArray());

        var title = Assert.IsType<List<Finding>>(
            Assert.IsType<ViewResult>(
                await controller.Index(null, "title")).Model);

        Assert.Equal(
            new[] { 22, 21 },
            title.Select(f => f.Id).ToArray());
    }
}
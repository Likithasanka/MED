using System;
using System.Linq;
using MED.Controllers;
using MED.Models;
using MED.Tests.Kushmi;
using MED.Tests.Navodi;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using static MED.Tests.Kushmi.KushmiTestDatabase;

namespace MED.Tests.Sakuni;

public class ManagementControllerTests
{
    private static ManagementController CreateController(
        KushmiTestDatabase database,
        int employeeId = EmployeeId)
    {
        return SetUser(
            new ManagementController(database.Store),
            employeeId,
            "Employee");
    }

    private static void SeedComment(
        KushmiTestDatabase database,
        int id = 51,
        int employeeId = EmployeeId)
    {
        using var db = database.CreateContext();

        db.NoticeComments.Add(new NoticeComment
        {
            Id = id,
            NoticeId = employeeId == EmployeeId
                ? NavodiTestDatabase.NoticeOneId
                : NavodiTestDatabase.NoticeTwoId,
            EmployeeId = employeeId,
            Text = "Original employee observation"
        });

        db.SaveChanges();
    }

    // SUT01 - Open the owned finding edit page.
    [Fact]
    public void SUT01_OwnedFinding_OpensEditPage()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = CreateController(database);

        var view = Assert.IsType<ViewResult>(
            controller.Edit(21));

        var finding = Assert.IsType<Finding>(view.Model);

        Assert.Equal(21, finding.Id);
        Assert.Equal(EmployeeId, finding.EmployeeId);
    }

    // SUT02 - Update finding and modification date.
    [Fact]
    public void SUT02_ValidEdit_UpdatesFinding()
    {
        using var database = new KushmiTestDatabase();

        var originalDate = new DateTime(2026, 1, 1);

        database.SeedFinding(
            21,
            updatedAt: originalDate);

        var controller = CreateController(database);

        var result = controller.Edit(
            21,
            "  Updated Safety Finding  ",
            "  Updated risk assessment.  ");

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Findings", redirect.ControllerName);

        using var db = database.CreateContext();

        var finding = db.Findings.Single(f => f.Id == 21);

        Assert.Equal("Updated Safety Finding", finding.Title);
        Assert.Equal("Updated risk assessment.", finding.Summary);
        Assert.Equal(EmployeeId, finding.EmployeeId);
        Assert.Equal(ReviewId, finding.ReviewId);
        Assert.True(finding.UpdatedAt > originalDate);
    }

    // SUT03 - Reject empty or whitespace titles.
    [Fact]
    public void SUT03_EmptyTitle_RejectsUpdate()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = CreateController(database);

        Assert.IsType<BadRequestResult>(
            controller.Edit(21, "", "Summary"));

        Assert.IsType<BadRequestResult>(
            controller.Edit(21, "   ", "Summary"));

        using var db = database.CreateContext();

        Assert.Equal(
            "Test Medical Finding",
            db.Findings.Single().Title);
    }

    // SUT04 - Accept maximum valid field lengths.
    [Fact]
    public void SUT04_MaximumFieldLengths_AreAccepted()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = CreateController(database);

        var result = controller.Edit(
            21,
            new string('T', 120),
            new string('S', 3000));

        Assert.IsType<RedirectToActionResult>(result);

        using var db = database.CreateContext();

        var finding = db.Findings.Single();

        Assert.Equal(120, finding.Title.Length);
        Assert.Equal(3000, finding.Summary.Length);
    }

    // SUT05 - Reject excessive field lengths.
    [Fact]
    public void SUT05_ExcessiveFieldLengths_AreRejected()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = CreateController(database);

        Assert.IsType<BadRequestResult>(
            controller.Edit(
                21,
                new string('T', 121),
                "Summary"));

        Assert.IsType<BadRequestResult>(
            controller.Edit(
                21,
                "Valid title",
                new string('S', 3001)));

        using var db = database.CreateContext();

        Assert.Equal(
            "Test Medical Finding",
            db.Findings.Single().Title);

        Assert.Equal(
            "Test finding summary",
            db.Findings.Single().Summary);
    }

    // SUT06 - Prevent editing another employee's finding.
    [Fact]
    public void SUT06_UnauthorizedEdit_IsRejected()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21, OtherEmployeeId);

        var controller = CreateController(database);

        Assert.IsType<NotFoundResult>(
            controller.Edit(21));

        Assert.IsType<NotFoundResult>(
            controller.Edit(
                21,
                "Unauthorized Update",
                "Unauthorized summary"));

        using var db = database.CreateContext();

        Assert.Equal(
            "Test Medical Finding",
            db.Findings.Single().Title);
    }

    // SUT07 - Reject editing a nonexistent finding.
    [Fact]
    public void SUT07_InvalidFindingId_ReturnsNotFound()
    {
        using var database = new KushmiTestDatabase();

        var controller = CreateController(database);

        Assert.IsType<NotFoundResult>(
            controller.Edit(99999));

        Assert.IsType<NotFoundResult>(
            controller.Edit(
                99999,
                "Invalid finding",
                "Test summary"));
    }

    // SUT08 - Successfully delete an owned finding.
    [Fact]
    public void SUT08_OwnedFinding_DeletesSuccessfully()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = CreateController(database);

        var redirect = Assert.IsType<RedirectToActionResult>(
            controller.Delete(21));

        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Findings", redirect.ControllerName);

        using var db = database.CreateContext();

        Assert.Empty(db.Findings.ToList());
    }

    // SUT09 - Delete associated shares and customer feedback.
    [Fact]
    public void SUT09_DeleteFinding_RemovesDependentRecords()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedFinding(22);

        database.SeedShare(31, 21, CustomerId);
        database.SeedShare(32, 21, OtherCustomerId);
        database.SeedShare(33, 22, CustomerId);

        database.SeedFeedback(
            41, 31, CustomerId,
            "First customer feedback",
            DateTime.UtcNow);

        database.SeedFeedback(
            42, 32, OtherCustomerId,
            "Second customer feedback",
            DateTime.UtcNow);

        database.SeedFeedback(
            43, 33, CustomerId,
            "Unrelated customer feedback",
            DateTime.UtcNow);

        var controller = CreateController(database);

        Assert.IsType<RedirectToActionResult>(
            controller.Delete(21));

        using var db = database.CreateContext();

        Assert.False(
            db.Findings.Any(f => f.Id == 21));

        Assert.False(
            db.FindingShares.Any(s => s.FindingId == 21));

        Assert.False(
            db.CustomerComments.Any(c =>
                c.ShareId == 31 || c.ShareId == 32));

        Assert.Equal(
            22,
            Assert.Single(db.Findings.ToList()).Id);

        Assert.Equal(
            33,
            Assert.Single(db.FindingShares.ToList()).Id);

        Assert.Equal(
            43,
            Assert.Single(db.CustomerComments.ToList()).Id);
    }

    // SUT10 - Preserve reviews, notices and employee comments.
    [Fact]
    public void SUT10_DeleteFinding_PreservesOriginalReviewData()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        SeedComment(database);

        var controller = CreateController(database);

        Assert.IsType<RedirectToActionResult>(
            controller.Delete(21));

        using var db = database.CreateContext();

        Assert.Empty(db.Findings.ToList());

        Assert.True(
            db.Reviews.Any(r => r.Id == ReviewId));

        Assert.True(
            db.Notices.Any(n =>
                n.Id == NavodiTestDatabase.NoticeOneId));

        Assert.True(
            db.ReviewNotices.Any(r =>
                r.ReviewId == ReviewId &&
                r.NoticeId == NavodiTestDatabase.NoticeOneId));

        Assert.Equal(
            "Original employee observation",
            db.NoticeComments.Single().Text);
    }

    // SUT11 - Reject unauthorized deletion.
    [Fact]
    public void SUT11_OtherEmployeeFinding_CannotBeDeleted()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21, OtherEmployeeId);
        database.SeedShare(31, 21);

        database.SeedFeedback(
            41, 31, CustomerId,
            "Protected feedback",
            DateTime.UtcNow);

        var controller = CreateController(database);

        Assert.IsType<NotFoundResult>(
            controller.Delete(21));

        using var db = database.CreateContext();

        Assert.Single(db.Findings.ToList());
        Assert.Single(db.FindingShares.ToList());
        Assert.Single(db.CustomerComments.ToList());
    }

    // SUT12 - Reject invalid and repeated deletion.
    [Fact]
    public void SUT12_InvalidOrRepeatedDeletion_IsRejected()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedFinding(22);

        var controller = CreateController(database);

        Assert.IsType<NotFoundResult>(
            controller.Delete(99999));

        Assert.IsType<RedirectToActionResult>(
            controller.Delete(21));

        Assert.IsType<NotFoundResult>(
            controller.Delete(21));

        using var db = database.CreateContext();

        Assert.Equal(
            22,
            Assert.Single(db.Findings.ToList()).Id);
    }

    // SUT13 - Update an owned employee comment.
    [Fact]
    public void SUT13_OwnedComment_UpdatesSuccessfully()
    {
        using var database = new KushmiTestDatabase();

        SeedComment(database);

        var controller = CreateController(database);

        var redirect = Assert.IsType<RedirectToActionResult>(
            controller.EditComment(
                51,
                "  Updated employee observation  "));

        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Comments", redirect.ControllerName);

        using var db = database.CreateContext();

        Assert.Equal(
            "Updated employee observation",
            db.NoticeComments.Single().Text);
    }

    // SUT14 - Reject invalid and unauthorized comment edits.
    [Fact]
    public void SUT14_InvalidCommentEdit_IsRejected()
    {
        using var database = new KushmiTestDatabase();

        SeedComment(database);
        SeedComment(database, 52, OtherEmployeeId);

        var controller = CreateController(database);

        Assert.IsType<BadRequestResult>(
            controller.EditComment(51, ""));

        Assert.IsType<BadRequestResult>(
            controller.EditComment(51, "   "));

        Assert.IsType<BadRequestResult>(
            controller.EditComment(
                51,
                new string('C', 1001)));

        Assert.IsType<NotFoundResult>(
            controller.EditComment(
                52,
                "Unauthorized update"));

        Assert.IsType<NotFoundResult>(
            controller.EditComment(
                99999,
                "Invalid comment"));

        using var db = database.CreateContext();

        Assert.All(
            db.NoticeComments.ToList(),
            comment => Assert.Equal(
                "Original employee observation",
                comment.Text));
    }
}
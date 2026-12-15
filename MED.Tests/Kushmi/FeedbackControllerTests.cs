using System;
using System.Linq;
using System.Collections.Generic;
using MED.Controllers;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using static MED.Tests.Kushmi.KushmiTestDatabase;

namespace MED.Tests.Kushmi;

public class FeedbackControllerTests
{
    private static FeedbackController CreateController(
        KushmiTestDatabase database,
        int userId = CustomerId,
        string role = "Customer")
    {
        return SetUser(
            new FeedbackController(database.Store),
            userId,
            role);
    }

    // KUT15 - Successfully submit customer feedback.
    [Fact]
    public void KUT15_ValidFeedback_SavesSuccessfully()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedShare(31, 21);

        var controller = CreateController(database);

        var redirect = Assert.IsType<RedirectToActionResult>(
            controller.Add(
                31,
                "  Useful medical safety findings.  "));

        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Customer", redirect.ControllerName);
        Assert.Equal(31, redirect.RouteValues!["id"]);

        using var db = database.CreateContext();

        var feedback =
            Assert.Single(db.CustomerComments.ToList());

        Assert.Equal(31, feedback.ShareId);
        Assert.Equal(CustomerId, feedback.CustomerId);
        Assert.Equal(
            "Useful medical safety findings.",
            feedback.Text);
    }

    // KUT16 - Reject empty or whitespace feedback.
    [Fact]
    public void KUT16_EmptyFeedback_IsRejected()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedShare(31, 21);

        var controller = CreateController(database);

        Assert.IsType<BadRequestResult>(
            controller.Add(31, ""));

        Assert.IsType<BadRequestResult>(
            controller.Add(31, "   "));

        using var db = database.CreateContext();

        Assert.Empty(db.CustomerComments.ToList());
    }

    // KUT17 - Accept 1000-character feedback.
    [Fact]
    public void KUT17_MaximumFeedbackLength_IsAccepted()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedShare(31, 21);

        var controller = CreateController(database);

        Assert.IsType<RedirectToActionResult>(
            controller.Add(31, new string('F', 1000)));

        using var db = database.CreateContext();

        Assert.Equal(
            1000,
            Assert.Single(
                db.CustomerComments.ToList()).Text.Length);
    }

    // KUT18 - Reject excessive feedback length.
    [Fact]
    public void KUT18_ExcessiveFeedbackLength_IsRejected()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedShare(31, 21);

        var controller = CreateController(database);

        Assert.IsType<BadRequestResult>(
            controller.Add(31, new string('F', 1001)));

        using var db = database.CreateContext();

        Assert.Empty(db.CustomerComments.ToList());
    }

    // KUT19 - Reject feedback on unauthorized shares.
    [Fact]
    public void KUT19_UnauthorizedShare_RejectsFeedback()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedShare(31, 21, OtherCustomerId);

        var controller = CreateController(database);

        Assert.IsType<ForbidResult>(
            controller.Add(31, "Unauthorized feedback"));

        Assert.IsType<ForbidResult>(
            controller.Add(99999, "Invalid share feedback"));

        using var db = database.CreateContext();

        Assert.Empty(db.CustomerComments.ToList());
    }

    // KUT20 - Retrieve relevant customer feedback.
    [Fact]
    public void KUT20_Employee_RetrievesRelevantFeedback()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);
        database.SeedFinding(22);

        database.SeedShare(31, 21, CustomerId);
        database.SeedShare(32, 21, OtherCustomerId);
        database.SeedShare(33, 22, CustomerId);

        database.SeedFeedback(
            41, 31, CustomerId,
            "First feedback",
            new DateTime(2026, 1, 1));

        database.SeedFeedback(
            42, 32, OtherCustomerId,
            "Latest feedback",
            new DateTime(2026, 1, 2));

        database.SeedFeedback(
            43, 33, CustomerId,
            "Unrelated feedback",
            new DateTime(2026, 1, 3));

        var controller = CreateController(
            database,
            EmployeeId,
            "Employee");

        var view = Assert.IsType<ViewResult>(
            controller.Index(21));

        var comments =
            Assert.IsType<List<CustomerComment>>(view.Model);

        Assert.Equal(2, comments.Count);

        Assert.Equal(
            new[] { 42, 41 },
            comments.Select(c => c.Id).ToArray());
    }

    // KUT21 - Protect another employee's feedback.
    [Fact]
    public void KUT21_UnauthorizedEmployee_CannotViewFeedback()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21, OtherEmployeeId);
        database.SeedShare(31, 21);

        database.SeedFeedback(
            41, 31, CustomerId,
            "Private feedback",
            DateTime.UtcNow);

        var controller = CreateController(
            database,
            EmployeeId,
            "Employee");

        Assert.IsType<NotFoundResult>(
            controller.Index(21));

        Assert.IsType<NotFoundResult>(
            controller.Index(99999));
    }

    // KUT22 - Handle findings with no customer feedback.
    [Fact]
    public void KUT22_NoFeedback_ReturnsEmptyList()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = CreateController(
            database,
            EmployeeId,
            "Employee");

        var view = Assert.IsType<ViewResult>(
            controller.Index(21));

        Assert.Empty(
            Assert.IsType<List<CustomerComment>>(view.Model));
    }
}
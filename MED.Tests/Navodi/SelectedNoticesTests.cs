using System.Linq;
using MED.Controllers;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MED.Tests.Navodi;

public class SelectedNoticesTests
{
    private static NoticeManagementController CreateController(
        NavodiTestDatabase database,
        int employeeId = NavodiTestDatabase.EmployeeId)
    {
        var controller =
            new NoticeManagementController(database.Store);

        NavodiTestDatabase.SetUser(
            controller,
            employeeId,
            "Employee");

        return controller;
    }

    // NUT01 - Successfully select a valid medical notice.
    [Fact]
    public void NUT01_ValidNotice_AddsSuccessfully()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Anesthesia Risk Review");

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Selected", redirect.ActionName);

        var reviews = database.Store.Read(
            d => d.Reviews.ToList());

        var review = Assert.Single(reviews);

        Assert.Equal(
            NavodiTestDatabase.EmployeeId,
            review.EmployeeId);

        Assert.Equal(
            "Anesthesia Risk Review",
            review.Title);

        Assert.Contains(
            NavodiTestDatabase.NoticeOneId,
            review.NoticeIds);
    }

    // NUT02 - Add multiple notices to the same review.
    [Fact]
    public void NUT02_MultipleNotices_UseSameReviewGroup()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Combined Risk Review");

        controller.Add(
            NavodiTestDatabase.NoticeTwoId,
            "Combined Risk Review");

        var reviews = database.Store.Read(
            d => d.Reviews.ToList());

        var review = Assert.Single(reviews);

        Assert.Equal(2, review.NoticeIds.Count);

        Assert.Contains(
            NavodiTestDatabase.NoticeOneId,
            review.NoticeIds);

        Assert.Contains(
            NavodiTestDatabase.NoticeTwoId,
            review.NoticeIds);
    }

    // NUT03 - Prevent duplicate notice selection.
    [Fact]
    public void NUT03_DuplicateNotice_IsNotDuplicated()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Duplicate Test Review");

        controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Duplicate Test Review");

        var reviews = database.Store.Read(
            d => d.Reviews.ToList());

        var review = Assert.Single(reviews);

        Assert.Single(review.NoticeIds);

        using var context = database.CreateContext();

        Assert.Single(context.ReviewNotices.ToList());
    }

    // NUT04 - Successfully remove a selected notice.
    [Fact]
    public void NUT04_SelectedNotice_RemovesSuccessfully()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Removal Test Review");

        controller.Add(
            NavodiTestDatabase.NoticeTwoId,
            "Removal Test Review");

        var reviewId = database.Store.Read(
            d => d.Reviews.Single().Id);

        var result = controller.Remove(
            reviewId,
            NavodiTestDatabase.NoticeTwoId);

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Selected", redirect.ActionName);

        var review = database.Store.Read(
            d => d.Reviews.Single());

        Assert.Single(review.NoticeIds);

        Assert.Contains(
            NavodiTestDatabase.NoticeOneId,
            review.NoticeIds);

        Assert.DoesNotContain(
            NavodiTestDatabase.NoticeTwoId,
            review.NoticeIds);
    }

    // NUT05 - Reject an invalid medical notice ID.
    [Fact]
    public void NUT05_InvalidNoticeId_ReturnsNotFound()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        var result = controller.Add(
            99999,
            "Invalid Notice Review");

        Assert.IsType<NotFoundResult>(result);

        var reviews = database.Store.Read(
            d => d.Reviews.ToList());

        Assert.Empty(reviews);
    }

    // NUT06 - Reject an empty review title.
    [Fact]
    public void NUT06_EmptyReviewTitle_ReturnsBadRequest()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "");

        Assert.IsType<BadRequestObjectResult>(result);

        var reviews = database.Store.Read(
            d => d.Reviews.ToList());

        Assert.Empty(reviews);
    }

    // NUT07 - Prevent removal from another employee's review.
    [Fact]
    public void NUT07_OtherEmployeeReview_RejectsRemoval()
    {
        using var database = new NavodiTestDatabase();

        var ownerController = CreateController(database);

        ownerController.Add(
            NavodiTestDatabase.NoticeOneId,
            "Protected Risk Review");

        var reviewId = database.Store.Read(
            d => d.Reviews.Single().Id);

        var otherController = CreateController(
            database,
            NavodiTestDatabase.OtherEmployeeId);

        var result = otherController.Remove(
            reviewId,
            NavodiTestDatabase.NoticeOneId);

        Assert.IsType<NotFoundResult>(result);

        var review = database.Store.Read(
            d => d.Reviews.Single());

        Assert.Contains(
            NavodiTestDatabase.NoticeOneId,
            review.NoticeIds);
    }

    // NUT08 - Retrieve only the current employee's reviews.
    [Fact]
    public void NUT08_SelectedReviews_ReturnsOnlyOwnReviews()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        var otherController = CreateController(
            database,
            NavodiTestDatabase.OtherEmployeeId);

        controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "My Risk Review");

        otherController.Add(
            NavodiTestDatabase.NoticeTwoId,
            "Other Employee Review");

        var result = controller.Selected();

        var view = Assert.IsType<ViewResult>(result);

        var reviews =
            Assert.IsType<System.Collections.Generic.List<Review>>(
                view.Model);

        var review = Assert.Single(reviews);

        Assert.Equal(
            NavodiTestDatabase.EmployeeId,
            review.EmployeeId);

        Assert.Equal("My Risk Review", review.Title);
    }
}
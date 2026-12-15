using System.Linq;
using System.Collections.Generic;
using MED.Controllers;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MED.Tests.Navodi;

public class CommentsControllerTests
{
    private static CommentsController CreateController(
        NavodiTestDatabase database,
        int employeeId = NavodiTestDatabase.EmployeeId)
    {
        var controller =
            new CommentsController(database.Store);

        NavodiTestDatabase.SetUser(
            controller,
            employeeId,
            "Employee");

        return controller;
    }

    private static void SelectNotice(
        NavodiTestDatabase database,
        int employeeId = NavodiTestDatabase.EmployeeId)
    {
        var controller =
            new NoticeManagementController(database.Store);

        NavodiTestDatabase.SetUser(
            controller,
            employeeId,
            "Employee");

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Comment Testing Review");

        Assert.IsType<RedirectToActionResult>(result);
    }

    // NUT09 - Successfully save a valid employee comment.
    [Fact]
    public void NUT09_ValidComment_SavesSuccessfully()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        var controller = CreateController(database);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "Further risk assessment is required.");

        var redirect =
            Assert.IsType<RedirectToActionResult>(result);

        Assert.Equal("Index", redirect.ActionName);

        var comments = database.Store.Read(
            d => d.NoticeComments.ToList());

        var comment = Assert.Single(comments);

        Assert.Equal(
            "Further risk assessment is required.",
            comment.Text);

        Assert.Equal(
            NavodiTestDatabase.EmployeeId,
            comment.EmployeeId);

        Assert.Equal(
            NavodiTestDatabase.NoticeOneId,
            comment.NoticeId);
    }

    // NUT10 - Reject an empty comment.
    [Fact]
    public void NUT10_EmptyComment_ReturnsBadRequest()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        var controller = CreateController(database);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "");

        Assert.IsType<BadRequestResult>(result);

        var comments = database.Store.Read(
            d => d.NoticeComments.ToList());

        Assert.Empty(comments);
    }

    // NUT11 - Reject a whitespace-only comment.
    [Fact]
    public void NUT11_WhitespaceComment_ReturnsBadRequest()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        var controller = CreateController(database);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            "     ");

        Assert.IsType<BadRequestResult>(result);

        var comments = database.Store.Read(
            d => d.NoticeComments.ToList());

        Assert.Empty(comments);
    }

    // NUT12 - Accept exactly 1000 characters.
    [Fact]
    public void NUT12_CommentWith1000Characters_IsAccepted()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        var controller = CreateController(database);

        var text = new string('A', 1000);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            text);

        Assert.IsType<RedirectToActionResult>(result);

        var comments = database.Store.Read(
            d => d.NoticeComments.ToList());

        var comment = Assert.Single(comments);

        Assert.Equal(1000, comment.Text.Length);

        Assert.Equal(text, comment.Text);
    }

    // NUT13 - Reject comments exceeding 1000 characters.
    [Fact]
    public void NUT13_CommentWith1001Characters_IsRejected()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        var controller = CreateController(database);

        var text = new string('A', 1001);

        var result = controller.Add(
            NavodiTestDatabase.NoticeOneId,
            text);

        Assert.IsType<BadRequestResult>(result);

        var comments = database.Store.Read(
            d => d.NoticeComments.ToList());

        Assert.Empty(comments);
    }

    // NUT14 - Reject comments on unselected notices.
    [Fact]
    public void NUT14_UnselectedNotice_ReturnsForbid()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        var controller = CreateController(database);

        var result = controller.Add(
            NavodiTestDatabase.NoticeTwoId,
            "Unauthorized test comment.");

        Assert.IsType<ForbidResult>(result);

        var comments = database.Store.Read(
            d => d.NoticeComments.ToList());

        Assert.Empty(comments);
    }

    // NUT15 - Retrieve only the current employee's comments.
    [Fact]
    public void NUT15_EmployeeComments_ReturnsOnlyOwnComments()
    {
        using var database = new NavodiTestDatabase();

        SelectNotice(database);

        SelectNotice(
            database,
            NavodiTestDatabase.OtherEmployeeId);

        var controller = CreateController(database);

        var otherController = CreateController(
            database,
            NavodiTestDatabase.OtherEmployeeId);

        Assert.IsType<RedirectToActionResult>(
            controller.Add(
                NavodiTestDatabase.NoticeOneId,
                "My employee comment."));

        Assert.IsType<RedirectToActionResult>(
            otherController.Add(
                NavodiTestDatabase.NoticeOneId,
                "Other employee comment."));

        var result = controller.Index(
            NavodiTestDatabase.NoticeOneId);

        var view = Assert.IsType<ViewResult>(result);

        var comments =
            Assert.IsType<List<NoticeComment>>(view.Model);

        var comment = Assert.Single(comments);

        Assert.Equal(
            NavodiTestDatabase.EmployeeId,
            comment.EmployeeId);

        Assert.Equal(
            "My employee comment.",
            comment.Text);
    }

    // NUT16 - Reject an invalid notice ID.
    [Fact]
    public void NUT16_InvalidNoticeId_ReturnsNotFound()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        var result = controller.Index(99999);

        Assert.IsType<NotFoundResult>(result);
    }
}
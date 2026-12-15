using System.Linq;
using MED.Controllers;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using static MED.Tests.Kushmi.KushmiTestDatabase;

namespace MED.Tests.Kushmi;

public class ManagementControllerTests
{
    // KUT13 - Verify successful finding editing.
    [Fact]
    public void KUT13_OwnedFinding_UpdatesSuccessfully()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21);

        var controller = SetUser(
            new ManagementController(database.Store),
            EmployeeId,
            "Employee");

        var view = Assert.IsType<ViewResult>(
            controller.Edit(21));

        Assert.IsType<Finding>(view.Model);

        var redirect = Assert.IsType<RedirectToActionResult>(
            controller.Edit(
                21,
                "Updated Medical Finding",
                "Updated safety assessment"));

        Assert.Equal("Details", redirect.ActionName);
        Assert.Equal("Findings", redirect.ControllerName);

        using var db = database.CreateContext();

        var finding = db.Findings.Single(f => f.Id == 21);

        Assert.Equal(
            "Updated Medical Finding",
            finding.Title);

        Assert.Equal(
            "Updated safety assessment",
            finding.Summary);
    }

    // KUT14 - Prevent unauthorized finding editing.
    [Fact]
    public void KUT14_OtherEmployeeFinding_CannotBeEdited()
    {
        using var database = new KushmiTestDatabase();

        database.SeedFinding(21, OtherEmployeeId);

        var controller = SetUser(
            new ManagementController(database.Store),
            EmployeeId,
            "Employee");

        Assert.IsType<NotFoundResult>(
            controller.Edit(21));

        Assert.IsType<NotFoundResult>(
            controller.Edit(
                21,
                "Unauthorized Change",
                "Unauthorized Summary"));

        using var db = database.CreateContext();

        var finding = db.Findings.Single(f => f.Id == 21);

        Assert.Equal("Test Medical Finding", finding.Title);
        Assert.Equal("Test finding summary", finding.Summary);
    }
}
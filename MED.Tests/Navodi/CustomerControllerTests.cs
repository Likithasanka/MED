using System.Linq;
using System.Collections.Generic;
using MED.Controllers;
using MED.Models;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MED.Tests.Navodi;

public class CustomerControllerTests
{
    private static CustomerController CreateController(
        NavodiTestDatabase database,
        int customerId = NavodiTestDatabase.CustomerId)
    {
        var controller =
            new CustomerController(database.Store);

        NavodiTestDatabase.SetUser(
            controller,
            customerId,
            "Customer");

        return controller;
    }

    private static void SeedSharedFinding(
        NavodiTestDatabase database,
        int customerId,
        int shareId = 1)
    {
        using var context = database.CreateContext();

        if (!context.Reviews.Any(r => r.Id == 1))
        {
            context.Reviews.Add(new Review
            {
                Id = 1,
                EmployeeId = NavodiTestDatabase.EmployeeId,
                Title = "Customer Testing Risk Review"
            });

            context.SaveChanges();

            context.ReviewNotices.Add(new ReviewNotice
            {
                ReviewId = 1,
                NoticeId = NavodiTestDatabase.NoticeOneId
            });

            context.Findings.Add(new Finding
            {
                Id = 1,
                EmployeeId = NavodiTestDatabase.EmployeeId,
                ReviewId = 1,
                Title = "Medical Device Safety Test Finding",
                Summary = "Synthetic finding for customer access testing."
            });

            context.SaveChanges();
        }

        context.FindingShares.Add(new FindingShare
        {
            Id = shareId,
            FindingId = 1,
            CustomerId = customerId
        });

        context.SaveChanges();
    }

    // NUT17 - Retrieve findings shared with a customer.
    [Fact]
    public void NUT17_SharedFindings_ReturnsCorrectRecords()
    {
        using var database = new NavodiTestDatabase();

        SeedSharedFinding(
            database,
            NavodiTestDatabase.CustomerId);

        var controller = CreateController(database);

        var result = controller.Index();

        var view = Assert.IsType<ViewResult>(result);

        var shares =
            Assert.IsType<List<FindingShare>>(view.Model);

        var share = Assert.Single(shares);

        Assert.Equal(
            NavodiTestDatabase.CustomerId,
            share.CustomerId);

        Assert.Equal(1, share.FindingId);
    }

    // NUT18 - Customer without shared findings.
    [Fact]
    public void NUT18_NoSharedFindings_ReturnsEmptyList()
    {
        using var database = new NavodiTestDatabase();

        var controller = CreateController(database);

        var result = controller.Index();

        var view = Assert.IsType<ViewResult>(result);

        var shares =
            Assert.IsType<List<FindingShare>>(view.Model);

        Assert.Empty(shares);
    }

    // NUT19 - Prevent exposure of another customer's share records.
    [Fact]
    public void NUT19_CustomerIsolation_ReturnsOnlyOwnShares()
    {
        using var database = new NavodiTestDatabase();

        SeedSharedFinding(
            database,
            NavodiTestDatabase.CustomerId,
            1);

        SeedSharedFinding(
            database,
            NavodiTestDatabase.OtherCustomerId,
            2);

        var controller = CreateController(database);

        var result = controller.Index();

        var view = Assert.IsType<ViewResult>(result);

        var shares =
            Assert.IsType<List<FindingShare>>(view.Model);

        var share = Assert.Single(shares);

        Assert.Equal(1, share.Id);

        Assert.Equal(
            NavodiTestDatabase.CustomerId,
            share.CustomerId);

        Assert.DoesNotContain(
            shares,
            s => s.CustomerId ==
                NavodiTestDatabase.OtherCustomerId);
    }

    // NUT20 - Access an authorized shared finding.
    [Fact]
    public void NUT20_AuthorizedFinding_ReturnsDetails()
    {
        using var database = new NavodiTestDatabase();

        SeedSharedFinding(
            database,
            NavodiTestDatabase.CustomerId);

        var controller = CreateController(database);

        var result = controller.Details(1);

        var view = Assert.IsType<ViewResult>(result);

        var share =
            Assert.IsType<FindingShare>(view.Model);

        Assert.Equal(1, share.Id);

        Assert.Equal(
            NavodiTestDatabase.CustomerId,
            share.CustomerId);

        var finding = Assert.IsType<Finding>(
            (object)controller.ViewBag.Finding);

        Assert.Equal(1, finding.Id);

        Assert.Equal(
            "Medical Device Safety Test Finding",
            finding.Title);
    }

    // NUT21 - Reject access to another customer's finding.
    [Fact]
    public void NUT21_OtherCustomerFinding_ReturnsNotFound()
    {
        using var database = new NavodiTestDatabase();

        SeedSharedFinding(
            database,
            NavodiTestDatabase.CustomerId);

        var controller = CreateController(
            database,
            NavodiTestDatabase.OtherCustomerId);

        var result = controller.Details(1);

        Assert.IsType<NotFoundResult>(result);
    }

    // NUT22 - Reject an invalid shared record ID.
    [Fact]
    public void NUT22_InvalidShareId_ReturnsNotFound()
    {
        using var database = new NavodiTestDatabase();

        SeedSharedFinding(
            database,
            NavodiTestDatabase.CustomerId);

        var controller = CreateController(database);

        var result = controller.Details(99999);

        Assert.IsType<NotFoundResult>(result);
    }
}
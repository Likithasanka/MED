using System;
using System.Collections.Generic;
using MED.Data;
using MED.Models;
using MED.Services;
using MED.Tests.Navodi;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace MED.Tests.Kushmi;

internal sealed class KushmiTestDatabase : IDisposable
{
    private readonly NavodiTestDatabase database = new();

    public MedStore Store => database.Store;

    public const int EmployeeId = 1;
    public const int OtherEmployeeId = 2;
    public const int CustomerId = 3;
    public const int OtherCustomerId = 4;

    public const int ReviewId = 11;
    public const int OtherReviewId = 12;

    public KushmiTestDatabase()
    {
        using var db = CreateContext();

        db.Reviews.AddRange(
            new Review
            {
                Id = ReviewId,
                EmployeeId = EmployeeId,
                Title = "Medical Device Risk Review"
            },
            new Review
            {
                Id = OtherReviewId,
                EmployeeId = OtherEmployeeId,
                Title = "Other Employee Review"
            });

        db.SaveChanges();

        db.ReviewNotices.AddRange(
            new ReviewNotice
            {
                ReviewId = ReviewId,
                NoticeId = NavodiTestDatabase.NoticeOneId
            },
            new ReviewNotice
            {
                ReviewId = OtherReviewId,
                NoticeId = NavodiTestDatabase.NoticeTwoId
            });

        db.SaveChanges();
    }

    public MedDbContext CreateContext()
    {
        return database.CreateContext();
    }

    public static T SetUser<T>(
        T controller,
        int userId,
        string role) where T : Controller
    {
        NavodiTestDatabase.SetUser(
            controller,
            userId,
            role);

        controller.TempData = new TempDataDictionary(
            controller.HttpContext,
            new TestTempDataProvider());

        return controller;
    }

    public void SeedFinding(
        int id,
        int employeeId = EmployeeId,
        string title = "Test Medical Finding",
        string summary = "Test finding summary",
        DateTime? updatedAt = null)
    {
        using var db = CreateContext();

        db.Findings.Add(new Finding
        {
            Id = id,
            EmployeeId = employeeId,
            ReviewId = employeeId == EmployeeId
                ? ReviewId
                : OtherReviewId,
            Title = title,
            Summary = summary,
            UpdatedAt = updatedAt ?? DateTime.UtcNow
        });

        db.SaveChanges();
    }

    public void SeedShare(
        int id,
        int findingId,
        int customerId = CustomerId)
    {
        using var db = CreateContext();

        db.FindingShares.Add(new FindingShare
        {
            Id = id,
            FindingId = findingId,
            CustomerId = customerId
        });

        db.SaveChanges();
    }

    public void SeedFeedback(
        int id,
        int shareId,
        int customerId,
        string text,
        DateTime createdAt)
    {
        using var db = CreateContext();

        db.CustomerComments.Add(new CustomerComment
        {
            Id = id,
            ShareId = shareId,
            CustomerId = customerId,
            Text = text,
            CreatedAt = createdAt
        });

        db.SaveChanges();
    }

    public void Dispose()
    {
        database.Dispose();
    }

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
}
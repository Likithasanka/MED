using MED.Data;
using MED.Models;
using Microsoft.EntityFrameworkCore;

namespace MED.Services;

public class MedStore
{
    private readonly IDbContextFactory<MedDbContext> factory;

    private readonly object gate = new();

    public MedStore(
        IDbContextFactory<MedDbContext> factory)
    {
        this.factory = factory;
    }

    // Load records from SQLite.
    private static MedDatabase Load(MedDbContext db)
    {
        var data = new MedDatabase
        {
            Users = db.Users.ToList(),

            Notices = db.Notices.ToList(),

            Reviews = db.Reviews.ToList(),

            NoticeComments = db.NoticeComments.ToList(),

            Findings = db.Findings.ToList(),

            Shares = db.FindingShares.ToList(),

            CustomerComments = db.CustomerComments.ToList()
        };

        // Restore selected notice IDs from the join table.
        var reviewNotices = db.ReviewNotices
            .ToList()
            .ToLookup(x => x.ReviewId);

        foreach (var review in data.Reviews)
        {
            review.NoticeIds = reviewNotices[review.Id]
                .Select(x => x.NoticeId)
                .ToList();
        }

        return data;
    }

    // Read database records.
    public T Read<T>(Func<MedDatabase, T> action)
    {
        lock (gate)
        {
            using var db = factory.CreateDbContext();

            using var transaction =
                db.Database.BeginTransaction();

            var data = Load(db);

            var result = action(data);

            transaction.Commit();

            return result;
        }
    }

    // Insert, update and delete database records.
    public T Change<T>(Func<MedDatabase, T> action)
    {
        lock (gate)
        {
            using var db = factory.CreateDbContext();

            using var transaction =
                db.Database.BeginTransaction();

            var data = Load(db);

            // Preserve the original records for comparison.
            var originalUsers = data.Users.ToList();

            var originalNotices = data.Notices.ToList();

            var originalReviews = data.Reviews.ToList();

            var originalNoticeComments =
                data.NoticeComments.ToList();

            var originalFindings =
                data.Findings.ToList();

            var originalShares =
                data.Shares.ToList();

            var originalCustomerComments =
                data.CustomerComments.ToList();

            var result = action(data);

            // Synchronize database entities.
            Sync(
                db,
                originalUsers,
                data.Users,
                x => x.Id);

            Sync(
                db,
                originalNotices,
                data.Notices,
                x => x.Id);

            Sync(
                db,
                originalReviews,
                data.Reviews,
                x => x.Id);

            Sync(
                db,
                originalNoticeComments,
                data.NoticeComments,
                x => x.Id);

            Sync(
                db,
                originalFindings,
                data.Findings,
                x => x.Id);

            Sync(
                db,
                originalShares,
                data.Shares,
                x => x.Id);

            Sync(
                db,
                originalCustomerComments,
                data.CustomerComments,
                x => x.Id);

            // Synchronize selected notices.
            SyncReviewNotices(db, data.Reviews);

            db.SaveChanges();

            transaction.Commit();

            return result;
        }
    }

    // Synchronize added, updated and removed records.
    private static void Sync<TEntity>(
        MedDbContext db,
        List<TEntity> original,
        List<TEntity> current,
        Func<TEntity, int> getId)
        where TEntity : class
    {
        var originalById =
            original.ToDictionary(getId);

        var currentById =
            current.ToDictionary(getId);

        // Remove deleted records.
        foreach (var entity in original)
        {
            if (!currentById.ContainsKey(getId(entity)))
            {
                db.Set<TEntity>().Remove(entity);
            }
        }

        // Insert new records and update existing records.
        foreach (var entity in current)
        {
            var id = getId(entity);

            if (!originalById.TryGetValue(
                    id,
                    out var existing))
            {
                db.Set<TEntity>().Add(entity);
            }
            else if (!ReferenceEquals(existing, entity))
            {
                db.Entry(existing)
                    .CurrentValues
                    .SetValues(entity);
            }
        }
    }

    // Synchronize ReviewNotices many-to-many relationships.
    private static void SyncReviewNotices(
        MedDbContext db,
        List<Review> reviews)
    {
        var existingLinks = db.ReviewNotices
            .ToList();

        var existingKeys = existingLinks
            .Select(x => (x.ReviewId, x.NoticeId))
            .ToHashSet();

        var desiredKeys = reviews
            .SelectMany(review =>
                review.NoticeIds.Select(noticeId =>
                    (
                        ReviewId: review.Id,
                        NoticeId: noticeId
                    )))
            .ToHashSet();

        // Remove links that are no longer selected.
        foreach (var link in existingLinks)
        {
            if (!desiredKeys.Contains(
                    (link.ReviewId, link.NoticeId)))
            {
                db.ReviewNotices.Remove(link);
            }
        }

        // Insert newly selected notice links.
        foreach (var key in desiredKeys)
        {
            if (!existingKeys.Contains(key))
            {
                db.ReviewNotices.Add(
                    new ReviewNotice
                    {
                        ReviewId = key.ReviewId,

                        NoticeId = key.NoticeId
                    });
            }
        }
    }

    // Preserve existing controller ID generation.
    public static int Next<T>(
        IEnumerable<T> items,
        Func<T, int> id)
    {
        return items
            .Select(id)
            .DefaultIfEmpty()
            .Max() + 1;
    }
}
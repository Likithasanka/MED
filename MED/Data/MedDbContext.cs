using MED.Models;
using Microsoft.EntityFrameworkCore;

namespace MED.Data;

public class MedDbContext : DbContext
{
    public MedDbContext(
        DbContextOptions<MedDbContext> options)
        : base(options)
    {
    }

    public DbSet<MedUser> Users => Set<MedUser>();

    public DbSet<Notice> Notices => Set<Notice>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<ReviewNotice> ReviewNotices =>
        Set<ReviewNotice>();

    public DbSet<NoticeComment> NoticeComments =>
        Set<NoticeComment>();

    public DbSet<Finding> Findings => Set<Finding>();

    public DbSet<FindingShare> FindingShares =>
        Set<FindingShare>();

    public DbSet<CustomerComment> CustomerComments =>
        Set<CustomerComment>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 01 - Users

        modelBuilder.Entity<MedUser>(entity =>
        {
            entity.ToTable("Users", table =>
            {
                table.HasCheckConstraint(
                    "CK_Users_Role",
                    "Role IN ('Employee', 'Customer')");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(254)
                .UseCollation("NOCASE");

            entity.HasIndex(x => x.Email)
                .IsUnique();

            entity.Property(x => x.PasswordHash)
                .IsRequired();

            entity.Property(x => x.Role)
                .IsRequired()
                .HasMaxLength(20);
        });

        // 02 - Notices

        modelBuilder.Entity<Notice>(entity =>
        {
            entity.ToTable("Notices", table =>
            {
                table.HasCheckConstraint(
                    "CK_Notices_RecallClass",
                    "RecallClass IS NULL OR RecallClass IN (1, 2, 3)");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired();

            entity.Property(x => x.Device)
                .IsRequired();

            entity.Property(x => x.Type)
                .IsRequired();

            entity.Property(x => x.Description)
                .IsRequired();

            entity.HasIndex(x => x.RecallNumber);

            entity.HasIndex(x => x.ProductCode);

            entity.HasIndex(x => x.Device);

            entity.HasIndex(x => x.Type);

            entity.HasIndex(x => x.Date);

            entity.HasIndex(x => x.RecallClass);
        });

        // 03 - Reviews

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(100);

            // NoticeIds remains available to existing code.
            // SQLite uses the ReviewNotices join table.
            entity.Ignore(x => x.NoticeIds);

            entity.HasOne<MedUser>()
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.EmployeeId);
        });

        // 04 - ReviewNotices

        modelBuilder.Entity<ReviewNotice>(entity =>
        {
            entity.ToTable("ReviewNotices");

            entity.HasKey(x => new
            {
                x.ReviewId,
                x.NoticeId
            });

            entity.HasOne<Review>()
                .WithMany()
                .HasForeignKey(x => x.ReviewId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<Notice>()
                .WithMany()
                .HasForeignKey(x => x.NoticeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 05 - NoticeComments

        modelBuilder.Entity<NoticeComment>(entity =>
        {
            entity.ToTable("NoticeComments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Text)
                .IsRequired()
                .HasMaxLength(1000);

            entity.HasOne<Notice>()
                .WithMany()
                .HasForeignKey(x => x.NoticeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<MedUser>()
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.NoticeId,
                x.EmployeeId
            });
        });

        // 06 - Findings

        modelBuilder.Entity<Finding>(entity =>
        {
            entity.ToTable("Findings");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(120);

            entity.Property(x => x.Summary)
                .HasMaxLength(3000);

            entity.HasOne<MedUser>()
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Review>()
                .WithMany()
                .HasForeignKey(x => x.ReviewId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.EmployeeId);

            entity.HasIndex(x => x.UpdatedAt);
        });

        // 07 - FindingShares

        modelBuilder.Entity<FindingShare>(entity =>
        {
            entity.ToTable("FindingShares");

            entity.HasKey(x => x.Id);

            entity.HasOne<Finding>()
                .WithMany()
                .HasForeignKey(x => x.FindingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<MedUser>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.FindingId,
                x.CustomerId
            })
            .IsUnique();
        });

        // 08 - CustomerComments

        modelBuilder.Entity<CustomerComment>(entity =>
        {
            entity.ToTable("CustomerComments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Text)
                .IsRequired()
                .HasMaxLength(1000);

            entity.HasOne<FindingShare>()
                .WithMany()
                .HasForeignKey(x => x.ShareId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<MedUser>()
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.ShareId);
        });
    }
}
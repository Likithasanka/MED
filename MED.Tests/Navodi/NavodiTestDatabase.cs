using System;
using MED.Data;
using MED.Models;
using MED.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MED.Tests.Navodi;

internal sealed class NavodiTestDatabase : IDisposable
{
    private readonly SqliteConnection connection;

    private readonly DbContextOptions<MedDbContext> options;

    public MedStore Store { get; }

    public const int EmployeeId = 1;
    public const int OtherEmployeeId = 2;
    public const int CustomerId = 3;
    public const int OtherCustomerId = 4;

    public const int NoticeOneId = 101;
    public const int NoticeTwoId = 102;

    public NavodiTestDatabase()
    {
        connection = new SqliteConnection(
            "Data Source=:memory:;Foreign Keys=True");

        connection.Open();

        options = new DbContextOptionsBuilder<MedDbContext>()
            .UseSqlite(connection)
            .Options;

        using (var db = new MedDbContext(options))
        {
            db.Database.EnsureCreated();

            db.Users.AddRange(
                new MedUser
                {
                    Id = EmployeeId,
                    Name = "Test Employee",
                    Email = "employee1@example.test",
                    PasswordHash = "test-only",
                    Role = "Employee"
                },
                new MedUser
                {
                    Id = OtherEmployeeId,
                    Name = "Other Employee",
                    Email = "employee2@example.test",
                    PasswordHash = "test-only",
                    Role = "Employee"
                },
                new MedUser
                {
                    Id = CustomerId,
                    Name = "Test Customer",
                    Email = "customer1@example.test",
                    PasswordHash = "test-only",
                    Role = "Customer"
                },
                new MedUser
                {
                    Id = OtherCustomerId,
                    Name = "Other Customer",
                    Email = "customer2@example.test",
                    PasswordHash = "test-only",
                    Role = "Customer"
                }
            );

            db.Notices.AddRange(
                new Notice
                {
                    Id = NoticeOneId,
                    Title = "Test Anesthesia Notice",
                    Device = "Anesthesia Machine",
                    Type = "Recall",
                    Description = "Automated test notice one.",
                    Date = new DateTime(2026, 9, 16),
                    RecallNumber = "TEST-001",
                    RecallClass = 2
                },
                new Notice
                {
                    Id = NoticeTwoId,
                    Title = "Test Infusion Pump Notice",
                    Device = "Infusion Pump",
                    Type = "Recall",
                    Description = "Automated test notice two.",
                    Date = new DateTime(2026, 9, 17),
                    RecallNumber = "TEST-002",
                    RecallClass = 1
                }
            );

            db.SaveChanges();
        }

        Store = new MedStore(
            new TestDbContextFactory(options));
    }

    public MedDbContext CreateContext()
    {
        return new MedDbContext(options);
    }

    public static void SetUser(
        Controller controller,
        int userId,
        string role)
    {
        var claims = new[]
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new Claim(
                ClaimTypes.Name,
                $"Test User {userId}"),

            new Claim(
                ClaimTypes.Role,
                role)
        };

        var identity = new ClaimsIdentity(
            claims,
            "TestAuthentication");

        controller.ControllerContext =
            new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            };
    }

    public void Dispose()
    {
        connection.Dispose();
    }

    private sealed class TestDbContextFactory
        : IDbContextFactory<MedDbContext>
    {
        private readonly DbContextOptions<MedDbContext> options;

        public TestDbContextFactory(
            DbContextOptions<MedDbContext> options)
        {
            this.options = options;
        }

        public MedDbContext CreateDbContext()
        {
            return new MedDbContext(options);
        }
    }
}
using MED.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MED.Data;

public static class MedDbSeeder
{
    public static async Task SeedUsersAsync(
        MedDbContext db,
        string initialPassword)
    {
        if (string.IsNullOrWhiteSpace(initialPassword)
            || initialPassword.Length < 8)
        {
            throw new ArgumentException(
                "Initial password must contain at least 8 characters.");
        }

        var users = new List<MedUser>
        {
            new()
            {
                Name = "Likitha Sanka",
                Email = "likitha@med.local",
                Role = "Employee"
            },
            new()
            {
                Name = "Chamathsara Navodi",
                Email = "navodi@med.local",
                Role = "Employee"
            },
            new()
            {
                Name = "Kushmi Abeysinghe",
                Email = "kushmi@med.local",
                Role = "Employee"
            },
            new()
            {
                Name = "Jenulee Dissanayake",
                Email = "jenulee@med.local",
                Role = "Employee"
            },
            new()
            {
                Name = "Sakuni Apsara",
                Email = "sakuni@med.local",
                Role = "Employee"
            },
            new()
            {
                Name = "Kasun",
                Email = "kasun@med.local",
                Role = "Customer"
            },
            new()
            {
                Name = "Nimal",
                Email = "nimal@med.local",
                Role = "Customer"
            }
        };

        var passwordHasher = new PasswordHasher<MedUser>();

        foreach (var user in users)
        {
            bool exists = await db.Users.AnyAsync(
                u => u.Email == user.Email);

            if (exists)
            {
                continue;
            }

            user.PasswordHash =
                passwordHasher.HashPassword(
                    user,
                    initialPassword);

            db.Users.Add(user);
        }

        await db.SaveChangesAsync();
    }
}
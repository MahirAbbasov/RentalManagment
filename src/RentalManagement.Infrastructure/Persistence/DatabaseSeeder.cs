using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Domain.Enums;

namespace RentalManagement.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config, IPasswordHasher hasher)
    {
        await db.Database.MigrateAsync();

        var adminUsername = (config["Admin:Username"] ?? "admin").ToLowerInvariant();
        var adminPassword = config["Admin:Password"] ?? "Admin!@#";

        var existing = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Username == adminUsername);

        if (existing == null)
        {
            db.Users.Add(new User
            {
                Username = adminUsername,
                PasswordHash = hasher.Hash(adminPassword),
                FullName = "Administrator",
                Role = UserRole.Admin,
                IsActive = true,
            });
            await db.SaveChangesAsync();
        }
        else if (!hasher.Verify(adminPassword, existing.PasswordHash))
        {
            existing.PasswordHash = hasher.Hash(adminPassword);
            await db.SaveChangesAsync();
        }
    }
}

/// <summary>Fixed expense main categories — mirrors Python EXPENSE_MAIN_CATEGORIES.</summary>
public static class ReferenceData
{
    public static readonly IReadOnlyList<string> ExpenseMainCategories = new[]
    {
        "Təmir", "Yanacaq", "Servis", "Sığorta", "Vergi", "Digər",
    };

    /// <summary>Fixed event types — mirrors Python EVENT_TYPES.</summary>
    public static readonly IReadOnlyList<string> EventTypes = new[]
    {
        "Qəza", "Təmir", "Servis", "Sığorta hadisəsi", "Yoxlama", "Digər",
    };
}

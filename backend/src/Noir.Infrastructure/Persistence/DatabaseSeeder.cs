using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Noir.Application.Abstractions;
using Noir.Domain.Entities;

namespace Noir.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    // The nine designs from the storefront. Stock is a starting point: change it from the admin page.
    private static readonly (int Design, string Name, ProductCategory Category, decimal Price, int Stock)[] Catalog =
    {
        (15, "Nine Lives", ProductCategory.MetalWallet, 649m, 25),
        (5, "Moon Maiden", ProductCategory.MetalWallet, 649m, 25),
        (9, "Black Slate", ProductCategory.MetalWallet, 649m, 25),
        (2, "Ocean Pearl", ProductCategory.MetalWallet, 649m, 25),
        (12, "Misty Landscape", ProductCategory.MetalWallet, 649m, 25),
        (4, "Peeking Cat", ProductCategory.MetalWallet, 649m, 25),
        (16, "After Hours", ProductCategory.MetalWallet, 599m, 25),
        (17, "Courage Rewind", ProductCategory.CardHolder, 499m, 25),
        (18, "Summer Mix ’01", ProductCategory.JewelleryCase, 399m, 0)
    };

    public static async Task SeedAsync(
        NoirDbContext db, IPasswordHasher hasher, string? adminEmail, string? adminPassword, ILogger logger,
        bool useMigrations = true)
    {
        if (useMigrations)
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }

        // Only fills an empty table, so prices and stock edited in the admin page are never overwritten.
        if (!await db.Products.AnyAsync())
        {
            db.Products.AddRange(Catalog.Select(c => new Product
            {
                DesignNumber = c.Design,
                Name = c.Name,
                Category = c.Category,
                UnitPrice = c.Price,
                StockQuantity = c.Stock
            }));
            await db.SaveChangesAsync();
        }

        if (!await db.Settings.AnyAsync())
        {
            db.Settings.Add(new StoreSettings());
            await db.SaveChangesAsync();
        }

        if (await db.AdminUsers.AnyAsync())
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("No admin account exists. Set Admin:Email and Admin:Password to create one.");
            return;
        }

        if (adminPassword.Length < 12)
        {
            logger.LogWarning("Admin:Password must be at least 12 characters. No admin account was created.");
            return;
        }

        db.AdminUsers.Add(new AdminUser
        {
            Email = adminEmail.Trim().ToLowerInvariant(),
            PasswordHash = hasher.Hash(adminPassword)
        });
        await db.SaveChangesAsync();
    }
}

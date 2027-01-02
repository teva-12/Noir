using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Noir.Application.Abstractions;
using Noir.Domain.Entities;

namespace Noir.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    // The nine designs from the storefront. Stock is a starting point: change it from the admin page.
    private record Seed(int Design, string Name, ProductCategory Category, decimal Price, int Stock, string Description, string Signature, string Colour, ProductBadge Badge, int SortOrder);

    private static readonly Seed[] Catalog =
    {
        new(15, "Nine Lives", ProductCategory.MetalWallet, 649m, 25, "A black cat with an amber stare against vivid scarlet. A little mischief for your pocket.", "A vintage metal wallet for those who make scarlet their signature.", "Scarlet", ProductBadge.BestSeller, 10),
        new(5, "Moon Maiden", ProductCategory.MetalWallet, 649m, 25, "A golden crescent frames a figure in a sky of sage green. The floral border draws on Art Nouveau posters.", "A vintage metal wallet that brings a touch of golden moonlight to your style.", "Sage & gold", ProductBadge.None, 20),
        new(9, "Black Slate", ProductCategory.MetalWallet, 649m, 25, "Fine silver lines trace the folds of dark slate, catching the light along the polished rim.", "A vintage metal wallet that echoes the quiet elegance of your style.", "Charcoal", ProductBadge.BestSeller, 30),
        new(2, "Ocean Pearl", ProductCategory.MetalWallet, 649m, 25, "Layers of indigo and violet fan out across the cover like the inside of a seashell.", "A vintage metal wallet for a personal style as rich as deep indigo.", "Indigo", ProductBadge.None, 40),
        new(12, "Misty Landscape", ProductCategory.MetalWallet, 649m, 25, "Pine branches and distant peaks emerge from pale mist in this delicate ink landscape.", "A vintage metal wallet for those who find elegance in a single brushstroke.", "Jade", ProductBadge.None, 50),
        new(4, "Peeking Cat", ProductCategory.MetalWallet, 649m, 25, "A ginger kitten peeks around a turquoise door, bringing a touch of storybook charm to the case.", "A vintage metal wallet that lets your playful side peek through.", "Turquoise", ProductBadge.None, 60),
        new(16, "After Hours", ProductCategory.MetalWallet, 599m, 25, "A green-eyed black cat in profile, with a ribbon of smoke curling against a vermilion sky.", "A vintage metal wallet that carries your evening style into daylight.", "Vermilion", ProductBadge.BestSeller, 70),
        new(17, "Courage Rewind", ProductCategory.CardHolder, 499m, 25, "A scarlet cassette, a tiny bee and a label that reads COURAGE. Slide your cards up in a fan and pick the one you need.", "A slim card holder with the bold colours of a favourite mixtape.", "Red & teal", ProductBadge.New, 80),
        new(18, "Summer Mix ’01", ProductCategory.JewelleryCase, 399m, 0, "A turquoise label and twin reels bring the summer of 2001 back in colour. Lift the clasp to tuck away rings and studs between a swim and dinner.", "A pink jewellery case for her, inspired by a handwritten summer mixtape.", "Pink", ProductBadge.New, 90)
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
                StockQuantity = c.Stock,
                Description = c.Description,
                Signature = c.Signature,
                Colour = c.Colour,
                Badge = c.Badge,
                SortOrder = c.SortOrder
            }));
            await db.SaveChangesAsync();
        }
        else
        {
            // Databases created before the admin could edit content: fill in the text once, never overwrite edits.
            var empty = await db.Products.Where(p => p.Description == null && p.Colour == null && p.Signature == null).ToListAsync();
            foreach (var product in empty)
            {
                var seed = Catalog.FirstOrDefault(c => c.Design == product.DesignNumber);
                if (seed == null)
                {
                    continue;
                }

                product.Description = seed.Description;
                product.Signature = seed.Signature;
                product.Colour = seed.Colour;
                product.Badge = seed.Badge;
                product.SortOrder = seed.SortOrder;
            }

            await db.SaveChangesAsync();
        }

        if (!await db.Settings.AnyAsync())
        {
            db.Settings.Add(new StoreSettings());
            await db.SaveChangesAsync();
        }
        else
        {
            // A settings row created before the social fields existed comes out of the migration with them empty.
            var existing = await db.Settings.OrderBy(s => s.Id).FirstAsync();
            if (string.IsNullOrEmpty(existing.InstagramHandle) && string.IsNullOrEmpty(existing.TikTokHandle) && string.IsNullOrEmpty(existing.ContactEmail))
            {
                var defaults = new StoreSettings();
                existing.InstagramHandle = defaults.InstagramHandle;
                existing.TikTokHandle = defaults.TikTokHandle;
                existing.ContactEmail = defaults.ContactEmail;
                await db.SaveChangesAsync();
            }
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

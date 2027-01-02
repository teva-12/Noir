using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Noir.Domain.Entities;
using Noir.Infrastructure.Persistence;

namespace Noir.Tests;

// A real relational database in memory (SQLite), so conditional UPDATEs, transactions and unique indexes
// behave like they do in production instead of being faked.
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDb()
    {
        _connection.Open();

        using var db = NewContext();
        db.Database.EnsureCreated();
        db.Products.AddRange(
            Product(15, "Nine Lives", ProductCategory.MetalWallet, 649m, 5),
            Product(5, "Moon Maiden", ProductCategory.MetalWallet, 649m, 5),
            Product(16, "After Hours", ProductCategory.MetalWallet, 599m, 5),
            Product(17, "Courage Rewind", ProductCategory.CardHolder, 499m, 2),
            Product(18, "Summer Mix", ProductCategory.JewelleryCase, 399m, 0),
            new Product { DesignNumber = 99, Name = "Retired", Category = ProductCategory.MetalWallet, UnitPrice = 100m, StockQuantity = 9, IsActive = false });
        db.SaveChanges();
    }

    public NoirDbContext NewContext() =>
        new(new DbContextOptionsBuilder<NoirDbContext>().UseSqlite(_connection).Options);

    public int Stock(int design)
    {
        using var db = NewContext();
        return db.Products.Single(p => p.DesignNumber == design).StockQuantity;
    }

    private static Product Product(int design, string name, ProductCategory category, decimal price, int stock) =>
        new() { DesignNumber = design, Name = name, Category = category, UnitPrice = price, StockQuantity = stock };

    public void Dispose() => _connection.Dispose();
}

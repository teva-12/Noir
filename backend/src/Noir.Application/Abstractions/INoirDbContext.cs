using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Noir.Domain.Entities;

namespace Noir.Application.Abstractions;

public interface INoirDbContext
{
    DbSet<Product> Products { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<AdminUser> AdminUsers { get; }
    DbSet<StoreSettings> Settings { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<Customer> Customers { get; }
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;
using Noir.Domain.Entities;

namespace Noir.Infrastructure.Persistence;

public class NoirDbContext : DbContext, INoirDbContext
{
    public NoirDbContext(DbContextOptions<NoirDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<StoreSettings> Settings => Set<StoreSettings>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Name).HasMaxLength(80).IsRequired();
            product.Property(p => p.Category).HasConversion<string>().HasMaxLength(20);
            product.Property(p => p.UnitPrice).HasPrecision(18, 2);
            product.HasIndex(p => p.DesignNumber).IsUnique();
            product.Property(p => p.Description).HasMaxLength(800);
            product.Property(p => p.Signature).HasMaxLength(240);
            product.Property(p => p.Colour).HasMaxLength(40);
            product.Property(p => p.Badge).HasConversion<string>().HasMaxLength(20);
            // A concurrent update must never push stock below zero, even if application code is wrong.
            product.ToTable(t => t.HasCheckConstraint("CK_Products_Stock", "[StockQuantity] >= 0"));
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.OrderNumber).HasMaxLength(20).IsRequired();
            order.HasIndex(o => o.OrderNumber).IsUnique();
            order.HasIndex(o => o.RequestId).IsUnique();
            order.HasIndex(o => o.CreatedAt);
            order.Property(o => o.CustomerName).HasMaxLength(90).IsRequired();
            order.Property(o => o.Phone).HasMaxLength(20).IsRequired();
            order.Property(o => o.Governorate).HasMaxLength(40).IsRequired();
            order.Property(o => o.Area).HasMaxLength(90).IsRequired();
            order.Property(o => o.Street).HasMaxLength(240).IsRequired();
            order.Property(o => o.Notes).HasMaxLength(180);
            order.Property(o => o.PaymentMethod).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.PaymentStatus).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.AdminNote).HasMaxLength(500);
            order.Property(o => o.Subtotal).HasPrecision(18, 2);
            order.Property(o => o.DuoSaving).HasPrecision(18, 2);
            order.Property(o => o.DeliveryFee).HasPrecision(18, 2);
            order.Property(o => o.Total).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Customer>(customer =>
        {
            customer.HasIndex(c => c.Email).IsUnique();
            customer.HasIndex(c => c.GoogleSubject).IsUnique().HasFilter("[GoogleSubject] IS NOT NULL");
            customer.Property(c => c.Email).HasMaxLength(200).IsRequired();
            customer.Property(c => c.Name).HasMaxLength(80).IsRequired();
            customer.Property(c => c.Persona).HasMaxLength(20);
            customer.Property(c => c.PasswordHash).HasMaxLength(200);
            customer.Property(c => c.GoogleSubject).HasMaxLength(64);
            customer.Property(c => c.ResetTokenHash).HasMaxLength(64);
        });

        modelBuilder.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ProductImage>(image =>
        {
            image.Property(i => i.ContentType).HasMaxLength(40).IsRequired();
            image.Property(i => i.Data).IsRequired();
            image.HasOne(i => i.Product).WithMany(p => p.Images).HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(item =>
        {
            item.Property(i => i.ProductName).HasMaxLength(80).IsRequired();
            item.Property(i => i.UnitPrice).HasPrecision(18, 2);
            item.Property(i => i.LineTotal).HasPrecision(18, 2);
            item.HasOne(i => i.Order).WithMany(o => o.Items).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
            item.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StoreSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.WhatsAppNumber).HasMaxLength(20).IsRequired();
            settings.Property(s => s.InstaPayHandle).HasMaxLength(60).IsRequired();
            settings.Property(s => s.VodafoneCashNumber).HasMaxLength(20).IsRequired();
            settings.Property(s => s.DeliveryFee).HasPrecision(18, 2);
            settings.Property(s => s.InstagramHandle).HasMaxLength(40).IsRequired();
            settings.Property(s => s.TikTokHandle).HasMaxLength(40).IsRequired();
            settings.Property(s => s.ContactEmail).HasMaxLength(120).IsRequired();
            settings.Property(s => s.ClosedMessage).HasMaxLength(200);
            settings.Property(s => s.Announcement).HasMaxLength(200);
        });

        modelBuilder.Entity<AdminUser>(admin =>
        {
            admin.Property(a => a.Email).HasMaxLength(200).IsRequired();
            admin.Property(a => a.PasswordHash).HasMaxLength(300).IsRequired();
            admin.HasIndex(a => a.Email).IsUnique();
        });
    }
}

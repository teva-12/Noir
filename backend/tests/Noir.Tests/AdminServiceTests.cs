using Microsoft.EntityFrameworkCore;
using Noir.Application;
using Noir.Application.Admin;
using Noir.Application.Orders;
using Noir.Domain.Entities;
using Noir.Infrastructure.Persistence;
using Noir.Infrastructure.Security;

namespace Noir.Tests;

public class AdminServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly Pbkdf2PasswordHasher _hasher = new();

    public void Dispose() => _db.Dispose();

    private AdminService Admin(NoirDbContext context) => new(context, _hasher, new OrderService(context));

    private async Task<string> PlaceOrder(int design = 15, int quantity = 2)
    {
        using var context = _db.NewContext();
        var result = await new OrderService(context).CreateAsync(new CreateOrderRequest
        {
            RequestId = Guid.NewGuid(),
            Customer = "Ali",
            Phone = "01012345678",
            Governorate = "Cairo",
            Area = "Nasr City",
            Street = "1 Test St",
            Items = new List<OrderLineRequest> { new() { Design = design, Quantity = quantity } }
        });
        return result.OrderNumber;
    }

    [Fact]
    public async Task Cancelling_an_order_returns_its_items_to_stock()
    {
        string number = await PlaceOrder(15, 2);
        Assert.Equal(3, _db.Stock(15));

        using var context = _db.NewContext();
        await Admin(context).UpdateStatusAsync(number, OrderStatus.Cancelled);

        Assert.Equal(5, _db.Stock(15));
    }

    [Fact]
    public async Task A_cancelled_order_cannot_be_changed_again()
    {
        string number = await PlaceOrder();
        using var context = _db.NewContext();
        var admin = Admin(context);
        await admin.UpdateStatusAsync(number, OrderStatus.Cancelled);

        await Assert.ThrowsAsync<StoreException>(() => admin.UpdateStatusAsync(number, OrderStatus.Shipped));
        Assert.Equal(5, _db.Stock(15));
    }

    [Fact]
    public async Task Moving_an_order_forward_does_not_touch_stock()
    {
        string number = await PlaceOrder(15, 2);
        using var context = _db.NewContext();

        await Admin(context).UpdateStatusAsync(number, OrderStatus.Confirmed);
        await Admin(context).UpdateStatusAsync(number, OrderStatus.Shipped);

        Assert.Equal(3, _db.Stock(15));
        var details = await Admin(context).GetOrderAsync(number);
        Assert.Equal(OrderStatus.Shipped, details!.Status);
    }

    [Fact]
    public async Task Setting_the_same_status_or_an_unknown_order_is_refused()
    {
        string number = await PlaceOrder();
        using var context = _db.NewContext();
        var admin = Admin(context);

        await Assert.ThrowsAsync<StoreException>(() => admin.UpdateStatusAsync(number, OrderStatus.Pending));
        await Assert.ThrowsAsync<StoreException>(() => admin.UpdateStatusAsync("NR-DOESNOTEXIST", OrderStatus.Confirmed));
    }

    [Fact]
    public async Task Orders_are_listed_newest_first_and_can_be_filtered_by_status()
    {
        string first = await PlaceOrder(15, 1);
        await Task.Delay(20);
        string second = await PlaceOrder(5, 1);
        using var context = _db.NewContext();
        var admin = Admin(context);
        await admin.UpdateStatusAsync(first, OrderStatus.Confirmed);

        var all = await admin.ListOrdersAsync(null, 1, 25);
        var pending = await admin.ListOrdersAsync(OrderStatus.Pending, 1, 25);

        Assert.Equal(new[] { second, first }, all.Select(o => o.OrderNumber));
        Assert.Equal(new[] { second }, pending.Select(o => o.OrderNumber));
    }

    [Fact]
    public async Task An_unknown_order_number_has_no_details()
    {
        using var context = _db.NewContext();

        Assert.Null(await Admin(context).GetOrderAsync("NR-NOPE"));
    }

    [Fact]
    public async Task Price_stock_and_visibility_can_be_changed()
    {
        using var context = _db.NewContext();

        await Admin(context).UpdateProductAsync(15, new UpdateProductRequest { Price = 699.5m, Stock = 12, IsActive = false });

        using var check = _db.NewContext();
        var product = await check.Products.SingleAsync(p => p.DesignNumber == 15);
        Assert.Equal(699.5m, product.UnitPrice);
        Assert.Equal(12, product.StockQuantity);
        Assert.False(product.IsActive);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(-5, null)]
    [InlineData(100_001, null)]
    [InlineData(null, -1)]
    [InlineData(null, 100_001)]
    public async Task Nonsense_prices_and_stock_are_refused(int? price, int? stock)
    {
        using var context = _db.NewContext();
        var request = new UpdateProductRequest { Price = price, Stock = stock };

        await Assert.ThrowsAsync<StoreException>(() => Admin(context).UpdateProductAsync(15, request));
    }

    [Fact]
    public async Task Updating_an_unknown_design_is_refused()
    {
        using var context = _db.NewContext();

        await Assert.ThrowsAsync<StoreException>(() => Admin(context).UpdateProductAsync(4242, new UpdateProductRequest { Stock = 1 }));
    }

    [Fact]
    public async Task Login_accepts_the_right_password_only()
    {
        using (var context = _db.NewContext())
        {
            context.AdminUsers.Add(new AdminUser { Email = "owner@noir.test", PasswordHash = _hasher.Hash("correct-horse-battery") });
            await context.SaveChangesAsync();
        }

        using var check = _db.NewContext();
        var admin = Admin(check);

        Assert.NotNull(await admin.LoginAsync("  Owner@Noir.test ", "correct-horse-battery"));
        Assert.Null(await admin.LoginAsync("owner@noir.test", "wrong"));
        Assert.Null(await admin.LoginAsync("nobody@noir.test", "correct-horse-battery"));
    }

    [Fact]
    public async Task The_catalog_lists_active_designs_with_their_stock_state()
    {
        using var context = _db.NewContext();

        var products = await new CatalogService(context).ListAsync();

        Assert.DoesNotContain(products, p => p.Design == 99);
        Assert.True(products.Single(p => p.Design == 15).InStock);
        Assert.False(products.Single(p => p.Design == 18).InStock);
        Assert.Equal(new[] { 5, 15, 16, 17, 18 }, products.Select(p => p.Design));
    }
}

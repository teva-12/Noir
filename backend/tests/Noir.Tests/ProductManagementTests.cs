using Noir.Application;
using Noir.Application.Admin;
using Noir.Application.Orders;
using Noir.Domain.Entities;
using Noir.Infrastructure.Persistence;
using Noir.Infrastructure.Security;

namespace Noir.Tests;

public class ProductManagementTests : IDisposable
{
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46 };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 };
    private static readonly byte[] Webp = { (byte)'R', (byte)'I', (byte)'F', (byte)'F', 1, 0, 0, 0, (byte)'W', (byte)'E', (byte)'B', (byte)'P' };

    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private static AdminService Admin(NoirDbContext context) =>
        new(context, new Pbkdf2PasswordHasher(), new OrderService(context));

    private static CreateProductRequest NewProduct() => new()
    {
        Name = "Desert Rose",
        Category = ProductCategory.MetalWallet,
        Price = 699m,
        Stock = 10,
        Description = "  Dusty pink petals.  ",
        Colour = "Rose"
    };

    [Fact]
    public async Task A_new_design_gets_the_next_number_and_appears_in_the_catalog()
    {
        int design;
        using (var context = _db.NewContext())
        {
            design = await Admin(context).CreateProductAsync(NewProduct());
            Assert.Equal(100, design);
        }

        using (var context = _db.NewContext())
        {
            var item = (await new CatalogService(context).ListAsync()).Single(p => p.Design == design);
            Assert.Equal("Desert Rose", item.Name);
            Assert.Equal("Dusty pink petals.", item.Description);
            Assert.Equal(699m, item.Price);
            Assert.True(item.InStock);
        }
    }

    [Fact]
    public async Task A_new_design_can_be_ordered()
    {
        using var context = _db.NewContext();
        int design = await Admin(context).CreateProductAsync(NewProduct());

        var confirmation = await new OrderService(context).CreateAsync(new CreateOrderRequest
        {
            RequestId = Guid.NewGuid(),
            Customer = "Ali",
            Phone = "01012345678",
            Governorate = "Cairo",
            Area = "Nasr City",
            Street = "1 Test St",
            Items = new List<OrderLineRequest> { new() { Design = design, Quantity = 1 } }
        });

        Assert.Equal(699m, confirmation.Subtotal);
    }

    [Theory]
    [InlineData("", 100, 1)]
    [InlineData("Ok name", 0, 1)]
    [InlineData("Ok name", 100, -1)]
    public async Task Invalid_products_are_rejected(string name, int price, int stock)
    {
        using var context = _db.NewContext();
        var request = NewProduct();
        request.Name = name;
        request.Price = price;
        request.Stock = stock;
        await Assert.ThrowsAsync<StoreException>(() => Admin(context).CreateProductAsync(request));
    }

    [Fact]
    public async Task Content_fields_can_be_edited_and_cleared()
    {
        using var context = _db.NewContext();
        var admin = Admin(context);
        await admin.UpdateProductAsync(15, new UpdateProductRequest
        {
            Description = "New text", Colour = "Ruby", Badge = ProductBadge.New, Category = ProductCategory.CardHolder
        });

        var changed = (await admin.ListProductsAsync()).Single(p => p.Design == 15);
        Assert.Equal("New text", changed.Description);
        Assert.Equal("Ruby", changed.Colour);
        Assert.Equal("New", changed.Badge);
        Assert.Equal("CardHolder", changed.Category);

        await admin.UpdateProductAsync(15, new UpdateProductRequest { Description = "   " });
        Assert.Null((await admin.ListProductsAsync()).Single(p => p.Design == 15).Description);
    }

    [Fact]
    public async Task A_design_without_orders_can_be_deleted_but_one_with_orders_cannot()
    {
        using var context = _db.NewContext();
        var admin = Admin(context);
        int fresh = await admin.CreateProductAsync(NewProduct());
        await admin.DeleteProductAsync(fresh);
        Assert.DoesNotContain(await admin.ListProductsAsync(), p => p.Design == fresh);

        await new OrderService(context).CreateAsync(new CreateOrderRequest
        {
            RequestId = Guid.NewGuid(),
            Customer = "Ali",
            Phone = "01012345678",
            Governorate = "Cairo",
            Area = "Nasr City",
            Street = "1 Test St",
            Items = new List<OrderLineRequest> { new() { Design = 15, Quantity = 1 } }
        });

        await Assert.ThrowsAsync<StoreException>(() => admin.DeleteProductAsync(15));
    }

    [Fact]
    public async Task Photos_are_accepted_by_content_and_served_in_order()
    {
        using var context = _db.NewContext();
        var admin = Admin(context);
        int first = await admin.AddImageAsync(15, Jpeg);
        int second = await admin.AddImageAsync(15, Png);
        int third = await admin.AddImageAsync(15, Webp);

        var ids = (await new CatalogService(context).ListAsync()).Single(p => p.Design == 15).ImageIds!;
        Assert.Equal(new[] { first, second, third }, ids);

        var file = await new CatalogService(context).GetImageAsync(15, second);
        Assert.Equal("image/png", file!.ContentType);

        await admin.MakePrimaryImageAsync(15, third);
        ids = (await new CatalogService(context).ListAsync()).Single(p => p.Design == 15).ImageIds!;
        Assert.Equal(third, ids[0]);

        await admin.DeleteImageAsync(15, first);
        Assert.Equal(2, (await new CatalogService(context).ListAsync()).Single(p => p.Design == 15).ImageIds!.Count);
    }

    [Fact]
    public async Task Files_that_are_not_photos_are_rejected_whatever_they_are_called()
    {
        using var context = _db.NewContext();
        var script = System.Text.Encoding.UTF8.GetBytes("<script>alert(1)</script>");
        await Assert.ThrowsAsync<StoreException>(() => Admin(context).AddImageAsync(15, script));
    }

    [Fact]
    public async Task A_design_can_hold_at_most_six_photos()
    {
        using var context = _db.NewContext();
        var admin = Admin(context);
        for (int i = 0; i < AdminService.MaxImagesPerProduct; i++)
        {
            await admin.AddImageAsync(15, Jpeg);
        }

        await Assert.ThrowsAsync<StoreException>(() => admin.AddImageAsync(15, Jpeg));
    }

    [Fact]
    public async Task A_hidden_designs_photos_are_not_served()
    {
        using var context = _db.NewContext();
        var admin = Admin(context);
        int id = await admin.AddImageAsync(15, Jpeg);
        await admin.UpdateProductAsync(15, new UpdateProductRequest { IsActive = false });

        Assert.Null(await new CatalogService(context).GetImageAsync(15, id));
    }
}

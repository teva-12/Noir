using Microsoft.EntityFrameworkCore;
using Noir.Application;
using Noir.Application.Orders;
using Noir.Domain.Entities;

namespace Noir.Tests;

public class OrderServiceTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private OrderService Service(Noir.Infrastructure.Persistence.NoirDbContext context) => new(context);

    private static CreateOrderRequest Request(Guid? requestId = null, string phone = "010 1234 5678", params (int Design, int Quantity)[] items) =>
        new()
        {
            RequestId = requestId ?? Guid.NewGuid(),
            Customer = "  Ali   Hassan ",
            Phone = phone,
            Governorate = "cairo",
            Area = "Nasr City",
            Street = "1 Test St",
            Payment = PaymentMethod.CashOnDelivery,
            Items = items.Select(i => new OrderLineRequest { Design = i.Design, Quantity = i.Quantity }).ToList()
        };

    private async Task<OrderConfirmation> Place(CreateOrderRequest request)
    {
        using var context = _db.NewContext();
        return await Service(context).CreateAsync(request);
    }

    [Fact]
    public async Task A_valid_order_is_saved_with_server_prices_and_takes_stock()
    {
        var result = await Place(Request(items: new[] { (15, 1), (5, 1) }));

        Assert.Matches("^NR-[2-9A-HJKMNP-Z]{10}$", result.OrderNumber);
        Assert.Equal(1298m, result.Subtotal);
        Assert.Equal(199m, result.DuoSaving);
        Assert.Equal(100m, result.DeliveryFee);
        Assert.Equal(1199m, result.Total);
        Assert.Equal(4, _db.Stock(15));
        Assert.Equal(4, _db.Stock(5));

        using var context = _db.NewContext();
        var order = await context.Orders.Include(o => o.Items).SingleAsync();
        Assert.Equal("Ali Hassan", order.CustomerName);
        Assert.Equal("01012345678", order.Phone);
        Assert.Equal("Cairo", order.Governorate);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public async Task The_price_comes_from_the_catalog_not_from_the_request()
    {
        using (var context = _db.NewContext())
        {
            var product = await context.Products.SingleAsync(p => p.DesignNumber == 15);
            product.UnitPrice = 700m;
            await context.SaveChangesAsync();
        }

        var result = await Place(Request(items: new[] { (15, 1) }));

        Assert.Equal(700m, result.Subtotal);
        Assert.Equal(800m, result.Total);
    }

    [Fact]
    public async Task An_order_for_more_than_the_stock_is_refused_and_changes_nothing()
    {
        var ex = await Assert.ThrowsAsync<StoreException>(() => Place(Request(items: new[] { (15, 2), (17, 3) })));

        Assert.Contains("Courage Rewind", ex.Message);
        Assert.Equal(5, _db.Stock(15));
        Assert.Equal(2, _db.Stock(17));

        using var context = _db.NewContext();
        Assert.Empty(context.Orders);
    }

    [Fact]
    public async Task The_last_piece_can_only_be_bought_once()
    {
        await Place(Request(phone: "01011111111", items: new[] { (17, 2) }));

        await Assert.ThrowsAsync<StoreException>(() => Place(Request(phone: "01022222222", items: new[] { (17, 1) })));
        Assert.Equal(0, _db.Stock(17));
    }

    [Theory]
    [InlineData(18)]
    [InlineData(99)]
    [InlineData(1234)]
    public async Task Out_of_stock_retired_and_unknown_designs_cannot_be_ordered(int design)
    {
        await Assert.ThrowsAsync<StoreException>(() => Place(Request(items: new[] { (design, 1) })));
    }

    [Fact]
    public async Task The_same_design_twice_in_one_order_is_refused()
    {
        await Assert.ThrowsAsync<StoreException>(() => Place(Request(items: new[] { (15, 1), (15, 1) })));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("0101234567a")]
    [InlineData("")]
    public async Task A_phone_number_that_is_not_egyptian_is_refused(string phone)
    {
        await Assert.ThrowsAsync<StoreException>(() => Place(Request(phone: phone, items: new[] { (15, 1) })));
    }

    [Fact]
    public async Task A_governorate_outside_the_list_is_refused()
    {
        var request = Request(items: new[] { (15, 1) });
        request.Governorate = "Atlantis";

        await Assert.ThrowsAsync<StoreException>(() => Place(request));
    }

    [Fact]
    public async Task A_missing_checkout_reference_is_refused()
    {
        var request = Request(items: new[] { (15, 1) });
        request.RequestId = Guid.Empty;

        await Assert.ThrowsAsync<StoreException>(() => Place(request));
    }

    [Fact]
    public async Task Correcting_the_details_reuses_the_order_and_takes_stock_only_once()
    {
        var checkout = Guid.NewGuid();
        var first = await Place(Request(checkout, items: new[] { (15, 2) }));
        var corrected = Request(checkout, items: new[] { (15, 1), (5, 1) });
        corrected.Area = "Maadi";

        var second = await Place(corrected);

        Assert.Equal(first.OrderNumber, second.OrderNumber);
        Assert.Equal(4, _db.Stock(15));
        Assert.Equal(4, _db.Stock(5));

        using var context = _db.NewContext();
        var order = await context.Orders.Include(o => o.Items).SingleAsync();
        Assert.Equal("Maadi", order.Area);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public async Task An_order_that_is_already_confirmed_cannot_be_rewritten()
    {
        var checkout = Guid.NewGuid();
        await Place(Request(checkout, items: new[] { (15, 1) }));

        using (var context = _db.NewContext())
        {
            var order = await context.Orders.SingleAsync();
            order.Status = OrderStatus.Confirmed;
            await context.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<StoreException>(() => Place(Request(checkout, items: new[] { (15, 3) })));
        Assert.Equal(4, _db.Stock(15));
    }

    [Fact]
    public async Task One_phone_number_cannot_hold_more_than_a_few_unconfirmed_orders()
    {
        for (int i = 0; i < OrderService.MaxOpenOrdersPerPhone; i++)
        {
            await Place(Request(items: new[] { (15, 1) }));
        }

        await Assert.ThrowsAsync<StoreException>(() => Place(Request(items: new[] { (15, 1) })));
        Assert.Equal(5 - OrderService.MaxOpenOrdersPerPhone, _db.Stock(15));
    }

    [Fact]
    public async Task Another_phone_number_is_not_affected_by_the_limit()
    {
        for (int i = 0; i < OrderService.MaxOpenOrdersPerPhone; i++)
        {
            await Place(Request(items: new[] { (15, 1) }));
        }

        var result = await Place(Request(phone: "01199999999", items: new[] { (5, 1) }));

        Assert.NotNull(result.OrderNumber);
    }
}

using Microsoft.EntityFrameworkCore;
using Noir.Application;
using Noir.Application.Admin;
using Noir.Application.Orders;
using Noir.Domain.Entities;
using Noir.Infrastructure.Persistence;
using Noir.Infrastructure.Security;

namespace Noir.Tests;

public class SettingsTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private static CreateOrderRequest Order() => new()
    {
        RequestId = Guid.NewGuid(),
        Customer = "Ali",
        Phone = "01012345678",
        Governorate = "Cairo",
        Area = "Nasr City",
        Street = "1 Test St",
        Items = new List<OrderLineRequest> { new() { Design = 15, Quantity = 1 } }
    };

    private async Task Update(UpdateSettingsRequest request)
    {
        using var context = _db.NewContext();
        await new SettingsService(context).UpdateAsync(request);
    }

    [Fact]
    public async Task Defaults_are_used_when_no_settings_row_exists()
    {
        using var context = _db.NewContext();
        var settings = await new SettingsService(context).GetAsync();

        Assert.Equal(100m, settings.DeliveryFee);
        Assert.True(settings.OrdersOpen);
        Assert.Equal("201067450800", settings.WhatsAppNumber);
    }

    [Fact]
    public async Task The_delivery_fee_from_settings_is_charged_on_new_orders()
    {
        await Update(new UpdateSettingsRequest { DeliveryFee = 60m });

        using var context = _db.NewContext();
        var result = await new OrderService(context).CreateAsync(Order());

        Assert.Equal(60m, result.DeliveryFee);
        Assert.Equal(649m + 60m, result.Total);
    }

    [Fact]
    public async Task A_closed_shop_refuses_orders_and_keeps_stock()
    {
        await Update(new UpdateSettingsRequest { OrdersOpen = false, ClosedMessage = "Back on Sunday." });

        using var context = _db.NewContext();
        var ex = await Assert.ThrowsAsync<StoreException>(() => new OrderService(context).CreateAsync(Order()));

        Assert.Equal("Back on Sunday.", ex.Message);
        Assert.Equal(5, _db.Stock(15));
    }

    [Theory]
    [InlineData("0101 234 5678", "201012345678")]
    [InlineData("+20 10 1234 5678", "201012345678")]
    public async Task The_whatsapp_number_is_stored_in_international_digits(string input, string expected)
    {
        await Update(new UpdateSettingsRequest { WhatsAppNumber = input });

        using var context = _db.NewContext();
        Assert.Equal(expected, (await new SettingsService(context).GetAsync()).WhatsAppNumber);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("abc")]
    public async Task An_invalid_whatsapp_number_is_rejected(string input)
    {
        await Assert.ThrowsAsync<StoreException>(() => Update(new UpdateSettingsRequest { WhatsAppNumber = input }));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5000)]
    public async Task An_unreasonable_delivery_fee_is_rejected(int fee)
    {
        await Assert.ThrowsAsync<StoreException>(() => Update(new UpdateSettingsRequest { DeliveryFee = fee }));
    }

    [Fact]
    public async Task Marking_an_order_paid_records_the_time_and_can_be_undone()
    {
        string number;
        using (var context = _db.NewContext())
        {
            number = (await new OrderService(context).CreateAsync(Order())).OrderNumber;
        }

        using (var context = _db.NewContext())
        {
            var admin = new AdminService(context, new Pbkdf2PasswordHasher(), new OrderService(context));
            await admin.UpdatePaymentAsync(number, PaymentStatus.Paid);
            var paid = await admin.GetOrderAsync(number);
            Assert.Equal(PaymentStatus.Paid, paid!.PaymentStatus);
            Assert.NotNull(paid.PaidAt);

            await admin.UpdatePaymentAsync(number, PaymentStatus.Unpaid);
            var unpaid = await admin.GetOrderAsync(number);
            Assert.Null(unpaid!.PaidAt);
        }
    }

    [Fact]
    public async Task A_cancelled_order_cannot_be_marked_paid()
    {
        string number;
        using (var context = _db.NewContext())
        {
            number = (await new OrderService(context).CreateAsync(Order())).OrderNumber;
            var admin = new AdminService(context, new Pbkdf2PasswordHasher(), new OrderService(context));
            await admin.UpdateStatusAsync(number, OrderStatus.Cancelled);
            await Assert.ThrowsAsync<StoreException>(() => admin.UpdatePaymentAsync(number, PaymentStatus.Paid));
        }
    }

    [Fact]
    public async Task The_admin_note_is_saved_and_trimmed()
    {
        string number;
        using (var context = _db.NewContext())
        {
            number = (await new OrderService(context).CreateAsync(Order())).OrderNumber;
            var admin = new AdminService(context, new Pbkdf2PasswordHasher(), new OrderService(context));
            await admin.UpdateNoteAsync(number, "  call before delivery  ");
            Assert.Equal("call before delivery", (await admin.GetOrderAsync(number))!.AdminNote);
        }
    }
}

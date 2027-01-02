using Noir.Application;
using Noir.Application.Abstractions;
using Noir.Application.Account;
using Noir.Application.Orders;
using Noir.Infrastructure.Security;

namespace Noir.Tests;

public class AccountServiceTests : IDisposable
{
    private sealed class FakeEmail : IEmailSender
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = new();

        public Task SendAsync(string toEmail, string subject, string textBody, CancellationToken cancellationToken = default)
        {
            Sent.Add((toEmail, subject, textBody));
            return Task.CompletedTask;
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly TestDb _db = new();
    private readonly FakeEmail _email = new();
    private readonly ManualTime _time = new();

    public void Dispose() => _db.Dispose();

    private AccountService Service(Noir.Infrastructure.Persistence.NoirDbContext context) =>
        new(context, new Pbkdf2PasswordHasher(), _email, _time);

    private static string TokenFrom(string body)
    {
        int start = body.IndexOf("?reset=", StringComparison.Ordinal) + "?reset=".Length;
        int end = body.IndexOfAny(new[] { '\n', '\r', ' ' }, start);
        return body[start..end];
    }

    [Fact]
    public async Task Register_then_login_works_and_email_is_case_insensitive()
    {
        using (var context = _db.NewContext())
        {
            var profile = await Service(context).RegisterAsync("Mona Said", "  Mona@Example.com ", "correct horse");
            Assert.Equal("mona@example.com", profile.Email);
        }

        using (var context = _db.NewContext())
        {
            Assert.NotNull(await Service(context).LoginAsync("MONA@example.com", "correct horse"));
            Assert.Null(await Service(context).LoginAsync("mona@example.com", "wrong password"));
            Assert.Null(await Service(context).LoginAsync("nobody@example.com", "correct horse"));
        }
    }

    [Theory]
    [InlineData("M", "a@b.co", "longenough1")]
    [InlineData("Mona", "not-an-email", "longenough1")]
    [InlineData("Mona", "a@b.co", "short")]
    public async Task Invalid_registrations_are_rejected(string name, string email, string password)
    {
        using var context = _db.NewContext();
        await Assert.ThrowsAsync<StoreException>(() => Service(context).RegisterAsync(name, email, password));
    }

    [Fact]
    public async Task A_second_account_with_the_same_email_is_rejected()
    {
        using var context = _db.NewContext();
        await Service(context).RegisterAsync("Mona", "mona@example.com", "longenough1");
        await Assert.ThrowsAsync<StoreException>(() => Service(context).RegisterAsync("Other", "MONA@example.com", "longenough2"));
    }

    [Fact]
    public async Task Passwords_are_not_stored_in_clear()
    {
        using var context = _db.NewContext();
        await Service(context).RegisterAsync("Mona", "mona@example.com", "longenough1");
        var stored = context.Customers.Single();
        Assert.NotNull(stored.PasswordHash);
        Assert.DoesNotContain("longenough1", stored.PasswordHash);
    }

    [Fact]
    public async Task Reset_flow_changes_the_password_once()
    {
        using (var context = _db.NewContext())
        {
            await Service(context).RegisterAsync("Mona", "mona@example.com", "old password 1");
            await Service(context).RequestPasswordResetAsync("mona@example.com", "https://razzmn.test");
        }

        var mail = Assert.Single(_email.Sent);
        Assert.Equal("mona@example.com", mail.To);
        Assert.Contains("https://razzmn.test/?reset=", mail.Body);
        string token = TokenFrom(mail.Body);

        using (var context = _db.NewContext())
        {
            // The database holds only a hash of the token.
            Assert.DoesNotContain(token, context.Customers.Single().ResetTokenHash!);
            await Service(context).ResetPasswordAsync(token, "new password 2");
        }

        using (var context = _db.NewContext())
        {
            Assert.NotNull(await Service(context).LoginAsync("mona@example.com", "new password 2"));
            Assert.Null(await Service(context).LoginAsync("mona@example.com", "old password 1"));
            await Assert.ThrowsAsync<StoreException>(() => Service(context).ResetPasswordAsync(token, "third password 3"));
        }
    }

    [Fact]
    public async Task An_expired_reset_link_is_refused()
    {
        using (var context = _db.NewContext())
        {
            await Service(context).RegisterAsync("Mona", "mona@example.com", "old password 1");
            await Service(context).RequestPasswordResetAsync("mona@example.com", "https://razzmn.test");
        }

        string token = TokenFrom(_email.Sent.Single().Body);
        _time.Now += AccountService.ResetLifetime + TimeSpan.FromMinutes(1);

        using var later = _db.NewContext();
        await Assert.ThrowsAsync<StoreException>(() => Service(later).ResetPasswordAsync(token, "new password 2"));
    }

    [Fact]
    public async Task Asking_for_a_reset_for_an_unknown_email_sends_nothing_and_does_not_fail()
    {
        using var context = _db.NewContext();
        await Service(context).RequestPasswordResetAsync("ghost@example.com", "https://razzmn.test");
        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Reset_requests_are_throttled_per_account()
    {
        using var context = _db.NewContext();
        await Service(context).RegisterAsync("Mona", "mona@example.com", "old password 1");
        await Service(context).RequestPasswordResetAsync("mona@example.com", "https://razzmn.test");
        await Service(context).RequestPasswordResetAsync("mona@example.com", "https://razzmn.test");
        Assert.Single(_email.Sent);

        _time.Now += AccountService.ResetCooldown + TimeSpan.FromSeconds(1);
        await Service(context).RequestPasswordResetAsync("mona@example.com", "https://razzmn.test");
        Assert.Equal(2, _email.Sent.Count);
    }

    [Fact]
    public async Task Google_sign_in_creates_then_reuses_then_links_accounts()
    {
        using var context = _db.NewContext();
        var service = Service(context);

        var first = await service.GoogleSignInAsync("sub-123", "Ali@Gmail.com", "Ali Hassan");
        var again = await service.GoogleSignInAsync("sub-123", "ali@gmail.com", "Ali Hassan");
        Assert.Equal(first.Id, again.Id);
        Assert.False(first.HasPassword);

        // An existing password account is linked by its verified email, not duplicated.
        await service.RegisterAsync("Mona", "mona@example.com", "longenough1");
        var linked = await service.GoogleSignInAsync("sub-999", "mona@example.com", "Mona");
        Assert.True(linked.HasPassword);
        Assert.Equal(2, context.Customers.Count());
    }

    [Fact]
    public async Task A_google_only_account_can_set_a_password_through_reset()
    {
        using var context = _db.NewContext();
        var service = Service(context);
        await service.GoogleSignInAsync("sub-123", "ali@gmail.com", "Ali");
        await service.RequestPasswordResetAsync("ali@gmail.com", "https://razzmn.test");

        await service.ResetPasswordAsync(TokenFrom(_email.Sent.Single().Body), "brand new pass 1");
        Assert.NotNull(await service.LoginAsync("ali@gmail.com", "brand new pass 1"));
    }

    [Fact]
    public async Task Orders_placed_while_signed_in_appear_in_the_history()
    {
        int customerId;
        using (var context = _db.NewContext())
        {
            customerId = (await Service(context).RegisterAsync("Mona", "mona@example.com", "longenough1")).Id;
        }

        using (var context = _db.NewContext())
        {
            await new OrderService(context).CreateAsync(new CreateOrderRequest
            {
                RequestId = Guid.NewGuid(),
                Customer = "Mona",
                Phone = "01012345678",
                Governorate = "Cairo",
                Area = "Nasr City",
                Street = "1 Test St",
                Items = new List<OrderLineRequest> { new() { Design = 15, Quantity = 1 } }
            }, default, customerId);
        }

        using (var context = _db.NewContext())
        {
            var history = await Service(context).ListOrdersAsync(customerId);
            var order = Assert.Single(history);
            Assert.Equal("Nine Lives", Assert.Single(order.Items).Name);
        }
    }

    [Fact]
    public async Task Tracking_needs_the_right_number_and_phone()
    {
        string number;
        using (var context = _db.NewContext())
        {
            number = (await new OrderService(context).CreateAsync(new CreateOrderRequest
            {
                RequestId = Guid.NewGuid(),
                Customer = "Ali",
                Phone = "01012345678",
                Governorate = "Cairo",
                Area = "Nasr City",
                Street = "1 Test St",
                Items = new List<OrderLineRequest> { new() { Design = 15, Quantity = 1 } }
            })).OrderNumber;
        }

        using var read = _db.NewContext();
        var orders = new OrderService(read);
        Assert.NotNull(await orders.TrackAsync(number.ToLowerInvariant(), "+20 10 1234 5678"));
        Assert.Null(await orders.TrackAsync(number, "01099999999"));
        Assert.Null(await orders.TrackAsync("RZ-NOTREAL123", "01012345678"));
    }

    [Fact]
    public async Task A_personality_is_saved_at_registration_and_can_be_changed_or_cleared()
    {
        using var context = _db.NewContext();
        var service = Service(context);

        var profile = await service.RegisterAsync("Mona", "mona@example.com", "longenough1", " Night-Owl ");
        Assert.Equal("night-owl", profile.Persona);

        Assert.Equal("rebel", (await service.SetPersonaAsync(profile.Id, "rebel")).Persona);
        Assert.Equal("rebel", (await service.GetAsync(profile.Id))!.Persona);
        Assert.Null((await service.SetPersonaAsync(profile.Id, "")).Persona);
    }

    [Fact]
    public async Task An_unknown_personality_is_refused()
    {
        using var context = _db.NewContext();
        var service = Service(context);

        await Assert.ThrowsAsync<StoreException>(() => service.RegisterAsync("Mona", "mona@example.com", "longenough1", "wizard"));

        var profile = await service.RegisterAsync("Mona", "mona@example.com", "longenough1");
        Assert.Null(profile.Persona);
        await Assert.ThrowsAsync<StoreException>(() => service.SetPersonaAsync(profile.Id, "wizard"));
    }
}

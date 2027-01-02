using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Noir.Tests;

public class ApiTests : IClassFixture<NoirFactory>
{
    private readonly NoirFactory _factory;

    public ApiTests(NoirFactory factory)
    {
        _factory = factory;
    }

    private static object Order(int design, int quantity, string phone = "010 1234 5678", string governorate = "Cairo") => new
    {
        requestId = Guid.NewGuid(),
        customer = "Ali Hassan",
        phone,
        governorate,
        area = "Nasr City",
        street = "1 Test St",
        notes = "",
        payment = "CashOnDelivery",
        items = new[] { new { design, quantity } }
    };

    private static async Task<string> ErrorOf(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("error").GetString()!;
    }

    private async Task<HttpClient> SignedInAdmin()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "noir-admin");
        var login = await client.PostAsJsonAsync("/api/admin/login", new { email = NoirFactory.AdminEmail, password = NoirFactory.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    [Fact]
    public async Task The_storefront_and_the_health_check_are_served()
    {
        var client = _factory.CreateClient();

        var home = await client.GetAsync("/");
        var health = await client.GetAsync("/health");
        var admin = await client.GetAsync("/admin/");

        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        Assert.Contains("RΛZZMN", await home.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
    }

    [Fact]
    public async Task Every_response_carries_the_security_headers()
    {
        var response = await _factory.CreateClient().GetAsync("/");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("object-src 'none'", csp);
        Assert.Contains("default-src 'self'", csp);
    }

    [Fact]
    public async Task Server_files_that_are_not_part_of_the_storefront_are_not_served()
    {
        var client = _factory.CreateClient();

        foreach (var path in new[] { "/appsettings.json", "/Noir.Api.dll", "/../appsettings.json", "/.git/config" })
        {
            var response = await client.GetAsync(path);
            Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task The_catalog_endpoint_lists_the_seeded_designs()
    {
        var products = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/products");

        Assert.Equal(9, products.GetArrayLength());
        var designs = products.EnumerateArray().ToDictionary(p => p.GetProperty("design").GetInt32());
        Assert.Equal(649m, designs[15].GetProperty("price").GetDecimal());
        Assert.True(designs[15].GetProperty("inStock").GetBoolean());
        Assert.False(designs[18].GetProperty("inStock").GetBoolean());
    }

    [Theory]
    [InlineData(100, "Quantity must be between 1 and 99.")]
    [InlineData(0, "Quantity must be between 1 and 99.")]
    [InlineData(-5, "Quantity must be between 1 and 99.")]
    [InlineData(int.MaxValue, "Quantity must be between 1 and 99.")]
    public async Task An_order_with_a_bad_quantity_is_refused(int quantity, string expected)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/orders", Order(15, quantity));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(expected, await ErrorOf(response));
    }

    [Fact]
    public async Task An_order_with_a_bad_phone_is_refused()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/orders", Order(15, 1, phone: "123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_order_without_items_is_refused()
    {
        var body = new { requestId = Guid.NewGuid(), customer = "Ali", phone = "01012345678", governorate = "Cairo", area = "A", street = "S", payment = "CashOnDelivery", items = Array.Empty<object>() };

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/orders", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_order_is_accepted_and_the_stock_goes_down()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/orders", Order(16, 1, phone: "01155555555"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var confirmation = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Matches("^RZ-[2-9A-HJKMNP-Z]{10}$", confirmation.GetProperty("orderNumber").GetString()!);
        Assert.Equal(699m, confirmation.GetProperty("total").GetDecimal());

        var products = await client.GetFromJsonAsync<JsonElement>("/api/products");
        var stock = products.EnumerateArray().Single(p => p.GetProperty("design").GetInt32() == 16).GetProperty("stock").GetInt32();
        Assert.Equal(24, stock);
    }

    [Fact]
    public async Task Admin_endpoints_need_a_sign_in()
    {
        var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/products")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/me")).StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_does_not_sign_in()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "noir-admin");

        var response = await client.PostAsJsonAsync("/api/admin/login", new { email = NoirFactory.AdminEmail, password = "nope-nope-nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/me")).StatusCode);
    }

    [Fact]
    public async Task The_admin_can_sign_in_read_orders_and_sign_out()
    {
        var client = await SignedInAdmin();

        var orders = await client.GetAsync("/api/admin/orders");
        Assert.Equal(HttpStatusCode.OK, orders.StatusCode);
        Assert.Equal("no-store", orders.Headers.CacheControl?.ToString());

        var logout = await client.PostAsync("/api/admin/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/orders")).StatusCode);
    }

    [Fact]
    public async Task Admin_writes_without_the_request_header_are_refused()
    {
        var client = await SignedInAdmin();
        client.DefaultRequestHeaders.Remove("X-Requested-With");

        var response = await client.PutAsJsonAsync("/api/admin/products/15", new { stock = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_admin_can_change_stock_and_it_shows_on_the_storefront()
    {
        var client = await SignedInAdmin();

        var update = await client.PutAsJsonAsync("/api/admin/products/18", new { stock = 7 });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var products = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/products");
        var summer = products.EnumerateArray().Single(p => p.GetProperty("design").GetInt32() == 18);
        Assert.True(summer.GetProperty("inStock").GetBoolean());
    }

    [Fact]
    public async Task An_unknown_status_is_refused()
    {
        var client = await SignedInAdmin();

        var response = await client.PostAsJsonAsync("/api/admin/orders/RZ-NOPE/status", new { status = "Teleported" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

// Own fixture, so these requests do not use up the order quota of the tests above.
public class RateLimitTests : IClassFixture<NoirFactory>
{
    private readonly NoirFactory _factory;

    public RateLimitTests(NoirFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Order_spam_from_one_address_is_slowed_down()
    {
        var client = _factory.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (int i = 0; i < 10; i++)
        {
            var body = new { requestId = Guid.NewGuid(), customer = "x", phone = "1", governorate = "x", area = "x", street = "x", payment = "CashOnDelivery", items = new[] { new { design = 15, quantity = 1 } } };
            statuses.Add((await client.PostAsJsonAsync("/api/orders", body)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
        Assert.Contains(HttpStatusCode.BadRequest, statuses);
    }
}

// Own fixture: the per-address login limit is shared, so other tests' sign-ins would otherwise use it up before the lockout shows.
public class LoginLockoutTests : IClassFixture<NoirFactory>
{
    private readonly NoirFactory _factory;

    public LoginLockoutTests(NoirFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Requested-With", "noir-admin");
        var body = new { email = "victim@noir.test", password = "wrong-password-1" };

        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/admin/login", body)).StatusCode);
        }

        var locked = await client.PostAsJsonAsync("/api/admin/login", body);

        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        var json = await locked.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Too many failed attempts", json.GetProperty("error").GetString());
    }
}

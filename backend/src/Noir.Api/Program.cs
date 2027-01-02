using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Noir.Api.Controllers;
using Noir.Api.Security;
using Noir.Application.Abstractions;
using Noir.Application.Account;
using Noir.Application.Admin;
using Noir.Application.Orders;
using Noir.Infrastructure.Email;
using Noir.Infrastructure.Persistence;
using Noir.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// Nothing in this API needs a large body: an order is a few hundred bytes.
const long MaxRequestBytes = 65_536;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxRequestBytes);
builder.Services.Configure<IISServerOptions>(options => options.MaxRequestBodySize = MaxRequestBytes);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        // The storefront shows one message, so answer validation failures with { error } like every other failure.
        options.InvalidModelStateResponseFactory = context =>
        {
            string message = context.ModelState.Values
                .SelectMany(entry => entry.Errors)
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)) ?? "The request is not valid.";
            return new BadRequestObjectResult(new { error = message });
        };
    });

builder.Services.AddDbContext<NoirDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<INoirDbContext>(sp => sp.GetRequiredService<NoirDbContext>());
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddSingleton(new EmailSettings(
    builder.Configuration["Email:Host"],
    builder.Configuration.GetValue("Email:Port", 587),
    builder.Configuration["Email:User"],
    builder.Configuration["Email:Password"],
    builder.Configuration["Email:From"]));
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<LoginAttemptTracker>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Noir.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // The admin page is a single page that reads status codes, not redirects.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// Shoppers sign in with a separate cookie, so a customer session can never reach the admin API.
builder.Services.AddAuthentication()
    .AddCookie(AccountController.Scheme, options =>
    {
        options.Cookie.Name = "Noir.Customer";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Per IP address: slows down password guessing and order spam.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    static RateLimitPartition<string> PerIp(HttpContext context, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });

    options.AddPolicy(AdminController.LoginRateLimitPolicy, context => PerIp(context, 10));
    options.AddPolicy(AccountController.RateLimitPolicy, context => PerIp(context, 12));
    // Every reset request can send an email, so it is limited harder: 5 per 10 minutes per address.
    options.AddPolicy(AccountController.ResetRateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    // Orders reserve stock, so they get a tighter limit than reads: 8 per 10 minutes per address.
    options.AddPolicy(OrdersController.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "Something went wrong. Please try again." });
}));
app.UseSecurityHeaders();
app.UseHttpsRedirection();

// The storefront (/dist) is published into wwwroot; while developing it is read straight from the repository.
string frontendRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
if (!Directory.Exists(frontendRoot))
{
    frontendRoot = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "..", "dist"));
}

var frontendFiles = new PhysicalFileProvider(frontendRoot);
var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".glb"] = "model/gltf-binary";

app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontendFiles });
app.UseStaticFiles(new StaticFileOptions { FileProvider = frontendFiles, ContentTypeProvider = contentTypes });

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.RequireAdminWriteHeader();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NoirDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    await DatabaseSeeder.SeedAsync(
        db, hasher, app.Configuration["Admin:Email"], app.Configuration["Admin:Password"], logger,
        app.Configuration.GetValue("Database:UseMigrations", true));
}

app.Run();

public partial class Program;

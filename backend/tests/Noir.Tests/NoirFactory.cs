using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Noir.Domain.Entities;
using Noir.Infrastructure.Persistence;

namespace Noir.Tests;

// Starts the whole API in memory (real pipeline, controllers, cookies, rate limits) on a SQLite database.
public class NoirFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "owner@noir.test";
    public const string AdminPassword = "correct-horse-battery";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.UseEnvironment("Development");
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("Database:UseMigrations", "false");

        builder.ConfigureServices(services =>
        {
            // Replace the SQL Server registration (and the option callbacks EF adds with it) with SQLite.
            var registrations = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<NoirDbContext>)
                    || (d.ServiceType.IsGenericType
                        && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration", StringComparison.Ordinal)
                        && d.ServiceType.GenericTypeArguments.Contains(typeof(NoirDbContext))))
                .ToList();
            foreach (var registration in registrations)
            {
                services.Remove(registration);
            }

            services.AddDbContext<NoirDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}

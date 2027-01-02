using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;
using Noir.Domain.Entities;

namespace Noir.Application.Account;

public record CustomerProfile(int Id, string Email, string Name, bool HasPassword, string? Persona);

public record CustomerOrderItem(string Name, int Quantity);

public record CustomerOrder(
    string OrderNumber, DateTime CreatedAt, OrderStatus Status, PaymentStatus PaymentStatus, decimal Total,
    IReadOnlyList<CustomerOrderItem> Items);

public class AccountService
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 100;
    public static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);
    public static readonly TimeSpan ResetCooldown = TimeSpan.FromMinutes(1);

    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly INoirDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IEmailSender _email;
    private readonly TimeProvider _clock;

    public AccountService(INoirDbContext db, IPasswordHasher hasher, IEmailSender email, TimeProvider clock)
    {
        _db = db;
        _hasher = hasher;
        _email = email;
        _clock = clock;
    }

    public async Task<CustomerProfile> RegisterAsync(string name, string email, string password, string? persona = null, CancellationToken cancellationToken = default)
    {
        string cleanEmail = CleanEmail(email);
        string cleanName = CleanName(name);
        CheckPassword(password);
        string? cleanPersona = CleanPersona(persona);

        if (await _db.Customers.AnyAsync(c => c.Email == cleanEmail, cancellationToken))
        {
            throw new StoreException("An account with this email already exists. Sign in, or choose \"Forgot password\".");
        }

        var customer = new Customer
        {
            Email = cleanEmail,
            Name = cleanName,
            PasswordHash = _hasher.Hash(password),
            Persona = cleanPersona,
            CreatedAt = _clock.GetUtcNow().UtcDateTime
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(cancellationToken);
        return ToProfile(customer);
    }

    // Null means wrong email or password; the caller must not say which.
    public async Task<CustomerProfile?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        string cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Email == cleanEmail, cancellationToken);

        // Always run one hash verification so a missing account takes as long as a wrong password.
        bool valid = _hasher.Verify(password ?? string.Empty, customer?.PasswordHash);
        return customer != null && valid ? ToProfile(customer) : null;
    }

    // The caller has already verified the Google ID token; subject is Google's stable user id.
    public async Task<CustomerProfile> GoogleSignInAsync(string subject, string email, string? name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 64)
        {
            throw new StoreException("Google sign-in failed.");
        }

        string cleanEmail = CleanEmail(email);
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.GoogleSubject == subject, cancellationToken)
            ?? await _db.Customers.FirstOrDefaultAsync(c => c.Email == cleanEmail, cancellationToken);

        if (customer == null)
        {
            customer = new Customer
            {
                Email = cleanEmail,
                Name = string.IsNullOrWhiteSpace(name) ? cleanEmail.Split('@')[0] : Truncate(name.Trim(), 80),
                GoogleSubject = subject,
                CreatedAt = _clock.GetUtcNow().UtcDateTime
            };
            _db.Customers.Add(customer);
        }
        else if (customer.GoogleSubject == null)
        {
            // Google has verified this email address, so the existing account can be linked safely.
            customer.GoogleSubject = subject;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ToProfile(customer);
    }

    // An empty value clears the choice; anything else must be one of the storefront's personalities.
    public async Task<CustomerProfile> SetPersonaAsync(int id, string? persona, CancellationToken cancellationToken = default)
    {
        string? clean = CleanPersona(persona);
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new StoreException("Account not found.");

        customer.Persona = clean;
        await _db.SaveChangesAsync(cancellationToken);
        return ToProfile(customer);
    }

    public async Task<CustomerProfile?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return customer == null ? null : ToProfile(customer);
    }

    // Always completes quietly, so the form cannot be used to find out which emails have accounts.
    public async Task RequestPasswordResetAsync(string email, string siteUrl, CancellationToken cancellationToken = default)
    {
        string cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Email == cleanEmail, cancellationToken);
        if (customer == null)
        {
            return;
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        if (customer.ResetRequestedAt.HasValue && now - customer.ResetRequestedAt.Value < ResetCooldown)
        {
            return;
        }

        string token = Base64Url(RandomNumberGenerator.GetBytes(32));
        customer.ResetTokenHash = Hash(token);
        customer.ResetTokenExpiresAt = now + ResetLifetime;
        customer.ResetRequestedAt = now;
        await _db.SaveChangesAsync(cancellationToken);

        string link = siteUrl.TrimEnd('/') + "/?reset=" + token;
        string body =
            $"Hi {customer.Name},\n\n" +
            "We received a request to reset your RΛZZMN password. Open this link to choose a new one (valid for 1 hour):\n\n" +
            link + "\n\n" +
            "If you did not ask for this, you can ignore this email. Your password stays the same.\n\n" +
            "RΛZZMN";

        await _email.SendAsync(customer.Email, "Reset your RΛZZMN password", body, cancellationToken);
    }

    public async Task<CustomerProfile> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default)
    {
        CheckPassword(newPassword);

        string hash = Hash(token ?? string.Empty);
        var now = _clock.GetUtcNow().UtcDateTime;
        var customer = await _db.Customers.FirstOrDefaultAsync(
            c => c.ResetTokenHash == hash && c.ResetTokenExpiresAt > now, cancellationToken);

        if (customer == null)
        {
            throw new StoreException("This reset link is invalid or has expired. Please request a new one.");
        }

        customer.PasswordHash = _hasher.Hash(newPassword);
        customer.ResetTokenHash = null;
        customer.ResetTokenExpiresAt = null;
        await _db.SaveChangesAsync(cancellationToken);
        return ToProfile(customer);
    }

    public async Task<IReadOnlyList<CustomerOrder>> ListOrdersAsync(int customerId, CancellationToken cancellationToken = default)
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt)
            .Take(50)
            .Select(o => new
            {
                o.OrderNumber, o.CreatedAt, o.Status, o.PaymentStatus, o.Total,
                Items = o.Items.Select(i => new CustomerOrderItem(i.ProductName, i.Quantity)).ToList()
            })
            .ToListAsync(cancellationToken);

        return orders
            .Select(o => new CustomerOrder(o.OrderNumber, o.CreatedAt, o.Status, o.PaymentStatus, o.Total, o.Items))
            .ToList();
    }

    private static CustomerProfile ToProfile(Customer c) => new(c.Id, c.Email, c.Name, c.PasswordHash != null, c.Persona);

    private static string? CleanPersona(string? persona)
    {
        string value = (persona ?? string.Empty).Trim().ToLowerInvariant();
        if (value.Length == 0)
        {
            return null;
        }

        return Personas.IsValid(value) ? value : throw new StoreException("Choose one of the personalities on the site.");
    }

    private static string CleanEmail(string? email)
    {
        string value = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (value.Length > 200 || !EmailPattern.IsMatch(value))
        {
            throw new StoreException("Enter a valid email address.");
        }

        return value;
    }

    private static string CleanName(string? name)
    {
        string value = (name ?? string.Empty).Trim();
        if (value.Length is < 2 or > 80)
        {
            throw new StoreException("Enter your name (2 to 80 characters).");
        }

        return value;
    }

    private static void CheckPassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            throw new StoreException($"Choose a password of at least {MinPasswordLength} characters.");
        }

        if (password.Length > MaxPasswordLength)
        {
            throw new StoreException($"The password can be at most {MaxPasswordLength} characters.");
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

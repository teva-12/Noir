using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Noir.Application.Abstractions;
using Noir.Domain.Entities;

namespace Noir.Application.Admin;

public record PublicSettings(
    string WhatsAppNumber, string InstaPayHandle, string VodafoneCashNumber, decimal DeliveryFee,
    bool OrdersOpen, string? ClosedMessage, string? Announcement,
    string InstagramHandle = "razzmn.eg", string TikTokHandle = "RAZZMN.eg", string ContactEmail = "razzmn26@gmail.com");

public class UpdateSettingsRequest
{
    public string? WhatsAppNumber { get; set; }
    public string? InstaPayHandle { get; set; }
    public string? VodafoneCashNumber { get; set; }
    public decimal? DeliveryFee { get; set; }
    public bool? OrdersOpen { get; set; }
    public string? ClosedMessage { get; set; }
    public string? Announcement { get; set; }
    public string? InstagramHandle { get; set; }
    public string? TikTokHandle { get; set; }
    public string? ContactEmail { get; set; }
}

public class SettingsService
{
    private static readonly Regex InternationalNumber = new(@"^[1-9][0-9]{9,14}$", RegexOptions.Compiled);

    private static readonly Regex Handle = new(@"^[A-Za-z0-9._]{2,40}$", RegexOptions.Compiled);
    private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly INoirDbContext _db;

    public SettingsService(INoirDbContext db)
    {
        _db = db;
    }

    public async Task<PublicSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(cancellationToken) ?? new StoreSettings();
        return ToDto(settings);
    }

    public async Task<PublicSettings> UpdateAsync(UpdateSettingsRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await _db.Settings.FirstOrDefaultAsync(cancellationToken);
        if (settings == null)
        {
            settings = new StoreSettings();
            _db.Settings.Add(settings);
        }

        if (request.WhatsAppNumber != null)
        {
            string digits = new string(request.WhatsAppNumber.Where(char.IsDigit).ToArray());
            if (digits.StartsWith("01") && digits.Length == 11)
            {
                digits = "2" + digits;
            }

            if (!InternationalNumber.IsMatch(digits))
            {
                throw new StoreException("Enter the WhatsApp number with country code, e.g. 201012345678.");
            }

            settings.WhatsAppNumber = digits;
        }

        if (request.InstaPayHandle != null)
        {
            string value = request.InstaPayHandle.Trim();
            if (value.Length is < 3 or > 60)
            {
                throw new StoreException("The InstaPay handle or number must be 3 to 60 characters.");
            }

            settings.InstaPayHandle = value;
        }

        if (request.VodafoneCashNumber != null)
        {
            string digits = new string(request.VodafoneCashNumber.Where(char.IsDigit).ToArray());
            if (digits.Length is < 10 or > 15)
            {
                throw new StoreException("Enter a valid Vodafone Cash number.");
            }

            settings.VodafoneCashNumber = digits;
        }

        if (request.DeliveryFee.HasValue)
        {
            if (request.DeliveryFee.Value < 0 || request.DeliveryFee.Value > 1_000)
            {
                throw new StoreException("The delivery fee must be between 0 and 1,000.");
            }

            settings.DeliveryFee = decimal.Round(request.DeliveryFee.Value, 2);
        }

        if (request.OrdersOpen.HasValue)
        {
            settings.OrdersOpen = request.OrdersOpen.Value;
        }

        if (request.ClosedMessage != null)
        {
            settings.ClosedMessage = Limit(request.ClosedMessage, "The closed message");
        }

        if (request.Announcement != null)
        {
            settings.Announcement = Limit(request.Announcement, "The announcement");
        }

        if (request.InstagramHandle != null)
        {
            settings.InstagramHandle = CleanHandle(request.InstagramHandle, "Instagram");
        }

        if (request.TikTokHandle != null)
        {
            settings.TikTokHandle = CleanHandle(request.TikTokHandle, "TikTok");
        }

        if (request.ContactEmail != null)
        {
            string email = request.ContactEmail.Trim();
            if (email.Length > 120 || !Email.IsMatch(email))
            {
                throw new StoreException("Enter a valid contact email.");
            }

            settings.ContactEmail = email;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ToDto(settings);
    }

    private static string CleanHandle(string value, string label)
    {
        string handle = value.Trim().TrimStart('@');
        if (!Handle.IsMatch(handle))
        {
            throw new StoreException($"Enter the {label} username without links, e.g. razzmn.eg.");
        }

        return handle;
    }

    private static string? Limit(string value, string label)
    {
        string trimmed = value.Trim();
        if (trimmed.Length > 200)
        {
            throw new StoreException($"{label} can be at most 200 characters.");
        }

        return trimmed.Length == 0 ? null : trimmed;
    }

    private static PublicSettings ToDto(StoreSettings s) =>
        new(s.WhatsAppNumber, s.InstaPayHandle, s.VodafoneCashNumber, s.DeliveryFee, s.OrdersOpen, s.ClosedMessage, s.Announcement, s.InstagramHandle, s.TikTokHandle, s.ContactEmail);
}

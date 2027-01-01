namespace Noir.Domain.Entities;

// One row (Id = 1) holding what the owner can change from the admin page without a new release.
public class StoreSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    // International format without "+", e.g. 201067450800. Used for every wa.me link on the storefront.
    public string WhatsAppNumber { get; set; } = "201067450800";

    // Where customers send money for InstaPay / Vodafone Cash orders.
    public string InstaPayHandle { get; set; } = "01067450800";
    public string VodafoneCashNumber { get; set; } = "01067450800";

    // Public contact details shown in the footer and on the privacy page.
    public string InstagramHandle { get; set; } = "razzmn.eg";
    public string TikTokHandle { get; set; } = "RAZZMN.eg";
    public string ContactEmail { get; set; } = "razzmn26@gmail.com";

    public decimal DeliveryFee { get; set; } = 100m;

    // When false, checkout refuses new orders and shows ClosedMessage.
    public bool OrdersOpen { get; set; } = true;
    public string? ClosedMessage { get; set; }

    // Optional one-line notice shown at the top of the storefront.
    public string? Announcement { get; set; }
}

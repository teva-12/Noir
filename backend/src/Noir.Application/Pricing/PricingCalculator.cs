using Noir.Domain.Entities;

namespace Noir.Application.Pricing;

public record PricedLine(int DesignNumber, ProductCategory Category, decimal UnitPrice, int Quantity);

public record PriceBreakdown(decimal Subtotal, int Pairs, decimal DuoSaving, decimal DeliveryFee)
{
    public decimal Total => Subtotal - DuoSaving + DeliveryFee;
}

// The shop's price rules, evaluated on the server so the browser cannot choose its own total.
// "Build Your Duo": two different metal wallets cost 1,099 together.
public static class PricingCalculator
{
    public const decimal DeliveryFee = 100m;
    public const decimal PairPrice = 1099m;

    // Two regular wallets (649 + 649) save 199 against the pair price.
    public const decimal RegularPairSaving = 199m;

    // After Hours costs 50 less than the others, so a pair that contains it saves 50 less.
    public const decimal AfterHoursReduction = 50m;
    public const int AfterHoursDesign = 16;

    public static PriceBreakdown Calculate(IReadOnlyCollection<PricedLine> lines, decimal deliveryFee = DeliveryFee)
    {
        decimal subtotal = lines.Sum(l => l.UnitPrice * l.Quantity);

        var wallets = lines.Where(l => l.Category == ProductCategory.MetalWallet).ToList();
        int units = wallets.Sum(l => l.Quantity);
        int mostOfOneDesign = wallets.Count == 0 ? 0 : wallets.Max(l => l.Quantity);

        // Every pair needs two different designs, so one design can fill at most one slot per pair.
        int pairs = Math.Min(units / 2, units - mostOfOneDesign);

        int premiumUnits = wallets
            .Where(l => l.DesignNumber != AfterHoursDesign)
            .Sum(l => Math.Min(pairs, l.Quantity));

        decimal saving = pairs * RegularPairSaving
            - Math.Max(0, 2 * pairs - premiumUnits) * AfterHoursReduction;

        return new PriceBreakdown(subtotal, pairs, saving, deliveryFee);
    }
}

using Noir.Application.Pricing;
using Noir.Domain.Entities;

namespace Noir.Tests;

// Expected numbers come from the storefront's own totals() function, so the server and the page agree.
public class PricingCalculatorTests
{
    private static PricedLine Wallet(int design, int quantity) =>
        new(design, ProductCategory.MetalWallet, design == 16 ? 599m : 649m, quantity);

    private static PriceBreakdown Price(params PricedLine[] lines) => PricingCalculator.Calculate(lines);

    [Fact]
    public void A_single_wallet_has_no_discount()
    {
        var price = Price(Wallet(15, 1));

        Assert.Equal(649m, price.Subtotal);
        Assert.Equal(0, price.Pairs);
        Assert.Equal(0m, price.DuoSaving);
        Assert.Equal(749m, price.Total);
    }

    [Fact]
    public void Two_different_wallets_cost_the_pair_price()
    {
        var price = Price(Wallet(15, 1), Wallet(5, 1));

        Assert.Equal(1, price.Pairs);
        Assert.Equal(199m, price.DuoSaving);
        Assert.Equal(1199m, price.Total);
    }

    [Fact]
    public void A_pair_with_after_hours_saves_50_less()
    {
        var price = Price(Wallet(15, 1), Wallet(16, 1));

        Assert.Equal(1248m, price.Subtotal);
        Assert.Equal(149m, price.DuoSaving);
        Assert.Equal(1199m, price.Total);
    }

    [Fact]
    public void Two_of_the_same_design_are_not_a_pair()
    {
        var price = Price(Wallet(15, 2));

        Assert.Equal(0, price.Pairs);
        Assert.Equal(1398m, price.Total);
    }

    [Fact]
    public void An_extra_unit_does_not_form_a_second_pair()
    {
        var price = Price(Wallet(15, 2), Wallet(5, 1));

        Assert.Equal(1, price.Pairs);
        Assert.Equal(199m, price.DuoSaving);
        Assert.Equal(1848m, price.Total);
    }

    [Fact]
    public void Several_pairs_add_up()
    {
        var price = Price(Wallet(15, 3), Wallet(5, 1), Wallet(16, 1));

        Assert.Equal(2, price.Pairs);
        Assert.Equal(348m, price.DuoSaving);
        Assert.Equal(2947m, price.Total);
    }

    [Fact]
    public void Card_holders_and_cases_are_never_discounted()
    {
        var price = Price(
            Wallet(15, 1),
            Wallet(16, 1),
            new PricedLine(17, ProductCategory.CardHolder, 499m, 1));

        Assert.Equal(1, price.Pairs);
        Assert.Equal(149m, price.DuoSaving);
        Assert.Equal(1698m, price.Total);
    }

    [Fact]
    public void Two_pairs_from_four_designs()
    {
        var price = Price(Wallet(5, 2), Wallet(9, 1), Wallet(15, 2));

        Assert.Equal(2, price.Pairs);
        Assert.Equal(398m, price.DuoSaving);
        Assert.Equal(2947m, price.Total);
    }
}

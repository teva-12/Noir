using Noir.Application.Orders;

namespace Noir.Tests;

public class OrderNumberGeneratorTests
{
    [Fact]
    public void Numbers_have_the_expected_shape()
    {
        Assert.Matches("^NR-[2-9A-HJKMNP-Z]{10}$", OrderNumberGenerator.Next());
    }

    [Fact]
    public void Numbers_are_not_repeated()
    {
        var numbers = Enumerable.Range(0, 1000).Select(_ => OrderNumberGenerator.Next()).ToHashSet();

        Assert.Equal(1000, numbers.Count);
    }
}

using Noir.Application.Orders;

namespace Noir.Tests;

public class EgyptianPhoneTests
{
    [Theory]
    [InlineData("01012345678", "01012345678")]
    [InlineData("010 1234 5678", "01012345678")]
    [InlineData("+20 10 1234 5678", "01012345678")]
    [InlineData("0020 10 1234 5678", "01012345678")]
    [InlineData("201112345678", "01112345678")]
    [InlineData("(010) 1234-5678", "01012345678")]
    [InlineData("٠١٠١٢٣٤٥٦٧٨", "01012345678")]
    public void Valid_numbers_are_normalised(string input, string expected)
    {
        Assert.True(EgyptianPhone.TryNormalize(input, out var phone));
        Assert.Equal(expected, phone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0101234567")]
    [InlineData("01312345678")]
    [InlineData("0101234567a")]
    [InlineData("0101234567801")]
    [InlineData("<script>")]
    public void Invalid_numbers_are_rejected(string input)
    {
        Assert.False(EgyptianPhone.TryNormalize(input, out _));
    }
}

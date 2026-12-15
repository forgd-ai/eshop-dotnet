using Microsoft.eShopWeb.ApplicationCore.Services;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Services.PromoCodeServiceTests;

public class DiscountOn
{
    [Fact]
    public void RoundsHalfUpAtTheMidpoint()
    {
        // 19.50 x 15% = 2.925: half up gives 2.93, the default half-to-even would give 2.92 (D1).
        var lookup = new PromoCodeLookup("SAVE15", PromoCodeStatus.Active, 15);

        Assert.Equal(2.93m, lookup.DiscountOn(19.50m));
    }

    [Fact]
    public void ReturnsPercentageOfSubtotalGivenActiveCode()
    {
        var lookup = new PromoCodeLookup("SAVE15", PromoCodeStatus.Active, 15);

        Assert.Equal(15.00m, lookup.DiscountOn(100.00m));
    }

    [Theory]
    [InlineData(PromoCodeStatus.Expired)]
    [InlineData(PromoCodeStatus.Unknown)]
    public void ReturnsZeroGivenCodeIsNotActive(PromoCodeStatus status)
    {
        var lookup = new PromoCodeLookup("OLD10", status, 10);

        Assert.Equal(0m, lookup.DiscountOn(100.00m));
    }
}

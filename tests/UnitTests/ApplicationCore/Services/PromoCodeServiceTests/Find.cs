using Microsoft.eShopWeb.ApplicationCore.Services;
using Microsoft.eShopWeb.UnitTests.Helpers;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Services.PromoCodeServiceTests;

public class Find
{
    private static readonly DateTimeOffset _today = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly PromoCodeSettings _settings = new()
    {
        Codes =
        [
            new PromoCodeDefinition { Code = "SAVE15", Percentage = 15, ExpiresOnUtc = new DateOnly(2030, 12, 31) },
            new PromoCodeDefinition { Code = "OLD10", Percentage = 10, ExpiresOnUtc = new DateOnly(2025, 1, 1) },
        ]
    };

    [Fact]
    public void ReturnsActiveWithPercentageGivenUnexpiredCode()
    {
        var service = new PromoCodeService(_settings, new FixedTimeProvider(_today));

        var lookup = service.Find("SAVE15");

        Assert.Equal(PromoCodeStatus.Active, lookup.Status);
        Assert.Equal("SAVE15", lookup.Code);
        Assert.Equal(15, lookup.Percentage);
    }

    [Fact]
    public void ReturnsExpiredGivenCodePastItsExpiryDate()
    {
        var service = new PromoCodeService(_settings, new FixedTimeProvider(_today));

        var lookup = service.Find("OLD10");

        Assert.Equal(PromoCodeStatus.Expired, lookup.Status);
        Assert.Equal(0m, lookup.DiscountOn(100.00m));
    }

    [Fact]
    public void ReturnsActiveAtTheLastMomentOfTheExpiryDateInUtc()
    {
        var lastTick = new DateTimeOffset(2031, 1, 1, 0, 0, 0, TimeSpan.Zero).AddTicks(-1);
        var service = new PromoCodeService(_settings, new FixedTimeProvider(lastTick));

        var lookup = service.Find("SAVE15");

        Assert.Equal(PromoCodeStatus.Active, lookup.Status);
    }

    [Fact]
    public void ReturnsExpiredFromMidnightUtcAfterTheExpiryDate()
    {
        var midnightAfter = new DateTimeOffset(2031, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var service = new PromoCodeService(_settings, new FixedTimeProvider(midnightAfter));

        var lookup = service.Find("SAVE15");

        Assert.Equal(PromoCodeStatus.Expired, lookup.Status);
    }

    [Fact]
    public void ReturnsUnknownGivenCodeNotInConfig()
    {
        // Also covers a code stored on a basket that has since been removed from config (R10).
        var service = new PromoCodeService(_settings, new FixedTimeProvider(_today));

        var lookup = service.Find("REMOVED20");

        Assert.Equal(PromoCodeStatus.Unknown, lookup.Status);
        Assert.Equal(0m, lookup.DiscountOn(100.00m));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReturnsUnknownGivenNullOrBlankCode(string? code)
    {
        var service = new PromoCodeService(_settings, new FixedTimeProvider(_today));

        var lookup = service.Find(code);

        Assert.Equal(PromoCodeStatus.Unknown, lookup.Status);
    }

    [Theory]
    [InlineData("save15")]
    [InlineData("Save15")]
    [InlineData("  SAVE15  ")]
    [InlineData(" save15 ")]
    public void MatchesIgnoringCaseAndSurroundingSpacesAndReturnsConfigSpelling(string code)
    {
        var service = new PromoCodeService(_settings, new FixedTimeProvider(_today));

        var lookup = service.Find(code);

        Assert.Equal(PromoCodeStatus.Active, lookup.Status);
        Assert.Equal("SAVE15", lookup.Code);
    }
}

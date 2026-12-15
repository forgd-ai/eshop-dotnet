using Microsoft.eShopWeb.ApplicationCore.Entities.BasketAggregate;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Entities.BasketTests;

public class BasketApplyPromoCode
{
    private const string TestBuyerId = "Test buyerId";

    [Fact]
    public void HasNoPromoCodeByDefault()
    {
        var basket = new Basket(TestBuyerId);

        Assert.Null(basket.PromoCode);
    }

    [Fact]
    public void StoresPromoCode()
    {
        var basket = new Basket(TestBuyerId);

        basket.ApplyPromoCode("SAVE15");

        Assert.Equal("SAVE15", basket.PromoCode);
    }

    [Fact]
    public void ReplacesExistingPromoCode()
    {
        var basket = new Basket(TestBuyerId);
        basket.ApplyPromoCode("SAVE15");

        basket.ApplyPromoCode("SAVE20");

        Assert.Equal("SAVE20", basket.PromoCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CantApplyNullOrWhitespacePromoCode(string? code)
    {
        var basket = new Basket(TestBuyerId);
        basket.ApplyPromoCode("SAVE15");

        Assert.ThrowsAny<ArgumentException>(() => basket.ApplyPromoCode(code!));
        Assert.Equal("SAVE15", basket.PromoCode);
    }
}

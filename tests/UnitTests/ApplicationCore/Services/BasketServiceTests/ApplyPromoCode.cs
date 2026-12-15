using Ardalis.Result;
using Microsoft.eShopWeb.ApplicationCore.Entities.BasketAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Services;
using Microsoft.eShopWeb.ApplicationCore.Specifications;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.ApplicationCore.Services.BasketServiceTests;

public class ApplyPromoCode
{
    private const string TestBuyerId = "Test buyerId";
    private const string ExistingCode = "SAVE15";

    private readonly IRepository<Basket> _mockBasketRepo = Substitute.For<IRepository<Basket>>();
    private readonly IAppLogger<BasketService> _mockLogger = Substitute.For<IAppLogger<BasketService>>();
    private readonly IPromoCodeService _mockPromoCodeService = Substitute.For<IPromoCodeService>();

    public ApplyPromoCode()
    {
        _mockPromoCodeService.Find(Arg.Any<string?>())
            .Returns(new PromoCodeLookup(null, PromoCodeStatus.Unknown, 0));
    }

    [Fact]
    public async Task ReturnsNotFoundGivenMissingBasket()
    {
        _mockBasketRepo.FirstOrDefaultAsync(Arg.Any<BasketWithItemsSpecification>(), Arg.Any<CancellationToken>())
            .Returns((Basket?)null);
        _mockPromoCodeService.Find("SAVE20").Returns(new PromoCodeLookup("SAVE20", PromoCodeStatus.Active, 20));
        var basketService = new BasketService(_mockBasketRepo, _mockLogger, _mockPromoCodeService);

        var result = await basketService.ApplyPromoCodeAsync(TestBuyerId, "SAVE20");

        Assert.Equal(ResultStatus.NotFound, result.Status);
        await _mockBasketRepo.DidNotReceive().UpdateAsync(Arg.Any<Basket>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StoresConfigSpellingOfValidCodeAndSavesBasket()
    {
        var basket = ArrangeBasket();
        _mockPromoCodeService.Find(" save20 ").Returns(new PromoCodeLookup("SAVE20", PromoCodeStatus.Active, 20));
        var basketService = new BasketService(_mockBasketRepo, _mockLogger, _mockPromoCodeService);

        var result = await basketService.ApplyPromoCodeAsync(TestBuyerId, " save20 ");

        Assert.True(result.IsSuccess);
        Assert.Equal("SAVE20", basket.PromoCode);
        await _mockBasketRepo.Received(1).UpdateAsync(basket, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("MADEUP99")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ReturnsInvalidAndLeavesBasketUnchangedGivenUnknownOrBlankCode(string code)
    {
        var basket = ArrangeBasket();
        var basketService = new BasketService(_mockBasketRepo, _mockLogger, _mockPromoCodeService);

        var result = await basketService.ApplyPromoCodeAsync(TestBuyerId, code);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("Unknown", Assert.Single(result.ValidationErrors).ErrorCode);
        Assert.Equal(ExistingCode, basket.PromoCode);
        await _mockBasketRepo.DidNotReceive().UpdateAsync(Arg.Any<Basket>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReturnsInvalidAndLeavesBasketUnchangedGivenExpiredCode()
    {
        var basket = ArrangeBasket();
        _mockPromoCodeService.Find("OLD10").Returns(new PromoCodeLookup("OLD10", PromoCodeStatus.Expired, 10));
        var basketService = new BasketService(_mockBasketRepo, _mockLogger, _mockPromoCodeService);

        var result = await basketService.ApplyPromoCodeAsync(TestBuyerId, "OLD10");

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("Expired", Assert.Single(result.ValidationErrors).ErrorCode);
        Assert.Equal(ExistingCode, basket.PromoCode);
        await _mockBasketRepo.DidNotReceive().UpdateAsync(Arg.Any<Basket>(), Arg.Any<CancellationToken>());
    }

    private Basket ArrangeBasket()
    {
        var basket = new Basket(TestBuyerId);
        basket.ApplyPromoCode(ExistingCode);
        _mockBasketRepo.FirstOrDefaultAsync(Arg.Any<BasketWithItemsSpecification>(), Arg.Any<CancellationToken>())
            .Returns(basket);
        return basket;
    }
}

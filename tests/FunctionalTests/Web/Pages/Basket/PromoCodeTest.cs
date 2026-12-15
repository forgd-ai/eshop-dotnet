using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.eShopWeb.Infrastructure.Data;
using Microsoft.eShopWeb.Web.Pages.Basket;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Microsoft.eShopWeb.FunctionalTests.Web.WebPageHelpers;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Pages.Basket;

/// <summary>
/// Promo codes on the basket and checkout pages. The codes come from src/Web/appsettings.json:
/// SAVE15 (15%, expires 2030-12-31) and OLD10 (10%, expired 2025-01-01).
/// </summary>
[Collection(WebTestCollection.Name)]
public class PromoCodeTest(TestApplication factory)
{
    // Each test gets its own client, so its own anonymous basket cookie.
    private readonly HttpClient _client = factory.CreateClient(allowAutoRedirect: true);

    /// <summary>The seeded ".NET Bot Black Sweatshirt", priced 19.50.</summary>
    private const int SweatshirtCatalogItemId = 1;

    [Fact]
    public async Task ShowsRoundedDiscountAndTotalGivenSave15OnOneSweatshirt()
    {
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);

        var response = await ApplyPromoCodeAsync(_client, basketPage, "SAVE15");

        // Post/redirect/get: the shopper lands back on the basket page.
        Assert.Equal("/Basket", response.RequestMessage!.RequestUri!.AbsolutePath);
        var appliedPage = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(IndexModel.PromoCodeAppliedMessage, appliedPage);
        Assert.Equal("SAVE15", GetAppliedPromoCode(appliedPage));
        Assert.Equal("19.50", GetSubtotal(appliedPage));
        // 19.50 x 15% = 2.925, rounded half up to 2.93 (not half to even, 2.92).
        Assert.Equal("2.93", GetDiscount(appliedPage));
        Assert.Equal("16.57", GetTotal(appliedPage));
    }

    [Fact]
    public async Task ShowsNoDiscountGivenNoCode()
    {
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);

        Assert.DoesNotContain(@"id=""basket-discount""", basketPage);
        Assert.Equal("19.50", GetTotal(basketPage));
    }

    [Theory]
    [InlineData("MADEUP99")]
    [InlineData("   ")]
    public async Task ShowsNotRecognisedMessageAndKeepsStoredCodeGivenUnknownCode(string code)
    {
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);
        await ApplyPromoCodeAsync(_client, basketPage, "SAVE15");

        var response = await ApplyPromoCodeAsync(_client, basketPage, code);

        var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(IndexModel.PromoCodeUnknownMessage, page);
        Assert.Equal("SAVE15", GetAppliedPromoCode(page));
        Assert.Equal("2.93", GetDiscount(page));
    }

    [Fact]
    public async Task ShowsExpiredMessageAndKeepsStoredCodeGivenOld10()
    {
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);
        await ApplyPromoCodeAsync(_client, basketPage, "SAVE15");

        var response = await ApplyPromoCodeAsync(_client, basketPage, "OLD10");

        var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(IndexModel.PromoCodeExpiredMessage, page);
        Assert.Equal("SAVE15", GetAppliedPromoCode(page));
        Assert.Equal("2.93", GetDiscount(page));
    }

    [Fact]
    public async Task ShowsNoDiscountGivenExpiredCodeOnBasketWithoutCode()
    {
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);

        var response = await ApplyPromoCodeAsync(_client, basketPage, "OLD10");

        var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(IndexModel.PromoCodeExpiredMessage, page);
        Assert.DoesNotContain(@"id=""basket-discount""", page);
        Assert.Equal("19.50", GetTotal(page));
    }

    [Fact]
    public async Task KeepsDiscountAfterBasketPageIsReloaded()
    {
        var ct = TestContext.Current.CancellationToken;
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);
        await ApplyPromoCodeAsync(_client, basketPage, "SAVE15");

        var reloaded = await _client.GetStringAsync("/basket", ct);

        Assert.DoesNotContain(IndexModel.PromoCodeAppliedMessage, reloaded);
        Assert.Equal("SAVE15", GetAppliedPromoCode(reloaded));
        Assert.Equal("2.93", GetDiscount(reloaded));
        Assert.Equal("16.57", GetTotal(reloaded));
    }

    [Theory]
    [InlineData("OLD10", IndexModel.PromoCodeExpiredMessage)]
    [InlineData("REMOVED20", IndexModel.PromoCodeUnknownMessage)]
    public async Task ShowsStoredCodeStatusAndNoDiscountGivenCodeExpiredOrRemovedSinceItWasApplied(string storedCode, string expectedMessage)
    {
        // Write the code straight onto the stored basket, as if it had been applied while valid:
        // OLD10 has since expired, and REMOVED20 is no longer in config (R9, R10).
        var ct = TestContext.Current.CancellationToken;
        var email = await CreateUserAsync(factory);
        await LoginAsync(_client, email);
        await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
            var basket = await context.Baskets.SingleAsync(b => b.BuyerId == email, ct);
            basket.ApplyPromoCode(storedCode);
            await context.SaveChangesAsync(ct);
        }

        var page = await _client.GetStringAsync("/basket", ct);

        var status = Regex.Match(page, @"id=""basket-promo-code-status"">\s*([^<]*?)\s*<").Groups[1].Value;
        Assert.Equal($"Promo code {storedCode}: {expectedMessage}", status);
        Assert.DoesNotContain(@"id=""basket-discount""", page);
        Assert.Equal("19.50", GetTotal(page));
    }

    [Fact]
    public async Task CheckoutShowsSameSubtotalDiscountAndTotalAsBasketPage()
    {
        var ct = TestContext.Current.CancellationToken;
        var email = await CreateUserAsync(factory);
        await LoginAsync(_client, email);
        var basketPage = await AddItemToBasketAsync(_client, SweatshirtCatalogItemId);
        var appliedResponse = await ApplyPromoCodeAsync(_client, basketPage, "SAVE15");
        var appliedPage = await appliedResponse.Content.ReadAsStringAsync(ct);

        var checkoutPage = await _client.GetStringAsync("/basket/checkout", ct);

        Assert.Equal(GetSubtotal(appliedPage), GetSubtotal(checkoutPage));
        Assert.Equal(GetDiscount(appliedPage), GetDiscount(checkoutPage));
        Assert.Equal(GetTotal(appliedPage), GetTotal(checkoutPage));
        Assert.Equal("16.57", GetTotal(checkoutPage));
    }

    private static Task<HttpResponseMessage> ApplyPromoCodeAsync(HttpClient client, string basketPage, string code) =>
        PostFormAsync(client, "/basket/applypromocode", basketPage, KeyValuePair.Create("promoCode", code));

    private static string GetAppliedPromoCode(string page) =>
        Regex.Match(page, @"id=""basket-promo-code-applied"">([^<]*)<").Groups[1].Value;

    private static string GetSubtotal(string page) =>
        Regex.Match(page, @"id=""basket-subtotal"">\$ ([\d.,]+)<").Groups[1].Value;

    private static string GetDiscount(string page) =>
        Regex.Match(page, @"id=""basket-discount"">- \$ ([\d.,]+)<").Groups[1].Value;

    private static string GetTotal(string page) =>
        Regex.Match(page, @"id=""basket-total"">\$ ([\d.,]+)<").Groups[1].Value;
}

using Microsoft.eShopWeb.ApplicationCore.Entities;
using Microsoft.eShopWeb.ApplicationCore.Entities.BasketAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Services;
using Microsoft.eShopWeb.ApplicationCore.Specifications;
using Microsoft.eShopWeb.Web.Pages.Basket;
using Microsoft.eShopWeb.Web.Services;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web;

public class BasketViewModelTotals
{
    [Fact]
    public void DiscountsSubtotalOfSeveralLinesGivenActiveCode()
    {
        // Subtotal: 19.50 + (12.00 x 2) + (8.50 x 3) = 69.00. 15% of 69.00 = 10.35.
        var viewModel = CreateViewModelWithSeveralLines();
        ApplyActiveCode(viewModel, "SAVE15", 15);

        Assert.Equal(69.00m, viewModel.Subtotal());
        Assert.Equal(10.35m, viewModel.Discount());
        Assert.Equal(58.65m, viewModel.Total());
    }

    [Fact]
    public void RoundsDiscountBeforeSubtractingItFromSubtotalOfSeveralLines()
    {
        // Subtotal: 19.50 + 0.99 = 20.49. 15% of 20.49 = 3.0735, rounded to 3.07.
        var viewModel = new BasketViewModel
        {
            Items =
            [
                new BasketItemViewModel { Id = 1, CatalogItemId = 1, UnitPrice = 19.50m, Quantity = 1 },
                new BasketItemViewModel { Id = 2, CatalogItemId = 2, UnitPrice = 0.99m, Quantity = 1 },
            ]
        };
        ApplyActiveCode(viewModel, "SAVE15", 15);

        Assert.Equal(20.49m, viewModel.Subtotal());
        Assert.Equal(3.07m, viewModel.Discount());
        Assert.Equal(17.42m, viewModel.Total());
    }

    [Fact]
    public void TotalEqualsSubtotalOfSeveralLinesGivenNoCode()
    {
        var viewModel = CreateViewModelWithSeveralLines();

        Assert.Equal(69.00m, viewModel.Subtotal());
        Assert.Equal(0m, viewModel.Discount());
        Assert.Equal(69.00m, viewModel.Total());
    }

    [Fact]
    public async Task ExcludesLineForDeletedCatalogItemFromSubtotalAndDiscount()
    {
        // New CatalogItems all have Id 0, so the line for catalog item 0 is still available
        // and the line for catalog item 1 has no catalog item: it was deleted.
        const int availableCatalogItemId = 0;
        const int deletedCatalogItemId = 1;
        var basket = new Basket("Test buyerId");
        basket.AddItem(availableCatalogItemId, 20.00m, 2);
        basket.AddItem(deletedCatalogItemId, 100.00m, 1);
        basket.ApplyPromoCode("SAVE15");

        var itemRepository = Substitute.For<IRepository<CatalogItem>>();
        itemRepository.ListAsync(Arg.Any<CatalogItemsSpecification>(), Arg.Any<CancellationToken>())
            .Returns([new CatalogItem(1, 1, "Still available", "Still available", 20.00m, "pic.png")]);
        var promoCodeService = Substitute.For<IPromoCodeService>();
        promoCodeService.Find("SAVE15").Returns(new PromoCodeLookup("SAVE15", PromoCodeStatus.Active, 15));
        var service = new BasketViewModelService(
            Substitute.For<IRepository<Basket>>(),
            itemRepository,
            Substitute.For<IUriComposer>(),
            Substitute.For<IBasketQueryService>(),
            promoCodeService);

        var viewModel = await service.Map(basket);

        Assert.Equal(40.00m, viewModel.Subtotal());
        Assert.Equal(6.00m, viewModel.Discount());
        Assert.Equal(34.00m, viewModel.Total());
    }

    private static BasketViewModel CreateViewModelWithSeveralLines() => new()
    {
        Items =
        [
            new BasketItemViewModel { Id = 1, CatalogItemId = 1, UnitPrice = 19.50m, Quantity = 1 },
            new BasketItemViewModel { Id = 2, CatalogItemId = 2, UnitPrice = 12.00m, Quantity = 2 },
            new BasketItemViewModel { Id = 3, CatalogItemId = 3, UnitPrice = 8.50m, Quantity = 3 },
        ]
    };

    private static void ApplyActiveCode(BasketViewModel viewModel, string code, decimal percentage)
    {
        viewModel.PromoCode = code;
        viewModel.PromoCodeStatus = PromoCodeStatus.Active;
        viewModel.DiscountPercentage = percentage;
    }
}

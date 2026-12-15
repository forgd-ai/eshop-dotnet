using Microsoft.eShopWeb.ApplicationCore.Services;

namespace Microsoft.eShopWeb.Web.Pages.Basket;

public class BasketViewModel
{
    public int Id { get; set; }
    public List<BasketItemViewModel> Items { get; set; } = new List<BasketItemViewModel>();
    public string? BuyerId { get; set; }
    public string? PromoCode { get; set; }
    public PromoCodeStatus? PromoCodeStatus { get; set; }
    public decimal DiscountPercentage { get; set; }

    // Stub: implementation pending (docs/promo/design.md, build step 3).
    public decimal Subtotal() => throw new NotImplementedException();

    // Stub: implementation pending (docs/promo/design.md, build step 3).
    public decimal Discount() => throw new NotImplementedException();

    public decimal Total()
    {
        return Math.Round(Items.Sum(x => x.UnitPrice * x.Quantity), 2);
    }
}

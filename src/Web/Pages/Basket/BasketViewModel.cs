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

    /// <summary>
    /// The sum of the lines. Lines whose catalog item was deleted are already left out of
    /// <see cref="Items"/> by <c>BasketViewModelService</c>, so they are not counted.
    /// </summary>
    public decimal Subtotal()
    {
        return Math.Round(Items.Sum(x => x.UnitPrice * x.Quantity), 2);
    }

    /// <summary>
    /// The discount from the basket's promo code, rounded half up to 2 decimals (D1).
    /// Zero when there is no code, or the code is expired or unknown.
    /// </summary>
    public decimal Discount()
    {
        if (PromoCodeStatus is not { } status) return 0m;

        return new PromoCodeLookup(PromoCode, status, DiscountPercentage).DiscountOn(Subtotal());
    }

    public decimal Total()
    {
        return Subtotal() - Discount();
    }
}

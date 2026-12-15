using System.Collections.Generic;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using Ardalis.Result;
using Microsoft.eShopWeb.ApplicationCore.Entities.BasketAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Specifications;

namespace Microsoft.eShopWeb.ApplicationCore.Services;

public class BasketService : IBasketService
{
    private readonly IRepository<Basket> _basketRepository;
    private readonly IAppLogger<BasketService> _logger;
    private readonly IPromoCodeService _promoCodeService;

    public BasketService(IRepository<Basket> basketRepository,
        IAppLogger<BasketService> logger,
        IPromoCodeService promoCodeService)
    {
        _basketRepository = basketRepository;
        _logger = logger;
        _promoCodeService = promoCodeService;
    }

    public async Task<Result> ApplyPromoCodeAsync(string buyerId, string code)
    {
        var basketSpec = new BasketWithItemsSpecification(buyerId);
        var basket = await _basketRepository.FirstOrDefaultAsync(basketSpec);
        if (basket == null) return Result.NotFound();

        var lookup = _promoCodeService.Find(code);
        if (lookup.Status != PromoCodeStatus.Active || lookup.Code == null)
        {
            var errorCode = lookup.Status == PromoCodeStatus.Expired ? nameof(PromoCodeStatus.Expired) : nameof(PromoCodeStatus.Unknown);
            var message = lookup.Status == PromoCodeStatus.Expired ? "The promo code has expired." : "The promo code is not recognised.";
            return Result.Invalid(new ValidationError
            {
                Identifier = nameof(code),
                ErrorMessage = message,
                ErrorCode = errorCode
            });
        }

        // Store the spelling from config, not what the shopper typed (D5).
        basket.ApplyPromoCode(lookup.Code);
        await _basketRepository.UpdateAsync(basket);
        return Result.Success();
    }

    public async Task<Basket> AddItemToBasket(string username, int catalogItemId, decimal price, int quantity = 1)
    {
        var basketSpec = new BasketWithItemsSpecification(username);
        var basket = await _basketRepository.FirstOrDefaultAsync(basketSpec);

        if (basket == null)
        {
            basket = new Basket(username);
            await _basketRepository.AddAsync(basket);
        }

        basket.AddItem(catalogItemId, price, quantity);

        await _basketRepository.UpdateAsync(basket);
        return basket;
    }

    public async Task DeleteBasketAsync(int basketId)
    {
        var basket = await _basketRepository.GetByIdAsync(basketId);
        Guard.Against.Null(basket, nameof(basket));
        await _basketRepository.DeleteAsync(basket);
    }

    public async Task<Result<Basket>> SetQuantities(int basketId, Dictionary<string, int> quantities)
    {
        var basketSpec = new BasketWithItemsSpecification(basketId);
        var basket = await _basketRepository.FirstOrDefaultAsync(basketSpec);
        if (basket == null) return Result<Basket>.NotFound();

        foreach (var item in basket.Items)
        {
            if (quantities.TryGetValue(item.Id.ToString(), out var quantity))
            {
                if (_logger != null) _logger.LogInformation("Updating quantity of item ID:{id} to {quantity}.", item.Id, quantity);
                item.SetQuantity(quantity);
            }
        }
        basket.RemoveEmptyItems();
        await _basketRepository.UpdateAsync(basket);
        return basket;
    }

    public async Task<Result<Basket>> RemoveItemsForCatalogItemsAsync(int basketId, IEnumerable<int> catalogItemIds)
    {
        var basketSpec = new BasketWithItemsSpecification(basketId);
        var basket = await _basketRepository.FirstOrDefaultAsync(basketSpec);
        if (basket == null) return Result<Basket>.NotFound();

        basket.RemoveItemsForCatalogItems(catalogItemIds);
        await _basketRepository.UpdateAsync(basket);
        return basket;
    }

    public async Task TransferBasketAsync(string anonymousId, string userName)
    {
        var anonymousBasketSpec = new BasketWithItemsSpecification(anonymousId);
        var anonymousBasket = await _basketRepository.FirstOrDefaultAsync(anonymousBasketSpec);
        if (anonymousBasket == null) return;
        var userBasketSpec = new BasketWithItemsSpecification(userName);
        var userBasket = await _basketRepository.FirstOrDefaultAsync(userBasketSpec);
        if (userBasket == null)
        {
            userBasket = new Basket(userName);
            await _basketRepository.AddAsync(userBasket);
        }
        foreach (var item in anonymousBasket.Items)
        {
            // Clamp rather than throw: an over-full merged line must not fail the user's login.
            userBasket.MergeItem(item.CatalogItemId, item.UnitPrice, item.Quantity);
        }
        // The anonymous basket's code was applied more recently, so it wins; with none,
        // the user basket keeps its own (D3).
        if (!string.IsNullOrWhiteSpace(anonymousBasket.PromoCode))
        {
            userBasket.ApplyPromoCode(anonymousBasket.PromoCode);
        }
        await _basketRepository.UpdateAsync(userBasket);
        await _basketRepository.DeleteAsync(anonymousBasket);
    }
}

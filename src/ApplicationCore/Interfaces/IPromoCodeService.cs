using Microsoft.eShopWeb.ApplicationCore.Services;

namespace Microsoft.eShopWeb.ApplicationCore.Interfaces;

public interface IPromoCodeService
{
    PromoCodeLookup Find(string? code);
}

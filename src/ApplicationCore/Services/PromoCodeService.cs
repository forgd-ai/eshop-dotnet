using System;
using System.Linq;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;

namespace Microsoft.eShopWeb.ApplicationCore.Services;

public enum PromoCodeStatus
{
    Active,
    Expired,
    Unknown
}

public record PromoCodeLookup(string? Code, PromoCodeStatus Status, decimal Percentage)
{
    /// <summary>
    /// The discount on <paramref name="subtotal"/>, rounded half up to 2 decimals (D1).
    /// Zero unless the code is <see cref="PromoCodeStatus.Active"/>.
    /// </summary>
    public decimal DiscountOn(decimal subtotal)
    {
        if (Status != PromoCodeStatus.Active) return 0m;

        // For the positive amounts a discount can have, AwayFromZero is half up.
        return Math.Round(subtotal * Percentage / 100, 2, MidpointRounding.AwayFromZero);
    }
}

public class PromoCodeService : IPromoCodeService
{
    private readonly PromoCodeSettings _settings;
    private readonly TimeProvider _timeProvider;

    public PromoCodeService(PromoCodeSettings settings, TimeProvider timeProvider)
    {
        _settings = settings;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Looks up <paramref name="code"/> in config, ignoring case and surrounding spaces (D5).
    /// A code is valid through the end of its expiry date in UTC (D4).
    /// </summary>
    public PromoCodeLookup Find(string? code)
    {
        var unknown = new PromoCodeLookup(null, PromoCodeStatus.Unknown, 0m);
        if (string.IsNullOrWhiteSpace(code)) return unknown;

        var trimmed = code.Trim();
        var definition = _settings.Codes.FirstOrDefault(c =>
            string.Equals(c.Code?.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
        if (definition == null) return unknown;

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var status = today <= definition.ExpiresOnUtc ? PromoCodeStatus.Active : PromoCodeStatus.Expired;

        return new PromoCodeLookup(definition.Code, status, definition.Percentage);
    }
}

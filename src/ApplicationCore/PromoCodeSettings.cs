using System;
using System.Collections.Generic;

namespace Microsoft.eShopWeb;

public class PromoCodeSettings
{
    public const string CONFIG_NAME = "PromoCodes";

    public List<PromoCodeDefinition> Codes { get; set; } = new();
}

public class PromoCodeDefinition
{
    public string Code { get; set; } = string.Empty;
    public decimal Percentage { get; set; }
    public DateOnly ExpiresOnUtc { get; set; }
}

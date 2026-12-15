namespace Microsoft.eShopWeb.UnitTests.Helpers;

/// <summary>
/// A <see cref="TimeProvider"/> that always reports the same UTC instant.
/// </summary>
public class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

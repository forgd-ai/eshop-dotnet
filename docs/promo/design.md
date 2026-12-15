# Design brief: basket promo codes

## Decisions from the user
- Codes live in `appsettings.json`. Each code has a percentage and an expiry date in UTC.
- Test codes:
  - `SAVE15`: 15%, expires 2030-12-31.
  - `OLD10`: 10%, expired 2025-01-01.
- The only condition on a code is its expiry date. A code applies to the whole basket.
- A basket holds one code at a time. Applying a new code replaces the old one.
- The basket stores only the code, so it survives a reload. The percentage is looked up from config every time the total is calculated, so an expired code gives no discount and is shown as expired.
- The discount is rounded to 2 decimals, then subtracted from the total.
- An unknown or expired code shows a message and changes nothing.
- Storefront only: no changes to PublicApi or the admin area.
- No migration. The lab uses the in-memory database, and `dotnet-ef` is not added.
- IntegrationTests and AppHostTests are not run.
- Carrying the discount into the order at checkout is out of scope.

## Rules
- **R1.** With `SAVE15` applied, the basket's discount is 15% of its subtotal, rounded to 2 decimals, and the total is the subtotal minus that discount.
- **R2.** The discount is rounded half up to 2 decimals before it is subtracted. Example: one .NET Bot Black Sweatshirt (19.50) with `SAVE15` gives 2.925, which rounds to a 2.93 discount and a 16.57 total, not 2.92 (see decision D1).
- **R3.** The subtotal leaves out lines whose catalog item was deleted, so the discount is calculated only on lines that are still available.
- **R4.** With no code on the basket, the total equals the subtotal, which is today's behaviour.
- **R5.** Applying an unknown or blank code shows the "not recognised" message and leaves the basket's stored code unchanged.
- **R6.** Applying an expired code (`OLD10`) shows the "expired" message and leaves the basket's stored code unchanged.
- **R7.** Applying a valid code replaces any code already on the basket, so the basket never holds more than one.
- **R8.** An applied code is still applied after the basket page is reloaded.
- **R9.** A stored code that has since expired gives a discount of 0, and the basket page shows it as expired.
- **R10.** A stored code that has been removed from config gives a discount of 0, and the basket page shows it as not recognised.
- **R11.** A code is valid through the end of its expiry date in UTC, and expired from 00:00 UTC the next day (see decision D4).
- **R12.** Codes are matched ignoring case and surrounding spaces, and the basket stores the code as it is spelled in config (see decision D5).
- **R13.** On login, if the anonymous basket has a code, that code replaces the user basket's code. If it has none, the user basket keeps its own (see decision D3).
- **R14.** The checkout page shows the same subtotal, discount and total as the basket page (see decision D2).

## Contract

### Where codes are configured
In `src/Web/appsettings.json`, bound to `PromoCodeSettings`:
```json
"PromoCodes": {
  "Codes": [
    { "Code": "SAVE15", "Percentage": 15, "ExpiresOnUtc": "2030-12-31" },
    { "Code": "OLD10",  "Percentage": 10, "ExpiresOnUtc": "2025-01-01" }
  ]
}
```

### ApplicationCore: new types
- `PromoCodeSettings` (`src/ApplicationCore/PromoCodeSettings.cs`)
  - Plain settings class, following the `CatalogSettings` pattern.
  - `const string CONFIG_NAME = "PromoCodes"`
  - `List<PromoCodeDefinition> Codes`
- `PromoCodeDefinition`
  - `string Code`
  - `decimal Percentage`
  - `DateOnly ExpiresOnUtc`
- `enum PromoCodeStatus`: `Active`, `Expired`, `Unknown`
- `record PromoCodeLookup(string? Code, PromoCodeStatus Status, decimal Percentage)`
  - `Code` is the spelling from config.
  - `decimal DiscountOn(decimal subtotal)` returns 0 unless the code is `Active`. Otherwise it returns `Math.Round(subtotal * Percentage / 100, 2, MidpointRounding.AwayFromZero)`. For the positive amounts a discount can have, `AwayFromZero` is half up (D1).
- `IPromoCodeService` (`Interfaces/IPromoCodeService.cs`)
  - `PromoCodeLookup Find(string? code)`
- `PromoCodeService` (`Services/PromoCodeService.cs`)
  - Takes `PromoCodeSettings` and `TimeProvider` (part of .NET itself, so no new package).

### ApplicationCore: `Basket`
- `string? PromoCode { get; private set; }`
- `void ApplyPromoCode(string code)`: guards against null or whitespace, and replaces any existing code.

### ApplicationCore: `IBasketService` / `BasketService`
- New method: `Task<Result> ApplyPromoCodeAsync(string buyerId, string code)`. It returns:
  - `Result.Success()` after the code is stored.
  - `Result.NotFound()` when the buyer has no basket.
  - `Result.Invalid(...)` with `ErrorCode` `"Unknown"` or `"Expired"` when the code isn't valid. Nothing is saved in that case.
- The constructor gains an `IPromoCodeService` parameter.
- `TransferBasketAsync` carries the anonymous basket's code over, per R13.

### Web: `IndexModel` (`Pages/Basket/Index.cshtml.cs`)
- New handler: `Task<IActionResult> OnPostApplyPromoCode(string? promoCode)`. It sets `StatusMessage` and redirects back to the page (post/redirect/get).
- New message constants:
  - `PromoCodeAppliedMessage`
  - `PromoCodeUnknownMessage`
  - `PromoCodeExpiredMessage`

### Web: `BasketViewModel`
These members support the contract above.
- New:
  - `string? PromoCode`
  - `PromoCodeStatus? PromoCodeStatus`
  - `decimal DiscountPercentage`
  - `decimal Subtotal()`: today's `Total()` calculation
  - `decimal Discount()`
- Changed: `Total()` becomes `Subtotal() - Discount()`.

## Tests

| Rule | Test | Project | File |
|---|---|---|---|
| R1, R4 | Discount and total, with several lines, with and without a code | UnitTests | `tests/UnitTests/Web/BasketViewModelTotals.cs` |
| R1, R2 | Applying SAVE15 to a basket holding one .NET Bot Black Sweatshirt shows a 2.93 discount and a 16.57 total | FunctionalTests | `tests/FunctionalTests/Web/Pages/Basket/PromoCodeTest.cs` |
| R2 | Half-up rounding at the midpoint: 19.50 × 15% = 2.925 gives 2.93, not 2.92 | UnitTests | `tests/UnitTests/ApplicationCore/Services/PromoCodeServiceTests/DiscountOn.cs` |
| R3 | A line for a deleted item is excluded from the subtotal and the discount | UnitTests | `tests/UnitTests/Web/BasketViewModelTotals.cs` |
| R5, R6 | Unknown, blank or expired code returns Invalid and the basket isn't updated | UnitTests | `tests/UnitTests/ApplicationCore/Services/BasketServiceTests/ApplyPromoCode.cs` |
| R5, R6 | The page shows the message and the stored code is unchanged (OLD10 and a made-up code) | FunctionalTests | `PromoCodeTest.cs` |
| R7 | A second valid code replaces the first | UnitTests | `tests/UnitTests/ApplicationCore/Entities/BasketTests/BasketApplyPromoCode.cs` |
| R8 | A GET after applying still shows the discount | FunctionalTests | `PromoCodeTest.cs` |
| R9, R10, R11, R12 | `Find`: expiry boundary, removed code, case and spaces | UnitTests | `tests/UnitTests/ApplicationCore/Services/PromoCodeServiceTests/Find.cs`, using a fixed `TimeProvider` test double in `tests/UnitTests/Helpers/FixedTimeProvider.cs` |
| R13 | Login transfer carries the code, replaces the user's code, or keeps the user's code | UnitTests | `tests/UnitTests/ApplicationCore/Services/BasketServiceTests/TransferBasket.cs` (extended) |
| R14 | The checkout page shows the same discount and total | FunctionalTests | `PromoCodeTest.cs` |

Existing tests whose `BasketService` constructor calls need updating:
- `tests/UnitTests/ApplicationCore/Services/BasketServiceTests/*`
- `tests/IntegrationTests/Repositories/BasketRepositoryTests/SetQuantities.cs`. This file only needs to compile; IntegrationTests is not run.

## Build order
Each step builds, passes UnitTests and FunctionalTests, and can be committed on its own.

1. **Code lookup.** Add `PromoCodeSettings`, `PromoCodeDefinition`, `PromoCodeStatus`, `PromoCodeLookup`, `IPromoCodeService` and `PromoCodeService`. Register them, with `TimeProvider.System`, in `ConfigureCoreServices`, and add the codes to `appsettings.json`. Tests: R2, R9–R12.
2. **The basket stores a code.**
   - Add `Basket.PromoCode` and `ApplyPromoCode`.
   - Add `IBasketService.ApplyPromoCodeAsync`, change the `BasketService` constructor and update the test call sites.
   - Carry the code in `TransferBasketAsync`.
   - Tests: R5–R7, R13.
3. **Totals.** Add the `BasketViewModel` members and have `BasketViewModelService` fill them from `IPromoCodeService`. Tests: R1, R3, R4.
4. **Pages.** Add the `IndexModel.OnPostApplyPromoCode` handler. Add the code form and the subtotal, discount and total lines to `Index.cshtml`, and the same lines to `Checkout.cshtml`. Functional tests: R1, R5, R6, R8, R14.

## Flagged concerns: decisions
**Decided by user** means the user chose it. **Default accepted** means it was my proposed default, which the user accepted without choosing otherwise.

- **D1. Rounding mode.** *Decided by user.*
  - Today's `BasketViewModel.Total()` uses `Math.Round` with its default, which rounds half to even.
  - Decision: round the discount half up, because shoppers and the finance team expect 2.925 to become 2.93, the way a till rounds.
  - The subtotal's existing rounding is unchanged (R2).
- **D2. The checkout page shows a discount the order doesn't get.** *Decided by user (kept my proposed default).*
  - `Order.Total()` is calculated from the order's items, and carrying the discount into the order is out of scope.
  - Decision: the checkout page shows the same discount as the basket page (R14).
  - Carrying the discount into the order is the first follow-up, and should be done before real use.
- **D3. Which code wins when baskets merge at login.** *Default accepted.*
  - The anonymous basket's code replaces the user's, because it was applied more recently (R13).
- **D4. What "expires 2030-12-31" means.** *Default accepted.*
  - The code is valid through the end of that UTC day (R11).
- **D5. Code matching.** *Default accepted.*
  - Matching ignores case and surrounding spaces, and the basket stores the spelling from config (R12).
- **D6. No `BasketConfiguration.cs` change.** *Decided by user.*
  - No migration is in scope, so the new column's max length is left to the migration follow-up.

## Scope check: files outside the test projects

| File | Named in Contract? | Why it's needed |
|---|---|---|
| `src/ApplicationCore/PromoCodeSettings.cs` (new, also holds `PromoCodeDefinition`) | Yes | |
| `src/ApplicationCore/Interfaces/IPromoCodeService.cs` (new) | Yes | |
| `src/ApplicationCore/Services/PromoCodeService.cs` (new, also holds `PromoCodeStatus` and `PromoCodeLookup`) | Yes | |
| `src/ApplicationCore/Entities/BasketAggregate/Basket.cs` | Yes | |
| `src/ApplicationCore/Interfaces/IBasketService.cs` | Yes | |
| `src/ApplicationCore/Services/BasketService.cs` | Yes | |
| `src/Web/Pages/Basket/Index.cshtml.cs` | Yes | |
| `src/Web/appsettings.json` | Yes (where codes are configured) | |
| `src/Web/Pages/Basket/BasketViewModel.cs` | Yes (Web section) | The total is calculated here today. |
| `src/Web/Services/BasketViewModelService.cs` | No | Fills the view model's code status and percentage, since the percentage is looked up each time. |
| `src/Web/Configuration/ConfigureCoreServices.cs` | No | Registers `PromoCodeSettings`, `TimeProvider.System` and `IPromoCodeService` with dependency injection. |
| `src/Web/Pages/Basket/Index.cshtml` | No | The code form and the discount lines. |
| `src/Web/Pages/Basket/Checkout.cshtml` | No | Shows the discount lines (D2). |

PublicApi, BlazorAdmin, the Order classes, `BasketConfiguration.cs` (D6) and the migrations are not touched.

## Out of scope
- Carrying the discount into `Order` at checkout.
- PublicApi and the admin area.
- EF migrations and `dotnet-ef`.
- Running IntegrationTests and AppHostTests.

## Follow-ups
- **From the review:** add `_BasketTotals.cshtml` (shared by the basket and checkout pages for R14) to the scope check, or inline it into both pages.
- **From the review:** add `docs/decisions/` records for D1 (rounding half up) and D2 (checkout shows a discount the order does not get).
- **Order discount (first follow-up, D2).** Carry the discount into `Order` so that `Order.Total()`, My Orders and Order Details match what the checkout page showed.
- **Migration.** Add an EF migration and snapshot change for `Basket.PromoCode`, including the column's max length in `BasketConfiguration` (D6). Until then, `IntegrationTests/Migrations/CatalogContextMigrations.MigratedSchemaMatchesTheSchemaBuiltFromTheModel` is expected to fail, and SQL Server runs (Aspire) will break on the missing column.
- **Startup validation.** Check the promo config at startup: percentage greater than 0 and at most 100, no duplicate codes, expiry date present.
- **Remove button.** Add a way to remove the applied code. Today a shopper can only replace it.
- **Clock in functional tests.** They use the real clock, so `SAVE15` stops working in them after 2030-12-31. Inject a fixed `TimeProvider` in `TestApplication`.
- **Docs.** Update the CLAUDE.md "Basket" section once this ships. Consider a `docs/decisions/` record for keeping codes in config.

## Verification (for the implementation, not this step)
After each build step:
- `dotnet build eShopOnWeb.slnx`
- `dotnet test --project tests/UnitTests/UnitTests.csproj`
- `dotnet test --project tests/FunctionalTests/FunctionalTests.csproj`
- `dotnet format eShopOnWeb.slnx --verify-no-changes`

Optionally, run Web with `--UseOnlyInMemoryDatabase=true` and try SAVE15 and OLD10 by hand.

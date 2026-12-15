# CLAUDE.md

Software acquisition rules for this lab are in `.claude/CLAUDE.md`. Read it before restoring, installing or pulling anything.

## Commands

The solution file is `eShopOnWeb.slnx`. Stop the running store before you build, or you will hit file-lock errors.

```bash
dotnet build eShopOnWeb.slnx
dotnet format eShopOnWeb.slnx --verify-no-changes
dotnet test --project tests/UnitTests/UnitTests.csproj
dotnet test --project tests/FunctionalTests/FunctionalTests.csproj
```

- `dotnet test` runs on Microsoft.Testing.Platform: it needs `--project` or `--solution`, not a positional path.
- A test project that runs zero tests exits with code 8, and CI fails on it on purpose. Do not add `--ignore-exit-code 8`.
- `IntegrationTests`, `AppHostTests` and `EndToEndTests` need containers or Playwright browsers, which this lab does not provide. `UnitTests` and `FunctionalTests` run with just the SDK.
- Tests use xUnit v3 and NSubstitute.
- `dotnet-ef` is not an approved acquisition here, so new migrations cannot be created in this lab.

## Conventions

- Data access goes through `IRepository<T>` / `IReadRepository<T>` with Ardalis.Specification classes in `ApplicationCore/Specifications/`, not ad-hoc LINQ in callers.
- Guard clauses use Ardalis.GuardClauses.
- All package versions live in `Directory.Packages.props`; `.csproj` files reference packages without versions.
- Follow `.editorconfig` (CI runs `dotnet format --verify-no-changes`).
- Architecture and behaviour decisions are recorded in `docs/decisions/`. Check it before changing anything it covers, and add a record there for new decisions of similar weight.

## Basket

- Any basket money total must leave out lines whose catalog item was deleted, as `BasketViewModel.Total()` does today (inference: the repo pins this only for the count and checkout, in the deleted-item tests).
- `Basket.TotalItems` and `BasketQueryService.CountTotalBasketItems` count quantities for the header badge, not money, so don't reuse them for a total.
- Unit prices must come from the catalog on the server, never from posted form fields (the commit history records the client-sent price as a fraud fix).
- `Basket.BuyerId` is either a username or an anonymous GUID from the `eShop` cookie, so read and write that cookie only through `BasketCookie`, which rejects non-GUID values and must stay `SameSite=Lax` per `docs/decisions/2026-11-19-cookie-samesite-policy.md`.
- Quantity rules live in `BasketItem` and are recorded only in tests and commit history: quantities stay between 0 and `BasketItem.MaxQuantity`, zero-quantity lines are removed, the login merge (`BasketService.TransferBasketAsync`) caps instead of throwing, and rows stored above the max before the cap existed must still load.
- No test checks the money total across several lines, so add one alongside any change to how the total is calculated (inference: a recommendation based on what the tests cover, not a rule the repo states).

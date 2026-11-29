# Source code

The ASP.NET Core MVC solution for Part 3 starts with the UC1 implementation: SaigonBite.Web (presentation),
SaigonBite.Business (services, pricing, state machine, payment strategies), SaigonBite.Data (EF Core),
SaigonBite.Tests (xUnit EP/BVA) and SaigonBite.E2E (Playwright, Tier 4).

## Run the UC1 demo

Use the .NET 8 SDK. The development demo creates a local SQLite database and seed accounts.
Run these commands from the repository root:

```bash
export ASPNETCORE_ENVIRONMENT=Development Demo__Seed=true
printf 'Demo password: '
read -rs Demo__Password
printf '\n'
export Demo__Password
dotnet run --project src/SaigonBite.Web --urls http://127.0.0.1:5080
```

Choose a password that meets the ASP.NET Core Identity rules. Use the same password
for the demo accounts `local`, `tourist`, `kitchen`, `shipper` and `admin`.
The demo estimates delivery distance from the selected area's center. For an isolated
session set `ConnectionStrings__Demo` to a separate SQLite file before starting the app.

For a SQL Server instance, set `ConnectionStrings__SaigonBite`. Set `Database__Initialize=true`
for the first run against an empty database. The app stores order lines, price snapshots,
payments and status history together in the order record. R1 apportions each included
order's final total across categories in proportion to the item subtotals, in whole VND.

## PayPal Developer sandbox

Configure `PayPal:ClientId`, `PayPal:Secret`, and `PayPal:VndPerUsd` with .NET user secrets
or environment variables with the corresponding double-underscore names. The order total
stays in VND and the sandbox charge is converted to USD at the configured rate.
Set `PayPal:PublicBaseUrl` to the app URL if the browser reaches the app through a proxy.
Use a sandbox buyer account to approve the payment.

## Tests

```bash
dotnet test src/SaigonBite.Tests
dotnet format src/SaigonBite.sln --verify-no-changes --no-restore
```

With the demo running, use a fresh demo database for the end-to-end run:

```bash
export SAIGONBITE_E2E_URL=http://127.0.0.1:5080
export SAIGONBITE_E2E_BROWSER=chrome
dotnet test src/SaigonBite.E2E -c Release --filter Category=E2E
```

The E2E runner needs the same `Demo__Password` as the app. To include the live PayPal test,
also set `SAIGONBITE_PAYPAL_BUYER` and `SAIGONBITE_PAYPAL_BUYER_PASSWORD` in the runner's environment.

The UC1 GitHub Actions check publishes the Release-build HTML report and Playwright
traces from its SQL Server LocalDB run. For a local run, set
`SAIGONBITE_E2E_ARTIFACTS` to an output directory to record traces.

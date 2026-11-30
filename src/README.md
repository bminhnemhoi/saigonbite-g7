# Source code

| Project | Layer | Contents |
|---|---|---|
| `SaigonBite.Web` | Presentation (MVC) | controllers, Razor views (Bootstrap 5), view models, cookie authentication with roles, EN/VI switch, `VnPayController` (return and IPN), DI registration, database setup on start |
| `SaigonBite.Business` | Business | `PricingService` (BR1–BR12), `OrderStateMachine` (BR15), payment strategies and resolver (BR13, BR14), VNPay Sandbox client and PayPal Orders v2 client (FR36), `OrderService` (UC1), `HubService` / `HubLoadService` (UC2), reports R1 and R2, dashboard (FR37), accounts (BR18), demo-data seeders |
| `SaigonBite.Data` | Data | EF Core Code First model, `SaigonBiteDbContext`, migration `InitialCreate` (SQL Server) |
| `../tests/SaigonBite.Tests` | – | xUnit on in-memory SQLite: EP/BVA pricing tests T-01…T-55 and PR-01…PR-07, state tests S-01…S-15 and SM-01…SM-07, payment and VNPay tests, Change Request CR-01…CR-04, hub, account and order-service tests |
| `../tests/SaigonBite.E2E` | – | Playwright for .NET (Microsoft Edge): E2E-01…E2E-08 |

Controllers only bind input and call one service; every rule lives in `SaigonBite.Business`.
How to build, run and test: see the [README](../README.md) at the repository root.

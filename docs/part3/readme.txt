SaigonBite G7 | Part 3 release candidate

GitHub repository
https://github.com/bminhnemhoi/saigonbite-g7
Release candidate tag: part3-rc1
https://github.com/bminhnemhoi/saigonbite-g7/releases/tag/part3-rc1

Deployed demo (Somee Free, ASP.NET Core 8 and SQL Server 2022 Express)
https://saigonbite-g7.somee.com/

Database setup
1. Install the .NET 8 SDK and make an empty Microsoft SQL Server database.
2. Set ConnectionStrings__SaigonBite to its SQL Server connection string
   in the application environment. Keep the connection string out of Git.
3. From the repository root, run:
   dotnet run --project src/SaigonBite.Web
4. At startup, the app applies EF Core migrations and populates the empty
   database with the demo catalogue, accounts and order history.
5. For a hosted demo, configure Seed__AdminPassword, Seed__StaffPassword,
   and Seed__CustomerPassword privately before the first startup.

Verification
Unit tests: dotnet test tests/SaigonBite.Tests
End-to-end: tests/run-e2e.ps1 on Windows with SQL Server and Microsoft Edge.
GitHub Actions: https://github.com/bminhnemhoi/saigonbite-g7/actions/workflows/part3.yml

PayPal is simulated on the current deployment. A live Sandbox test requires
configuring the team's PayPal Sandbox client ID and secret on the host.

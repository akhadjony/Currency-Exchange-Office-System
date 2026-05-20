# Lab-by-lab notes

This file maps each laboratory meeting to concrete deliverables in the
repository, so an evaluator can trace requirements to source.

## Lab 1 - Introduction to WCF and Web Services
* Service: `WCF-Service/CurrencyExchange.Service/Services/HelloService.cs`
* Contract: `WCF-Service/CurrencyExchange.Contracts/ServiceContracts/IHelloService.cs`
* Console client: `Client-Application/CurrencyExchange.ConsoleClient/Program.cs` (choice "1")
* Smoke test: see `README.md > Running the demo`. Sample output:

  ```
  > 1
  Your name: student
  Hello, student! Greetings from the Currency Exchange Office WCF service.
  Server time (UTC): 2026-05-20T15:29:11Z
  ```

## Labs 2-4 - Currency Exchange Rate Web Service
* Service: `CurrencyRatesService.GetCurrentRate(string)`
* NBP integration: `NbpApiClient.GetCurrentRateAsync` (table A)
* No authorization required (per requirement).
* Console client choice "2"; desktop client "Current Rates" page.

## Lab 5 - Project architecture and service design
* See `Documentation/ARCHITECTURE.md`.

## Lab 6 - Currency exchange logic
* See `ExchangeOfficeService.BuyCurrency` and `SellCurrency`.
* Spread is configurable in `appsettings.json -> ExchangeOffice`.

## Lab 7 - Integration with the NBP API
* `NbpApiClient` registered via `AddHttpClient<NbpApiClient>()`.
* Caching in `IMemoryCache` (TTL configurable).

## Lab 8 - Initial client application (WPF/desktop)
* Avalonia 11 (`net8.0` cross-platform) for the desktop GUI.
* MVVM with CommunityToolkit.Mvvm.
* Same `BasicHttpBinding` consumption as the console client.

## Lab 9 - User account management
* `ExchangeOfficeService.Register`, `Login`, `GetProfile`.
* PBKDF2-SHA256 password hashing in `PasswordHasher.cs`.
* Session token persisted in `Sessions` table.

## Lab 10 - Currency transaction implementation
* `ExchangeOfficeService.BuyCurrency` / `SellCurrency` are now backed by DB.

## Lab 11 - Database integration
* EF Core 8 + SQLite.
* `AppDbContext`, four entities.
* `Database.EnsureCreated()` runs on service start.

## Lab 12 - Storage of transactions and balances
* `Transactions` table, `Balances` table.
* `GetTransactionHistory(token)` returns the audit trail.

## Lab 13 - Historical exchange rates and reporting
* `CurrencyRatesService.GetHistoricalRates(code, from, to)`.
* Console-client choice "3"; desktop "Historical Rates" page.

## Lab 14 - Testing, debugging, and final improvements
* Console client exercises every operation against the live service.
* WSDL metadata exposed on `?wsdl` for external verification.

## Lab 15 - Project Presentation and Evaluation
* Run `dotnet run` in the service project, then start either the console
  client or the desktop client.
* The README's "Running the demo" section provides an end-to-end script.

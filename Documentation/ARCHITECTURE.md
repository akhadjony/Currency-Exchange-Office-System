# Architecture - Currency Exchange Office System

## Overview

The system simulates an online currency exchange office. It is composed of
three components communicating over SOAP/HTTP via the WCF programming model
(Windows Communication Foundation, implemented here through **CoreWCF** so the
solution works on .NET 8 and cross-platform).

```
+----------------------------+
| CurrencyExchange.WCF       |   <-- BasicHttpBinding (SOAP 1.1 / HTTP)
| Service (CoreWCF)          |
|                            |
|  +--------------------+    |
|  | HelloService       |    |   Lab 1 demo endpoint
|  +--------------------+    |
|  +--------------------+    |
|  | CurrencyRates      |    |   Labs 2-4, 13 (NBP API)
|  +--------------------+    |
|  +--------------------+    |
|  | ExchangeOffice     |    |   Labs 5-14 (users, trading)
|  +--------------------+    |
|        |          |        |
|        v          v        |
|  +--------+   +--------+   |
|  | EF Core|   | NBP    |   |
|  | SQLite |   | HTTP   |   |
|  +--------+   +--------+   |
+-----------|----------|-----+
            |          |
   +--------+          +--------+
   |  WCF clients               |
   | (Console + Desktop GUI)    |
   +----------------------------+
```

## Projects

| Project                              | Lab(s)        | Description |
|--------------------------------------|---------------|-------------|
| `WCF-Service/CurrencyExchange.Contracts` | All          | Shared service & data contracts (`[ServiceContract]`, `[DataContract]`) — referenced by service and both clients so they share types instead of using `svcutil`-generated proxies. |
| `WCF-Service/CurrencyExchange.Service`   | 1-14         | CoreWCF host running on Kestrel. Three services, BasicHttpBinding endpoints, WSDL metadata exposed. |
| `Client-Application/CurrencyExchange.ConsoleClient` | 1, 2-4, 13, 5-14 | A console app that exercises every operation. Acts as the Lab 1 client and as a smoke-test harness for later labs. |
| `Client-Application/CurrencyExchange.DesktopClient` | 8-14 | Avalonia desktop app (XAML + MVVM, WPF-compatible). Implements the suggested features: registration, login, top-up, rates, history, buy/sell, transactions. |
| `Database/*.sql`                      | 11-12         | SQLite schema mirroring the EF Core model. EF runs `EnsureCreated()` automatically; the SQL is provided for manual provisioning/documentation. |

## Communication

* Binding: `BasicHttpBinding` (SOAP 1.1 over HTTP).
* Transport: HTTP on port 5005 (configurable in `appsettings.json`).
* Service paths:
  * `/HelloService.svc`           - Lab 1 demo (no auth)
  * `/CurrencyRatesService.svc`   - Public, no auth (per Labs 2-4 requirement)
  * `/ExchangeOfficeService.svc`  - Token-based auth (server issues a session token on `Login`; client passes it in subsequent calls)
* WSDL: append `?wsdl` to any endpoint URL to obtain the contract description (so the service can be consumed by Visual Studio's "Add Service Reference" or `svcutil`).

## Persistence

* Engine: SQLite (file `currency-exchange.db`, created in the service's working directory on first start).
* ORM: Entity Framework Core 8.
* Tables: `Users`, `Balances`, `Transactions`, `Sessions`. Schema is created via `Database.EnsureCreated()` in `Program.cs`. The same shape is reproduced in `Database/schema.sql`.

## NBP integration (Lab 7)

* Endpoint: `https://api.nbp.pl/api/exchangerates/rates/A/{code}/?format=json` for current rates and `.../{code}/{from}/{to}/?format=json` for a date window (NBP limits ranges to 367 days).
* The `NbpApiClient` is registered as an `IHttpClientFactory`-managed typed client and caches results in `IMemoryCache` for `ExchangeOffice:RateCacheMinutes` (default 10 minutes) to avoid hammering NBP during rate-heavy UI sessions.
* The fallback list of supported codes (`USD, EUR, GBP, ...`) is hard-coded for offline use when NBP is unreachable.

## Trading logic (Lab 6)

* `BuyCurrency(token, code, amount)`:
  * Fetch NBP mid rate.
  * Apply `BuySpread` (default 1.5 %) -> `buyRate = mid * (1 + spread)`.
  * Compute `costPln = round(amount * buyRate, 2)`.
  * Atomically debit PLN balance and credit foreign-currency balance.
* `SellCurrency(token, code, amount)`:
  * Fetch NBP mid rate.
  * Apply `SellSpread` -> `sellRate = mid * (1 - spread)`.
  * Compute `proceedsPln = round(amount * sellRate, 2)`.
  * Debit foreign-currency balance, credit PLN.
* Each operation is logged in `Transactions` with the exact rate applied at the time so history is reproducible.

## Security note

This is a course project. Passwords are hashed with PBKDF2-SHA256 (100 000
iterations) and a per-user random 16-byte salt, but the transport is plain
HTTP (BasicHttpBinding). For a real deployment swap the binding for one with
transport security (HTTPS) and consider WS-Security for message-level auth.

## Lab traceability

| Lab | Implemented by |
|-----|----------------|
| 1   | `HelloService` + `ConsoleClient.Lab1Demo` + `HelloViewModel`/`HelloView` |
| 2-4 | `CurrencyRatesService.GetCurrentRate` / `GetCurrentRateInfo` + `NbpApiClient` |
| 5   | Project layout (this document) |
| 6   | `ExchangeOfficeService.BuyCurrency` / `SellCurrency` |
| 7   | `NbpApiClient` integration |
| 8   | `DesktopClient` MainWindow + Login view |
| 9   | `ExchangeOfficeService.Register` / `Login` / `GetProfile` |
| 10  | `ExchangeOfficeService.BuyCurrency` / `SellCurrency` (DB-backed) |
| 11  | `AppDbContext` + EF Core SQLite |
| 12  | `Transaction` entity, `GetTransactionHistory` |
| 13  | `CurrencyRatesService.GetHistoricalRates` + `HistoryRatesView` |
| 14  | Console-client + Desktop-client smoke tests against the live service |
| 15  | Submission: this repository |

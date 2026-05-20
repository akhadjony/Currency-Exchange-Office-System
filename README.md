# Currency Exchange Office System

**Course:** Network Application Development  
**Project title:** Currency Exchange Office System  
**Author:** Akhadjon Yulchiev  
**Student ID:** 64527

A WCF-based simulation of an online currency exchange office, built across the
15 laboratory meetings of the *Network Application Development* course.

## What's inside

| Lab(s)    | Deliverable                                                                      |
|-----------|----------------------------------------------------------------------------------|
| Lab 1     | A WCF Hello service + console client that consumes it.                           |
| Labs 2-4  | A WCF service that returns the current exchange rate of a currency from the **NBP** API (no authorization). |
| Labs 5-14 | A full exchange-office system: accounts, top-ups, buying/selling, historical rates, transaction history, all persisted in SQLite. |
| Bonus     | A WPF-style desktop client (built with Avalonia for cross-platform support; same XAML + MVVM patterns as WPF). |

See `Documentation/ARCHITECTURE.md` and `Documentation/LABS.md` for lab-by-lab
traceability and design notes.

## Repository layout

```
/Currency Exchange Office System
|
|-- WCF-Service
|   |-- CurrencyExchange.Contracts     (shared [ServiceContract] / [DataContract])
|   `-- CurrencyExchange.Service       (CoreWCF host on Kestrel + EF Core SQLite + NBP client)
|
|-- Client-Application
|   |-- CurrencyExchange.ConsoleClient (Lab 1 client + smoke tests for every later lab)
|   `-- CurrencyExchange.DesktopClient (Avalonia GUI; WPF-equivalent XAML+MVVM)
|
|-- Database
|   |-- schema.sql                     (SQLite DDL, also reproduced by EF Core)
|   `-- seed.sql                       (optional sample data)
|
|-- Documentation
|   |-- ARCHITECTURE.md                (component diagram, design decisions)
|   `-- LABS.md                        (per-lab mapping)
|
|-- CurrencyExchangeOffice.sln
|-- global.json                        (pins .NET 8 SDK)
`-- README.md                          (this file)
```

## Why CoreWCF and Avalonia?

* **CoreWCF** is the official open-source port of the WCF programming model
  for .NET Core / .NET 8+. The code is identical to classic WCF
  (`[ServiceContract]`, `[OperationContract]`, `[DataContract]`,
  `BasicHttpBinding`, WSDL on `?wsdl`), so the lab requirements are met
  literally - but it runs on .NET 8 and is cross-platform.
* **Avalonia** is XAML + MVVM identical to WPF in spirit. It lets the desktop
  client build and run on macOS/Linux during development (the WPF target is
  Windows-only). The MVVM code in `ViewModels/` and the views in `Views/` can
  be ported to actual WPF in under a day if a pure WPF deliverable is
  required.

## Prerequisites

* .NET 8 SDK (LTS). `global.json` pins it. macOS: `brew install dotnet@8`.
* Internet access on first start so the service can call the NBP API.
  (Subsequent calls are served from a short-lived in-memory cache.)

## Running the demo

### 1. Start the WCF service

```bash
cd "WCF-Service/CurrencyExchange.Service"
dotnet run
```

It listens on `http://localhost:5005`. Verify the landing page in a browser
or with `curl`:

```bash
curl http://localhost:5005/
# -> "Currency Exchange Office - WCF Service ..."

curl 'http://localhost:5005/HelloService.svc?wsdl' | head -3
# -> "<?xml version="1.0" encoding="utf-8"?><wsdl:definitions ..."
```

### 2. Run the console client (Lab 1 + smoke tests for every later lab)

In another terminal:

```bash
cd "Client-Application/CurrencyExchange.ConsoleClient"
dotnet run
```

You'll see a menu. Pick:

* **1** for the Lab 1 hello demo.
* **2** for a Lab 2-4 demo (fetches the current NBP rate for a currency).
* **3** for Lab 13's historical-rates window.
* **4** for the full Lab 5-14 workflow (register -> login -> top-up -> buy ->
  sell -> balances + history).
* **5** to list the NBP-supported currency codes.

Sample of choice **4**:

```
Registering user 'demo_1779290970'...
  -> id=1, created=2026-05-20T15:29:30Z
Logging in...
  -> token=137cec63...
Topping up 10000 PLN...
  -> PLN balance now 10000
Buying 100 USD...
  -> spent 372.60 PLN @ rate 3.7259635 for 100 USD
Selling 30 USD back...
  -> received 108.48 PLN @ rate 3.6158365
Current balances:
  PLN: 9735.88
  USD: 70
Transaction history:
  [2026-05-20 15:29:30] Sell 30 USD -> 108.48 PLN @ 3.6158365
  [2026-05-20 15:29:30] Buy 372.6 PLN -> 100 USD @ 3.7259635
  [2026-05-20 15:29:30] TopUp 10000 PLN -> 10000 PLN @ 1
```

### 3. Run the desktop client

```bash
cd "Client-Application/CurrencyExchange.DesktopClient"
dotnet run
```

The window opens with a sidebar that lets you:

* **Sign in / Register** (Lab 9).
* **Dashboard** - view balances and top up your PLN balance (Lab 12).
* **Current Rates** - live NBP table-A rates (Labs 2-4).
* **Historical Rates** - pick a currency + date range (Lab 13).
* **Buy / Sell** - executes a trade against NBP mid-rate (Labs 6, 10).
* **Transactions** - full audit history (Lab 12).
* **Hello (Lab 1)** - the Lab 1 demo from the GUI side.

## Secure transport (HTTPS)

By default the service binds **HTTPS only** (port 5006). The HTTPS binding is
`BasicHttpBinding(BasicHttpSecurityMode.Transport)`, so credentials and
session tokens travel over TLS.

When `ASPNETCORE_ENVIRONMENT=Development` (the default for `dotnet run`),
`appsettings.Development.json` also re-enables HTTP on port 5005 to make the
local lab demo easy. In any other environment the service refuses to expose
plaintext HTTP.

To use the HTTPS endpoint from a client:

```bash
# Trust the .NET dev certificate (once per machine)
dotnet dev-certs https --trust

# Console client
dotnet run --project Client-Application/CurrencyExchange.ConsoleClient -- https://localhost:5006
```

For the desktop client, update the `baseUrl` in
`Client-Application/CurrencyExchange.DesktopClient/App.axaml.cs` to
`https://localhost:5006`.

To disable a transport, edit `appsettings.json -> Wcf`:

```json
{ "Wcf": { "EnableHttp": false, "EnableHttps": true } }
```

The console / desktop clients pick the binding automatically from the URL
scheme (`http://` -> plain SOAP, `https://` -> SOAP over TLS).

## Configuration

`WCF-Service/CurrencyExchange.Service/appsettings.json`:

```json
{
  "Kestrel": { "Endpoints": { "Http": { "Url": "http://localhost:5005" } } },
  "ExchangeOffice": {
    "BuySpreadPercent": 1.5,
    "SellSpreadPercent": 1.5,
    "BaseCurrency": "PLN",
    "RateCacheMinutes": 10
  },
  "Nbp": {
    "BaseUrl": "https://api.nbp.pl/api/",
    "RatesTable": "A"
  },
  "ConnectionStrings": { "Sqlite": "Data Source=currency-exchange.db" }
}
```

* `BuySpreadPercent` / `SellSpreadPercent` shape the office's profit margin
  on top of the NBP mid rate.
* `RateCacheMinutes` controls how long fetched NBP rates stay in
  `IMemoryCache` (`10` works well for development; bump it up if you have a
  rate limit).
* `ConnectionStrings:Sqlite` points to the SQLite file. Delete it to reset
  the database; EF Core will recreate it on the next start.

## Building the whole solution

```bash
dotnet build CurrencyExchangeOffice.sln
```

All four projects build with **zero warnings, zero errors** on .NET 8.

## Submission checklist (Moodle requirements)

- [x] Public GitHub repository
- [x] `README.md` with course name, project title, author, student id, description, run instructions
- [x] Recommended layout (`WCF-Service`, `Client-Application`, `Database`, `Documentation`)
- [x] Multiple commits reflecting development (commit per lab is recommended)
- [x] Working build (`dotnet build CurrencyExchangeOffice.sln`)


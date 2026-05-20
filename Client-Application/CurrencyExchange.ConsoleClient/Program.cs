using System.ServiceModel;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.Contracts.ServiceContracts;

// Console client for the Currency Exchange Office WCF service.
// Demonstrates Lab 1 (Hello) + Labs 2-4 (NBP rate lookup) + Labs 5-14 (full workflow).

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5005";
Console.WriteLine($"Currency Exchange Office - Console Client");
Console.WriteLine($"Service base URL: {baseUrl}");
Console.WriteLine();

// Pick TLS binding when the URL says so - credentials + session tokens
// travel encrypted on https://, plaintext on http:// (lab default).
var useHttps = baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
var binding = useHttps
    ? new BasicHttpBinding(BasicHttpSecurityMode.Transport)
    : new BasicHttpBinding();
binding.MaxReceivedMessageSize = 4 * 1024 * 1024;
binding.OpenTimeout = TimeSpan.FromSeconds(15);
binding.SendTimeout = TimeSpan.FromSeconds(30);
binding.ReceiveTimeout = TimeSpan.FromSeconds(30);

while (true)
{
    Console.WriteLine("Choose an action:");
    Console.WriteLine("  1) Lab 1 demo - SayHello / GetServerTime");
    Console.WriteLine("  2) Lab 2-4 demo - GetCurrentRate for a currency");
    Console.WriteLine("  3) Lab 13 demo - Historical rates window");
    Console.WriteLine("  4) Lab 5-14 demo - Full workflow (register, top-up, buy, sell, history)");
    Console.WriteLine("  5) Show supported currency codes");
    Console.WriteLine("  q) Quit");
    Console.Write("> ");
    var pick = Console.ReadLine()?.Trim().ToLowerInvariant();
    Console.WriteLine();

    try
    {
        switch (pick)
        {
            case "1": await Lab1Demo(); break;
            case "2": await Lab234Demo(); break;
            case "3": await Lab13Demo(); break;
            case "4": await FullWorkflowDemo(); break;
            case "5": await ShowCurrencies(); break;
            case "q": case "quit": case "exit": return;
            default: Console.WriteLine("Unknown choice."); break;
        }
    }
    catch (FaultException<ServiceFault> fex)
    {
        Console.WriteLine($"Service fault [{fex.Detail.Code}]: {fex.Detail.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }

    Console.WriteLine();
}

// -------------------- Lab 1 --------------------
async Task Lab1Demo()
{
    var f = new ChannelFactory<IHelloService>(binding, new EndpointAddress($"{baseUrl}/HelloService.svc"));
    var c = f.CreateChannel();
    Console.Write("Your name: ");
    var name = Console.ReadLine();
    Console.WriteLine(await c.SayHelloAsync(name ?? "student"));
    Console.WriteLine($"Server time (UTC): {await c.GetServerTimeAsync()}");
    ((IClientChannel)c).Close();
}

// -------------------- Labs 2-4 --------------------
async Task Lab234Demo()
{
    var f = new ChannelFactory<ICurrencyRatesService>(binding, new EndpointAddress($"{baseUrl}/CurrencyRatesService.svc"));
    var c = f.CreateChannel();
    Console.Write("Currency code (e.g. USD, EUR, GBP): ");
    var code = (Console.ReadLine() ?? "USD").Trim();
    var rate = await c.GetCurrentRateAsync(code);
    var info = await c.GetCurrentRateInfoAsync(code);
    Console.WriteLine($"  1 {code} = {rate} PLN");
    Console.WriteLine($"  Source: NBP table {info.TableNumber} effective {info.EffectiveDate:yyyy-MM-dd} ({info.CurrencyName})");
    ((IClientChannel)c).Close();
}

// -------------------- Lab 13 --------------------
async Task Lab13Demo()
{
    var f = new ChannelFactory<ICurrencyRatesService>(binding, new EndpointAddress($"{baseUrl}/CurrencyRatesService.svc"));
    var c = f.CreateChannel();
    Console.Write("Currency code: ");
    var code = (Console.ReadLine() ?? "USD").Trim();
    Console.Write("From (yyyy-MM-dd, default 30 days ago): ");
    var fromStr = Console.ReadLine();
    Console.Write("To (yyyy-MM-dd, default today): ");
    var toStr = Console.ReadLine();
    var from = string.IsNullOrWhiteSpace(fromStr) ? DateTime.UtcNow.Date.AddDays(-30) : DateTime.Parse(fromStr);
    var to = string.IsNullOrWhiteSpace(toStr) ? DateTime.UtcNow.Date : DateTime.Parse(toStr);
    var rates = await c.GetHistoricalRatesAsync(code, from, to);
    Console.WriteLine($"  {rates.Length} entries:");
    foreach (var r in rates.Take(15))
        Console.WriteLine($"    {r.EffectiveDate:yyyy-MM-dd}  table {r.TableNumber}  mid={r.MidRate}");
    if (rates.Length > 15) Console.WriteLine($"    ... and {rates.Length - 15} more");
    ((IClientChannel)c).Close();
}

// -------------------- Labs 5-14 (full workflow) --------------------
async Task FullWorkflowDemo()
{
    var f = new ChannelFactory<IExchangeOfficeService>(binding, new EndpointAddress($"{baseUrl}/ExchangeOfficeService.svc"));
    var c = f.CreateChannel();

    var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var username = $"demo_{ts}";
    var password = "P@ssword1";
    var email = $"{username}@example.com";

    Console.WriteLine($"Registering user '{username}'...");
    var user = await c.RegisterAsync(username, password, email);
    Console.WriteLine($"  -> id={user.Id}, created={user.CreatedAt:o}");

    Console.WriteLine("Logging in...");
    var login = await c.LoginAsync(username, password);
    if (!login.Success) { Console.WriteLine($"  login failed: {login.Message}"); return; }
    Console.WriteLine($"  -> token={login.Token.Substring(0, 8)}...");

    Console.WriteLine("Topping up 10000 PLN...");
    var bal = await c.TopUpAsync(login.Token, 10_000m);
    Console.WriteLine($"  -> {bal.CurrencyCode} balance now {bal.Amount}");

    Console.WriteLine("Buying 100 USD...");
    var buy = await c.BuyCurrencyAsync(login.Token, "USD", 100m);
    Console.WriteLine($"  -> spent {buy.SourceAmount} {buy.SourceCurrency} @ rate {buy.RateApplied} for {buy.TargetAmount} {buy.TargetCurrency}");

    Console.WriteLine("Selling 30 USD back...");
    var sell = await c.SellCurrencyAsync(login.Token, "USD", 30m);
    Console.WriteLine($"  -> received {sell.TargetAmount} {sell.TargetCurrency} @ rate {sell.RateApplied}");

    Console.WriteLine("Current balances:");
    foreach (var b in await c.GetBalancesAsync(login.Token))
        Console.WriteLine($"  {b.CurrencyCode}: {b.Amount}");

    Console.WriteLine("Transaction history:");
    foreach (var t in await c.GetTransactionHistoryAsync(login.Token))
        Console.WriteLine($"  [{t.ExecutedAt:yyyy-MM-dd HH:mm:ss}] {t.Type} {t.SourceAmount} {t.SourceCurrency} -> {t.TargetAmount} {t.TargetCurrency} @ {t.RateApplied}");

    ((IClientChannel)c).Close();
}

async Task ShowCurrencies()
{
    var f = new ChannelFactory<ICurrencyRatesService>(binding, new EndpointAddress($"{baseUrl}/CurrencyRatesService.svc"));
    var c = f.CreateChannel();
    var codes = await c.GetSupportedCurrenciesAsync();
    Console.WriteLine($"Supported currencies ({codes.Length}):");
    Console.WriteLine(string.Join(", ", codes));
    ((IClientChannel)c).Close();
}

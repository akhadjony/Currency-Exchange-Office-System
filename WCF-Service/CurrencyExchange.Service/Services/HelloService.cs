using CoreWCF;
using CurrencyExchange.Contracts.ServiceContracts;

namespace CurrencyExchange.Service.Services;

// Lab 1 — demonstrates a minimal WCF service operation consumed by the console client.
[ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall)]
public class HelloService : IHelloService
{
    public Task<string> SayHelloAsync(string name)
    {
        var safe = string.IsNullOrWhiteSpace(name) ? "world" : name.Trim();
        return Task.FromResult($"Hello, {safe}! Greetings from the Currency Exchange Office WCF service.");
    }

    public Task<string> GetServerTimeAsync()
        => Task.FromResult(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"));
}

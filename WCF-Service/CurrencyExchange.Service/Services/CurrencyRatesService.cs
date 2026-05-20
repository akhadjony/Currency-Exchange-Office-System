using CoreWCF;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.Contracts.ServiceContracts;

namespace CurrencyExchange.Service.Services;

// Labs 2-4 + Lab 13. No authorization (per Lab 2-4 requirement).
[ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, ConcurrencyMode = ConcurrencyMode.Multiple)]
public class CurrencyRatesService : ICurrencyRatesService
{
    private readonly NbpApiClient _nbp;
    private readonly ILogger<CurrencyRatesService> _log;

    public CurrencyRatesService(NbpApiClient nbp, ILogger<CurrencyRatesService> log)
    {
        _nbp = nbp;
        _log = log;
    }

    // Lab 2-4: minimal signature — code in, rate out.
    public async Task<decimal> GetCurrentRateAsync(string currencyCode)
    {
        try
        {
            var info = await _nbp.GetCurrentRateAsync(currencyCode);
            return info.MidRate;
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "GetCurrentRate failed for {Code}", currencyCode);
            throw Fault("NBP_LOOKUP_FAILED", ex.Message);
        }
    }

    public async Task<RateInfo> GetCurrentRateInfoAsync(string currencyCode)
    {
        try
        {
            return await _nbp.GetCurrentRateAsync(currencyCode);
        }
        catch (Exception ex)
        {
            throw Fault("NBP_LOOKUP_FAILED", ex.Message);
        }
    }

    // Concurrency limit when fanning out to NBP - keeps us well under the
    // hosted API's rate limits and avoids socket pressure on the client side.
    private const int MaxConcurrentRateLookups = 4;

    public async Task<RateInfo[]> GetCurrentRatesAsync(string[] currencyCodes)
    {
        if (currencyCodes is null || currencyCodes.Length == 0)
            return Array.Empty<RateInfo>();

        var unique = currencyCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        using var gate = new SemaphoreSlim(MaxConcurrentRateLookups, MaxConcurrentRateLookups);
        try
        {
            var tasks = unique.Select(async c =>
            {
                await gate.WaitAsync();
                try { return await _nbp.GetCurrentRateAsync(c); }
                finally { gate.Release(); }
            });
            return await Task.WhenAll(tasks);
        }
        catch (Exception ex)
        {
            throw Fault("NBP_LOOKUP_FAILED", ex.Message);
        }
    }

    public async Task<RateInfo[]> GetHistoricalRatesAsync(string currencyCode, DateTime from, DateTime to)
    {
        try
        {
            return await _nbp.GetHistoricalRatesAsync(currencyCode, from, to);
        }
        catch (Exception ex)
        {
            throw Fault("NBP_LOOKUP_FAILED", ex.Message);
        }
    }

    public async Task<string[]> GetSupportedCurrenciesAsync()
    {
        try
        {
            return await _nbp.GetSupportedCodesAsync();
        }
        catch
        {
            return new[] { "USD", "EUR", "GBP", "CHF", "JPY", "NOK", "SEK", "CZK", "DKK", "CAD" };
        }
    }

    private static FaultException<ServiceFault> Fault(string code, string message)
        => new(new ServiceFault { Code = code, Message = message }, new FaultReason(message));
}

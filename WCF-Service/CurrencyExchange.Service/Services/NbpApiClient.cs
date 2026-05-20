using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CurrencyExchange.Contracts.DataContracts;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CurrencyExchange.Service.Services;

public sealed class NbpOptions
{
    public string BaseUrl { get; set; } = "https://api.nbp.pl/api/";
    public string RatesTable { get; set; } = "A";
}

public sealed class ExchangeOfficeOptions
{
    public decimal BuySpreadPercent { get; set; } = 1.5m;
    public decimal SellSpreadPercent { get; set; } = 1.5m;
    public string BaseCurrency { get; set; } = "PLN";
    public int RateCacheMinutes { get; set; } = 10;
}

// Thin HTTP client over http://api.nbp.pl. Used by Labs 2-4 (current rate)
// and Lab 13 (historical rate window). Rates are cached briefly so a burst
// of UI calls doesn't hammer NBP.
public class NbpApiClient
{
    private readonly HttpClient _http;
    private readonly NbpOptions _opts;
    private readonly IMemoryCache _cache;
    private readonly ILogger<NbpApiClient> _log;
    private readonly TimeSpan _cacheTtl;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public NbpApiClient(
        HttpClient http,
        IOptions<NbpOptions> opts,
        IOptions<ExchangeOfficeOptions> exOpts,
        IMemoryCache cache,
        ILogger<NbpApiClient> log)
    {
        _http = http;
        _opts = opts.Value;
        _cache = cache;
        _log = log;
        _cacheTtl = TimeSpan.FromMinutes(Math.Max(1, exOpts.Value.RateCacheMinutes));

        if (_http.BaseAddress == null)
            _http.BaseAddress = new Uri(_opts.BaseUrl);
    }

    public async Task<RateInfo> GetCurrentRateAsync(string currencyCode, CancellationToken ct = default)
    {
        currencyCode = NormalizeCode(currencyCode);
        var cacheKey = $"rate:{currencyCode}";
        if (_cache.TryGetValue(cacheKey, out RateInfo? cached) && cached is not null)
            return cached;

        var url = $"exchangerates/rates/{_opts.RatesTable}/{currencyCode}/?format=json";
        var dto = await GetJsonAsync<NbpRateResponse>(url, ct);
        var rate = MapSingle(dto);
        _cache.Set(cacheKey, rate, _cacheTtl);
        return rate;
    }

    public async Task<RateInfo[]> GetHistoricalRatesAsync(string currencyCode, DateTime from, DateTime to, CancellationToken ct = default)
    {
        currencyCode = NormalizeCode(currencyCode);
        if (from > to) (from, to) = (to, from);
        // NBP enforces <= 367 days per call.
        if ((to - from).TotalDays > 367)
            throw new ArgumentException("Date range cannot exceed 367 days.");

        var url = $"exchangerates/rates/{_opts.RatesTable}/{currencyCode}/{from:yyyy-MM-dd}/{to:yyyy-MM-dd}/?format=json";
        var dto = await GetJsonAsync<NbpRateResponse>(url, ct);
        return dto.Rates.Select(r => new RateInfo
        {
            CurrencyCode = dto.Code,
            CurrencyName = dto.Currency,
            MidRate = r.Mid,
            EffectiveDate = r.EffectiveDate,
            TableNumber = r.No
        }).ToArray();
    }

    public async Task<string[]> GetSupportedCodesAsync(CancellationToken ct = default)
    {
        const string cacheKey = "supported-codes";
        if (_cache.TryGetValue(cacheKey, out string[]? cached) && cached is not null)
            return cached;

        var url = $"exchangerates/tables/{_opts.RatesTable}/?format=json";
        var tables = await GetJsonAsync<NbpTableResponse[]>(url, ct);
        var codes = tables.FirstOrDefault()?.Rates.Select(r => r.Code).ToArray() ?? Array.Empty<string>();
        _cache.Set(cacheKey, codes, TimeSpan.FromHours(6));
        return codes;
    }

    private async Task<T> GetJsonAsync<T>(string relativeUrl, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync(relativeUrl, ct);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException("Currency code or date range not found in NBP database.");
            resp.EnsureSuccessStatusCode();
            var data = await resp.Content.ReadFromJsonAsync<T>(JsonOpts, ct);
            return data ?? throw new InvalidOperationException("Empty NBP response.");
        }
        catch (HttpRequestException ex)
        {
            _log.LogError(ex, "NBP request failed: {Url}", relativeUrl);
            throw new InvalidOperationException("Could not reach the NBP API.", ex);
        }
    }

    private static RateInfo MapSingle(NbpRateResponse dto)
    {
        var r = dto.Rates.FirstOrDefault() ?? throw new InvalidOperationException("No rates in response.");
        return new RateInfo
        {
            CurrencyCode = dto.Code,
            CurrencyName = dto.Currency,
            MidRate = r.Mid,
            EffectiveDate = r.EffectiveDate,
            TableNumber = r.No
        };
    }

    private static string NormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Currency code is required.", nameof(code));
        return code.Trim().ToUpperInvariant();
    }

    // ---- DTOs matching the NBP JSON envelope ------------------------------
    private sealed class NbpRateResponse
    {
        public string Table { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public List<NbpRateEntry> Rates { get; set; } = new();
    }

    private sealed class NbpRateEntry
    {
        public string No { get; set; } = string.Empty;
        public DateTime EffectiveDate { get; set; }
        public decimal Mid { get; set; }
    }

    private sealed class NbpTableResponse
    {
        public string Table { get; set; } = string.Empty;
        public string No { get; set; } = string.Empty;
        public DateTime EffectiveDate { get; set; }
        public List<NbpTableRate> Rates { get; set; } = new();
    }

    private sealed class NbpTableRate
    {
        public string Currency { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public decimal Mid { get; set; }
    }
}

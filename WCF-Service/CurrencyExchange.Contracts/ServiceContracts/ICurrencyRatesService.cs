using System;
using System.ServiceModel;
using System.Threading.Tasks;
using CurrencyExchange.Contracts.DataContracts;

namespace CurrencyExchange.Contracts.ServiceContracts;

// Labs 2-4 — currency rates from NBP. Labs 7 + 13 extend with historical lookups.
[ServiceContract(Namespace = "http://currency-exchange.univer/services")]
public interface ICurrencyRatesService
{
    // Lab 2-4: accepts an ISO 4217 code, returns the current NBP mid rate.
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<decimal> GetCurrentRateAsync(string currencyCode);

    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<RateInfo> GetCurrentRateInfoAsync(string currencyCode);

    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<RateInfo[]> GetCurrentRatesAsync(string[] currencyCodes);

    // Lab 13 — historical rates over a date window (max 367 days per NBP API).
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<RateInfo[]> GetHistoricalRatesAsync(string currencyCode, DateTime from, DateTime to);

    [OperationContract]
    Task<string[]> GetSupportedCurrenciesAsync();
}

using System.ServiceModel;
using System.Threading.Tasks;
using CurrencyExchange.Contracts.DataContracts;

namespace CurrencyExchange.Contracts.ServiceContracts;

// Labs 5-14 — the exchange office: accounts, balances, top-ups, buy/sell, history.
[ServiceContract(Namespace = "http://currency-exchange.univer/services")]
public interface IExchangeOfficeService
{
    // ---- Account management (Lab 9) ----------------------------------------
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<UserInfo> RegisterAsync(string username, string password, string email);

    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<LoginResult> LoginAsync(string username, string password);

    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<UserInfo> GetProfileAsync(string token);

    // ---- Balances + top-up (Labs 9-12) -------------------------------------
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<BalanceInfo[]> GetBalancesAsync(string token);

    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<BalanceInfo> TopUpAsync(string token, decimal amountPln);

    // ---- Trading (Labs 6, 10, 12) ------------------------------------------
    // BuyCurrencyAsync: spend PLN to receive `amount` of foreign currency.
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<TransactionInfo> BuyCurrencyAsync(string token, string currencyCode, decimal amount);

    // SellCurrencyAsync: give up `amount` of foreign currency, receive PLN.
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<TransactionInfo> SellCurrencyAsync(string token, string currencyCode, decimal amount);

    // ---- History (Lab 12-13) -----------------------------------------------
    [OperationContract]
    [FaultContract(typeof(ServiceFault))]
    Task<TransactionInfo[]> GetTransactionHistoryAsync(string token);
}

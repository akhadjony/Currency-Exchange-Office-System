using System.Runtime.Serialization;

namespace CurrencyExchange.Contracts.DataContracts;

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public class BalanceInfo
{
    [DataMember(Order = 1)]
    public string CurrencyCode { get; set; } = string.Empty;

    [DataMember(Order = 2)]
    public decimal Amount { get; set; }
}

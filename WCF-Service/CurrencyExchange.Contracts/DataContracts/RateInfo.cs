using System;
using System.Runtime.Serialization;

namespace CurrencyExchange.Contracts.DataContracts;

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public class RateInfo
{
    [DataMember(Order = 1)]
    public string CurrencyCode { get; set; } = string.Empty;

    [DataMember(Order = 2)]
    public string CurrencyName { get; set; } = string.Empty;

    [DataMember(Order = 3)]
    public decimal MidRate { get; set; }

    [DataMember(Order = 4)]
    public DateTime EffectiveDate { get; set; }

    [DataMember(Order = 5)]
    public string TableNumber { get; set; } = string.Empty;
}

using System;
using System.Runtime.Serialization;

namespace CurrencyExchange.Contracts.DataContracts;

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public enum TransactionType
{
    [EnumMember] TopUp = 0,
    [EnumMember] Buy = 1,
    [EnumMember] Sell = 2,
}

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public class TransactionInfo
{
    [DataMember(Order = 1)]
    public int Id { get; set; }

    [DataMember(Order = 2)]
    public TransactionType Type { get; set; }

    [DataMember(Order = 3)]
    public string SourceCurrency { get; set; } = string.Empty;

    [DataMember(Order = 4)]
    public string TargetCurrency { get; set; } = string.Empty;

    [DataMember(Order = 5)]
    public decimal SourceAmount { get; set; }

    [DataMember(Order = 6)]
    public decimal TargetAmount { get; set; }

    [DataMember(Order = 7)]
    public decimal RateApplied { get; set; }

    [DataMember(Order = 8)]
    public DateTime ExecutedAt { get; set; }
}

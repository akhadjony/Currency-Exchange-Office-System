using System.Runtime.Serialization;

namespace CurrencyExchange.Contracts.DataContracts;

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public class ServiceFault
{
    [DataMember(Order = 1)]
    public string Code { get; set; } = string.Empty;

    [DataMember(Order = 2)]
    public string Message { get; set; } = string.Empty;
}

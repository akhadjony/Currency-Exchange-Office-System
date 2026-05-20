using System;
using System.Runtime.Serialization;

namespace CurrencyExchange.Contracts.DataContracts;

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public class UserInfo
{
    [DataMember(Order = 1)]
    public int Id { get; set; }

    [DataMember(Order = 2)]
    public string Username { get; set; } = string.Empty;

    [DataMember(Order = 3)]
    public string Email { get; set; } = string.Empty;

    [DataMember(Order = 4)]
    public DateTime CreatedAt { get; set; }
}

[DataContract(Namespace = "http://currency-exchange.univer/contracts")]
public class LoginResult
{
    [DataMember(Order = 1)]
    public bool Success { get; set; }

    [DataMember(Order = 2)]
    public int UserId { get; set; }

    [DataMember(Order = 3)]
    public string Username { get; set; } = string.Empty;

    [DataMember(Order = 4)]
    public string Token { get; set; } = string.Empty;

    [DataMember(Order = 5)]
    public string Message { get; set; } = string.Empty;
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CurrencyExchange.Service.Data.Entities;

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(64)]
    public string Username { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string PasswordSalt { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CurrencyBalance> Balances { get; set; } = new();
    public List<Transaction> Transactions { get; set; } = new();
}

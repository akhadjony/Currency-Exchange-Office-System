using System;
using System.ComponentModel.DataAnnotations;
using CurrencyExchange.Contracts.DataContracts;

namespace CurrencyExchange.Service.Data.Entities;

public class Transaction
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public TransactionType Type { get; set; }

    [Required, MaxLength(3)]
    public string SourceCurrency { get; set; } = string.Empty;

    [Required, MaxLength(3)]
    public string TargetCurrency { get; set; } = string.Empty;

    public decimal SourceAmount { get; set; }
    public decimal TargetAmount { get; set; }
    public decimal RateApplied { get; set; }

    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
}

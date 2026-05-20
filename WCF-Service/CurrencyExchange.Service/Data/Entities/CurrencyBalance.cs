using System.ComponentModel.DataAnnotations;

namespace CurrencyExchange.Service.Data.Entities;

public class CurrencyBalance
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    [Required, MaxLength(3)]
    public string CurrencyCode { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

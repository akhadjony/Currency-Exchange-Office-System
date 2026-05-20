using System;
using System.ComponentModel.DataAnnotations;

namespace CurrencyExchange.Service.Data.Entities;

// In-memory session is fine for the lab; persisting it keeps tokens valid across restarts.
public class Session
{
    [Key, MaxLength(64)]
    public string Token { get; set; } = string.Empty;

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(8);
}

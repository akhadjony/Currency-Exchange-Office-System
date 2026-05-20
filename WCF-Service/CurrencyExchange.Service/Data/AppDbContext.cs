using CurrencyExchange.Service.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CurrencyExchange.Service.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<CurrencyBalance> Balances => Set<CurrencyBalance>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        b.Entity<CurrencyBalance>()
            .HasIndex(x => new { x.UserId, x.CurrencyCode })
            .IsUnique();

        // SQLite has no native decimal; EF Core stores it as TEXT to preserve precision.
        b.Entity<CurrencyBalance>().Property(x => x.Amount).HasConversion<double>();
        b.Entity<Transaction>().Property(x => x.SourceAmount).HasConversion<double>();
        b.Entity<Transaction>().Property(x => x.TargetAmount).HasConversion<double>();
        b.Entity<Transaction>().Property(x => x.RateApplied).HasConversion<double>();

        b.Entity<Session>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

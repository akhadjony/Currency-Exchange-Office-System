using System.Security.Cryptography;
using CoreWCF;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.Contracts.ServiceContracts;
using CurrencyExchange.Service.Data;
using CurrencyExchange.Service.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CurrencyExchange.Service.Services;

[ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, ConcurrencyMode = ConcurrencyMode.Single)]
public class ExchangeOfficeService : IExchangeOfficeService
{
    private readonly AppDbContext _db;
    private readonly NbpApiClient _nbp;
    private readonly ExchangeOfficeOptions _opts;
    private readonly ILogger<ExchangeOfficeService> _log;

    public ExchangeOfficeService(
        AppDbContext db,
        NbpApiClient nbp,
        IOptions<ExchangeOfficeOptions> opts,
        ILogger<ExchangeOfficeService> log)
    {
        _db = db;
        _nbp = nbp;
        _opts = opts.Value;
        _log = log;
    }

    // ---- Account management ------------------------------------------------
    public async Task<UserInfo> RegisterAsync(string username, string password, string email)
    {
        username = (username ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
            throw Fault("INVALID_USERNAME", "Username must be at least 3 characters.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw Fault("WEAK_PASSWORD", "Password must be at least 6 characters.");
        if (!email.Contains('@'))
            throw Fault("INVALID_EMAIL", "Email looks invalid.");

        if (await _db.Users.AnyAsync(u => u.Username == username))
            throw Fault("USERNAME_TAKEN", "Username is already taken.");

        var (hash, salt) = PasswordHasher.Hash(password);
        var user = new User
        {
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            Email = email,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Users.Add(user);

        // Seed an empty PLN balance so the user has something to top-up against.
        _db.Balances.Add(new CurrencyBalance
        {
            User = user,
            CurrencyCode = _opts.BaseCurrency,
            Amount = 0m,
        });
        await _db.SaveChangesAsync();

        return new UserInfo
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
        };
    }

    public async Task<LoginResult> LoginAsync(string username, string password)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
        {
            return new LoginResult { Success = false, Message = "Invalid credentials." };
        }

        // Session tokens need to be unpredictable, not just unique - so use a
        // CSPRNG (256 bits of entropy, URL-safe base64) rather than a GUID.
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        _db.Sessions.Add(new Session
        {
            Token = token,
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(8),
        });
        await _db.SaveChangesAsync();

        return new LoginResult
        {
            Success = true,
            UserId = user.Id,
            Username = user.Username,
            Token = token,
            Message = "Welcome",
        };
    }

    public async Task<UserInfo> GetProfileAsync(string token)
    {
        var user = await ResolveUserAsync(token);
        return new UserInfo
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
        };
    }

    // ---- Balances + top-up -------------------------------------------------
    public async Task<BalanceInfo[]> GetBalancesAsync(string token)
    {
        var user = await ResolveUserAsync(token);
        return await _db.Balances
            .Where(b => b.UserId == user.Id)
            .OrderBy(b => b.CurrencyCode)
            .Select(b => new BalanceInfo { CurrencyCode = b.CurrencyCode, Amount = b.Amount })
            .ToArrayAsync();
    }

    public async Task<BalanceInfo> TopUpAsync(string token, decimal amountPln)
    {
        if (amountPln <= 0)
            throw Fault("INVALID_AMOUNT", "Top-up amount must be positive.");

        var user = await ResolveUserAsync(token);
        var bal = await EnsureBalanceAsync(user.Id, _opts.BaseCurrency);
        bal.Amount += amountPln;

        _db.Transactions.Add(new Transaction
        {
            UserId = user.Id,
            Type = TransactionType.TopUp,
            SourceCurrency = _opts.BaseCurrency,
            TargetCurrency = _opts.BaseCurrency,
            SourceAmount = amountPln,
            TargetAmount = amountPln,
            RateApplied = 1m,
            ExecutedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync();

        return new BalanceInfo { CurrencyCode = bal.CurrencyCode, Amount = bal.Amount };
    }

    // ---- Trading -----------------------------------------------------------
    public async Task<TransactionInfo> BuyCurrencyAsync(string token, string currencyCode, decimal amount)
    {
        if (amount <= 0) throw Fault("INVALID_AMOUNT", "Amount must be positive.");
        currencyCode = NormalizeCode(currencyCode);
        if (currencyCode == _opts.BaseCurrency)
            throw Fault("SAME_CURRENCY", "Cannot exchange the base currency for itself.");

        var user = await ResolveUserAsync(token);
        var mid = await FetchMidRateAsync(currencyCode);
        var buyRate = mid * (1m + _opts.BuySpreadPercent / 100m);
        var costPln = Math.Round(amount * buyRate, 2, MidpointRounding.AwayFromZero);

        var plnBalance = await EnsureBalanceAsync(user.Id, _opts.BaseCurrency);
        if (plnBalance.Amount < costPln)
            throw Fault("INSUFFICIENT_FUNDS", $"Need {costPln} {_opts.BaseCurrency} but only have {plnBalance.Amount}.");

        var fxBalance = await EnsureBalanceAsync(user.Id, currencyCode);
        plnBalance.Amount -= costPln;
        fxBalance.Amount += amount;

        var tx = new Transaction
        {
            UserId = user.Id,
            Type = TransactionType.Buy,
            SourceCurrency = _opts.BaseCurrency,
            TargetCurrency = currencyCode,
            SourceAmount = costPln,
            TargetAmount = amount,
            RateApplied = buyRate,
            ExecutedAt = DateTime.UtcNow,
        };
        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();
        return ToInfo(tx);
    }

    public async Task<TransactionInfo> SellCurrencyAsync(string token, string currencyCode, decimal amount)
    {
        if (amount <= 0) throw Fault("INVALID_AMOUNT", "Amount must be positive.");
        currencyCode = NormalizeCode(currencyCode);
        if (currencyCode == _opts.BaseCurrency)
            throw Fault("SAME_CURRENCY", "Cannot exchange the base currency for itself.");

        var user = await ResolveUserAsync(token);
        var mid = await FetchMidRateAsync(currencyCode);
        var sellRate = mid * (1m - _opts.SellSpreadPercent / 100m);
        var proceedsPln = Math.Round(amount * sellRate, 2, MidpointRounding.AwayFromZero);

        var fxBalance = await EnsureBalanceAsync(user.Id, currencyCode);
        if (fxBalance.Amount < amount)
            throw Fault("INSUFFICIENT_FUNDS", $"Need {amount} {currencyCode} but only have {fxBalance.Amount}.");

        var plnBalance = await EnsureBalanceAsync(user.Id, _opts.BaseCurrency);
        fxBalance.Amount -= amount;
        plnBalance.Amount += proceedsPln;

        var tx = new Transaction
        {
            UserId = user.Id,
            Type = TransactionType.Sell,
            SourceCurrency = currencyCode,
            TargetCurrency = _opts.BaseCurrency,
            SourceAmount = amount,
            TargetAmount = proceedsPln,
            RateApplied = sellRate,
            ExecutedAt = DateTime.UtcNow,
        };
        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();
        return ToInfo(tx);
    }

    public async Task<TransactionInfo[]> GetTransactionHistoryAsync(string token)
    {
        var user = await ResolveUserAsync(token);
        var rows = await _db.Transactions
            .Where(t => t.UserId == user.Id)
            .OrderByDescending(t => t.ExecutedAt)
            .ToListAsync();
        return rows.Select(ToInfo).ToArray();
    }

    // ---- Helpers -----------------------------------------------------------
    private async Task<User> ResolveUserAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw Fault("UNAUTHENTICATED", "Session token is required.");

        var session = await _db.Sessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Token == token);

        if (session is null) throw Fault("INVALID_TOKEN", "Unknown session.");
        if (session.ExpiresAt < DateTime.UtcNow)
        {
            _db.Sessions.Remove(session);
            await _db.SaveChangesAsync();
            throw Fault("SESSION_EXPIRED", "Session has expired. Please log in again.");
        }
        return session.User!;
    }

    private async Task<CurrencyBalance> EnsureBalanceAsync(int userId, string code)
    {
        var bal = await _db.Balances.FirstOrDefaultAsync(b => b.UserId == userId && b.CurrencyCode == code);
        if (bal is null)
        {
            bal = new CurrencyBalance { UserId = userId, CurrencyCode = code, Amount = 0m };
            _db.Balances.Add(bal);
            await _db.SaveChangesAsync();
        }
        return bal;
    }

    private async Task<decimal> FetchMidRateAsync(string code)
    {
        try
        {
            var info = await _nbp.GetCurrentRateAsync(code);
            return info.MidRate;
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Mid rate fetch failed for {Code}", code);
            throw Fault("NBP_LOOKUP_FAILED", ex.Message);
        }
    }

    private static string NormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw Fault("INVALID_CURRENCY", "Currency code is required.");
        return code.Trim().ToUpperInvariant();
    }

    private static TransactionInfo ToInfo(Transaction t) => new()
    {
        Id = t.Id,
        Type = t.Type,
        SourceCurrency = t.SourceCurrency,
        TargetCurrency = t.TargetCurrency,
        SourceAmount = t.SourceAmount,
        TargetAmount = t.TargetAmount,
        RateApplied = t.RateApplied,
        ExecutedAt = t.ExecutedAt,
    };

    private static FaultException<ServiceFault> Fault(string code, string message)
        => new(new ServiceFault { Code = code, Message = message }, new FaultReason(message));
}

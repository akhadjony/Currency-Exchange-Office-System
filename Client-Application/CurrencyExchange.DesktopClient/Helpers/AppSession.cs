using CurrencyExchange.Contracts.DataContracts;

namespace CurrencyExchange.DesktopClient.Helpers;

// Holds the currently-logged-in user's token & info, shared across view models.
public class AppSession
{
    public string? Token { get; private set; }
    public UserInfo? User { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token) && User is not null;

    public event EventHandler? Changed;

    public void SignIn(string token, UserInfo user)
    {
        Token = token;
        User = user;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SignOut()
    {
        Token = null;
        User = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

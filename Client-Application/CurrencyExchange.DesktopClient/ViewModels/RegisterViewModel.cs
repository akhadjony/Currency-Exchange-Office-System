using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class RegisterViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private readonly AppSession _session;
    private readonly Action _onSuccess;
    private readonly Action _onGoToLogin;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _passwordConfirm = string.Empty;

    public RegisterViewModel(WcfClientFactory factory, AppSession session, Action onSuccess, Action onGoToLogin)
    {
        _factory = factory;
        _session = session;
        _onSuccess = onSuccess;
        _onGoToLogin = onGoToLogin;
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        ClearMessages();
        if (Password != PasswordConfirm) { ErrorMessage = "Passwords do not match."; return; }

        IsBusy = true;
        try
        {
            var registerClient = _factory.CreateOfficeClient();
            await ServiceCaller.CallAsync(registerClient, c => c.RegisterAsync(Username, Password, Email));

            var loginClient = _factory.CreateOfficeClient();
            var login = await ServiceCaller.CallAsync(loginClient, c => c.LoginAsync(Username, Password));
            if (!login.Success) { ErrorMessage = login.Message; return; }

            var profileClient = _factory.CreateOfficeClient();
            var profile = await ServiceCaller.CallAsync(profileClient, c => c.GetProfileAsync(login.Token));
            _session.SignIn(login.Token, profile);
            _onSuccess();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void GoToLogin() => _onGoToLogin();
}

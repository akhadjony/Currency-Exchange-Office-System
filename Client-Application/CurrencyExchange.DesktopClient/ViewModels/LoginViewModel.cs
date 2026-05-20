using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private readonly AppSession _session;
    private readonly Action _onSuccess;
    private readonly Action _onGoToRegister;

    [ObservableProperty] private string _username = string.Empty;
    [ObservableProperty] private string _password = string.Empty;

    public LoginViewModel(WcfClientFactory factory, AppSession session, Action onSuccess, Action onGoToRegister)
    {
        _factory = factory;
        _session = session;
        _onSuccess = onSuccess;
        _onGoToRegister = onGoToRegister;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        ClearMessages();
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Username and password are required.";
            return;
        }

        IsBusy = true;
        try
        {
            var client = _factory.CreateOfficeClient();
            var result = await ServiceCaller.CallAsync(client, c => c.LoginAsync(Username, Password));
            if (!result.Success)
            {
                ErrorMessage = string.IsNullOrWhiteSpace(result.Message) ? "Login failed." : result.Message;
                return;
            }

            var profileClient = _factory.CreateOfficeClient();
            var profile = await ServiceCaller.CallAsync(profileClient, c => c.GetProfileAsync(result.Token));
            _session.SignIn(result.Token, profile);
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
    private void GoToRegister() => _onGoToRegister();
}

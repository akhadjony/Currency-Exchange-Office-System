using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private readonly AppSession _session;

    [ObservableProperty] private ViewModelBase _currentPage;
    [ObservableProperty] private bool _isAuthenticated;
    [ObservableProperty] private string _activeUserDisplay = string.Empty;
    [ObservableProperty] private string _serviceEndpointDisplay;

    public MainWindowViewModel(WcfClientFactory factory)
    {
        _factory = factory;
        _session = new AppSession();
        _session.Changed += (_, _) => RefreshAuthState();
        _serviceEndpointDisplay = factory.BaseUrl;
        _currentPage = new LoginViewModel(_factory, _session, GoToDashboard, GoToRegister);
        RefreshAuthState();
    }

    private void RefreshAuthState()
    {
        IsAuthenticated = _session.IsAuthenticated;
        ActiveUserDisplay = _session.User?.Username ?? string.Empty;
    }

    [RelayCommand] private void GoToDashboard() => CurrentPage = new DashboardViewModel(_factory, _session);
    [RelayCommand] private void GoToRates() => CurrentPage = new RatesViewModel(_factory);
    [RelayCommand] private void GoToHistory() => CurrentPage = new HistoryRatesViewModel(_factory);
    [RelayCommand] private void GoToTrade() => CurrentPage = new TradeViewModel(_factory, _session);
    [RelayCommand] private void GoToTransactions() => CurrentPage = new TransactionHistoryViewModel(_factory, _session);
    [RelayCommand] private void GoToHello() => CurrentPage = new HelloViewModel(_factory);
    [RelayCommand] private void GoToRegister() => CurrentPage = new RegisterViewModel(_factory, _session, GoToDashboard, GoToLogin);
    [RelayCommand] private void GoToLogin() => CurrentPage = new LoginViewModel(_factory, _session, GoToDashboard, GoToRegister);

    [RelayCommand]
    private void SignOut()
    {
        _session.SignOut();
        CurrentPage = new LoginViewModel(_factory, _session, GoToDashboard, GoToRegister);
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private readonly AppSession _session;

    public ObservableCollection<BalanceInfo> Balances { get; } = new();
    [ObservableProperty] private string _topUpAmount = "100";

    public DashboardViewModel(WcfClientFactory factory, AppSession session)
    {
        _factory = factory;
        _session = session;
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (_session.Token is null) return;
        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateOfficeClient();
            var balances = await ServiceCaller.CallAsync(client, c => c.GetBalancesAsync(_session.Token!));
            Balances.Clear();
            foreach (var b in balances) Balances.Add(b);
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task TopUpAsync()
    {
        if (_session.Token is null) return;
        if (!decimal.TryParse(TopUpAmount, out var amount) || amount <= 0)
        {
            ErrorMessage = "Enter a positive amount in PLN."; return;
        }
        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateOfficeClient();
            var updated = await ServiceCaller.CallAsync(client, c => c.TopUpAsync(_session.Token!, amount));
            StatusMessage = $"Account topped up. New PLN balance: {updated.Amount}";
            await RefreshAsync();
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}

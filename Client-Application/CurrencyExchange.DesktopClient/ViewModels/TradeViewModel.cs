using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class TradeViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private readonly AppSession _session;

    [ObservableProperty] private string _currencyCode = "USD";
    [ObservableProperty] private string _amount = "10";
    [ObservableProperty] private decimal _currentRate;
    [ObservableProperty] private string _rateEffectiveDate = string.Empty;

    public ObservableCollection<BalanceInfo> Balances { get; } = new();

    public TradeViewModel(WcfClientFactory factory, AppSession session)
    {
        _factory = factory;
        _session = session;
        _ = LookupRateAsync();
        _ = RefreshBalancesAsync();
    }

    partial void OnCurrencyCodeChanged(string value) => _ = LookupRateAsync();

    [RelayCommand]
    private async Task LookupRateAsync()
    {
        ClearMessages();
        if (string.IsNullOrWhiteSpace(CurrencyCode)) return;
        IsBusy = true;
        try
        {
            var client = _factory.CreateRatesClient();
            var info = await ServiceCaller.CallAsync(client, c => c.GetCurrentRateInfoAsync(CurrencyCode));
            CurrentRate = info.MidRate;
            RateEffectiveDate = info.EffectiveDate.ToString("yyyy-MM-dd");
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task BuyAsync() => await TradeAsync(buy: true);

    [RelayCommand]
    private async Task SellAsync() => await TradeAsync(buy: false);

    private async Task TradeAsync(bool buy)
    {
        if (_session.Token is null) { ErrorMessage = "Please log in first."; return; }
        if (!decimal.TryParse(Amount, out var amt) || amt <= 0) { ErrorMessage = "Enter a positive amount."; return; }

        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateOfficeClient();
            var tx = buy
                ? await ServiceCaller.CallAsync(client, c => c.BuyCurrencyAsync(_session.Token!, CurrencyCode, amt))
                : await ServiceCaller.CallAsync(client, c => c.SellCurrencyAsync(_session.Token!, CurrencyCode, amt));
            StatusMessage = buy
                ? $"Bought {tx.TargetAmount} {tx.TargetCurrency} for {tx.SourceAmount} {tx.SourceCurrency} @ {tx.RateApplied:F4}"
                : $"Sold {tx.SourceAmount} {tx.SourceCurrency} for {tx.TargetAmount} {tx.TargetCurrency} @ {tx.RateApplied:F4}";
            await RefreshBalancesAsync();
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RefreshBalancesAsync()
    {
        if (_session.Token is null) return;
        try
        {
            var client = _factory.CreateOfficeClient();
            var bals = await ServiceCaller.CallAsync(client, c => c.GetBalancesAsync(_session.Token!));
            Balances.Clear();
            foreach (var b in bals) Balances.Add(b);
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
    }
}

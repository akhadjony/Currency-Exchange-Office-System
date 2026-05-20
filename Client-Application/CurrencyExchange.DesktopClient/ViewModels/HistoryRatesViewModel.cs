using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class HistoryRatesViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;

    [ObservableProperty] private string _currencyCode = "USD";
    [ObservableProperty] private DateTime _fromDate = DateTime.UtcNow.Date.AddDays(-30);
    [ObservableProperty] private DateTime _toDate = DateTime.UtcNow.Date;

    public ObservableCollection<RateInfo> Rates { get; } = new();

    public HistoryRatesViewModel(WcfClientFactory factory)
    {
        _factory = factory;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateRatesClient();
            var rates = await ServiceCaller.CallAsync(client, c => c.GetHistoricalRatesAsync(CurrencyCode, FromDate, ToDate));
            Rates.Clear();
            foreach (var r in rates) Rates.Add(r);
            StatusMessage = $"Loaded {rates.Length} historical rates for {CurrencyCode}.";
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}

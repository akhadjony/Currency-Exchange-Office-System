using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class RatesViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private static readonly string[] DefaultCodes =
        { "USD", "EUR", "GBP", "CHF", "JPY", "NOK", "SEK", "CZK", "DKK", "CAD" };

    public ObservableCollection<RateInfo> Rates { get; } = new();

    public RatesViewModel(WcfClientFactory factory)
    {
        _factory = factory;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateRatesClient();
            var rates = await ServiceCaller.CallAsync(client, c => c.GetCurrentRatesAsync(DefaultCodes));
            Rates.Clear();
            foreach (var r in rates) Rates.Add(r);
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}

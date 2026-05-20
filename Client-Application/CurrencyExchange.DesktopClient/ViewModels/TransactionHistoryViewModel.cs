using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.Contracts.DataContracts;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

public partial class TransactionHistoryViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;
    private readonly AppSession _session;

    public ObservableCollection<TransactionInfo> Transactions { get; } = new();

    public TransactionHistoryViewModel(WcfClientFactory factory, AppSession session)
    {
        _factory = factory;
        _session = session;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_session.Token is null) return;
        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateOfficeClient();
            var txs = await ServiceCaller.CallAsync(client, c => c.GetTransactionHistoryAsync(_session.Token!));
            Transactions.Clear();
            foreach (var t in txs) Transactions.Add(t);
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}

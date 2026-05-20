using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurrencyExchange.DesktopClient.Helpers;
using CurrencyExchange.DesktopClient.ServiceProxy;

namespace CurrencyExchange.DesktopClient.ViewModels;

// Lab 1 demo from the GUI side — confirms the WCF wiring end-to-end.
public partial class HelloViewModel : ViewModelBase
{
    private readonly WcfClientFactory _factory;

    [ObservableProperty] private string _name = "student";
    [ObservableProperty] private string _greeting = string.Empty;
    [ObservableProperty] private string _serverTime = string.Empty;

    public HelloViewModel(WcfClientFactory factory) { _factory = factory; }

    [RelayCommand]
    private async Task GreetAsync()
    {
        ClearMessages();
        IsBusy = true;
        try
        {
            var client = _factory.CreateHelloClient();
            Greeting = await ServiceCaller.CallAsync(client, c => c.SayHelloAsync(Name));
            var time = _factory.CreateHelloClient();
            ServerTime = await ServiceCaller.CallAsync(time, c => c.GetServerTimeAsync());
        }
        catch (Exception ex) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CurrencyExchange.DesktopClient.ServiceProxy;
using CurrencyExchange.DesktopClient.ViewModels;
using CurrencyExchange.DesktopClient.Views;

namespace CurrencyExchange.DesktopClient;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var clientFactory = new WcfClientFactory("http://localhost:5005");
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(clientFactory),
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}

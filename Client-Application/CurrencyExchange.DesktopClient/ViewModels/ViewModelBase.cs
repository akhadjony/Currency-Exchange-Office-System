using CommunityToolkit.Mvvm.ComponentModel;

namespace CurrencyExchange.DesktopClient.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private string? _statusMessage;

    protected void ClearMessages()
    {
        ErrorMessage = null;
        StatusMessage = null;
    }
}

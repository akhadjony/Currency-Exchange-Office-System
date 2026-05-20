using System.ServiceModel;
using CurrencyExchange.Contracts.DataContracts;

namespace CurrencyExchange.DesktopClient.Helpers;

// Tiny helper: opens a per-call channel, runs the async action, gracefully closes
// the channel, and translates FaultException<ServiceFault> into friendly errors.
public static class ServiceCaller
{
    public static async Task<T> CallAsync<TClient, T>(TClient client, Func<TClient, Task<T>> action) where TClient : class
    {
        try
        {
            return await action(client);
        }
        catch (FaultException<ServiceFault> fex)
        {
            throw new InvalidOperationException(fex.Detail.Message);
        }
        finally
        {
            (client as IClientChannel)?.SafeClose();
        }
    }

    public static async Task CallAsync<TClient>(TClient client, Func<TClient, Task> action) where TClient : class
    {
        try
        {
            await action(client);
        }
        catch (FaultException<ServiceFault> fex)
        {
            throw new InvalidOperationException(fex.Detail.Message);
        }
        finally
        {
            (client as IClientChannel)?.SafeClose();
        }
    }

    private static void SafeClose(this IClientChannel? channel)
    {
        if (channel == null) return;
        try { if (channel.State == CommunicationState.Faulted) channel.Abort(); else channel.Close(); }
        catch { channel.Abort(); }
    }
}

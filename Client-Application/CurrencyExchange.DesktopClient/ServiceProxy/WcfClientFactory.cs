using System.ServiceModel;
using CurrencyExchange.Contracts.ServiceContracts;

namespace CurrencyExchange.DesktopClient.ServiceProxy;

// Builds per-call WCF channels.
// Uses BasicHttpBinding with the appropriate security mode based on the URL
// scheme. On https://, credentials and session tokens are protected by TLS;
// on http:// (the local lab default), traffic is plaintext.
public class WcfClientFactory
{
    private readonly string _baseUrl;
    private readonly bool _useHttps;

    public WcfClientFactory(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _useHttps = _baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    public string BaseUrl => _baseUrl;

    private BasicHttpBinding CreateBinding()
    {
        var b = _useHttps
            ? new BasicHttpBinding(BasicHttpSecurityMode.Transport)
            : new BasicHttpBinding();
        b.MaxReceivedMessageSize = 4 * 1024 * 1024;
        b.OpenTimeout = TimeSpan.FromSeconds(15);
        b.SendTimeout = TimeSpan.FromSeconds(30);
        b.ReceiveTimeout = TimeSpan.FromSeconds(30);
        return b;
    }

    public ICurrencyRatesService CreateRatesClient() =>
        new ChannelFactory<ICurrencyRatesService>(CreateBinding(), new EndpointAddress($"{_baseUrl}/CurrencyRatesService.svc"))
            .CreateChannel();

    public IExchangeOfficeService CreateOfficeClient() =>
        new ChannelFactory<IExchangeOfficeService>(CreateBinding(), new EndpointAddress($"{_baseUrl}/ExchangeOfficeService.svc"))
            .CreateChannel();

    public IHelloService CreateHelloClient() =>
        new ChannelFactory<IHelloService>(CreateBinding(), new EndpointAddress($"{_baseUrl}/HelloService.svc"))
            .CreateChannel();
}

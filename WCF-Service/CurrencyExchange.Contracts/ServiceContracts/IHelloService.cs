using System.ServiceModel;
using System.Threading.Tasks;

namespace CurrencyExchange.Contracts.ServiceContracts;

// Lab 1 — simple service used to verify WCF + console-client wiring.
[ServiceContract(Namespace = "http://currency-exchange.univer/services")]
public interface IHelloService
{
    [OperationContract]
    Task<string> SayHelloAsync(string name);

    [OperationContract]
    Task<string> GetServerTimeAsync();
}

using System.ServiceModel;
using CondorClient.Compras;
using CondorClient.Vuelos;

namespace CondorClient;

/// <summary>Builds SOAP clients for the Aerolineas Condor services from a single base URL.</summary>
public sealed class CondorClients(string baseUrl)
{
    public const string DefaultBaseUrl = "http://localhost:5001";

    private readonly string _baseUrl = baseUrl.TrimEnd('/');

    private static BasicHttpBinding Binding(Uri uri) => new(
        uri.Scheme == Uri.UriSchemeHttps ? BasicHttpSecurityMode.Transport : BasicHttpSecurityMode.None)
    {
        MaxReceivedMessageSize = 1_048_576,
        SendTimeout = TimeSpan.FromSeconds(30)
    };

    public VuelosServiceClient Vuelos()
    {
        var uri = new Uri($"{_baseUrl}/VuelosService.svc");
        return new VuelosServiceClient(Binding(uri), new EndpointAddress(uri));
    }

    public CompraServiceClient Compras()
    {
        var uri = new Uri($"{_baseUrl}/CompraService.svc");
        return new CompraServiceClient(Binding(uri), new EndpointAddress(uri));
    }

    /// <summary>Extracts the server message from a SOAP fault, or a generic message otherwise.</summary>
    public static string ErrorMessage(Exception ex) => ex switch
    {
        FaultException f => f.Message,
        EndpointNotFoundException => "No se pudo conectar con el servicio de Aerolineas Condor.",
        CommunicationException => "Error de comunicacion con el servicio de Aerolineas Condor.",
        TimeoutException => "El servicio de Aerolineas Condor no respondio a tiempo.",
        _ => ex.Message
    };
}

using System.ServiceModel;

namespace CondorClient;

public static class ClientExtensions
{
    /// <summary>Runs one call and closes the client; aborts it when the call or close fails.</summary>
    public static async Task<TResult> CallAsync<TClient, TResult>(this TClient client, Func<TClient, Task<TResult>> call)
        where TClient : ICommunicationObject
    {
        try
        {
            var result = await call(client);
            client.Close();
            return result;
        }
        catch
        {
            client.Abort();
            throw;
        }
    }
}

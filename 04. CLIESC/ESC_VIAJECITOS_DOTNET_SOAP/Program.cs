namespace ESC_VIAJECITOS_DOTNET_SOAP;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var baseUrl = args.FirstOrDefault()
            ?? Environment.GetEnvironmentVariable("CONDOR_URL")
            ?? CondorClient.CondorClients.DefaultBaseUrl;
        Application.Run(new MainForm(baseUrl));
    }
}

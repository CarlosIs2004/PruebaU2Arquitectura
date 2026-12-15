using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Microsoft.EntityFrameworkCore;
using WS_CONDOR_DOTNET_SOAP.Contracts;
using WS_CONDOR_DOTNET_SOAP.Data;
using WS_CONDOR_DOTNET_SOAP.Services;

var builder = WebApplication.CreateBuilder(args);

// Connection string comes from user-secrets (local) or env var ConnectionStrings__Condor (cloud). Never from Git.
var connectionString = builder.Configuration.GetConnectionString("Condor")
    ?? throw new InvalidOperationException(
        "Missing ConnectionStrings:Condor. Run: dotnet user-secrets set \"ConnectionStrings:Condor\" \"<connection string>\"");

builder.Services.AddDbContext<CondorContext>(o => o.UseSqlServer(connectionString), ServiceLifetime.Transient);
builder.Services.AddTransient<VuelosService>();
builder.Services.AddTransient<CompraService>();

builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();

var app = builder.Build();

var binding = new BasicHttpBinding { MaxReceivedMessageSize = 1_048_576 };

app.UseServiceModel(sm =>
{
    sm.AddService<VuelosService>(o => o.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment());
    sm.AddServiceEndpoint<VuelosService, IVuelosService>(binding, "/VuelosService.svc");

    sm.AddService<CompraService>(o => o.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment());
    sm.AddServiceEndpoint<CompraService, ICompraService>(binding, "/CompraService.svc");

    var metadata = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    metadata.HttpGetEnabled = true;
});

app.MapGet("/", () => Results.Text(
    "Aerolineas Condor SOAP\n/VuelosService.svc?wsdl\n/CompraService.svc?wsdl"));

app.Run();

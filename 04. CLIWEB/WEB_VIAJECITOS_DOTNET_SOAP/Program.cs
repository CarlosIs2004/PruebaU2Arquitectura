using CondorClient;
using WEB_VIAJECITOS_DOTNET_SOAP.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// SOAP clients for Aerolineas Condor (separate system, reached only through SOAP).
builder.Services.AddSingleton(new CondorClients(
    builder.Configuration["Condor:BaseUrl"] ?? CondorClients.DefaultBaseUrl));

// Mashups: Frankfurter (exchange rates) and QRCoder (QR payment). OSRM + Leaflet run in the browser.
builder.Services.AddHttpClient<TipoCambioService>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Mashups:FrankfurterBaseUrl"] ?? "https://api.frankfurter.dev/v2/rate/");
    c.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<QrService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

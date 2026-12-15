using System.Net.Http.Json;

namespace WEB_VIAJECITOS_DOTNET_SOAP.Services;

/// <summary>Frankfurter mashup: converts USD amounts to other currencies. Never breaks the page on failure.</summary>
public class TipoCambioService(HttpClient http, IConfiguration config, ILogger<TipoCambioService> logger)
{
    public async Task<IReadOnlyList<Conversion>> ConvertirAsync(decimal montoUsd)
    {
        var monedas = config.GetSection("Mashups:Monedas").Get<string[]>() ?? ["EUR"];
        var tareas = monedas.Select(async moneda =>
        {
            try
            {
                var r = await http.GetFromJsonAsync<RateResponse>($"USD/{moneda}");
                return r is { Rate: > 0 }
                    ? new Conversion(moneda, Math.Round(montoUsd * r.Rate, 2), r.Rate, r.Date)
                    : null;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Frankfurter failed for {Currency}", moneda);
                return null;
            }
        });
        var resultados = await Task.WhenAll(tareas);
        return resultados.OfType<Conversion>().ToList();
    }

    private sealed class RateResponse
    {
        public decimal Rate { get; set; }
        public string? Date { get; set; }
    }
}

public record Conversion(string Moneda, decimal Monto, decimal Tasa, string? Fecha);

using CondorClient;
using CondorClient.Compras;
using Microsoft.AspNetCore.Mvc;
using WEB_VIAJECITOS_DOTNET_SOAP.Models;
using WEB_VIAJECITOS_DOTNET_SOAP.Services;

namespace WEB_VIAJECITOS_DOTNET_SOAP.Controllers;

public class CompraController(
    CondorClients condor, TipoCambioService tipoCambio, QrService qr, IConfiguration config) : Controller
{
    // Step 1 of functionality 3: passenger data and payment method.
    [HttpGet]
    public async Task<IActionResult> Reservar(int vueloId, string origen, string destino, DateTime fecha)
    {
        var input = new ReservaInput { VueloId = vueloId, Origen = origen, Destino = destino, Fecha = fecha };
        var model = await CargarReserva(input);
        return model is null ? RedirectToAction("Buscar", "Vuelos") : View(model);
    }

    // Step 2: seat selection.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Asientos(ReservaInput input)
    {
        ValidarFormaPago(input);
        var model = await CargarReserva(input);
        if (model is null) return RedirectToAction("Buscar", "Vuelos");
        if (!ModelState.IsValid) return View("Reservar", model);
        if (model.Vuelo.AsientosDisponibles < input.Cantidad)
        {
            model.Error = $"Solo quedan {model.Vuelo.AsientosDisponibles} asientos disponibles.";
            return View("Reservar", model);
        }
        return View(model);
    }

    // Step 3: buy the ticket through the Condor SOAP service.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Comprar(ReservaInput input)
    {
        ValidarFormaPago(input);
        if (input.Asientos.Length != input.Cantidad)
            ModelState.AddModelError(nameof(input.Asientos), $"Seleccione exactamente {input.Cantidad} asiento(s).");

        if (ModelState.IsValid)
        {
            try
            {
                var factura = await condor.Compras().CallAsync(c => c.ComprarBoletoAsync(new CompraRequest
                {
                    VueloId = input.VueloId,
                    Cedula = input.Cedula,
                    Nombres = input.Nombres,
                    Correo = input.Correo,
                    Telefono = input.Telefono,
                    Asientos = input.Asientos,
                    FormaPago = input.FormaPago,
                    Cuotas = input.FormaPago == "CREDITO" ? input.Cuotas : null
                }));
                return RedirectToAction(nameof(Factura), new { id = factura.CompraId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", CondorClients.ErrorMessage(ex));
            }
        }

        var model = await CargarReserva(input);
        if (model is null) return RedirectToAction("Buscar", "Vuelos");
        model.Error = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        return View("Asientos", model);
    }

    [HttpGet]
    public async Task<IActionResult> Factura(int id)
    {
        FacturaDto factura;
        try
        {
            factura = await condor.Compras().CallAsync(c => c.ObtenerFacturaAsync(id));
        }
        catch (Exception ex)
        {
            TempData["Error"] = CondorClients.ErrorMessage(ex);
            return RedirectToAction("Buscar", "Vuelos");
        }

        var ciudades = await condor.Vuelos().CallAsync(c => c.ListarCiudadesAsync());
        var model = new FacturaViewModel
        {
            Factura = factura,
            CiudadOrigen = ciudades.FirstOrDefault(c => c.Codigo == factura.Vuelo.CiudadOrigen),
            CiudadDestino = ciudades.FirstOrDefault(c => c.Codigo == factura.Vuelo.CiudadDestino),
            Conversiones = await tipoCambio.ConvertirAsync(factura.Total)
        };

        if (factura.FormaPago == "QR" && factura.ReferenciaQr is not null)
        {
            model.UrlPagoQr = UrlPublica(Url.Action(nameof(PagarQr), new { referencia = factura.ReferenciaQr })!);
            model.QrDataUri = qr.GenerarDataUri(model.UrlPagoQr);
        }
        return View(model);
    }

    // Page opened when the QR is scanned from a phone.
    [HttpGet]
    public IActionResult PagarQr(string referencia)
    {
        if (string.IsNullOrWhiteSpace(referencia)) return NotFound("Referencia QR no encontrada.");
        ViewData["Referencia"] = referencia;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("PagarQr")]
    public async Task<IActionResult> ConfirmarPagoQr(string referencia)
    {
        try
        {
            var factura = await condor.Compras().CallAsync(c => c.ConfirmarPagoQrAsync(referencia));
            TempData["Ok"] = "Pago QR confirmado.";
            return RedirectToAction(nameof(Factura), new { id = factura.CompraId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = CondorClients.ErrorMessage(ex);
            return RedirectToAction(nameof(PagarQr), new { referencia });
        }
    }

    [HttpGet]
    public IActionResult Escanear() => View();

    private async Task<ReservaViewModel?> CargarReserva(ReservaInput input)
    {
        try
        {
            var vuelos = await condor.Vuelos().CallAsync(c =>
                c.BuscarVuelosAsync(input.Origen, input.Destino, input.Fecha));
            var vuelo = vuelos.FirstOrDefault(v => v.Id == input.VueloId);
            if (vuelo is null) return null;
            var ocupados = await condor.Vuelos().CallAsync(c => c.AsientosOcupadosAsync(vuelo.Id));
            return new ReservaViewModel { Input = input, Vuelo = vuelo, Ocupados = ocupados };
        }
        catch (Exception ex)
        {
            TempData["Error"] = CondorClients.ErrorMessage(ex);
            return null;
        }
    }

    private void ValidarFormaPago(ReservaInput input)
    {
        input.FormaPago = (input.FormaPago ?? "").ToUpperInvariant();
        if (input.FormaPago is not ("CONTADO" or "CREDITO" or "QR"))
            ModelState.AddModelError(nameof(input.FormaPago), "Forma de pago no valida.");
        if (input.FormaPago == "CREDITO" && input.Cuotas is not (3 or 6 or 12))
            ModelState.AddModelError(nameof(input.Cuotas), "Seleccione 3, 6 o 12 cuotas.");
    }

    private string UrlPublica(string path)
    {
        var configured = config["Mashups:PublicBaseUrl"];
        var baseUrl = string.IsNullOrWhiteSpace(configured)
            ? $"{Request.Scheme}://{Request.Host}"
            : configured.TrimEnd('/');
        return baseUrl + path;
    }
}

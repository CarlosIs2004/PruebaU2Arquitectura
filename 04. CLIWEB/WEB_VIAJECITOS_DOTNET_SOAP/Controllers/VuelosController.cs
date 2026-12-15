using CondorClient;
using CondorClient.Vuelos;
using Microsoft.AspNetCore.Mvc;
using WEB_VIAJECITOS_DOTNET_SOAP.Models;
using WEB_VIAJECITOS_DOTNET_SOAP.Services;

namespace WEB_VIAJECITOS_DOTNET_SOAP.Controllers;

public class VuelosController(CondorClients condor, TipoCambioService tipoCambio) : Controller
{
    // Functionality 1: user enters origin, destination and travel date.
    [HttpGet]
    public async Task<IActionResult> Buscar()
    {
        var model = new BusquedaViewModel();
        await CargarCiudades(model);
        return View(model);
    }

    // Functionality 2: show the highest-value flight, or "Vuelo no Disponible".
    [HttpGet]
    public async Task<IActionResult> Resultados(BusquedaViewModel busqueda)
    {
        busqueda.Origen = (busqueda.Origen ?? "").Trim().ToUpperInvariant();
        busqueda.Destino = (busqueda.Destino ?? "").Trim().ToUpperInvariant();
        if (!ModelState.IsValid)
        {
            await CargarCiudades(busqueda);
            return View("Buscar", busqueda);
        }

        var model = new ResultadoViewModel { Busqueda = busqueda };
        try
        {
            model.MayorValor = await condor.Vuelos().CallAsync(c =>
                c.ObtenerVueloMayorValorAsync(busqueda.Origen, busqueda.Destino, busqueda.Fecha));
            model.Vuelos = await condor.Vuelos().CallAsync(c =>
                c.BuscarVuelosAsync(busqueda.Origen, busqueda.Destino, busqueda.Fecha));
            var ciudades = await condor.Vuelos().CallAsync(c => c.ListarCiudadesAsync());
            model.CiudadOrigen = ciudades.FirstOrDefault(c => c.Codigo == busqueda.Origen);
            model.CiudadDestino = ciudades.FirstOrDefault(c => c.Codigo == busqueda.Destino);
        }
        catch (Exception ex)
        {
            busqueda.Error = CondorClients.ErrorMessage(ex);
            await CargarCiudades(busqueda);
            return View("Buscar", busqueda);
        }

        if (model.MayorValor is not null)
            model.Conversiones = await tipoCambio.ConvertirAsync(model.MayorValor.Valor);

        return View(model);
    }

    private async Task CargarCiudades(BusquedaViewModel model)
    {
        try
        {
            model.Ciudades = await condor.Vuelos().CallAsync(c => c.ListarCiudadesAsync());
        }
        catch (Exception ex)
        {
            model.Error ??= CondorClients.ErrorMessage(ex);
        }
    }
}

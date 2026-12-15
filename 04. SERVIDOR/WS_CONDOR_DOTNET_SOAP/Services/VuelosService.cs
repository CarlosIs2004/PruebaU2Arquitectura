using CoreWCF;
using Microsoft.EntityFrameworkCore;
using WS_CONDOR_DOTNET_SOAP.Contracts;
using WS_CONDOR_DOTNET_SOAP.Data;
using WS_CONDOR_DOTNET_SOAP.Models;

namespace WS_CONDOR_DOTNET_SOAP.Services;

public class VuelosService(CondorContext db) : IVuelosService
{
    public VueloDto[] BuscarVuelos(string origen, string destino, DateTime? fecha)
    {
        var o = Normalize(origen);
        var d = Normalize(destino);
        var query = db.Vuelos.AsNoTracking()
            .Include(v => v.Origen).Include(v => v.Destino)
            .Where(v => v.CiudadOrigen == o && v.CiudadDestino == d);

        if (fecha is { } day)
        {
            var from = day.Date;
            var to = from.AddDays(1);
            query = query.Where(v => v.HoraSalida >= from && v.HoraSalida < to);
        }

        var vuelos = query.OrderBy(v => v.HoraSalida).ToList();
        return vuelos.Select(v => ToDto(v, Ocupados(v.Id))).ToArray();
    }

    public VueloDto? ObtenerVueloMayorValor(string origen, string destino, DateTime fecha) =>
        BuscarVuelos(origen, destino, fecha)
            .OrderByDescending(v => v.Valor)
            .FirstOrDefault();

    public CiudadDto[] ListarCiudades() =>
        db.Ciudades.AsNoTracking().OrderBy(c => c.Nombre).Select(c => new CiudadDto
        {
            Codigo = c.Codigo,
            Nombre = c.Nombre,
            Pais = c.Pais,
            Aeropuerto = c.Aeropuerto,
            Latitud = c.Latitud,
            Longitud = c.Longitud
        }).ToArray();

    public string[] AsientosOcupados(int vueloId) =>
        db.Boletos.AsNoTracking().Where(b => b.VueloId == vueloId)
            .Select(b => b.Asiento).OrderBy(a => a).ToArray();

    private int Ocupados(int vueloId) => db.Boletos.Count(b => b.VueloId == vueloId);

    internal static VueloDto ToDto(Vuelo v, int ocupados) => new()
    {
        Id = v.Id,
        CiudadOrigen = v.CiudadOrigen,
        CiudadDestino = v.CiudadDestino,
        NombreOrigen = v.Origen?.Nombre ?? v.CiudadOrigen,
        NombreDestino = v.Destino?.Nombre ?? v.CiudadDestino,
        Valor = v.Valor,
        HoraSalida = v.HoraSalida,
        Capacidad = v.Capacidad,
        AsientosDisponibles = v.Capacidad - ocupados
    };

    private static string Normalize(string code)
    {
        var value = (code ?? "").Trim().ToUpperInvariant();
        if (value.Length != 3)
            throw new FaultException("El codigo de ciudad debe tener 3 letras.");
        return value;
    }
}

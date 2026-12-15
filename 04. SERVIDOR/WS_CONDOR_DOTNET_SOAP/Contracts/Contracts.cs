using System.Runtime.Serialization;
using CoreWCF;

namespace WS_CONDOR_DOTNET_SOAP.Contracts;

public static class Ns
{
    public const string Value = "http://condor.ec/soap";
}

[ServiceContract(Namespace = Ns.Value)]
public interface IVuelosService
{
    /// <summary>All flights matching origin and destination; fecha filters by departure day when provided.</summary>
    [OperationContract] VueloDto[] BuscarVuelos(string origen, string destino, DateTime? fecha);

    /// <summary>Highest-value flight for the route and day, or null when none exists ("Vuelo no Disponible").</summary>
    [OperationContract] VueloDto? ObtenerVueloMayorValor(string origen, string destino, DateTime fecha);

    [OperationContract] CiudadDto[] ListarCiudades();

    [OperationContract] string[] AsientosOcupados(int vueloId);
}

[ServiceContract(Namespace = Ns.Value)]
public interface ICompraService
{
    [OperationContract] FacturaDto ComprarBoleto(CompraRequest request);

    [OperationContract] FacturaDto ObtenerFactura(int compraId);

    /// <summary>Marks a pending QR purchase as paid. Returns the updated invoice.</summary>
    [OperationContract] FacturaDto ConfirmarPagoQr(string referencia);

    [OperationContract] FacturaDto[] ComprasPorCliente(string cedula);
}

[DataContract(Namespace = Ns.Value)]
public class CiudadDto
{
    [DataMember] public string Codigo { get; set; } = "";
    [DataMember] public string Nombre { get; set; } = "";
    [DataMember] public string Pais { get; set; } = "";
    [DataMember] public string Aeropuerto { get; set; } = "";
    [DataMember] public decimal Latitud { get; set; }
    [DataMember] public decimal Longitud { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public class VueloDto
{
    [DataMember] public int Id { get; set; }
    [DataMember] public string CiudadOrigen { get; set; } = "";
    [DataMember] public string CiudadDestino { get; set; } = "";
    [DataMember] public string NombreOrigen { get; set; } = "";
    [DataMember] public string NombreDestino { get; set; } = "";
    [DataMember] public decimal Valor { get; set; }
    [DataMember] public DateTime HoraSalida { get; set; }
    [DataMember] public int Capacidad { get; set; }
    [DataMember] public int AsientosDisponibles { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public class CompraRequest
{
    [DataMember] public int VueloId { get; set; }
    [DataMember] public string Cedula { get; set; } = "";
    [DataMember] public string Nombres { get; set; } = "";
    [DataMember] public string? Correo { get; set; }
    [DataMember] public string? Telefono { get; set; }
    [DataMember] public string[] Asientos { get; set; } = [];
    /// <summary>CONTADO | CREDITO | QR</summary>
    [DataMember] public string FormaPago { get; set; } = "CONTADO";
    /// <summary>3, 6 or 12; only for CREDITO.</summary>
    [DataMember] public int? Cuotas { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public class AmortizacionDto
{
    [DataMember] public int Numero { get; set; }
    [DataMember] public decimal Cuota { get; set; }
    [DataMember] public decimal Interes { get; set; }
    [DataMember] public decimal Capital { get; set; }
    [DataMember] public decimal Saldo { get; set; }
}

[DataContract(Namespace = Ns.Value)]
public class FacturaDto
{
    [DataMember] public int CompraId { get; set; }
    [DataMember] public string NumeroFactura { get; set; } = "";
    [DataMember] public DateTime Fecha { get; set; }
    [DataMember] public string Cedula { get; set; } = "";
    [DataMember] public string Nombres { get; set; } = "";
    [DataMember] public string? Correo { get; set; }
    [DataMember] public VueloDto Vuelo { get; set; } = new();
    [DataMember] public string[] Asientos { get; set; } = [];
    [DataMember] public decimal PrecioUnitario { get; set; }
    [DataMember] public int Cantidad { get; set; }
    [DataMember] public decimal Subtotal { get; set; }
    [DataMember] public decimal Iva { get; set; }
    [DataMember] public decimal Total { get; set; }
    [DataMember] public string FormaPago { get; set; } = "";
    [DataMember] public string Estado { get; set; } = "";
    [DataMember] public int? Cuotas { get; set; }
    [DataMember] public decimal? TasaAnual { get; set; }
    [DataMember] public string? ReferenciaQr { get; set; }
    [DataMember] public AmortizacionDto[] Amortizacion { get; set; } = [];
}

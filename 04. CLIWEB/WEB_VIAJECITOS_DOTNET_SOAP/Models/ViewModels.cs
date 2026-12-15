using System.ComponentModel.DataAnnotations;
using CondorClient.Compras;
using CondorClient.Vuelos;
using WEB_VIAJECITOS_DOTNET_SOAP.Services;

namespace WEB_VIAJECITOS_DOTNET_SOAP.Models;

public class BusquedaViewModel
{
    [Required(ErrorMessage = "Ingrese la ciudad de origen.")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "Use el codigo de 3 letras.")]
    public string Origen { get; set; } = "UIO";

    [Required(ErrorMessage = "Ingrese la ciudad de destino.")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "Use el codigo de 3 letras.")]
    public string Destino { get; set; } = "GYE";

    [Required(ErrorMessage = "Ingrese la fecha de viaje.")]
    [DataType(DataType.Date)]
    public DateTime Fecha { get; set; } = new(2026, 12, 20);

    public CiudadDto[] Ciudades { get; set; } = [];
    public string? Error { get; set; }
}

public class ResultadoViewModel
{
    public BusquedaViewModel Busqueda { get; set; } = new();
    public CondorClient.Vuelos.VueloDto? MayorValor { get; set; }
    public CondorClient.Vuelos.VueloDto[] Vuelos { get; set; } = [];
    public CiudadDto? CiudadOrigen { get; set; }
    public CiudadDto? CiudadDestino { get; set; }
    public IReadOnlyList<Conversion> Conversiones { get; set; } = [];
}

public class ReservaInput
{
    public int VueloId { get; set; }
    public string Origen { get; set; } = "";
    public string Destino { get; set; } = "";
    public DateTime Fecha { get; set; }

    [Required(ErrorMessage = "La cedula es obligatoria.")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "La cedula debe tener 10 digitos.")]
    public string Cedula { get; set; } = "";

    [Required(ErrorMessage = "Los nombres son obligatorios.")]
    public string Nombres { get; set; } = "";

    [EmailAddress(ErrorMessage = "Correo no valido.")]
    public string? Correo { get; set; }

    public string? Telefono { get; set; }

    [Range(1, 6, ErrorMessage = "Puede comprar de 1 a 6 boletos.")]
    public int Cantidad { get; set; } = 1;

    [Required]
    public string FormaPago { get; set; } = "CONTADO";

    public int? Cuotas { get; set; }

    public string[] Asientos { get; set; } = [];
}

public class ReservaViewModel
{
    public ReservaInput Input { get; set; } = new();
    public CondorClient.Vuelos.VueloDto Vuelo { get; set; } = new();
    public string[] Ocupados { get; set; } = [];
    public string? Error { get; set; }
}

public class FacturaViewModel
{
    public FacturaDto Factura { get; set; } = new();
    public CiudadDto? CiudadOrigen { get; set; }
    public CiudadDto? CiudadDestino { get; set; }
    public IReadOnlyList<Conversion> Conversiones { get; set; } = [];
    public string? QrDataUri { get; set; }
    public string? UrlPagoQr { get; set; }
}

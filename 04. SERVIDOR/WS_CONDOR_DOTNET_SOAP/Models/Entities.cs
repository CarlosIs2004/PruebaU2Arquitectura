namespace WS_CONDOR_DOTNET_SOAP.Models;

public class Ciudad
{
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Pais { get; set; } = "";
    public string Aeropuerto { get; set; } = "";
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
}

public class Vuelo
{
    public int Id { get; set; }
    public string CiudadOrigen { get; set; } = "";
    public string CiudadDestino { get; set; } = "";
    public decimal Valor { get; set; }
    public DateTime HoraSalida { get; set; }
    public int Capacidad { get; set; }
    public Ciudad? Origen { get; set; }
    public Ciudad? Destino { get; set; }
}

public class Cliente
{
    public string Cedula { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
}

public class Compra
{
    public int Id { get; set; }
    public string NumeroFactura { get; set; } = "";
    public int VueloId { get; set; }
    public string Cedula { get; set; } = "";
    public DateTime Fecha { get; set; }
    public string FormaPago { get; set; } = "";
    public string Estado { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Iva { get; set; }
    public decimal Total { get; set; }
    public int? Cuotas { get; set; }
    public decimal? TasaAnual { get; set; }
    public string? ReferenciaQr { get; set; }
    public Vuelo? Vuelo { get; set; }
    public Cliente? Cliente { get; set; }
    public List<Boleto> Boletos { get; set; } = [];
    public List<Amortizacion> Amortizaciones { get; set; } = [];
}

public class Boleto
{
    public int Id { get; set; }
    public int CompraId { get; set; }
    public int VueloId { get; set; }
    public string Asiento { get; set; } = "";
    public decimal Precio { get; set; }
}

public class Amortizacion
{
    public int CompraId { get; set; }
    public int Numero { get; set; }
    public decimal Cuota { get; set; }
    public decimal Interes { get; set; }
    public decimal Capital { get; set; }
    public decimal Saldo { get; set; }
}

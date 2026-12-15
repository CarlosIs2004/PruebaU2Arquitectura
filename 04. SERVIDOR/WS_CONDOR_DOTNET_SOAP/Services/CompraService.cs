using CoreWCF;
using Microsoft.EntityFrameworkCore;
using WS_CONDOR_DOTNET_SOAP.Contracts;
using WS_CONDOR_DOTNET_SOAP.Data;
using WS_CONDOR_DOTNET_SOAP.Models;

namespace WS_CONDOR_DOTNET_SOAP.Services;

public class CompraService(CondorContext db) : ICompraService
{
    public const decimal IvaRate = 0.15m;
    public const decimal CreditAnnualRate = 16.50m;
    private static readonly int[] AllowedInstallments = [3, 6, 12];
    private const string SeatLetters = "ABCDEF";

    public FacturaDto ComprarBoleto(CompraRequest request)
    {
        if (request is null) throw new FaultException("La solicitud de compra es obligatoria.");

        var cedula = (request.Cedula ?? "").Trim();
        var nombres = (request.Nombres ?? "").Trim();
        if (cedula.Length is < 10 or > 10 || !cedula.All(char.IsDigit))
            throw new FaultException("La cedula debe tener 10 digitos.");
        if (nombres.Length == 0) throw new FaultException("Los nombres son obligatorios.");

        var formaPago = (request.FormaPago ?? "").Trim().ToUpperInvariant();
        if (formaPago is not ("CONTADO" or "CREDITO" or "QR"))
            throw new FaultException("Forma de pago no valida. Use CONTADO, CREDITO o QR.");
        if (formaPago == "CREDITO" && (request.Cuotas is null || !AllowedInstallments.Contains(request.Cuotas.Value)))
            throw new FaultException("Para credito las cuotas deben ser 3, 6 o 12.");

        var asientos = (request.Asientos ?? [])
            .Select(a => (a ?? "").Trim().ToUpperInvariant())
            .Where(a => a.Length > 0)
            .ToArray();
        if (asientos.Length == 0) throw new FaultException("Debe seleccionar al menos un asiento.");
        if (asientos.Distinct().Count() != asientos.Length) throw new FaultException("Hay asientos repetidos.");

        var vuelo = db.Vuelos.Include(v => v.Origen).Include(v => v.Destino)
            .FirstOrDefault(v => v.Id == request.VueloId)
            ?? throw new FaultException("Vuelo no Disponible");

        var validos = ValidSeats(vuelo.Capacidad);
        var invalido = asientos.FirstOrDefault(a => !validos.Contains(a));
        if (invalido is not null) throw new FaultException($"El asiento {invalido} no existe en este vuelo.");

        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);

        var ocupados = db.Boletos.Where(b => b.VueloId == vuelo.Id).Select(b => b.Asiento).ToList();
        var tomados = asientos.Intersect(ocupados).ToArray();
        if (tomados.Length > 0) throw new FaultException($"Asientos ocupados: {string.Join(", ", tomados)}");

        var cliente = db.Clientes.Find(cedula);
        if (cliente is null)
        {
            cliente = new Cliente { Cedula = cedula };
            db.Clientes.Add(cliente);
        }
        cliente.Nombres = nombres;
        cliente.Correo = string.IsNullOrWhiteSpace(request.Correo) ? cliente.Correo : request.Correo.Trim();
        cliente.Telefono = string.IsNullOrWhiteSpace(request.Telefono) ? cliente.Telefono : request.Telefono.Trim();

        var subtotal = Math.Round(vuelo.Valor * asientos.Length, 2);
        var iva = Math.Round(subtotal * IvaRate, 2);
        var compra = new Compra
        {
            NumeroFactura = "TMP-" + Guid.NewGuid().ToString("N")[..12],
            VueloId = vuelo.Id,
            Cedula = cedula,
            Fecha = DateTime.Now,
            FormaPago = formaPago,
            Estado = formaPago == "QR" ? "PENDIENTE" : "PAGADA",
            Cantidad = asientos.Length,
            Subtotal = subtotal,
            Iva = iva,
            Total = subtotal + iva,
            Cuotas = formaPago == "CREDITO" ? request.Cuotas : null,
            TasaAnual = formaPago == "CREDITO" ? CreditAnnualRate : null,
            ReferenciaQr = formaPago == "QR" ? "QR-" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant() : null,
            Boletos = asientos.Select(a => new Boleto { VueloId = vuelo.Id, Asiento = a, Precio = vuelo.Valor }).ToList()
        };

        if (formaPago == "CREDITO")
            compra.Amortizaciones = BuildSchedule(compra.Total, CreditAnnualRate, compra.Cuotas!.Value);

        db.Compras.Add(compra);
        try
        {
            db.SaveChanges();
            compra.NumeroFactura = $"FAC-{compra.Id:D6}";
            db.SaveChanges();
            tx.Commit();
        }
        catch (DbUpdateException)
        {
            throw new FaultException("No se pudo registrar la compra: algun asiento ya fue vendido.");
        }

        return ObtenerFactura(compra.Id);
    }

    public FacturaDto ObtenerFactura(int compraId)
    {
        var compra = LoadCompras().FirstOrDefault(c => c.Id == compraId)
            ?? throw new FaultException($"No existe la compra {compraId}.");
        return ToFactura(compra);
    }

    public FacturaDto ConfirmarPagoQr(string referencia)
    {
        var compra = db.Compras.FirstOrDefault(c => c.ReferenciaQr == referencia)
            ?? throw new FaultException("Referencia QR no encontrada.");
        if (compra.Estado != "PAGADA")
        {
            compra.Estado = "PAGADA";
            db.SaveChanges();
        }
        return ObtenerFactura(compra.Id);
    }

    public FacturaDto[] ComprasPorCliente(string cedula) =>
        LoadCompras().Where(c => c.Cedula == cedula).OrderByDescending(c => c.Fecha)
            .AsEnumerable().Select(ToFactura).ToArray();

    /// <summary>French amortization: fixed installment; last row absorbs rounding.</summary>
    public static List<Amortizacion> BuildSchedule(decimal amount, decimal annualRatePercent, int installments)
    {
        var i = (double)(annualRatePercent / 100m / 12m);
        var cuota = Math.Round((decimal)((double)amount * i / (1 - Math.Pow(1 + i, -installments))), 2);
        var saldo = amount;
        var rows = new List<Amortizacion>();
        for (var n = 1; n <= installments; n++)
        {
            var interes = Math.Round(saldo * (decimal)i, 2);
            var capital = n == installments ? saldo : cuota - interes;
            var pago = n == installments ? capital + interes : cuota;
            saldo -= capital;
            rows.Add(new Amortizacion { Numero = n, Cuota = pago, Interes = interes, Capital = capital, Saldo = saldo });
        }
        return rows;
    }

    public static HashSet<string> ValidSeats(int capacity)
    {
        var set = new HashSet<string>();
        for (var k = 0; k < capacity; k++)
            set.Add($"{k / SeatLetters.Length + 1}{SeatLetters[k % SeatLetters.Length]}");
        return set;
    }

    private IQueryable<Compra> LoadCompras() =>
        db.Compras.AsNoTracking()
            .Include(c => c.Cliente)
            .Include(c => c.Boletos)
            .Include(c => c.Amortizaciones)
            .Include(c => c.Vuelo!).ThenInclude(v => v.Origen)
            .Include(c => c.Vuelo!).ThenInclude(v => v.Destino);

    private FacturaDto ToFactura(Compra c) => new()
    {
        CompraId = c.Id,
        NumeroFactura = c.NumeroFactura,
        Fecha = c.Fecha,
        Cedula = c.Cedula,
        Nombres = c.Cliente?.Nombres ?? "",
        Correo = c.Cliente?.Correo,
        Vuelo = VuelosService.ToDto(c.Vuelo!, db.Boletos.Count(b => b.VueloId == c.VueloId)),
        Asientos = c.Boletos.Select(b => b.Asiento).OrderBy(a => a).ToArray(),
        PrecioUnitario = c.Vuelo!.Valor,
        Cantidad = c.Cantidad,
        Subtotal = c.Subtotal,
        Iva = c.Iva,
        Total = c.Total,
        FormaPago = c.FormaPago,
        Estado = c.Estado,
        Cuotas = c.Cuotas,
        TasaAnual = c.TasaAnual,
        ReferenciaQr = c.ReferenciaQr,
        Amortizacion = c.Amortizaciones.OrderBy(a => a.Numero).Select(a => new AmortizacionDto
        {
            Numero = a.Numero, Cuota = a.Cuota, Interes = a.Interes, Capital = a.Capital, Saldo = a.Saldo
        }).ToArray()
    };
}

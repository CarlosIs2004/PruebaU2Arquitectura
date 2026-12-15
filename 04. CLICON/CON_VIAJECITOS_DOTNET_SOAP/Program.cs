using System.Globalization;
using CondorClient;
using CondorClient.Compras;
using Vuelo = CondorClient.Vuelos.VueloDto;

Console.OutputEncoding = System.Text.Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-EC");

const int Ancho = 62;
const string Letras = "ABCDEF";
var baseUrl = args.FirstOrDefault() ?? Environment.GetEnvironmentVariable("CONDOR_URL") ?? CondorClients.DefaultBaseUrl;
var condor = new CondorClients(baseUrl);

Encabezado("VIAJECITOS SA  ·  Venta de boletos", $"Aerolíneas Cóndor vía SOAP  ·  {baseUrl}");

while (true)
{
    Console.WriteLine();
    Color(ConsoleColor.DarkGray, "  MENÚ PRINCIPAL");
    Opcion("1", "Buscar vuelos (lista y mayor valor)");
    Opcion("2", "Comprar boleto");
    Opcion("3", "Ver factura por número de compra");
    Opcion("4", "Confirmar pago QR");
    Opcion("5", "Listar ciudades");
    Opcion("0", "Salir");

    var opcion = Leer("Opción");
    try
    {
        switch (opcion)
        {
            case "1": await BuscarAsync(); break;
            case "2": await ComprarAsync(); break;
            case "3": await VerFacturaAsync(); break;
            case "4": await ConfirmarQrAsync(); break;
            case "5": await CiudadesAsync(); break;
            case "0":
                Color(ConsoleColor.Cyan, "\n  ¡Hasta pronto!");
                return;
            default: Aviso("Opción no válida."); break;
        }
    }
    catch (Exception ex)
    {
        MensajeError(CondorClients.ErrorMessage(ex));
    }
}

async Task CiudadesAsync()
{
    Seccion("CIUDADES");
    var ciudades = await condor.Vuelos().CallAsync(c => c.ListarCiudadesAsync());
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"  {"Código",-9}{"Ciudad",-12}{"País",-18}Aeropuerto");
    Console.ResetColor();
    foreach (var c in ciudades)
        Console.WriteLine($"  {c.Codigo,-9}{c.Nombre,-12}{c.Pais,-18}{c.Aeropuerto}");
}

async Task<Vuelo?> BuscarAsync()
{
    Seccion("BUSCAR VUELOS");
    var origen = Leer("Ciudad origen (ej. UIO)").ToUpperInvariant();
    var destino = Leer("Ciudad destino (ej. GYE)").ToUpperInvariant();
    var fecha = LeerFecha("Fecha de viaje (yyyy-MM-dd)");

    var lista = await condor.Vuelos().CallAsync(c => c.BuscarVuelosAsync(origen, destino, fecha));
    if (lista.Length == 0)
    {
        Console.WriteLine();
        Aviso("Vuelo no Disponible");
        return null;
    }

    var mayor = await condor.Vuelos().CallAsync(c => c.ObtenerVueloMayorValorAsync(origen, destino, fecha));
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"  {"",-3}{"Vuelo",-7}{"Salida",-18}{"Valor",12}{"Libres",10}");
    Console.ResetColor();
    foreach (var v in lista.OrderBy(v => v.HoraSalida))
    {
        var es = v.Id == mayor?.Id;
        Console.ForegroundColor = es ? ConsoleColor.Green : ConsoleColor.White;
        Console.WriteLine($"  {(es ? "★" : " "),-3}{"#" + v.Id,-7}{v.HoraSalida.ToString("dd/MM/yyyy HH:mm"),-18}{v.Valor,12:N2}{v.AsientosDisponibles,10}");
        Console.ResetColor();
    }

    if (mayor is not null)
    {
        Console.WriteLine();
        Borde("┌", "┐");
        Fila("★ VUELO DE MAYOR VALOR", ConsoleColor.Yellow);
        Fila($"#{mayor.Id}   {mayor.NombreOrigen} → {mayor.NombreDestino}", ConsoleColor.Green);
        Fila($"Salida: {mayor.HoraSalida:dd/MM/yyyy HH:mm}     Valor: ${mayor.Valor:N2}");
        Fila($"Asientos libres: {mayor.AsientosDisponibles} de {mayor.Capacidad}");
        Borde("└", "┘");
    }
    return mayor;
}

async Task ComprarAsync()
{
    var vuelo = await BuscarAsync();
    if (vuelo is null) return;

    var ocupados = await condor.Vuelos().CallAsync(c => c.AsientosOcupadosAsync(vuelo.Id));
    Seccion("MAPA DE ASIENTOS");
    Mapa(vuelo.Capacidad, ocupados);

    Seccion("DATOS DEL PASAJERO");
    var cedula = Leer("Cédula (10 dígitos)");
    var nombres = Leer("Nombres completos");
    var correo = LeerOpcional("Correo");
    var asientos = Leer("Asientos separados por coma (ej. 2A,2B)")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var formaPago = Leer("Forma de pago (CONTADO / CREDITO / QR)").ToUpperInvariant();

    var request = new CompraRequest
    {
        VueloId = vuelo.Id,
        Cedula = cedula,
        Nombres = nombres,
        Correo = correo,
        Asientos = asientos,
        FormaPago = formaPago
    };
    if (formaPago == "CREDITO")
        request.Cuotas = int.Parse(Leer("Cuotas (3 / 6 / 12)"));

    var factura = await condor.Compras().CallAsync(c => c.ComprarBoletoAsync(request));
    Ok($"Compra registrada: {factura.NumeroFactura}");
    Factura(factura);
}

async Task VerFacturaAsync()
{
    Seccion("FACTURA");
    var id = int.Parse(Leer("Número de compra (ID)"));
    Factura(await condor.Compras().CallAsync(c => c.ObtenerFacturaAsync(id)));
}

async Task ConfirmarQrAsync()
{
    Seccion("PAGO CON QR");
    var referencia = Leer("Referencia QR (QR-...)");
    var factura = await condor.Compras().CallAsync(c => c.ConfirmarPagoQrAsync(referencia));
    Ok("Pago QR confirmado.");
    Factura(factura);
}

void Mapa(int capacidad, string[] ocupados)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("           A     B     C        D     E     F");
    Console.ResetColor();
    var filas = (int)Math.Ceiling(capacidad / 6.0);
    for (var f = 1; f <= filas; f++)
    {
        Console.Write($"      {f,2}   ");
        for (var l = 0; l < 6; l++)
        {
            if (l == 3) Console.Write("   ");
            var codigo = $"{f}{Letras[l]}";
            if (ocupados.Contains(codigo))
                Tinta(ConsoleColor.Red, "[✖✖]");
            else
                Tinta(ConsoleColor.Green, $"[{codigo}]");
            Console.Write(" ");
        }
        Console.WriteLine();
    }
    Console.Write("      ");
    Tinta(ConsoleColor.Green, "[2A] libre");
    Console.Write("    ");
    Tinta(ConsoleColor.Red, "[✖✖] ocupado");
    Console.WriteLine();
}

void Factura(FacturaDto f)
{
    Borde("┌", "┐");
    Fila($"FACTURA {f.NumeroFactura}   ·   Compra #{f.CompraId}", ConsoleColor.Cyan);
    Fila($"Fecha: {f.Fecha:dd/MM/yyyy HH:mm}   Estado: {f.Estado}", f.Estado == "PAGADA" ? ConsoleColor.Green : ConsoleColor.Yellow);
    Borde("├", "┤");
    Fila($"Cliente: {f.Nombres}   C.I. {f.Cedula}");
    Fila($"Vuelo #{f.Vuelo.Id}: {f.Vuelo.NombreOrigen} → {f.Vuelo.NombreDestino}");
    Fila($"Salida: {f.Vuelo.HoraSalida:dd/MM/yyyy HH:mm}");
    Fila($"Asientos: {string.Join(", ", f.Asientos)}   ×  ${f.PrecioUnitario:N2}");
    Fila($"Forma de pago: {f.FormaPago}" + (f.Cuotas is null ? "" : $"  ·  {f.Cuotas} cuotas al {f.TasaAnual:N2}% anual"));
    if (f.ReferenciaQr is not null)
        Fila($"Referencia QR: {f.ReferenciaQr}", ConsoleColor.Magenta);
    Borde("├", "┤");
    Fila($"{"Subtotal",-30}${f.Subtotal,12:N2}");
    Fila($"{"IVA 15%",-30}${f.Iva,12:N2}");
    Fila($"{"TOTAL",-30}${f.Total,12:N2}", ConsoleColor.Green);
    if (f.Amortizacion.Length > 0)
    {
        Borde("├", "┤");
        Fila("TABLA DE AMORTIZACIÓN", ConsoleColor.Yellow);
        Fila($"{"N°",3} {"Cuota",12} {"Interés",12} {"Capital",12} {"Saldo",12}", ConsoleColor.DarkGray);
        foreach (var r in f.Amortizacion)
            Fila($"{r.Numero,3} {r.Cuota,12:N2} {r.Interes,12:N2} {r.Capital,12:N2} {r.Saldo,12:N2}");
    }
    Borde("└", "┘");
}

void Encabezado(string titulo, string subtitulo)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("╔" + new string('═', Ancho) + "╗");
    Console.WriteLine("║" + Pad("  " + titulo, Ancho) + "║");
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("║" + Pad("  " + subtitulo, Ancho) + "║");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("╚" + new string('═', Ancho) + "╝");
    Console.ResetColor();
}

void Seccion(string titulo)
{
    Console.WriteLine();
    Color(ConsoleColor.Cyan, "  ── " + titulo + " " + new string('─', Math.Max(4, Ancho - titulo.Length - 4)));
}

void Opcion(string numero, string texto)
{
    Console.Write("   ");
    Tinta(ConsoleColor.Yellow, $"[{numero}]");
    Console.WriteLine(" " + texto);
}

void Borde(string inicio, string fin)
{
    Console.ForegroundColor = ConsoleColor.DarkCyan;
    Console.WriteLine("  " + inicio + new string('─', Ancho) + fin);
    Console.ResetColor();
}

void Fila(string texto, ConsoleColor color = ConsoleColor.White)
{
    Console.ForegroundColor = ConsoleColor.DarkCyan;
    Console.Write("  │");
    Console.ForegroundColor = color;
    Console.Write(Pad(" " + texto, Ancho));
    Console.ForegroundColor = ConsoleColor.DarkCyan;
    Console.WriteLine("│");
    Console.ResetColor();
}

void Ok(string texto) => Color(ConsoleColor.Green, "\n  ✔ " + texto);
void Aviso(string texto) => Color(ConsoleColor.Yellow, "\n  ⚠ " + texto);
void MensajeError(string texto) => Color(ConsoleColor.Red, "\n  ✖ " + texto);
void Color(ConsoleColor color, string texto)
{
    Console.ForegroundColor = color;
    Console.WriteLine(texto);
    Console.ResetColor();
}
void Tinta(ConsoleColor color, string texto)
{
    Console.ForegroundColor = color;
    Console.Write(texto);
    Console.ResetColor();
}

string Leer(string etiqueta)
{
    while (true)
    {
        Tinta(ConsoleColor.Cyan, $"  ▸ {etiqueta}: ");
        var valor = Console.ReadLine()?.Trim();
        if (valor is null) Environment.Exit(0);
        if (valor.Length > 0) return valor;
    }
}

string? LeerOpcional(string etiqueta)
{
    Tinta(ConsoleColor.DarkGray, $"  ▸ {etiqueta} (opcional): ");
    var valor = Console.ReadLine()?.Trim();
    return string.IsNullOrEmpty(valor) ? null : valor;
}

DateTime LeerFecha(string etiqueta)
{
    while (true)
    {
        if (DateTime.TryParseExact(Leer(etiqueta), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            return fecha;
        Aviso("Formato inválido. Use yyyy-MM-dd.");
    }
}

static string Pad(string texto, int ancho) => texto.Length >= ancho ? texto[..ancho] : texto.PadRight(ancho);

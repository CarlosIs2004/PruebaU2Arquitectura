using System.Globalization;
using CondorClient;
using Microsoft.Maui.Controls.Shapes;
using CondorClient.Compras;
using VueloDto = CondorClient.Vuelos.VueloDto;

namespace MOV_VIAJECITOS_DOTNET_SOAP;

/// <summary>Viajecitos SA mobile client: search, seat selection, purchase and invoice via SOAP.</summary>
public class MainPage : ContentPage
{
    // 10.0.2.2 is the host machine as seen from the Android emulator.
    private const string DefaultUrl = "http://10.0.2.2:5001";
    private const string Letras = "ABCDEF";

    private static readonly Color Fondo = Color.FromArgb("#F3F6FB");
    private static readonly Color Primario = Color.FromArgb("#0B3D91");
    private static readonly Color Acento = Color.FromArgb("#1E88E5");
    private static readonly Color Verde = Color.FromArgb("#2E7D32");
    private static readonly Color Naranja = Color.FromArgb("#E65100");
    private static readonly Color Libre = Color.FromArgb("#E3EEFD");
    private static readonly Color Ocupado = Color.FromArgb("#E57373");
    private static readonly Color Borde = Color.FromArgb("#D7DEEA");
    private static readonly Color Texto = Color.FromArgb("#1F2A3C");

    private readonly Entry _url = Campo("URL del servicio SOAP", Preferences.Get("condor_url", DefaultUrl));
    private readonly Entry _origen = Campo("Origen (UIO)", "UIO");
    private readonly Entry _destino = Campo("Destino (GYE)", "GYE");
    private readonly DatePicker _fecha = new() { Date = new DateTime(2026, 12, 20), Format = "dd/MM/yyyy", TextColor = Texto };
    private readonly Label _resultado = new() { FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Primario };
    private readonly Label _resultadoDetalle = new() { FontSize = 13, TextColor = Colors.Gray };
    private readonly Grid _asientos = new() { ColumnSpacing = 6, RowSpacing = 6 };
    private readonly Entry _cedula = Campo("Cédula (10 dígitos)", keyboard: Keyboard.Numeric, max: 10);
    private readonly Entry _nombres = Campo("Nombres completos");
    private readonly Entry _correo = Campo("Correo (opcional)", keyboard: Keyboard.Email);
    private readonly Picker _formaPago = new() { Title = "Forma de pago", ItemsSource = new[] { "CONTADO", "CREDITO", "QR" }, SelectedIndex = 0, TextColor = Texto };
    private readonly Picker _cuotas = new() { Title = "Cuotas", ItemsSource = new[] { 3, 6, 12 }, SelectedIndex = 0, IsVisible = false, TextColor = Texto };
    private readonly Button _comprar = Boton("Comprar boleto", Verde);
    private readonly Label _factura = new() { FontFamily = "monospace", FontSize = 12, TextColor = Texto };
    private readonly ActivityIndicator _cargando = new() { Color = Primario, IsVisible = false };
    private readonly HashSet<string> _seleccion = [];
    private readonly Label _estado = new() { FontSize = 12, TextColor = Colors.Gray, HorizontalTextAlignment = TextAlignment.Center };
    private VueloDto? _vuelo;

    public MainPage()
    {
        Title = "Viajecitos SA";
        BackgroundColor = Fondo;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-EC");
        _formaPago.SelectedIndexChanged += (_, _) => _cuotas.IsVisible = (string)_formaPago.SelectedItem == "CREDITO";

        var buscar = Boton("Buscar vuelo", Primario);
        buscar.Clicked += async (_, _) => await BuscarAsync();
        _comprar.Clicked += async (_, _) => await ComprarAsync();
        var qr = Boton("Confirmar pago QR", Naranja);
        qr.Clicked += async (_, _) => await ConfirmarQrAsync();

        var rutaFila = new Grid
        {
            ColumnDefinitions = { new(GridLength.Star), new(GridLength.Star) },
            ColumnSpacing = 10,
            Children = { Col(_origen, 0), Col(_destino, 1) }
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 12, 16, 24),
                Spacing = 14,
                Children =
                {
                    Encabezado(),
                    Tarjeta("Servidor", _url),
                    Tarjeta("1. Buscar vuelo",
                        rutaFila,
                        Etiqueta("Fecha de viaje"), _fecha,
                        buscar, _cargando,
                        _resultado, _resultadoDetalle),
                    Tarjeta("2. Asientos",
                        Etiqueta("Libre · seleccionado · ocupado"),
                        _asientos),
                    Tarjeta("3. Pasajero",
                        _cedula, _nombres, _correo,
                        _formaPago, _cuotas,
                        _comprar, qr),
                    Tarjeta("Factura", _factura),
                    _estado
                }
            }
        };
    }

    private static Border Encabezado()
    {
        var stack = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                new Label { Text = "✈  Viajecitos SA", FontSize = 26, FontAttributes = FontAttributes.Bold, TextColor = Colors.White },
                new Label { Text = "Boletos de Aerolíneas Cóndor · SOAP", FontSize = 13, TextColor = Color.FromArgb("#C5D7F5") }
            }
        };
        return new Border
        {
            BackgroundColor = Primario,
            Stroke = Primario,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(18),
            Content = stack
        };
    }

    private static Border Tarjeta(string titulo, params View[] contenido)
    {
        var stack = new VerticalStackLayout { Spacing = 10 };
        stack.Children.Add(new Label { Text = titulo, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Primario });
        foreach (var v in contenido) stack.Children.Add(v);
        return new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Borde,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(14),
            Content = stack
        };
    }

    private static Label Etiqueta(string texto) => new() { Text = texto, FontSize = 12, TextColor = Colors.Gray };

    private static Entry Campo(string placeholder, string? texto = null, Keyboard? keyboard = null, int max = -1) => new()
    {
        Placeholder = placeholder,
        Text = texto,
        Keyboard = keyboard ?? Keyboard.Default,
        MaxLength = max < 0 ? 100 : max,
        TextColor = Texto,
        PlaceholderColor = Colors.Gray
    };

    private static Button Boton(string texto, Color fondo) => new()
    {
        Text = texto,
        BackgroundColor = fondo,
        TextColor = Colors.White,
        FontAttributes = FontAttributes.Bold,
        CornerRadius = 12,
        HeightRequest = 48
    };

    private static View Col(View view, int column)
    {
        Grid.SetColumn(view, column);
        return view;
    }

    private CondorClients Condor()
    {
        var url = (_url.Text ?? DefaultUrl).Trim();
        Preferences.Set("condor_url", url);
        return new CondorClients(url);
    }

    private async Task BuscarAsync()
    {
        var origen = (_origen.Text ?? "").Trim().ToUpperInvariant();
        var destino = (_destino.Text ?? "").Trim().ToUpperInvariant();
        var fecha = (_fecha.Date ?? DateTime.Today).Date;
        await Ejecutar(async () =>
        {
            var condor = Condor();
            _vuelo = await condor.Vuelos().CallAsync(c => c.ObtenerVueloMayorValorAsync(origen, destino, fecha));
            _seleccion.Clear();
            _asientos.Children.Clear();
            _comprar.IsEnabled = _vuelo is not null;
            if (_vuelo is null)
            {
                _resultado.TextColor = Naranja;
                _resultado.Text = "Vuelo no Disponible";
                _resultadoDetalle.Text = $"No hay vuelos {origen} → {destino} el {fecha:dd/MM/yyyy}.";
                Estado("Sin vuelos para la búsqueda");
                return;
            }
            _resultado.TextColor = Primario;
            _resultado.Text = $"★ Mayor valor  ·  #{_vuelo.Id}";
            _resultadoDetalle.Text = $"{_vuelo.NombreOrigen} → {_vuelo.NombreDestino}\n" +
                                     $"{_vuelo.HoraSalida:dd/MM/yyyy HH:mm}  ·  ${_vuelo.Valor:N2}  ·  {_vuelo.AsientosDisponibles} libres";
            var id = _vuelo.Id;
            var ocupados = await condor.Vuelos().CallAsync(c => c.AsientosOcupadosAsync(id));
            DibujarAsientos(_vuelo.Capacidad, ocupados);
            Estado($"Vuelo #{id} cargado · elija sus asientos");
        });
    }

    private void DibujarAsientos(int capacidad, string[] ocupados)
    {
        _asientos.ColumnDefinitions.Clear();
        _asientos.RowDefinitions.Clear();
        _asientos.Children.Clear();
        for (var c = 0; c < 7; c++)
            _asientos.ColumnDefinitions.Add(new ColumnDefinition(c == 3 ? new GridLength(14) : GridLength.Star));
        var filas = (int)Math.Ceiling(capacidad / 6.0);
        for (var f = 0; f < filas; f++) _asientos.RowDefinitions.Add(new RowDefinition(44));

        for (var k = 0; k < capacidad; k++)
        {
            var codigo = $"{k / 6 + 1}{Letras[k % 6]}";
            var ocupado = ocupados.Contains(codigo);
            var boton = new Button
            {
                Text = ocupado ? "✖" : codigo,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                Padding = 0,
                CornerRadius = 8,
                HeightRequest = 44,
                BackgroundColor = ocupado ? Ocupado : Libre,
                TextColor = ocupado ? Colors.White : Primario
            };
            if (!ocupado)
            {
                boton.Clicked += (_, _) =>
                {
                    var seleccionado = !_seleccion.Contains(codigo);
                    if (seleccionado) _seleccion.Add(codigo); else _seleccion.Remove(codigo);
                    boton.BackgroundColor = seleccionado ? Acento : Libre;
                    boton.TextColor = seleccionado ? Colors.White : Primario;
                };
            }
            var col = k % 6;
            _asientos.Add(boton, col >= 3 ? col + 1 : col, k / 6);
        }
    }

    private async Task ComprarAsync()
    {
        if (_vuelo is null) return;
        if (_seleccion.Count == 0)
        {
            Estado("Seleccione al menos un asiento");
            return;
        }
        var formaPago = (string)_formaPago.SelectedItem;
        var request = new CompraRequest
        {
            VueloId = _vuelo.Id,
            Cedula = (_cedula.Text ?? "").Trim(),
            Nombres = (_nombres.Text ?? "").Trim(),
            Correo = string.IsNullOrWhiteSpace(_correo.Text) ? null : _correo.Text.Trim(),
            Asientos = _seleccion.OrderBy(s => s).ToArray(),
            FormaPago = formaPago,
            Cuotas = formaPago == "CREDITO" ? (int)_cuotas.SelectedItem : null
        };
        await Ejecutar(async () =>
        {
            var factura = await Condor().Compras().CallAsync(c => c.ComprarBoletoAsync(request));
            MostrarFactura(factura);
            Estado($"Compra registrada · {factura.NumeroFactura}");
            await DisplayAlertAsync("Compra registrada", $"Factura {factura.NumeroFactura} por ${factura.Total:N2}", "OK");
            await BuscarAsync();
        });
    }

    private async Task ConfirmarQrAsync()
    {
        var referencia = await DisplayPromptAsync("Pago QR", "Ingrese la referencia (QR-...)");
        if (string.IsNullOrWhiteSpace(referencia)) return;
        await Ejecutar(async () =>
        {
            var factura = await Condor().Compras().CallAsync(c => c.ConfirmarPagoQrAsync(referencia.Trim()));
            MostrarFactura(factura);
            Estado($"Pago QR confirmado · {factura.NumeroFactura}");
        });
    }

    private void MostrarFactura(FacturaDto f)
    {
        var texto =
            $"AEROLÍNEAS CÓNDOR · Viajecitos SA\n" +
            $"FACTURA {f.NumeroFactura}  ({f.Estado})\n" +
            $"{f.Fecha:dd/MM/yyyy HH:mm}\n\n" +
            $"Cliente: {f.Nombres}\nC.I.: {f.Cedula}\n" +
            $"Vuelo #{f.Vuelo.Id}: {f.Vuelo.CiudadOrigen} → {f.Vuelo.CiudadDestino}\n" +
            $"Asientos: {string.Join(", ", f.Asientos)}\n\n" +
            $"Subtotal  ${f.Subtotal,10:N2}\n" +
            $"IVA 15%   ${f.Iva,10:N2}\n" +
            $"TOTAL     ${f.Total,10:N2}\n" +
            $"Pago: {f.FormaPago}\n";
        if (f.ReferenciaQr is not null) texto += $"Referencia QR: {f.ReferenciaQr}\n";
        if (f.Amortizacion.Length > 0)
        {
            texto += $"\nAMORTIZACIÓN ({f.Cuotas} cuotas, {f.TasaAnual:N2}%)\n" +
                     " N°      Cuota    Interés      Saldo\n";
            foreach (var r in f.Amortizacion)
                texto += $"{r.Numero,3} {r.Cuota,10:N2} {r.Interes,9:N2} {r.Saldo,10:N2}\n";
        }
        _factura.Text = texto;
    }

    private void Estado(string texto) => _estado.Text = texto;

    private async Task Ejecutar(Func<Task> accion)
    {
        try
        {
            _cargando.IsVisible = true;
            _cargando.IsRunning = true;
            await accion();
        }
        catch (Exception ex)
        {
            Estado("Error: " + CondorClients.ErrorMessage(ex));
            await DisplayAlertAsync("Viajecitos SA", CondorClients.ErrorMessage(ex), "OK");
        }
        finally
        {
            _cargando.IsRunning = false;
            _cargando.IsVisible = false;
        }
    }
}

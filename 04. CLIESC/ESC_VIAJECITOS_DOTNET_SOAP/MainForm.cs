using System.Globalization;
using CondorClient;
using CondorClient.Compras;
using VueloDto = CondorClient.Vuelos.VueloDto;

namespace ESC_VIAJECITOS_DOTNET_SOAP;

/// <summary>Viajecitos SA desktop client: search, seat selection, purchase and invoice via SOAP.</summary>
public class MainForm : Form
{
    private static readonly Color Azul = Color.FromArgb(11, 61, 145);
    private static readonly Color AzulSuave = Color.FromArgb(227, 238, 253);
    private static readonly Color Verde = Color.FromArgb(46, 125, 50);
    private static readonly Color Naranja = Color.FromArgb(230, 81, 0);
    private static readonly Color Ocupado = Color.FromArgb(239, 154, 154);
    private static readonly Color Fondo = Color.FromArgb(243, 246, 251);
    private const string Letras = "ABCDEF";

    private readonly CondorClients _condor;
    private VueloDto? _vuelo;

    private readonly ComboBox _origen = Lista(150);
    private readonly ComboBox _destino = Lista(150);
    private readonly DateTimePicker _fecha = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = new DateTime(2026, 12, 20) };
    private readonly Button _buscar = Boton("Buscar vuelo", Azul, 130);
    private readonly Label _rutaTitulo = Etiqueta(new Font("Segoe UI Semibold", 13f), Azul);
    private readonly Label _rutaDetalle = Etiqueta(new Font("Segoe UI", 9.5f), Color.DimGray);
    private readonly Label _precio = Etiqueta(new Font("Segoe UI", 22f, FontStyle.Bold), Azul, ContentAlignment.MiddleRight);
    private readonly FlowLayoutPanel _asientos = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(10) };
    private readonly Label _leyenda = Etiqueta(new Font("Segoe UI", 9f), Color.DimGray);
    private readonly TextBox _cedula = Caja();
    private readonly TextBox _nombres = Caja();
    private readonly TextBox _correo = Caja();
    private readonly ComboBox _formaPago = Lista(120);
    private readonly ComboBox _cuotas = Lista(70);
    private readonly Button _comprar = Boton("Comprar boleto", Verde, 170);
    private readonly Button _confirmarQr = Boton("Confirmar pago QR", Naranja, 170);
    private readonly TextBox _factura = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font("Consolas", 10f), Padding = new Padding(8)
    };
    private readonly DataGridView _amortizacion = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        RowHeadersVisible = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly Label _estado = Etiqueta(new Font("Segoe UI", 9f), Color.White);

    public MainForm(string baseUrl)
    {
        _condor = new CondorClients(baseUrl);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-EC");
        Text = "Viajecitos SA · Escritorio";
        ClientSize = new Size(1240, 780);
        MinimumSize = new Size(1080, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Fondo;
        Font = new Font("Segoe UI", 9.5f);

        _formaPago.Items.AddRange(["CONTADO", "CREDITO", "QR"]);
        _formaPago.SelectedIndex = 0;
        _cuotas.Items.AddRange([3, 6, 12]);
        _cuotas.SelectedIndex = 0;
        _cuotas.Enabled = false;
        _formaPago.SelectedIndexChanged += (_, _) => _cuotas.Enabled = (string)_formaPago.SelectedItem! == "CREDITO";

        _buscar.Click += async (_, _) => await BuscarAsync();
        _comprar.Click += async (_, _) => await ComprarAsync();
        _confirmarQr.Click += async (_, _) => await ConfirmarQrAsync();

        _leyenda.Text = "Azul claro: libre     Azul: seleccionado     Rojo: ocupado";
        _estado.Text = $"  Conectado a {baseUrl}";
        EstilarTabla();

        Controls.Add(ConstruirRaiz());
        Load += async (_, _) => await CargarCiudadesAsync();
    }

    private Control ConstruirRaiz()
    {
        var raiz = Tabla(1, 4);
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        var encabezado = Etiqueta(new Font("Segoe UI Semibold", 15f), Color.White);
        encabezado.BackColor = Azul;
        encabezado.Text = "  Viajecitos SA   ·   Venta de boletos de Aerolíneas Cóndor";
        encabezado.TextAlign = ContentAlignment.MiddleLeft;

        _estado.BackColor = Azul;
        _estado.TextAlign = ContentAlignment.MiddleLeft;

        raiz.Controls.Add(encabezado, 0, 0);
        raiz.Controls.Add(BarraBusqueda(), 0, 1);
        raiz.Controls.Add(Cuerpo(), 0, 2);
        raiz.Controls.Add(_estado, 0, 3);
        return raiz;
    }

    private Control BarraBusqueda()
    {
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 14, 16, 8), WrapContents = false
        };
        barra.Controls.AddRange([Rotulo("Origen"), _origen, Rotulo("Destino"), _destino, Rotulo("Fecha de viaje"), _fecha, _buscar]);
        return barra;
    }

    private Control Cuerpo()
    {
        var cuerpo = Tabla(2, 1);
        cuerpo.Padding = new Padding(12, 10, 12, 10);
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cuerpo.Controls.Add(Izquierda(), 0, 0);
        cuerpo.Controls.Add(Derecha(), 1, 0);
        return cuerpo;
    }

    private Control Izquierda()
    {
        var izq = Tabla(1, 3);
        izq.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        izq.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        izq.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        izq.RowStyles.Add(new RowStyle(SizeType.Absolute, 230));

        var resultado = Tabla(2, 2, Color.White);
        resultado.Padding = new Padding(12);
        resultado.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        resultado.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        resultado.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        resultado.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        resultado.Controls.Add(_rutaTitulo, 0, 0);
        resultado.Controls.Add(_rutaDetalle, 0, 1);
        resultado.Controls.Add(_precio, 1, 0);
        resultado.SetRowSpan(_precio, 2);

        var asientos = Tabla(1, 2, Color.White);
        asientos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        asientos.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        asientos.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        asientos.Controls.Add(_leyenda, 0, 0);
        asientos.Controls.Add(_asientos, 0, 1);

        izq.Controls.Add(Tarjeta("Resultado", resultado), 0, 0);
        izq.Controls.Add(Tarjeta("Asientos", asientos), 0, 1);
        izq.Controls.Add(Tarjeta("Datos del pasajero", Pasajero()), 0, 2);
        return izq;
    }

    private Control Pasajero()
    {
        var t = Tabla(4, 4, Color.White);
        t.Padding = new Padding(4);
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (var r = 0; r < 3; r++) t.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        Ubicar(t, Rotulo("Cédula"), 0, 0);
        Ubicar(t, _cedula, 1, 0);
        Ubicar(t, Rotulo("Nombres"), 2, 0);
        Ubicar(t, _nombres, 3, 0);
        Ubicar(t, Rotulo("Correo"), 0, 1);
        Ubicar(t, _correo, 1, 1, 3);
        Ubicar(t, Rotulo("Forma de pago"), 0, 2);
        Ubicar(t, _formaPago, 1, 2);
        Ubicar(t, Rotulo("Cuotas"), 2, 2);
        Ubicar(t, _cuotas, 3, 2);

        var botones = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0, 8, 0, 0) };
        botones.Controls.AddRange([_comprar, _confirmarQr]);
        Ubicar(t, botones, 0, 3, 4);
        return t;
    }

    private Control Derecha()
    {
        var der = Tabla(1, 2);
        der.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        der.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        der.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        der.Controls.Add(Tarjeta("Factura", _factura), 0, 0);
        der.Controls.Add(Tarjeta("Tabla de amortización", _amortizacion), 0, 1);
        return der;
    }

    private async Task CargarCiudadesAsync()
    {
        try
        {
            var ciudades = await _condor.Vuelos().CallAsync(c => c.ListarCiudadesAsync());
            var items = ciudades.Select(c => new Opcion(c.Codigo, $"{c.Codigo} · {c.Nombre}")).ToArray();
            _origen.Items.AddRange(items);
            _destino.Items.AddRange(items);
            _origen.SelectedItem = items.FirstOrDefault(i => i.Codigo == "UIO");
            _destino.SelectedItem = items.FirstOrDefault(i => i.Codigo == "GYE");
            Estado($"Conectado · {ciudades.Length} ciudades cargadas");
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    private async Task BuscarAsync()
    {
        if (_origen.SelectedItem is not Opcion o || _destino.SelectedItem is not Opcion d) return;
        try
        {
            UseWaitCursor = true;
            _vuelo = await _condor.Vuelos().CallAsync(c => c.ObtenerVueloMayorValorAsync(o.Codigo, d.Codigo, _fecha.Value.Date));
            _asientos.Controls.Clear();
            _comprar.Enabled = _vuelo is not null;
            _rutaDetalle.ForeColor = Color.DimGray;
            _precio.Text = "";
            if (_vuelo is null)
            {
                _rutaTitulo.ForeColor = Naranja;
                _rutaTitulo.Text = "Vuelo no Disponible";
                _rutaDetalle.Text = $"No hay vuelos {o.Codigo} → {d.Codigo} el {_fecha.Value:dd/MM/yyyy}.";
                Estado("Sin vuelos para la búsqueda");
                return;
            }
            _rutaTitulo.ForeColor = Azul;
            _rutaTitulo.Text = $"★ Mayor valor · #{_vuelo.Id}   {_vuelo.NombreOrigen} → {_vuelo.NombreDestino}";
            _rutaDetalle.Text = $"Salida {_vuelo.HoraSalida:dd/MM/yyyy HH:mm}   ·   {_vuelo.AsientosDisponibles} de {_vuelo.Capacidad} asientos libres";
            _precio.Text = $"${_vuelo.Valor:N2}";

            var vueloId = _vuelo.Id;
            var ocupados = await _condor.Vuelos().CallAsync(c => c.AsientosOcupadosAsync(vueloId));
            DibujarAsientos(_vuelo.Capacidad, ocupados);
            Estado($"Vuelo #{_vuelo.Id} cargado · elija sus asientos");
        }
        catch (Exception ex)
        {
            Error(ex);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void DibujarAsientos(int capacidad, string[] ocupados)
    {
        _asientos.Controls.Clear();
        for (var k = 0; k < capacidad; k++)
        {
            var codigo = $"{k / 6 + 1}{Letras[k % 6]}";
            var ocupado = ocupados.Contains(codigo);
            var cb = new CheckBox
            {
                Text = codigo,
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(54, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(k % 6 == 3 ? 24 : 4, 4, 4, 4),
                BackColor = ocupado ? Ocupado : AzulSuave,
                ForeColor = ocupado ? Color.White : Color.FromArgb(30, 40, 60),
                Enabled = !ocupado,
                Cursor = ocupado ? Cursors.No : Cursors.Hand
            };
            cb.FlatAppearance.BorderColor = Color.LightSteelBlue;
            cb.FlatAppearance.CheckedBackColor = Azul;
            cb.FlatAppearance.MouseOverBackColor = Color.FromArgb(200, 220, 250);
            cb.CheckedChanged += (_, _) => cb.ForeColor = cb.Checked ? Color.White : Color.FromArgb(30, 40, 60);
            _asientos.Controls.Add(cb);
            if (k % 6 == 5) _asientos.SetFlowBreak(cb, true);
        }
    }

    private async Task ComprarAsync()
    {
        if (_vuelo is null) return;
        var asientos = _asientos.Controls.OfType<CheckBox>().Where(c => c.Checked).Select(c => c.Text).ToArray();
        if (asientos.Length == 0)
        {
            Estado("Seleccione al menos un asiento");
            return;
        }
        var formaPago = (string)_formaPago.SelectedItem!;
        var request = new CompraRequest
        {
            VueloId = _vuelo.Id,
            Cedula = _cedula.Text.Trim(),
            Nombres = _nombres.Text.Trim(),
            Correo = string.IsNullOrWhiteSpace(_correo.Text) ? null : _correo.Text.Trim(),
            Asientos = asientos,
            FormaPago = formaPago,
            Cuotas = formaPago == "CREDITO" ? (int)_cuotas.SelectedItem! : null
        };
        try
        {
            UseWaitCursor = true;
            var factura = await _condor.Compras().CallAsync(c => c.ComprarBoletoAsync(request));
            MostrarFactura(factura);
            Estado($"Compra registrada · {factura.NumeroFactura} · total ${factura.Total:N2}");
            await BuscarAsync();
        }
        catch (Exception ex)
        {
            Error(ex);
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private async Task ConfirmarQrAsync()
    {
        var referencia = Microsoft.VisualBasic.Interaction.InputBox("Referencia QR (QR-...)", "Confirmar pago QR");
        if (string.IsNullOrWhiteSpace(referencia)) return;
        try
        {
            var factura = await _condor.Compras().CallAsync(c => c.ConfirmarPagoQrAsync(referencia.Trim()));
            MostrarFactura(factura);
            Estado($"Pago QR confirmado · {factura.NumeroFactura}");
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    private void MostrarFactura(FacturaDto f)
    {
        var nl = Environment.NewLine;
        _factura.Text =
            $"  AEROLÍNEAS CÓNDOR  ·  vendido por Viajecitos SA{nl}" +
            $"  FACTURA {f.NumeroFactura}   ·   Compra #{f.CompraId}{nl}" +
            $"  Fecha: {f.Fecha:dd/MM/yyyy HH:mm}   ·   Estado: {f.Estado}{nl}{nl}" +
            $"  Cliente:   {f.Nombres}  (C.I. {f.Cedula}){nl}" +
            $"  Vuelo #{f.Vuelo.Id}:  {f.Vuelo.NombreOrigen} → {f.Vuelo.NombreDestino}{nl}" +
            $"  Salida:    {f.Vuelo.HoraSalida:dd/MM/yyyy HH:mm}{nl}" +
            $"  Asientos:  {string.Join(", ", f.Asientos)}   ×   ${f.PrecioUnitario:N2}{nl}{nl}" +
            $"  Subtotal:  ${f.Subtotal,10:N2}{nl}" +
            $"  IVA 15%:   ${f.Iva,10:N2}{nl}" +
            $"  TOTAL:     ${f.Total,10:N2}{nl}{nl}" +
            $"  Forma de pago: {f.FormaPago}" + (f.Cuotas is null ? "" : $"  ({f.Cuotas} cuotas al {f.TasaAnual:N2}% anual)") + nl +
            (f.ReferenciaQr is null ? "" : $"  Referencia QR: {f.ReferenciaQr}{nl}");
        _amortizacion.DataSource = f.Amortizacion
            .Select(r => new
            {
                N = r.Numero,
                Cuota = r.Cuota.ToString("N2"),
                Interés = r.Interes.ToString("N2"),
                Capital = r.Capital.ToString("N2"),
                Saldo = r.Saldo.ToString("N2")
            })
            .ToList();
    }

    private void EstilarTabla()
    {
        _amortizacion.EnableHeadersVisualStyles = false;
        _amortizacion.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _amortizacion.ColumnHeadersDefaultCellStyle.BackColor = Azul;
        _amortizacion.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _amortizacion.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
        _amortizacion.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 249, 253);
        _amortizacion.DefaultCellStyle.SelectionBackColor = AzulSuave;
        _amortizacion.DefaultCellStyle.SelectionForeColor = Color.Black;
    }

    private void Estado(string texto) => _estado.Text = "  " + texto;

    private void Error(Exception ex)
    {
        Estado("Error: " + CondorClients.ErrorMessage(ex));
        MessageBox.Show(this, CondorClients.ErrorMessage(ex), "Viajecitos SA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static Control Tarjeta(string titulo, Control contenido)
    {
        var caja = new GroupBox
        {
            Text = titulo, Dock = DockStyle.Fill, BackColor = Color.White,
            ForeColor = Color.FromArgb(11, 61, 145), Font = new Font("Segoe UI Semibold", 9.5f),
            Padding = new Padding(8), Margin = new Padding(0, 0, 0, 10)
        };
        contenido.Dock = DockStyle.Fill;
        caja.Controls.Add(contenido);
        return caja;
    }

    private static TableLayoutPanel Tabla(int columnas, int filas, Color? fondo = null) => new()
    {
        Dock = DockStyle.Fill, ColumnCount = columnas, RowCount = filas, BackColor = fondo ?? Color.FromArgb(243, 246, 251),
        Margin = new Padding(0)
    };

    private static void Ubicar(TableLayoutPanel t, Control c, int columna, int fila, int span = 1)
    {
        if (c is TextBox or ComboBox) c.Dock = DockStyle.Fill;
        t.Controls.Add(c, columna, fila);
        if (span > 1) t.SetColumnSpan(c, span);
    }

    private static Label Rotulo(string texto) => new()
    {
        Text = texto, AutoSize = true, Margin = new Padding(0, 8, 6, 0), ForeColor = Color.FromArgb(60, 70, 90)
    };

    private static Label Etiqueta(Font fuente, Color color, ContentAlignment alineacion = ContentAlignment.MiddleLeft) => new()
    {
        Font = fuente, ForeColor = color, AutoSize = false, Dock = DockStyle.Fill, TextAlign = alineacion
    };

    private static Button Boton(string texto, Color fondo, int ancho) => new()
    {
        Text = texto, Width = ancho, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = fondo, ForeColor = Color.White,
        Font = new Font("Segoe UI Semibold", 9.5f), Cursor = Cursors.Hand, Margin = new Padding(4, 2, 6, 2)
    };

    private static ComboBox Lista(int ancho) => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Width = ancho, FlatStyle = FlatStyle.Flat
    };

    private static TextBox Caja() => new() { BorderStyle = BorderStyle.FixedSingle };

    private sealed record Opcion(string Codigo, string Texto)
    {
        public override string ToString() => Texto;
    }
}

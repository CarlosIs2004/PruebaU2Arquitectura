using Microsoft.EntityFrameworkCore;
using WS_CONDOR_DOTNET_SOAP.Models;

namespace WS_CONDOR_DOTNET_SOAP.Data;

/// <summary>Maps the existing CONDOR schema (03. BDD/nube/condor.sql). No migrations.</summary>
public class CondorContext(DbContextOptions<CondorContext> options) : DbContext(options)
{
    public DbSet<Ciudad> Ciudades => Set<Ciudad>();
    public DbSet<Vuelo> Vuelos => Set<Vuelo>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<Boleto> Boletos => Set<Boleto>();
    public DbSet<Amortizacion> Amortizaciones => Set<Amortizacion>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Ciudad>(e =>
        {
            e.ToTable("CIUDAD");
            e.HasKey(x => x.Codigo);
            e.Property(x => x.Codigo).HasColumnName("CODIGO");
            e.Property(x => x.Nombre).HasColumnName("NOMBRE");
            e.Property(x => x.Pais).HasColumnName("PAIS");
            e.Property(x => x.Aeropuerto).HasColumnName("AEROPUERTO");
            e.Property(x => x.Latitud).HasColumnName("LATITUD").HasPrecision(9, 6);
            e.Property(x => x.Longitud).HasColumnName("LONGITUD").HasPrecision(9, 6);
        });

        b.Entity<Vuelo>(e =>
        {
            e.ToTable("VUELO");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID");
            e.Property(x => x.CiudadOrigen).HasColumnName("CIUDAD_ORIGEN");
            e.Property(x => x.CiudadDestino).HasColumnName("CIUDAD_DESTINO");
            e.Property(x => x.Valor).HasColumnName("VALOR").HasPrecision(7, 2);
            e.Property(x => x.HoraSalida).HasColumnName("HORA_SALIDA").HasColumnType("datetime");
            e.Property(x => x.Capacidad).HasColumnName("CAPACIDAD");
            e.HasOne(x => x.Origen).WithMany().HasForeignKey(x => x.CiudadOrigen);
            e.HasOne(x => x.Destino).WithMany().HasForeignKey(x => x.CiudadDestino);
        });

        b.Entity<Cliente>(e =>
        {
            e.ToTable("CLIENTE");
            e.HasKey(x => x.Cedula);
            e.Property(x => x.Cedula).HasColumnName("CEDULA");
            e.Property(x => x.Nombres).HasColumnName("NOMBRES");
            e.Property(x => x.Correo).HasColumnName("CORREO");
            e.Property(x => x.Telefono).HasColumnName("TELEFONO");
        });

        b.Entity<Compra>(e =>
        {
            e.ToTable("COMPRA");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID");
            e.Property(x => x.NumeroFactura).HasColumnName("NUMERO_FACTURA");
            e.Property(x => x.VueloId).HasColumnName("VUELO_ID");
            e.Property(x => x.Cedula).HasColumnName("CEDULA");
            e.Property(x => x.Fecha).HasColumnName("FECHA").HasColumnType("datetime");
            e.Property(x => x.FormaPago).HasColumnName("FORMA_PAGO");
            e.Property(x => x.Estado).HasColumnName("ESTADO");
            e.Property(x => x.Cantidad).HasColumnName("CANTIDAD");
            e.Property(x => x.Subtotal).HasColumnName("SUBTOTAL").HasPrecision(9, 2);
            e.Property(x => x.Iva).HasColumnName("IVA").HasPrecision(9, 2);
            e.Property(x => x.Total).HasColumnName("TOTAL").HasPrecision(9, 2);
            e.Property(x => x.Cuotas).HasColumnName("CUOTAS");
            e.Property(x => x.TasaAnual).HasColumnName("TASA_ANUAL").HasPrecision(5, 2);
            e.Property(x => x.ReferenciaQr).HasColumnName("REFERENCIA_QR");
            e.HasOne(x => x.Vuelo).WithMany().HasForeignKey(x => x.VueloId);
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.Cedula);
            e.HasMany(x => x.Boletos).WithOne().HasForeignKey(x => x.CompraId);
            e.HasMany(x => x.Amortizaciones).WithOne().HasForeignKey(x => x.CompraId);
        });

        b.Entity<Boleto>(e =>
        {
            e.ToTable("BOLETO");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("ID");
            e.Property(x => x.CompraId).HasColumnName("COMPRA_ID");
            e.Property(x => x.VueloId).HasColumnName("VUELO_ID");
            e.Property(x => x.Asiento).HasColumnName("ASIENTO");
            e.Property(x => x.Precio).HasColumnName("PRECIO").HasPrecision(7, 2);
        });

        b.Entity<Amortizacion>(e =>
        {
            e.ToTable("AMORTIZACION");
            e.HasKey(x => new { x.CompraId, x.Numero });
            e.Property(x => x.CompraId).HasColumnName("COMPRA_ID");
            e.Property(x => x.Numero).HasColumnName("NUMERO");
            e.Property(x => x.Cuota).HasColumnName("CUOTA").HasPrecision(9, 2);
            e.Property(x => x.Interes).HasColumnName("INTERES").HasPrecision(9, 2);
            e.Property(x => x.Capital).HasColumnName("CAPITAL").HasPrecision(9, 2);
            e.Property(x => x.Saldo).HasColumnName("SALDO").HasPrecision(9, 2);
        });
    }
}

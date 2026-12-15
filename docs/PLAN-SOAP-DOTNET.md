# Plan: TicketPremium FIFA 2026 con SOAP + .NET

> **Estado (15/12/2026):** plan para la opción **SOAP + .NET** de la decisión D1 de [PLAN.md](PLAN.md). El docente todavía no eligió la tecnología. Este documento agrega solo lo propio de .NET: los requisitos, los contratos, los casos de prueba y las fases generales siguen en `PLAN.md`.

## 1. ¿Hace falta Windows?

Casi nunca. .NET 10 y CoreWCF corren en Linux, así que los servidores, la web, la consola y el móvil se desarrollan y se ejecutan en Fedora.

| Pieza | Fedora (este equipo) | Windows |
|---|---|---|
| FIFA, Banco y TicketPremium (CoreWCF sobre ASP.NET Core) | Sí, también en Docker | Sí |
| SQL Server | Sí, en Docker (fase A) | Sí |
| Web MVC (Razor) | Sí | Sí |
| Consola | Sí | Sí |
| Móvil con .NET MAUI | Sí, solo Android | Sí |
| Escritorio con Avalonia | Sí | Sí |
| Escritorio con WinForms o WPF | Compila (con `EnableWindowsTargeting`), pero no se ejecuta | Sí |
| WCF clásico o ASMX (.NET Framework 4.8) | No | Sí |
| Visual Studio | No existe para Linux: se usa VS Code con C# Dev Kit y la extensión .NET MAUI, o JetBrains Rider | Sí |

**Windows hace falta solo en dos casos:** si el escritorio es WinForms o WPF, o si el docente exige WCF clásico. Lo segundo es poco probable: la tarea TI.2.2 del curso (`Parcial_2/TI.2.2.APIs_PUBLICOS_en_C_Sharp_y_SQL_NRC36883`) ya es ASP.NET Core MVC sobre `net10.0`.

**Qué SDK usar.** Este equipo tiene dos:

| SDK | Ruta | ¿Sirve? |
|---|---|---|
| Fedora, 8.0.134 | `/usr/bin/dotnet` | No. Es la versión 8, que no compila `net10.0`. Además, Fedora compila .NET desde el código fuente y su SDK no ofrece las cargas de trabajo de Android ni de MAUI |
| Microsoft, 10.0.402 | `~/.dotnet` | Sí: es el que hay que usar (sección 9) |

El SDK de Android ya está en `~/Android/Sdk`, porque lo usó la versión de referencia.

## 2. Tecnologías

Versiones vigentes al 15/12/2026; se confirman al iniciar la fase B.

| Pieza | Elección | Motivo |
|---|---|---|
| Plataforma | .NET 10 (LTS) | Es la que usa el curso (TI.2.2) y tiene soporte largo |
| Servicios SOAP | CoreWCF 1.9 sobre ASP.NET Core, con `BasicHttpBinding` (SOAP 1.1) y el WSDL publicado en `?wsdl` | Es la continuación de WCF para .NET moderno, con soporte de Microsoft. El binding básico lo entienden `dotnet-svcutil`, Android, SoapUI y un sobre escrito a mano |
| Clientes SOAP | Proxies generados con `dotnet-svcutil` desde el WSDL | Herramienta de línea de comandos que funciona en Linux |
| Datos | EF Core con SQL Server, generado desde las bases existentes (`dotnet ef dbcontext scaffold`), sin migraciones de EF | A diferencia de la TI.2.2, acá el esquema ya existe y lo definen los scripts de `database/`. Si las migraciones de EF también lo modificaran, habría dos fuentes del esquema |
| Web MVC | ASP.NET Core MVC con Razor, dentro de TicketPremium (decisión N1) | Igual que la TI.2.2 |
| Escritorio | Avalonia o WinForms (decisión N2) | Avalonia corre en Fedora; WinForms, solo en Windows |
| Móvil | .NET MAUI, solo Android | Todo el proyecto queda en C# |
| Claves | BCrypt.Net-Next | Verifica los hashes BCrypt de los usuarios de prueba |
| Reloj | `TimeProvider`, con `FakeTimeProvider` en las pruebas | Permite probar partidos pasados y reservas vencidas sin esperar |
| Mashups | `HttpClient` para Frankfurter, QRCoder para generar los QR, y el JavaScript de la referencia para el mapa, las rutas y la lectura de QR | El JavaScript corre en el navegador: se reutiliza y solo cambian sus llamadas al servidor |
| Pruebas | xUnit | |

## 3. Estructura de la solución

Se agrega a lo que ya existe (`database/`, `docs/` y `scripts/`):

```text
PruebaU2Arquitectura/
├── contracts/                 WSDL y XSD publicados por cada sistema
├── servers/
│   ├── Fifa/                  CoreWCF → FifaDB
│   ├── Banco/                 CoreWCF → BancoDB
│   └── TicketPremium/         CoreWCF y MVC → TicketPremiumDB; proxies de FIFA y del Banco
├── clients/
│   ├── TicketPremium.Client/  proxy de TicketPremium, compartido por los tres clientes
│   ├── Console/
│   ├── Desktop/
│   └── Mobile/                .NET MAUI (Android)
└── tests/                     un proyecto xUnit por servidor
```

- **Ningún proyecto referencia a otro sistema.** TicketPremium no usa clases de FIFA ni del Banco: genera su proxy desde el WSDL publicado. Es el equivalente en código de "ningún sistema lee la base de otro", y demuestra R18 y R19.
- Cada servidor separa las capas en carpetas: `Soap` (exposición: interfaz, DTO e implementación CoreWCF), `Services` (reglas de negocio) y `Data` (repositorio y modelo: `DbContext` y entidades de EF Core).
- Los DTO del contrato nunca son las entidades de EF: así no se filtran columnas como el hash de la clave.
- FIFA y el Banco solo se publican en `127.0.0.1`. TicketPremium escucha en todas las interfaces, para que el teléfono llegue por Wi-Fi.

## 4. Contratos en CoreWCF

Cada operación de la sección 4 de `PLAN.md` es un `[OperationContract]` con el mismo nombre. Por ejemplo, en FIFA:

```csharp
[ServiceContract(Namespace = "urn:fifa:2026")]
public interface IFifaService
{
    [OperationContract]
    List<PartidoDto> ListarPartidosDisponibles();

    [OperationContract]
    [FaultContract(typeof(ErrorServicio))]
    List<LocalidadDto> ListarLocalidades(string codigoPartido);
}
```

| Tema | Regla |
|---|---|
| Espacio de nombres | Uno fijo por sistema: `urn:fifa:2026`, `urn:banco:2026` y `urn:ticketpremium:2026`. Si no se define, queda `http://tempuri.org/` en el WSDL, y cambiarlo después rompe los proxies |
| DTO | `[DataContract]` y `[DataMember]` |
| Errores | `FaultException<ErrorServicio>` con el código de la tabla de errores de `PLAN.md`, declarado con `[FaultContract]`. `IncludeExceptionDetailInFaults` no se activa, para no enviar trazas internas al cliente |
| Dinero | `decimal`, que en el WSDL es `xs:decimal`. Nunca `double` |
| Fechas de los partidos | `DateTime` sin zona (`Kind = Unspecified`), como `DATETIME2` en la base. Con `Local` o `Utc`, el XML lleva la zona horaria y un cliente en otra zona mostraría otra hora |
| Token de sesión | Cabecera SOAP `Token`. El servidor la valida en un solo lugar; los clientes la agregan con un `IClientMessageInspector` |
| Tamaño de las respuestas | `MaxReceivedMessageSize` en 1 MB en todos los clientes. El límite por defecto es 64 KB, y la lista de partidos (104) y la de asientos de un partido (230) se acercan a él |
| WSDL | Se guarda en `contracts/`, y un script (`scripts/generate-proxies.sh`) genera todos los proxies desde ahí. Así se generan sin los servidores encendidos y cualquier cambio de contrato aparece en el diff |

## 5. Detalles de .NET que cambian resultados

| Tema | Qué hacer | Qué pasa si no |
|---|---|---|
| Redondeo | `Math.Round(valor, 2, MidpointRounding.AwayFromZero)` | `Math.Round` redondea al par por defecto y los centavos no coinciden con los casos de prueba de `PLAN.md` |
| "Hoy" | Zona horaria configurada (`America/Guayaquil`), leída con `TimeZoneInfo.FindSystemTimeZoneById`, y la hora actual siempre desde `TimeProvider` | Windows ignora la variable `TZ`: la misma aplicación cambiaría de día según el equipo donde corra |
| Claves | `BCrypt.Net.BCrypt.Verify` | Con el hash de ASP.NET Identity, los usuarios de prueba no pueden entrar |
| Conexión | Cadena desde variables de entorno (`ConnectionStrings__Fifa` y equivalentes), con el usuario propio de cada sistema (`fifa_app`, `banco_app`, `ticket_app`). Con el SQL Server de Docker, `TrustServerCertificate=True` | `Microsoft.Data.SqlClient` cifra por defecto y rechaza el certificado autofirmado del contenedor |
| Generación del modelo | `dotnet ef dbcontext scaffold` con `--no-onconfiguring` y `--no-pluralize` | Sin el primero, EF escribe la cadena de conexión, con la contraseña, dentro del código. Sin el segundo, su singularizador en inglés genera clases como `Localidade`, `Sesione` o `Paise` |
| Venta doble | Un solo `ExecuteUpdate` condicionado a que el asiento esté libre (o su reserva haya vencido), dentro de una transacción. Si cambian menos filas que asientos pedidos, se revierte y se responde `CONFLICTO` | Leer el estado y después escribirlo permite vender el mismo asiento dos veces |
| HTTP en Android | Permitir tráfico sin TLS solo para desarrollo (`usesCleartextTraffic`). Desde el emulador, el equipo es `10.0.2.2` | Android bloquea HTTP sin TLS desde la versión 9 (API 28) |

## 6. Fases

Las fases y sus criterios de cierre son los de la sección 8 de `PLAN.md`. Con .NET, la fase B queda así:

1. Crear la solución, los tres servidores con CoreWCF y el modelo de las tres bases (sección 5).
2. FIFA expone `ListarPartidosDisponibles` real (R2): recorre toda la cadena y su respuesta es de las más grandes, así que prueba también el tamaño y las fechas. El Banco expone `Estado`. TicketPremium expone `ListarPartidos`, que delega en FIFA, y `Estado`, que consulta al Banco.
3. Guardar los WSDL en `contracts/` y generar los proxies con el script.
4. Llamar a TicketPremium desde los cuatro clientes: consola y web en Fedora, móvil en el emulador o el teléfono, y escritorio según N2.
5. Si el proxy WCF falla en Android, plan B: armar el sobre SOAP a mano con `HttpClient` y leer la respuesta con `XDocument`.
6. Agregar los tres servidores al `docker-compose.yml`, con la imagen `mcr.microsoft.com/dotnet/aspnet:10.0`.
7. Medir la memoria con todo encendido.

**Se considera terminada cuando** los cuatro clientes muestran los partidos, un `curl` (o SoapUI) con un sobre SOAP escrito a mano recibe la respuesta en XML, y `scripts/check-databases.sh` sigue pasando.

| Fase (tarea) | Qué cambia con .NET |
|---|---|
| C. FIFA (T3) | Fechas y vencimiento de reservas con `TimeProvider`. La venta doble se prueba con dos llamadas simultáneas (`Task.WhenAll`) contra el entorno desechable |
| D. Banco (T4) | Cuota, tabla y monto máximo como funciones sin base de datos, probadas con `[Theory]` y los valores de la sección 5 de `PLAN.md` |
| E1. Sesión, catálogo y CRUD (T5) | La web usa cookies de ASP.NET Core; los clientes SOAP, la cabecera `Token`. Las dos vías verifican la clave con BCrypt. Cada tabla del CRUD tiene su controlador y sus vistas Razor |
| E2. Compra (T6) | Un `BackgroundService` reintenta cada 30 segundos las facturas `PENDIENTE` |
| F. Web y mashups (T7) | Vistas Razor de las figuras 65 a 71 y QR con QRCoder. El JavaScript del mapa, las rutas y la lectura de QR se toma de `clients/web` de la referencia |
| G. Consola, escritorio y móvil (T8) | Los tres usan `TicketPremium.Client` |
| H. AWS (T9) | Solo cambian las cadenas de conexión: `Encrypt=True` con el certificado de Amazon RDS, sin `TrustServerCertificate` |
| I. Cierre (T10) | Pruebas de punta a punta con los proxies, contra el entorno desechable |

## 7. Riesgos de esta opción

| Riesgo | Mitigación |
|---|---|
| El docente espera WCF clásico (.NET Framework 4.8 con Visual Studio, solo Windows) | Preguntarlo junto con D1 (N3). CoreWCF usa los mismos atributos (`[ServiceContract]`, `[OperationContract]`), así que el código de los servicios casi no cambiaría |
| El escritorio exige Windows y la demostración es en una laptop con Fedora | Avalonia, si el docente lo acepta (N2). Si no, WinForms en otra máquina o en una máquina virtual con Windows, probado ya en la fase B |
| El proxy WCF falla en Android (usa reflexión, y la compilación Release recorta código) | Probarlo en la fase B, con el plan B del sobre armado a mano |
| El build de Android pide una versión de JDK distinta de la instalada | Confirmarlo al instalar la carga de trabajo, en la fase B |
| Usar por error el SDK de Fedora | `~/.dotnet` primero en el `PATH` (sección 9); `dotnet --list-sdks` debe mostrar 10.0 |
| CoreWCF no implementa todo lo de WCF clásico | Usar solo `BasicHttpBinding`, sin WS-Security ni sesiones de WCF |
| Proxies desactualizados después de cambiar un contrato | Regenerarlos siempre con el script, desde `contracts/` |
| Memoria: tres servidores, SQL Server y el emulador | Medir en la fase B; usar el teléfono por USB en lugar del emulador |

## 8. Decisiones de esta opción

Se suman a las de la sección 9 de `PLAN.md`.

| # | Decisión | Quién | Propuesta |
|---|---|---|---|
| N1 | La web va dentro de TicketPremium o como aplicación aparte | Estudiante | Dentro. R9 pide el MVC en el sistema de facturación, la web usa las mismas reglas sin pasar por XML y hay un proyecto menos. La web sigue invocando el servicio de FIFA, a través de TicketPremium |
| N2 | Escritorio con Avalonia (Linux y Windows) o con WinForms (solo Windows) | Docente | Avalonia, si lo acepta |
| N3 | CoreWCF sobre .NET 10 o WCF clásico sobre .NET Framework | Docente | CoreWCF |

## 9. Primeros pasos en este equipo

Agregar a `~/.zshrc`, para que el SDK de Microsoft vaya antes que el de Fedora:

```bash
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$HOME/.dotnet:$HOME/.dotnet/tools:$PATH
export ANDROID_HOME=$HOME/Android/Sdk
```

Después:

```bash
dotnet --list-sdks                                                  # debe mostrar 10.0.402
dotnet tool install --global dotnet-svcutil --allow-roll-forward
dotnet tool install --global dotnet-ef --allow-roll-forward
dotnet workload install maui-android                                # solo para el móvil
```

## Siguiente paso

Cuando el docente confirme SOAP + .NET (D1) y responda N2 y N3: la sección 9 y después la fase B.

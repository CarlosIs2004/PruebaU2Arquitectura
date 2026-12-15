# Plan: TicketPremium FIFA 2026 con SOAP + .NET

> **Estado (15/12/2026):** la tecnología está decidida: **SOAP + .NET** (decisión D1 de [PLAN.md](PLAN.md), tomada por el docente). Este es el plan de implementación; todavía no hay código. La implementación se hace en **Windows**; Fedora queda como segundo entorno. Los requisitos, los contratos, los casos de prueba y las decisiones D1-D8 siguen en `PLAN.md`.

## 1. Plataformas

.NET 10 y CoreWCF corren en Windows y en Linux. Solo el escritorio con WinForms o WPF y el WCF clásico exigen Windows.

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

Que el docente exija WCF clásico es poco probable: la tarea TI.2.2 del curso (`Parcial_2/TI.2.2.APIs_PUBLICOS_en_C_Sharp_y_SQL_NRC36883`) ya es ASP.NET Core MVC sobre `net10.0` (N3).

## 2. Entorno en Windows (principal)

| Herramienta | Uso |
|---|---|
| Visual Studio 2026 Community con las cargas de trabajo "ASP.NET and web development", ".NET desktop development" y ".NET Multi-platform App UI development" | Servidores y web, escritorio WinForms y móvil. La última carga instala el SDK de Android y el emulador |
| Docker Desktop con WSL 2 | SQL Server y, desde la fase B, los tres servidores |
| Git for Windows | Clonar y versionar |
| WSL (Ubuntu) | Ejecutar `scripts/check-databases.sh` |

Pasos:

1. Clonar la rama:

   ```powershell
   git clone -b feat/ticketpremium-replica https://github.com/CarlosIs2004/PruebaU2Arquitectura.git
   ```

   Alternativa: clonar el repositorio del curso con `--recurse-submodules` y, dentro de `Parcial_2/PruebaU2Arquitectura`, ejecutar `git switch feat/ticketpremium-replica`.
2. Crear el archivo de entorno como indica el [README](../README.md); no está en Git. Después, desde PowerShell: `docker compose up -d sqlserver db-init`.
3. Ejecutar `scripts/check-databases.sh` desde WSL, no desde Git Bash: la conversión de rutas de MSYS en Git Bash reescribe argumentos como `/opt/mssql-tools18/bin/sqlcmd` y `/dev/null` antes de que lleguen a `docker.exe`. `.gitattributes` ya fuerza LF. En Docker Desktop hay que activar la integración con Ubuntu (Settings > Resources > WSL integration).
4. Instalar las herramientas globales y comprobar el SDK:

   ```powershell
   dotnet --list-sdks                                                  # debe mostrar un SDK 10.0
   dotnet tool install --global dotnet-svcutil --allow-roll-forward
   dotnet tool install --global dotnet-ef --allow-roll-forward
   ```

Reglas del entorno:

- **Las comprobaciones nuevas son proyectos de `dotnet test`**, nunca scripts de bash: así se ejecutan desde PowerShell. `scripts/check-databases.sh` es la única excepción y corre en WSL.
- **Puertos:** cada proyecto fija el suyo (sección 5) en su `Properties/launchSettings.json`. En Visual Studio, la solución usa varios proyectos de inicio para levantar los tres servidores a la vez.
- **Cadenas de conexión:** en local, en los secretos de usuario de cada proyecto (`dotnet user-secrets init` y `dotnet user-secrets set "ConnectionStrings:Fifa" "<cadena>"`, y equivalentes). En Docker, desde variables de entorno (`ConnectionStrings__Fifa` y equivalentes). Nunca en `appsettings.json` ni en el código.

## 3. Entorno en Fedora (secundario)

Este equipo tiene dos SDK:

| SDK | Ruta | ¿Sirve? |
|---|---|---|
| Fedora, 8.0.134 | `/usr/bin/dotnet` | No. Es la versión 8, que no compila `net10.0`. Además, Fedora compila .NET desde el código fuente y su SDK no ofrece las cargas de trabajo de Android ni de MAUI |
| Microsoft, 10.0.402 | `~/.dotnet` | Sí: es el que hay que usar |

El SDK de Android ya está en `~/Android/Sdk`, porque lo usó la versión de referencia. Agregar a `~/.zshrc`, para que el SDK de Microsoft vaya antes que el de Fedora:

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

En Fedora se ejecutan los servidores, la web, la consola, el móvil (Android) y todas las pruebas. El escritorio WinForms no se ejecuta (sección 1).

## 4. Tecnologías

Versiones vigentes al 15/12/2026; se confirman al iniciar la fase B.

| Pieza | Elección | Motivo |
|---|---|---|
| Plataforma | .NET 10 (LTS) | Es la que usa el curso (TI.2.2) y tiene soporte largo |
| Servicios SOAP | CoreWCF 1.9 sobre ASP.NET Core, con `BasicHttpBinding` (SOAP 1.1) y el WSDL publicado en `?wsdl` | Es la continuación de WCF para .NET moderno, con soporte de Microsoft. El binding básico lo entienden `dotnet-svcutil`, Android, SoapUI y un sobre escrito a mano |
| Clientes SOAP | Proxies generados con `dotnet-svcutil` desde el WSDL de cada servicio (sección 6) | Herramienta de línea de comandos: el mismo comando en Windows y en Fedora |
| Datos | EF Core con SQL Server, generado desde las bases existentes (`dotnet ef dbcontext scaffold`), sin migraciones de EF | A diferencia de la TI.2.2, acá el esquema ya existe y lo definen los scripts de `database/`. Si las migraciones de EF también lo modificaran, habría dos fuentes del esquema |
| Web MVC | ASP.NET Core MVC con Razor, dentro de TicketPremium (decisión N1) | Igual que la TI.2.2 |
| Escritorio | WinForms (decisión N2) | El trabajo se hace en Windows, con el diseñador de Visual Studio |
| Móvil | .NET MAUI, solo Android | Todo el proyecto queda en C# |
| Claves | BCrypt.Net-Next | Verifica los hashes BCrypt de los usuarios de prueba |
| Reloj | `TimeProvider`, con `FakeTimeProvider` (paquete `Microsoft.Extensions.TimeProvider.Testing`) en las pruebas | Permite probar partidos pasados y reservas vencidas sin esperar |
| Mashups | `HttpClient` para Frankfurter, QRCoder para generar los QR, y el JavaScript de la referencia para el mapa, las rutas y la lectura de QR | El JavaScript corre en el navegador: se reutiliza y solo cambian sus llamadas al servidor |
| Pruebas | xUnit: pruebas unitarias por servidor y `tests/Integration.Tests` con sobres SOAP | Se ejecutan con `dotnet test`, en Windows y en Fedora |

## 5. Estructura y direcciones

Se agrega a lo que ya existe (`database/`, `docs/` y `scripts/`):

```text
PruebaU2Arquitectura/
├── servers/
│   ├── Fifa/                  CoreWCF → FifaDB
│   ├── Banco/                 CoreWCF → BancoDB
│   └── TicketPremium/         CoreWCF y MVC → TicketPremiumDB; proxies de FIFA y del Banco
├── clients/
│   ├── TicketPremium.Client/  proxy de TicketPremium, compartido por los tres clientes
│   ├── ConsoleClient/
│   ├── DesktopClient/         WinForms
│   └── MobileClient/          .NET MAUI (Android)
└── tests/
    ├── Fifa.Tests/            un proyecto xUnit por servidor
    ├── Banco.Tests/
    ├── TicketPremium.Tests/
    └── Integration.Tests/     sobres SOAP contra los servicios en marcha
```

- **Ningún proyecto ni espacio de nombres se llama `Console`:** ocultaría `System.Console`. Por eso los clientes son `ConsoleClient`, `DesktopClient` y `MobileClient`.
- **Ningún proyecto referencia a otro sistema.** TicketPremium no usa clases de FIFA ni del Banco: genera su proxy desde el WSDL publicado. Es el equivalente en código de "ningún sistema lee la base de otro", y demuestra R18 y R19.
- Cada servidor separa las capas en carpetas: `Soap` (exposición: interfaz, DTO e implementación CoreWCF), `Services` (reglas de negocio) y `Data` (repositorio y modelo: `DbContext` y entidades de EF Core).
- Los DTO del contrato nunca son las entidades de EF: así no se filtran columnas como el hash de la clave.

| Sistema | Puerto | Punto de acceso |
|---|---|---|
| TicketPremium | 8080 | Web y `/TicketPremiumService.svc` |
| FIFA | 8081 | `/FifaService.svc` |
| Banco | 8082 | `/BancoService.svc` |

Cada WSDL está en `?wsdl` (por ejemplo, `http://localhost:8081/FifaService.svc?wsdl`). FIFA y el Banco solo se publican en `127.0.0.1`. TicketPremium escucha en todas las interfaces, para que el teléfono llegue por Wi-Fi.

## 6. Contratos en CoreWCF

Cada operación de la sección 4 de `PLAN.md` es un `[OperationContract]` con el mismo nombre. Por la decisión N1, el contrato SOAP de TicketPremium cubre solo lo que usan la consola, el escritorio y el móvil (sesión, catálogo, compra y consultas); la administración, los reportes y los mashups son acciones MVC. Por ejemplo, en FIFA:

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

### Generación de proxies

No hay carpeta `contracts/`: el contrato vigente es el WSDL que publica cada servicio en marcha.

- Con el servicio encendido, dentro de la carpeta del proyecto que lo consume:

  | Proyecto consumidor | Comando |
  |---|---|
  | `servers/TicketPremium` | `dotnet-svcutil "http://localhost:8081/FifaService.svc?wsdl" --namespace "*,TicketPremium.Proxies.Fifa"` |
  | `servers/TicketPremium` | `dotnet-svcutil "http://localhost:8082/BancoService.svc?wsdl" --namespace "*,TicketPremium.Proxies.Banco"` |
  | `clients/TicketPremium.Client` | `dotnet-svcutil "http://localhost:8080/TicketPremiumService.svc?wsdl" --namespace "*,TicketPremium.Client.Proxy"` |

- El código generado se versiona: un cambio de contrato aparece en el diff. En la defensa se muestra el WSDL en vivo, en `?wsdl`.
- En Visual Studio, Connected Services > "WCF Web Service Reference" genera el mismo proxy. Se prefiere el comando documentado, que es repetible.

## 7. Detalles de .NET que cambian resultados

| Tema | Qué hacer | Qué pasa si no |
|---|---|---|
| Redondeo | `Math.Round(valor, 2, MidpointRounding.AwayFromZero)` | `Math.Round` redondea al par por defecto y los centavos no coinciden con los casos de prueba de `PLAN.md` |
| "Hoy" | Zona horaria configurada (`America/Guayaquil`), leída con `TimeZoneInfo.FindSystemTimeZoneById`, y la hora actual siempre desde `TimeProvider` | Windows ignora la variable `TZ`: la misma aplicación cambiaría de día según el equipo donde corra |
| Claves | `BCrypt.Net.BCrypt.Verify` | Con el hash de ASP.NET Identity, los usuarios de prueba no pueden entrar |
| Conexión | Cadena desde los secretos de usuario en local y desde variables de entorno en Docker (sección 2), con el usuario propio de cada sistema (`fifa_app`, `banco_app`, `ticket_app`). Con el SQL Server de Docker, `TrustServerCertificate=True` | `Microsoft.Data.SqlClient` cifra por defecto y rechaza el certificado autofirmado del contenedor |
| Generación del modelo | `dotnet ef dbcontext scaffold` con `--no-onconfiguring` y `--no-pluralize` | Sin el primero, EF escribe la cadena de conexión, con la contraseña, dentro del código. Sin el segundo, su singularizador en inglés genera clases como `Localidade`, `Sesione` o `Paise` |
| Venta doble | Un solo `ExecuteUpdate` condicionado a que el asiento esté libre (o su reserva haya vencido), dentro de una transacción. Si cambian menos filas que asientos pedidos, se revierte y se responde `CONFLICTO` | Leer el estado y después escribirlo permite vender el mismo asiento dos veces |
| HTTP en Android | Permitir tráfico sin TLS solo para desarrollo (`usesCleartextTraffic`). Desde el emulador, el equipo es `10.0.2.2` | Android bloquea HTTP sin TLS desde la versión 9 (API 28) |

## 8. Fases B a I

Los criterios de cierre generales son los de la sección 8 de `PLAN.md`; las comprobaciones llevan el nombre de los casos de su sección 5. Cada fase cierra con un commit de unidad de trabajo, con `dotnet test` en verde.

### B. Esqueleto de punta a punta (T2), primero la prueba

1. Crear la solución (`dotnet new sln`; el formato del archivo, a confirmar en la fase B) y `tests/Integration.Tests` (`dotnet new xunit`). Para cada servicio, la prueba envía con `HttpClient` un sobre SOAP escrito a mano y comprueba la respuesta XML.
2. Ejecutar `dotnet test` y observar que falla, porque todavía no hay servicios.
3. Crear los proyectos dentro de su carpeta (sección 5): `dotnet new web` en `servers/Fifa` y `servers/Banco`, `dotnet new mvc` en `servers/TicketPremium`, y agregarlos con `dotnet sln add`. Agregar CoreWCF (`CoreWCF.Primitives` y `CoreWCF.Http`) y EF Core (`Microsoft.EntityFrameworkCore.SqlServer` y `Microsoft.EntityFrameworkCore.Design`), y generar el modelo de las tres bases (sección 7).
4. FIFA expone `ListarPartidosDisponibles` real (R2): recorre toda la cadena y su respuesta es de las más grandes, así que prueba también el tamaño y las fechas. El Banco expone `Estado`. TicketPremium expone `ListarPartidos`, que delega en FIFA, y `Estado`, que consulta al Banco.
5. Generar los proxies con `dotnet-svcutil` (sección 6).
6. Mostrar los partidos en los cuatro clientes. La web, con una vista MVC dentro de TicketPremium (N1). La consola (`dotnet new console` en `clients/ConsoleClient`), el escritorio (`dotnet new winforms` en `clients/DesktopClient`) y el móvil (`dotnet new maui` en `clients/MobileClient`, en el emulador o el teléfono), sobre `TicketPremium.Client` (`dotnet new classlib`).
7. Si el proxy WCF falla en Android, plan B: armar el sobre SOAP a mano con `HttpClient` y leer la respuesta con `XDocument`.
8. Agregar los tres servidores al `docker-compose.yml`, con la imagen `mcr.microsoft.com/dotnet/aspnet:10.0`.
9. Medir la memoria con todo encendido.

**Se considera terminada cuando** los cuatro clientes muestran los partidos, `tests/Integration.Tests` pasa y `scripts/check-databases.sh` sigue pasando (desde WSL). Commit: `feat: add end-to-end SOAP skeleton`.

### C. FIFA (T3)

- Operaciones restantes: `ListarLocalidades`, `ConsultarAsientos`, `ReservarAsientos`, `ConfirmarReserva` y `LiberarReserva`.
- Si se adopta D5, una migración idempotente nueva para `Disponibilidad` (por ejemplo, `database/migrations/03_disponibilidad.sql`), con la restricción `>= 0`. `init.sh` ejecuta las migraciones en cada arranque, así que también llega a las bases ya creadas.
- Fechas y vencimiento de reservas con `FakeTimeProvider`; la venta doble, con dos llamadas simultáneas (`Task.WhenAll`).
- Comprobaciones: "Partidos pasados", "Localidad agotada", "Venta doble", "Reserva vencida" y "Confirmación repetida".
- Commit: `feat(fifa): add localities and seat reservations`.

### D. Banco (T4)

- Cuota, tabla y monto máximo como funciones puras, probadas con `[Theory]`.
- Comprobaciones unitarias: "Cuota fija" (450,00 a 6 meses: cuota 78,65 y primer interés 6,19), "Última cuota" (saldo final 0,00), "Plazo en el límite" (3 y 18 meses) y "Plazo fuera de rango" (2 y 19 meses), y un rechazo por regla: "Varón menor de 25", "Sin depósitos", "Cliente inactivo", "No es cliente del Banco" y "Crédito activo", además de "Varón de 25 años" y "Mujer menor de 25".
- Comprobación de integración: "Monto máximo" (2 160,00 para los clientes de demostración) y "Crédito repetido".
- Commit: `feat(banco): add credit rules, maximum amount and amortization`.

### E1. TicketPremium: sesión, catálogo y CRUD (T5)

- Inicio de sesión MVC con cookies de ASP.NET Core y cabecera SOAP `Token` para los clientes; las dos vías verifican la clave con BCrypt.
- Controladores y vistas Razor del CRUD con `[Authorize(Roles = "ADMIN")]`.
- Borrar un cliente con facturas responde `CONFLICTO`.
- Commit: `feat(ticketpremium): add session, catalogue and CRUD`.

### E2. TicketPremium: compra (T6)

- El flujo de compra de la sección 4 de `PLAN.md`, con sus compensaciones.
- Un `BackgroundService` reintenta cada 30 segundos las facturas `PENDIENTE`.
- Comprobaciones: "Factura en efectivo" (202,40), "Factura a crédito" (230,00), "Monto excedido", "Rechazo y pago en efectivo" y "FIFA rechaza la confirmación".
- Commit: `feat(ticketpremium): add purchase and invoicing`.

### F. Web y mashups (T7)

- Vistas Razor de las figuras 65 a 71.
- Mapa SVG del estadio y reporte de ventas (comprobación "Reporte").
- Mashups: Frankfurter, QRCoder, `html5-qrcode` y el JavaScript de Leaflet y OSRM de la referencia (`clients/web`).
- Commit: `feat(web): add screens, sales report, stadium map and mashups`.

### G. Consola, escritorio y móvil (T8)

- Los tres clientes sobre `TicketPremium.Client`: partidos y localidades; la compra, según D7.
- Commit: `feat(clients): add console, desktop and mobile clients`.

### H. AWS (T9)

- Solo cambian las cadenas de conexión: `Encrypt=True` con el certificado de Amazon RDS, sin `TrustServerCertificate`. Solo si se confirma D4.
- Commit: `docs: add Amazon RDS configuration`.

### I. Cierre (T10)

- Pruebas de punta a punta con los proxies, contra los servicios levantados con `docker compose`.
- Guía del README para Windows y para Fedora, y guion de la demostración.
- Commit: `docs: add installation guide and demo script`.

## 9. Riesgos

| Riesgo | Mitigación |
|---|---|
| La decisión del docente (D1: .NET en lugar de Java) no está por escrito | Pedirla por escrito antes de la defensa |
| El docente espera WCF clásico (.NET Framework 4.8 con Visual Studio, solo Windows) | Preguntarlo (N3). CoreWCF usa los mismos atributos (`[ServiceContract]`, `[OperationContract]`), así que el código de los servicios casi no cambiaría |
| La demostración se hace en un equipo con Fedora, donde WinForms no se ejecuta | Demostrar en el equipo con Windows; si no es posible, Avalonia, si el docente lo acepta (N2) |
| Git Bash reescribe las rutas de `scripts/check-databases.sh` | Ejecutarlo desde WSL (sección 2) |
| El emulador de Android y Docker Desktop en el mismo Windows: ambos necesitan la Plataforma del hipervisor de Windows | Si el emulador no arranca, usar un teléfono por USB |
| El proxy WCF falla en Android (usa reflexión, y la compilación Release recorta código) | Probarlo en la fase B, con el plan B del sobre armado a mano |
| El build de Android pide una versión de JDK distinta de la instalada | Confirmarlo al instalar la carga de trabajo, en la fase B |
| En Fedora, usar por error el SDK de Fedora | `~/.dotnet` primero en el `PATH` (sección 3); `dotnet --list-sdks` debe mostrar 10.0 |
| CoreWCF no implementa todo lo de WCF clásico | Usar solo `BasicHttpBinding`, sin WS-Security ni sesiones de WCF |
| Proxies desactualizados después de cambiar un contrato | Regenerarlos con los comandos de la sección 6; el diff muestra el cambio |
| Memoria: tres servidores, SQL Server y el emulador | Medir en la fase B; usar el teléfono por USB en lugar del emulador |

## 10. Decisiones

Se suman a las de la sección 9 de `PLAN.md`.

| # | Decisión | Quién | Propuesta |
|---|---|---|---|
| N1 | La web va dentro de TicketPremium o como aplicación aparte | Estudiante | Dentro. R9 pide el MVC en el sistema de facturación, la web usa las mismas reglas sin pasar por XML y hay un proyecto menos. La web sigue invocando el servicio de FIFA, a través de TicketPremium. Consecuencia: la administración, los reportes y los mashups son acciones MVC, no operaciones SOAP |
| N2 | Escritorio con WinForms (Windows, con el diseñador de Visual Studio) o con Avalonia (Fedora, solo si el docente lo acepta). Depende de dónde se desarrolla y se hace la demostración | Estudiante | WinForms, porque el trabajo se hace en Windows |
| N3 | CoreWCF sobre .NET 10 o WCF clásico sobre .NET Framework | Docente | CoreWCF |

## Siguiente paso

Cuando el estudiante autorice la implementación: preparar el entorno de Windows (sección 2) y empezar la fase B (sección 8).

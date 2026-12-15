# Plan: Viajecitos SA + Aerolíneas Cóndor (SOAP + .NET + AWS)

> **Estado (15/12/2026):** reemplaza el alcance de TicketPremium. Única fuente de requisitos: `docs/Aerolineas.docx`. Mashups según la guía "TALLER MASHUP EUREKABANK DOTNET_SQL". Tiempo disponible: 90 minutos.

## 1. Requisitos (del examen)

| ID | Requisito |
|---|---|
| R1 | Web Service SOAP de Aerolíneas Cóndor que recibe ciudad origen y destino y devuelve la lista de vuelos que coinciden |
| R2 | Cliente de ese Web Service usado por el sistema de Viajecitos SA |
| R3 | Web Service SOAP de Aerolíneas Cóndor para comprar el vuelo |
| F1 | Página donde el usuario ingresa código de ciudad origen, ciudad destino y fecha de viaje |
| F2 | Se muestra el vuelo de **mayor valor**; si no hay vuelos: "Vuelo no Disponible" |
| F3 | El usuario compra el boleto; se registra en la base de datos de Aerolíneas Cóndor |
| F4 | Pantallas del mashup del examen: inicio, búsqueda, resultados, reserva, selección de asientos, tabla de amortización (compra a crédito), factura |
| F5 | Mashups vistos en clase: rutas (OSRM + Leaflet), conversión de moneda (Frankfurter), pago con QR (QRCoder) |
| X1 | Viajecitos y Cóndor son **dos sistemas distintos** (procesos, proyectos y puertos separados) |
| X2 | Integración solo por SOAP |
| X3 | Al menos 6 vuelos de prueba |
| X4 | Base de datos en la nube (Amazon RDS for SQL Server) |
| X5 | Todos los clientes: web, consola, escritorio, móvil |

## 2. Arquitectura

```
[Web MVC Viajecitos] ─┐
[Consola]            ─┤  SOAP   ┌───────────────────────────────┐   EF Core   ┌──────────────────────┐
[Escritorio WinForms]─┼────────▶│ Aerolíneas Cóndor (CoreWCF)   │────────────▶│ Amazon RDS SQL Server│
[Móvil MAUI]         ─┘         │ IVuelosService / ICompraService│            │ BD: CONDOR           │
                                └───────────────────────────────┘             └──────────────────────┘
Web MVC además consume: OSRM + Leaflet/OSM (ruta al aeropuerto), Frankfurter (USD → EUR/otras), QRCoder (QR de pago)
```

| Proyecto | Carpeta | Tecnología | Puerto |
|---|---|---|---|
| `WS_CONDOR_DOTNET_SOAP` | `04. SERVIDOR/` | ASP.NET Core `net10.0` + CoreWCF + EF Core SqlServer | 5001 |
| `WEB_VIAJECITOS_DOTNET_SOAP` | `04. CLIWEB/` | ASP.NET Core MVC + cliente `dotnet-svcutil` | 5002 |
| `CON_VIAJECITOS_DOTNET_SOAP` | `04. CLICON/` | Consola + cliente SOAP | — |
| `ESC_VIAJECITOS_DOTNET_SOAP` | `04. CLIESC/` | WinForms + cliente SOAP | — |
| `MOV_VIAJECITOS_DOTNET_SOAP` | `04. CLIMOV/` | .NET MAUI Android + cliente SOAP | — |

Las carpetas `*_EUREKABANK_*` vacías se reemplazan por estas.

## 3. Base de datos `CONDOR` (Amazon RDS)

| Tabla | Campos |
|---|---|
| `CIUDAD` | `CODIGO VARCHAR(3) PK`, `NOMBRE`, `AEROPUERTO`, `LATITUD`, `LONGITUD` (para la ruta OSRM) |
| `VUELO` | `ID PK`, `CIUDAD_ORIGEN VARCHAR(3) FK`, `CIUDAD_DESTINO VARCHAR(3) FK`, `VALOR NUMERIC(7,2)`, `HORA_SALIDA DATETIME`, `CAPACIDAD INT` |
| `CLIENTE` | `CEDULA VARCHAR(10) PK`, `NOMBRES`, `CORREO` |
| `COMPRA` | `ID PK`, `VUELO_ID FK`, `CEDULA FK`, `FECHA`, `FORMA_PAGO` (`CONTADO`/`CREDITO`/`QR`), `SUBTOTAL`, `IVA`, `TOTAL`, `CUOTAS`, `TASA` |
| `BOLETO` | `ID PK`, `COMPRA_ID FK`, `VUELO_ID FK`, `ASIENTO VARCHAR(4)`, único (`VUELO_ID`,`ASIENTO`) |
| `AMORTIZACION` | `COMPRA_ID FK`, `NUMERO`, `CUOTA`, `INTERES`, `CAPITAL`, `SALDO` |

Semilla: 6 ciudades (UIO, GYE, CUE, BOG, LIM, MIA) y ≥ 8 vuelos, con al menos una ruta con varios vuelos (para probar "mayor valor") y una sin vuelos (para "Vuelo no Disponible").

Script en `03. BDD/nube/condor.sql`. Cadena de conexión solo por `dotnet user-secrets` o variable de entorno `ConnectionStrings__Condor`; nunca en Git.

## 4. Contrato SOAP

`IVuelosService`
- `BuscarVuelos(origen, destino, fecha) : VueloDto[]` — R1. Filtra por fecha de `HORA_SALIDA`.
- `ObtenerVueloMayorValor(origen, destino, fecha) : VueloDto?` — F2 (`null` → el cliente muestra "Vuelo no Disponible").
- `ListarCiudades() : CiudadDto[]`
- `AsientosOcupados(vueloId) : string[]`

`ICompraService`
- `ComprarBoleto(CompraRequest{vueloId, cedula, nombres, correo, asientos[], formaPago, cuotas}) : FacturaDto` — R3/F3, transacción EF; rechaza asiento ocupado o capacidad excedida con `FaultException`.
- `ObtenerFactura(compraId) : FacturaDto` — incluye la amortización si es crédito.

Reglas de negocio: IVA 15 %; crédito de 3, 6 o 12 cuotas, tasa 16,5 % anual, método francés (cuota fija).

## 5. Mashups (solo en la web; los otros clientes cubren el flujo SOAP)

| Mashup | Dónde | Cómo |
|---|---|---|
| Rutas | Página de resultados/factura | Leaflet + OSM; ubicación del navegador → aeropuerto de origen con OSRM (`router.project-osrm.org`, `alternatives=true`), ruta recomendada resaltada |
| Conversión | Resultados y factura | Frankfurter: precio en USD → EUR, COP, PEN (servicio `HttpClient` en el servidor web, con fallback si la API falla) |
| Pago QR | Forma de pago `QR` | QRCoder genera el QR con la referencia de compra y el total; la página de confirmación marca la compra como pagada |

## 6. Cronograma (90 min)

| Min | Tarea | Resultado verificable |
|---|---|---|
| 0–5 | **Tú:** crear la instancia RDS SQL Server Express (acceso público, Security Group abierto a tu IP, puerto 1433). Tarda ~10 min en aprovisionarse | Endpoint RDS |
| 0–20 | Servidor Cóndor (CoreWCF + EF) contra SQL Server local de Docker mientras RDS se crea | WSDL en `http://localhost:5001/VuelosService.svc?wsdl` |
| 20–25 | Ejecutar `condor.sql` en RDS y cambiar la cadena de conexión | Búsqueda SOAP devuelve vuelos desde RDS |
| 25–50 | Web MVC: las 7 pantallas de F4 + 3 mashups | Flujo completo compra contado, crédito y QR |
| 50–70 | Consola, escritorio y móvil (en paralelo; mismo proxy generado) | Cada cliente busca, muestra mayor valor y compra |
| 70–85 | Prueba punta a punta y capturas | Compra registrada en RDS |
| 85–90 | Commit y push | Rama en GitHub |

## 7. Riesgos

| Riesgo | Mitigación |
|---|---|
| RDS tarda o falla | Todo se desarrolla contra SQL Server local; solo cambia la cadena |
| Workload MAUI/Android no instalado | El móvil es el último; si no compila a tiempo, se entrega como cliente MAUI Windows |
| OSRM/Frankfurter caídos en la demo | Mensaje de error en la UI sin romper la compra |
| CoreWCF y svcutil | Generar el proxy una sola vez en una librería compartida `CondorClient` que referencian los 4 clientes |

# Plan: TicketPremium FIFA 2026, nueva versión (requisitos, contratos y casos de prueba)

> **Estado (15/12/2026):** el docente decidió la tecnología: **SOAP + .NET** (decisión D1). El plan de implementación es [PLAN-SOAP-DOTNET.md](PLAN-SOAP-DOTNET.md); este documento conserva los requisitos, los contratos, los casos de prueba, las fases y las decisiones.
>
> **Dato clave:** el enunciado (sección *Restricciones*) dice: *"La integración de los sistemas se la debe realizar utilizando Web Services que utilicen el protocolo SOAP y como herramienta JAVA."* El docente indicó **.NET en lugar de Java**. Conviene tener esa indicación por escrito para la defensa.

## 0. Punto de partida

Este proyecto replica una versión anterior, ya terminada, hecha con REST + Java. Esa versión es la **referencia**.

| Material | Dónde está |
|---|---|
| Versión de referencia (REST + Java, JAX-RS en Payara Micro) | Repositorio `arquitectura-prueba` (https://github.com/Juangranda3424/arquitectura-prueba); copia local en la carpeta `PruebaJuan` |
| Enunciado | `Proyecto TicketPremium FIFA2026.docx`, en la raíz de la referencia |
| Scripts SQL originales, ajustes y migraciones | `database/` de la referencia |
| Plan de la referencia | `docs/PLANIFICACION.md` de la referencia |

Nada de eso está copiado todavía en este repositorio: lo trae la fase A.

## 1. Requisitos del enunciado

Cada requisito tiene un identificador para marcarlo como terminado y demostrarlo.

| # | Requisito | Sistema |
|---|---|---|
| R1 | Tablas `PARTIDO_FUTBOL` (CODIGO, EQUIPO_LOCAL, EQUIPO_VISITA, FECHA, LUGAR) y `LOCALIDAD_PARTIDO` (CODIGO_LOCALIDAD, DISPONIBILIDAD, PRECIO), relacionadas | FIFA |
| R2 | Servicio: partidos con `FECHA >= hoy` | FIFA |
| R3 | Servicio: localidades de un partido con `DISPONIBILIDAD > 0` y su precio | FIFA |
| R4 | Servicio que disminuye `DISPONIBILIDAD` al comprar | FIFA |
| R5 | Clientes de consola, escritorio, web y móvil que invocan el servicio de partidos disponibles (R2) | TicketPremium |
| R6 | Localidades con precio del partido elegido | TicketPremium |
| R7 | Compra de varios partidos y varias localidades por partido, con factura e IVA | TicketPremium |
| R8 | Reporte "Resumen de ventas de un partido": localidad, vendidos, total recaudado | TicketPremium |
| R9 | CRUD con MVC de países, estadios, localidades, partidos y clientes | TicketPremium |
| R10 | Pago en efectivo con 12 % de descuento | TicketPremium |
| R11 | Crédito directo: consulta al Banco si es sujeto de crédito y el monto máximo | TicketPremium → Banco |
| R12 | Reglas de sujeto de crédito (cliente, depósito en el último mes, varón ≥ 25 años, sin crédito activo) | Banco |
| R13 | Monto máximo: `((prom. depósitos − prom. retiros) × 30 %) × 6`, últimos 3 meses | Banco |
| R14 | Tabla de amortización con cuota fija, 16,5 % anual, de 3 a 18 meses | Banco |
| R15 | Mashup web: plantilla del estadio con localidades libres, reservadas y compradas; por localidad, factura, cliente y ocupante | TicketPremium (web) |
| R16 | Mashups de los talleres de clase | TicketPremium |
| R17 | Banco: aplicación separada que solo expone servicios | Banco |
| R18 | TicketPremium y FIFA demostrablemente separados | Todos |
| R19 | Integración por servicios web SOAP. El enunciado dice Java; el docente decidió .NET (D1) | Todos |
| R20 | Pantallas de las figuras 65 a 71: bienvenida, partidos, asientos, pago, mis compras, carrito y administración | TicketPremium (web) |
| R21 | Modelo de datos de la facturación, definido por el estudiante | TicketPremium |
| R22 | Módulo de crédito en el mismo esquema del Core: solo el crédito y su tabla de amortización | Banco |

### Diferencias entre el enunciado y los scripts originales de FIFA

Los scripts originales no usan los nombres del enunciado. Conviene tener esta equivalencia a mano para la defensa.

| Enunciado | Scripts originales | Qué hacer |
|---|---|---|
| `PARTIDO_FUTBOL` / `LOCALIDAD_PARTIDO` | `PartidosFutbol` / `LocalidadesPartido` | Solo cambia el nombre |
| `FECHA` | `FechaHora` | Solo cambia el nombre |
| `EQUIPO_VISITA` | `EquipoVisitante` | Solo cambia el nombre |
| `LUGAR` | `EstadioCodigo` | Exponerlo como `lugar` en el contrato |
| `PRECIO` | `PrecioBase` | Solo cambia el nombre |
| `DISPONIBILIDAD` | **No existe.** La referencia cuenta los asientos `LIBRE` | Ver la decisión D5 |

## 2. Arquitectura

```text
  Consola · Escritorio · Web · Móvil
                 │  servicio web
         ┌───────▼────────┐
         │ TicketPremium  │──► TicketPremiumDB
         └───┬────────┬───┘
   servicio  │        │  servicio
   web       │        │  web
     ┌───────▼──┐  ┌──▼───────┐
     │   FIFA   │  │  Banco   │
     └────┬─────┘  └────┬─────┘
        FifaDB        BancoDB
```

- Tres aplicaciones, tres bases y tres puertos. Ningún sistema lee la base de otro.
- Los clientes solo hablan con TicketPremium (ver la decisión D6).
- FIFA es la autoridad sobre partidos, precios y asientos. TicketPremium es la autoridad sobre clientes y facturas.
- Cada aplicación se separa en capas: **exposición** (SOAP), **servicio** (reglas de negocio), **repositorio** (datos) y **modelo**.

### Estructura del repositorio

```text
PruebaU2Arquitectura/
├── docs/                este plan y la guía de instalación
├── database/            scripts originales, ajustes y migraciones
├── docker-compose.yml
├── servers/             fifa, banco y ticketpremium
└── clients/             console, desktop, mobile y web
```

En .NET, una solución (`.sln`) con un proyecto por carpeta.

## 3. Lo que se puede dejar listo ya

| Pieza | Por qué no depende de la tecnología | Origen |
|---|---|---|
| Bases de datos SQL Server | La referencia (Java) y esta versión (.NET) usan el mismo SQL Server | `database/` de la referencia (originales, ajustes y migraciones) |
| Docker Compose de SQL Server | Solo levanta la base | Servicio de la base en el `docker-compose.yml` de la referencia |
| Contrato de cada servicio | Lista de operaciones, entradas, salidas y errores | Sección 4 |
| Casos de prueba con resultados esperados | Son números, no código | Sección 5 |
| Diseño de pantallas y del mapa del estadio | Basado en las figuras 65 a 71 | `clients/web` de la referencia, como guía visual |
| Datos de prueba | Clientes que existen en el Banco y en TicketPremium, con movimientos | `database/adjustments/03_movimientos.sql` de la referencia |

### Modelo de datos

| Base | Tablas |
|---|---|
| FifaDB | `PartidosFutbol`, `LocalidadesPartido`, `Asientos`, `Reservas` |
| BancoDB | `Clientes`, `Cuentas`, `Movimientos`, `Creditos`, `Amortizaciones` |
| TicketPremiumDB | `Paises`, `Estadios`, `Localidades`, `Partidos`, `Asientos`, `Clientes`, `Facturas`, `DetallesFactura`, `Reservas`, `Sesiones` |

### Correcciones de los scripts originales

Ya están resueltas en los scripts de ajuste de la referencia; se copian tal cual. Detalle completo: `docs/PLANIFICACION.md` de la referencia, sección 3.

| # | Problema | Corrección |
|---|---|---|
| P1 | Los partidos terminaban el 19/07/2026: `FECHA >= hoy` no devolvía nada | Migración que los corre 27 semanas: del 17/12/2026 al 24/01/2027 |
| P2 | Ninguna cédula coincidía entre TicketPremium y el Banco | Clientes de prueba registrados en ambos sistemas |
| P3 | El Banco no tenía cuentas ni movimientos | Cuentas, depósitos y retiros de tres meses |
| P4 | `Amortizaciones` no guardaba interés, capital ni saldo | Columnas `InteresPagado`, `CapitalPagado` y `Saldo` |
| P5 | Los partidos PAR-073 a PAR-104 no coincidían entre FIFA y TicketPremium | TicketPremium sincronizado desde FIFA |
| P6 | No se registraba quién ocupa cada asiento | `OcupanteCedula` y `OcupanteNombre` en `DetallesFactura` |
| P7 | Nada impedía vender dos veces el mismo asiento | Índice único sobre `DetallesFactura.AsientoCodigo` |
| P8 | Borrar un cliente borraba sus facturas en cascada | Sin cascada; el borrado se rechaza con `CONFLICTO` |
| P9 | Nombres mal escritos ("Canadáá", "Haitííí", "Panamáá") | Script de corrección |
| P10 | Los scripts de datos fallaban en la segunda ejecución | Los datos se cargan una sola vez, al crear el contenedor |

## 4. Contratos de servicio

### Reglas comunes

| Tema | Regla |
|---|---|
| Errores | Fault SOAP cuyo `detail` lleva `ErrorServicio` con `codigo` y `mensaje` |
| Dinero | Decimal con 2 decimales, nunca `float` ni `double`. Redondeo a la mitad hacia arriba (sección 5) |
| Fechas | ISO 8601 (`xs:dateTime` en SOAP) |
| "Hoy" | Fecha de la zona horaria `TZ` del sistema, calculada por la aplicación y no con `GETDATE()`: en Amazon RDS el servidor usa UTC por defecto. Un partido se muestra hasta el final del día en que se juega |
| Sesión | `IniciarSesion` devuelve un token, que viaja en una cabecera SOAP `Token` |
| FIFA y Banco | No piden token: son de uso interno y su puerto solo se abre en `localhost` |

| Código de error | SOAP |
|---|---|
| `DATOS_INVALIDOS` | Fault |
| `NO_AUTENTICADO` / `SIN_PERMISO` | Fault |
| `NO_EXISTE` | Fault |
| `CONFLICTO` (asiento ocupado, reserva vencida, cliente con facturas) | Fault |
| `CREDITO_RECHAZADO` | Respuesta con motivos (no es un error técnico) |

### FIFA

| Operación | Entrada | Salida | Requisito |
|---|---|---|---|
| `ListarPartidosDisponibles` | — | Partidos con fecha ≥ hoy | R2 |
| `ListarLocalidades` | código de partido | Localidades con precio y disponibilidad > 0 | R3 |
| `ConsultarAsientos` | código de partido | Estado de cada asiento | R15 |
| `ReservarAsientos` | lista de asientos | Id de reserva: todos o ninguno, válida 10 minutos | R4 |
| `ConfirmarReserva` | id de reserva | Asientos vendidos y disponibilidad disminuida. Repetirla no descuenta dos veces | R4 |
| `LiberarReserva` | id de reserva | Asientos libres | R4 |

Una reserva sin confirmar vence a los 10 minutos: sus asientos cuentan como libres aunque nadie la haya liberado.

### Banco

| Operación | Entrada | Salida | Requisito |
|---|---|---|---|
| `VerificarSujetoCredito` | cédula | Sí o no, y motivos de rechazo | R12 |
| `ObtenerMontoMaximo` | cédula | Monto máximo | R13 |
| `OtorgarCredito` | cédula, monto, plazo, referencia de factura | Código, cuota y tabla. Vuelve a evaluar las reglas y el monto máximo; una referencia repetida devuelve el mismo crédito | R14 |
| `ConsultarAmortizacion` | código de crédito | Tabla de amortización | R14 |
| `AnularCredito` | referencia de factura | Crédito anulado | Compensación |

### TicketPremium

| Grupo | Operaciones | Requisito |
|---|---|---|
| Sesión | `IniciarSesion`, `Registrarse` | — |
| Catálogo | `ListarPartidos`, `ListarLocalidades`, `ConsultarAsientos` (delegan en FIFA) | R5, R6 |
| Compra | `Reservar`, `CancelarReserva`, `Comprar` (efectivo o crédito) | R7, R10, R11 |
| Consultas | `MisCompras`, `ObtenerFactura` | R7 |
| Administración | CRUD de países, estadios, localidades, partidos y clientes | R9 |
| Reportes | `ResumenVentasPartido`, `ConsultarOcupanteAsiento` (solo administrador) | R8, R15 |
| Mashups | `ConvertirMoneda`, `GenerarQr`, `LeerQr` | R16 |

**Nota:** con la decisión N1 de [PLAN-SOAP-DOTNET.md](PLAN-SOAP-DOTNET.md), la administración, los reportes y los mashups son acciones de la web MVC, no operaciones SOAP. El contrato SOAP de TicketPremium cubre solo lo que usan la consola, el escritorio y el móvil: sesión, catálogo, compra y consultas.

### Factura

```text
Subtotal  = suma de los precios de los asientos (los da FIFA, nunca el cliente)
Descuento = 12 % del subtotal (solo en efectivo)
IVA       = 15 % de (Subtotal − Descuento)
Total     = Subtotal − Descuento + IVA
```

### Flujo de compra

1. TicketPremium pide a FIFA reservar todos los asientos; si alguno está ocupado, falla todo.
2. Guarda la factura como `PENDIENTE`.
3. Si es a crédito, pide al Banco otorgar el crédito con el número de factura como referencia. Si lo rechaza, anula la factura y la reserva sigue vigente para pagar en efectivo.
4. Confirma la reserva en FIFA. Si FIFA la rechaza (por ejemplo, porque venció), anula el crédito y la factura.
5. La factura pasa a `EMITIDA`.

Si FIFA o el Banco **no responden**, no se sabe si la operación se hizo: la factura queda `PENDIENTE` y se reintenta la misma operación cada 30 segundos. Por eso `OtorgarCredito` y `ConfirmarReserva` no repiten su efecto. Anular la factura sin saberlo dejaría asientos vendidos sin factura.

## 5. Casos de prueba con resultado esperado

Las cédulas son las de los datos de prueba de la referencia.

| Caso | Entrada | Resultado esperado |
|---|---|---|
| Factura en efectivo | Subtotal 200,00, IVA 15 % | Descuento 24,00, IVA 26,40, **total 202,40** |
| Factura a crédito | Subtotal 200,00, IVA 15 % | Sin descuento, IVA 30,00, **total 230,00** |
| Cuota fija | 450,00 a 6 meses, 16,5 % anual | **Cuota 78,65**, primer interés 6,19 |
| Última cuota | Mismo crédito | El saldo cierra en 0,00 (la última cuota absorbe el centavo) |
| Plazo en el límite | 3 o 18 meses | Aceptado |
| Plazo fuera de rango | 2 o 19 meses | Rechazado |
| Monto máximo | `1718765439`, `1709876542` o `1712345683` | **2 160,00** |
| Monto excedido | Total mayor al monto máximo | Crédito rechazado |
| Varón menor de 25 | `1712345680` | No es sujeto de crédito |
| Varón de 25 años | Con depósito y sin crédito activo | Sí es sujeto de crédito |
| Mujer menor de 25 | Con depósito y sin crédito activo (agregar a los datos si no existe) | Sí es sujeto de crédito: la regla de edad solo aplica a varones |
| Sin depósitos | `1712345682` | No es sujeto de crédito |
| Cliente inactivo | `1712345681` | No es sujeto de crédito |
| No es cliente del Banco | `1712345691` | Crédito rechazado |
| Crédito activo | Ya tiene un crédito activo | No es sujeto de crédito |
| Rechazo y pago en efectivo | El Banco rechaza; se paga en efectivo con la misma reserva | La compra se completa |
| Crédito repetido | `OtorgarCredito` dos veces con la misma factura | Un solo crédito |
| Venta doble | Dos reservas simultáneas del mismo asiento | Una tiene éxito y la otra falla con `CONFLICTO` |
| Reserva vencida | Reserva sin confirmar después de 10 minutos | Los asientos vuelven a estar libres |
| Confirmación repetida | `ConfirmarReserva` dos veces | La disponibilidad baja una sola vez |
| FIFA rechaza la confirmación | Compra a crédito con la reserva vencida | Crédito y factura anulados |
| Partidos pasados | Partido con fecha de ayer | No aparece en la lista |
| Localidad agotada | Disponibilidad 0 | No aparece en la lista |
| Reporte | Ventas de un partido | Por localidad: asientos vendidos y suma de sus precios. No cuenta facturas pendientes ni anuladas |

**Redondeo:** a 2 decimales y a la mitad hacia arriba, fila por fila. En .NET, `MidpointRounding.AwayFromZero`, equivalente al `RoundingMode.HALF_UP` de la referencia: `Math.Round` redondea al par por defecto y daría otros centavos.

## 6. Mashups

| Mashup | Qué hace | Dónde corre | Servicios externos |
|---|---|---|---|
| Plantilla del estadio (enunciado) | Mapa de asientos libres, reservados y vendidos; por asiento, factura, cliente y ocupante | Web y servidor | Ninguno: usa `ConsultarAsientos` y `ConsultarOcupanteAsiento` |
| Conversión de moneda (taller) | Total en MXN, CAD o EUR | Servidor | API de Frankfurter |
| Códigos QR (taller) | Una entrada con QR por asiento; el administrador la lee | Servidor genera; navegador lee | QRCoder y `html5-qrcode` |
| Mapa y mejor ruta (taller) | "Cómo llegar" al estadio | Navegador | Leaflet, OpenStreetMap y OSRM |

El mapa y el lector de QR son JavaScript del navegador: sirven igual con cualquier tecnología de servidor. **Confirmado (14/12/2026):** son los tres mashups del taller de EurekaBank.

## 7. Tecnología

La tecnología está decidida: **SOAP + .NET** (D1). Todo lo propio de ella (herramientas, entorno en Windows y en Fedora, estructura de la solución, pasos de cada fase y riesgos técnicos) está en [PLAN-SOAP-DOTNET.md](PLAN-SOAP-DOTNET.md).

## 8. Fases

La fase B prueba primero lo más riesgoso: llamar a un servicio desde cada tipo de cliente. Si se deja para el final, el riesgo aparece cuando ya no queda tiempo.

| Fase | Cuándo | Contenido | Se considera terminada cuando |
|---|---|---|---|
| A. Preparación | Ya | Copiar `database/` y el servicio de SQL Server desde la referencia; contratos y casos de prueba (este documento). Cubre R21 y R22 | `docker compose up` crea las tres bases en este repositorio y el plan está revisado |
| B. Esqueleto de punta a punta | Ya: la tecnología está decidida | Tres aplicaciones que exponen una operación de prueba leyendo su base, y la misma operación llamada desde consola, escritorio, web y móvil. Demuestra R18 y R19 | Cada cliente muestra la respuesta, incluido el móvil |
| C. FIFA | Después de B | R1 a R4 | Pasan venta doble, partidos pasados, localidad agotada, reserva vencida y confirmación repetida |
| D. Banco | En paralelo con C | R12 a R14 y R17 | Pasan el caso de 450,00, los límites de plazo y un rechazo por cada regla |
| E1. TicketPremium: catálogo y administración | Después de C | Sesión, R6 y R9 | Los clientes de B listan partidos y localidades reales; funciona el CRUD |
| E2. TicketPremium: compra | Después de D y E1 | R7, R10, R11 y el flujo de compra | Se compra en efectivo y a crédito, y cada fallo revierte |
| F. Web y mashups | Después de E2 | R8, R15, R16 y R20 | Se completa una compra desde el navegador, con los cuatro mashups |
| G. Consola, escritorio y móvil | Después de E1 | R5 (y la compra, según D7) | Cada cliente lista partidos y localidades |
| H. AWS | Solo si se confirma D4 | Bases en Amazon RDS | Las tres aplicaciones funcionan contra RDS sin cambiar código |
| I. Cierre | Al final | Pruebas de punta a punta, guía y guion de la demostración | Otra persona levanta el proyecto con la guía |

**Orden:** C y D van en paralelo. G puede empezar apenas termina E1, sin esperar la compra.

## 9. Decisiones

### Tomadas

| # | Decisión | Resultado |
|---|---|---|
| D1 | Tecnología | SOAP + .NET, docente, 15/12/2026 |

### Pendientes

| # | Decisión | Quién | Propuesta mientras tanto |
|---|---|---|---|
| D2 | Valor del IVA | Docente | 15 %, según la pantalla de pago del enunciado |
| D3 | 30 % o 35 % para el monto máximo (el texto y la fórmula no coinciden) | Docente | 30 %, la fórmula, como valor configurable |
| D4 | Si las bases van en AWS | Docente | Solo las bases, al final |
| D5 | `DISPONIBILIDAD`: columna que se disminuye, como dice el enunciado, o conteo de asientos libres, como la referencia | Estudiante | Columna en `LocalidadesPartido`, iniciada con la cantidad de asientos (no con `Capacidad`), disminuida en la misma transacción que vende los asientos y con la restricción `>= 0`. Así R1 y R4 se demuestran tal cual los pide el enunciado |
| D6 | El enunciado pide que los clientes invoquen el servicio de partidos de FIFA; la referencia lo hace a través de TicketPremium | Docente | A través de TicketPremium, como la referencia: FIFA queda interno |
| D7 | Alcance de consola, escritorio y móvil: el enunciado solo pide mostrar los partidos; la referencia además compra | Estudiante | Mínimo, partidos y localidades. La compra, solo si sobra tiempo |
| D8 | Fecha de entrega y de la demostración | Docente | Define si hay que actualizar las fechas de los datos (ver la sección 10) |

### Interpretaciones ya tomadas en la referencia

| Tema | Interpretación |
|---|---|
| "Ser cliente de la empresa que comercializa" | TicketPremium valida su propio cliente; el Banco valida que exista y esté `ACTIVO` en su base |
| "El valor del teléfono que desea comprar" (error de copia del enunciado) | Es el total de la factura |
| Total recaudado del reporte | Suma de los precios de los asientos vendidos, antes del descuento y del IVA |
| `Capacidad` de la localidad | Es el aforo total (por ejemplo, 82 500), pero solo hay 230 asientos por partido: la disponibilidad sale de los asientos |

## 10. Riesgos

| Riesgo | Mitigación |
|---|---|
| Escritorio .NET solo en Windows | Decisión N2 de [PLAN-SOAP-DOTNET.md](PLAN-SOAP-DOTNET.md) |
| Centavos distintos entre tecnologías por el redondeo | Los casos de la sección 5 como pruebas automáticas |
| Los datos vencen: los partidos terminan el 24/01/2027 y los depósitos de prueba valen un mes desde la instalación | Antes de la demostración, actualizar las fechas de los partidos y renovar los depósitos (`banco_movimientos.sql`) |
| Venta doble de un asiento | Actualización condicionada al estado `LIBRE`, índice único y prueba de concurrencia |
| Fallo entre sistemas durante la compra | Estado `PENDIENTE`, reintentos y operaciones que no repiten su efecto (sección 4) |
| Memoria (15 GB) con tres servidores y SQL Server | Medir en la fase B y poner límites de memoria en Compose |
| Los mashups necesitan Internet | Probar la red del aula y llevar capturas de respaldo |
| Base expuesta a Internet en AWS | Puerto 1433 solo desde la IP autorizada, conexión cifrada, alerta de presupuesto y borrar la instancia después de la entrega |

## Siguiente paso

Fase B, tal como la describe [PLAN-SOAP-DOTNET.md](PLAN-SOAP-DOTNET.md), cuando el estudiante autorice el inicio de la implementación.

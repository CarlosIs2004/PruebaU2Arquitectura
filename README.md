# PruebaU2Arquitectura

Réplica de TicketPremium · Mundial FIFA 2026 en la tecnología que elija el docente. Planificación: [docs/PLAN.md](docs/PLAN.md).

## Puesta en marcha de las bases

Requisitos: Docker con Compose.

1. Cree un archivo `.env` en la raíz con las variables de la tabla. Por ejemplo:

   ```bash
   MSSQL_SA_PASSWORD=Cambiar_Admin_2026!
   FIFA_DB_PASSWORD=Cambiar_Fifa_2026!
   BANCO_DB_PASSWORD=Cambiar_Banco_2026!
   TICKET_DB_PASSWORD=Cambiar_Ticket_2026!
   TZ=America/Guayaquil
   SQL_PORT=14330
   ```

   Las contraseñas necesitan al menos 8 caracteres con mayúsculas, minúsculas, números y símbolos.

2. Levante SQL Server y cree las bases:

   ```bash
   docker compose up -d sqlserver db-init
   ```

   La primera vez tarda alrededor de un minuto. El servicio `db-init` crea `FifaDB`, `BancoDB` y `TicketPremiumDB` y termina con el mensaje `Databases ready` (`docker compose logs db-init`). Volver a ejecutar el comando no repite la carga de datos.

| Variable | Uso |
|---|---|
| `MSSQL_SA_PASSWORD` | Administrador del SQL Server local |
| `FIFA_DB_PASSWORD`, `BANCO_DB_PASSWORD`, `TICKET_DB_PASSWORD` | Usuario de cada aplicación, con acceso solo a su base |
| `TZ` | Zona horaria |
| `SQL_PORT` | Puerto local de SQL Server (por defecto 14330) |
| `DB_HOST`, `DB_PORT`, `DB_ADMIN_USER`, `DB_ADMIN_PASSWORD` | Solo para AWS |

### Verificación

```bash
scripts/check-databases.sh
```

Levanta las bases en un proyecto de Compose desechable, con su propio volumen, contraseñas temporales y un puerto libre; no lee el `.env`. Comprueba las bases y sus tablas, que cada usuario acceda solo a su base, que haya partidos desde hoy, que el cliente de demostración `1718765439` exista en el Banco y en TicketPremium, y que un segundo arranque no falle. Al terminar elimina sus contenedores y su volumen. Devuelve 0 solo si todo pasa.

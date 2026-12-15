#!/bin/bash
# Creates the three databases once. Works against Docker or any reachable SQL Server.
set -euo pipefail
cd "$(dirname "$0")"

run() {
  /opt/mssql-tools18/bin/sqlcmd -C -I -b -S "$DB_HOST" -U "$DB_ADMIN_USER" -P "$DB_ADMIN_PASSWORD" "$@"
}

ready=$(run -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID('TicketPremiumDB.dbo.InicializacionCompleta') IS NULL THEN 0 ELSE 1 END")
if [ "$ready" != "1" ]; then
  for script in original/*_DDL.sql original/*_DML.sql adjustments/[0-9]*.sql; do
    echo "Running $script"
    run -i "$script" > /tmp/out.log || { tail -20 /tmp/out.log; exit 1; }
  done
fi

for script in migrations/*.sql; do
  echo "Running $script"
  run -i "$script"
done

# Each API gets its own login, limited to its own database.
create_user() {
  run -v LOGIN="$2" PASS="${3//\'/\'\'}" DB="$1" -i app-user.sql > /dev/null
}
create_user FifaDB fifa_app "$FIFA_DB_PASSWORD"
create_user BancoDB banco_app "$BANCO_DB_PASSWORD"
create_user TicketPremiumDB ticket_app "$TICKET_DB_PASSWORD"

if [ "$ready" != "1" ]; then
  run -Q "CREATE TABLE TicketPremiumDB.dbo.InicializacionCompleta (Fecha DATETIME2 NOT NULL DEFAULT SYSDATETIME())"
fi
echo "Databases ready"

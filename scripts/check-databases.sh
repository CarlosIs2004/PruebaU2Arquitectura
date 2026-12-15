#!/bin/bash
# Checks phase A on a fresh, disposable database stack: databases, tables, logins, dates and demo data.
# Uses its own compose project and volume, throwaway passwords and a random host port; never reads .env.
# Usage: scripts/check-databases.sh
set -euo pipefail
cd "$(dirname "$0")/.."

project="tp-dbcheck-$$-$RANDOM"
compose() { docker compose -p "$project" --env-file /dev/null "$@"; }

# Throwaway passwords: uppercase, lowercase, digit and symbol, as SQL Server requires.
secret() { printf '%s%s' "$(head -c 12 /dev/urandom | od -An -tx1 | tr -d ' \n')" "$1"; }
export MSSQL_SA_PASSWORD FIFA_DB_PASSWORD BANCO_DB_PASSWORD TICKET_DB_PASSWORD
MSSQL_SA_PASSWORD=$(secret 'Sa_9x')
FIFA_DB_PASSWORD=$(secret 'Fi_9x')
BANCO_DB_PASSWORD=$(secret 'Ba_9x')
TICKET_DB_PASSWORD=$(secret 'Ti_9x')
# Port 0 lets Docker pick a free host port, so this never collides with another stack.
export SQL_PORT=0
unset DB_HOST DB_PORT DB_ADMIN_USER DB_ADMIN_PASSWORD

trap 'compose down -v --remove-orphans > /dev/null 2>&1 || true' EXIT

failures=0
pass() { echo "PASS $1"; }
fail() { echo "FAIL $1"; failures=$((failures + 1)); }

# Starts the database services and waits until a new run of db-init finishes; fails if it does not succeed.
start() {
  local init before="" code
  init=$(compose ps -aq db-init)
  [ -z "$init" ] || before=$(docker inspect -f '{{.State.StartedAt}}' "$init")
  compose up -d --quiet-pull sqlserver db-init > /dev/null 2>&1 || return 1
  init=$(compose ps -aq db-init)
  [ -n "$init" ] || return 1
  [ "$(docker inspect -f '{{.State.StartedAt}}' "$init")" != "$before" ] || { echo "db-init did not run again"; return 1; }
  code=$(docker wait "$init")
  [ "$code" = "0" ] || { compose logs db-init | tail -20; return 1; }
}

# Runs one query inside the SQL Server container as the given login; prints the bare result.
query() {
  local user=$1 password=$2 sql=$3
  compose exec -T -e SQLCMDPASSWORD="$password" sqlserver \
    /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U "$user" -h -1 -W -Q "SET NOCOUNT ON; $sql" 2>&1
}

if ! start; then
  echo "FAIL first up: database initialization did not finish"
  exit 1
fi
pass "first up: database initialization finished"
echo "INFO SQL Server published on $(compose port sqlserver 1433)"

# (a) Databases and tables of docs/PLAN.md section 3.
declare -A tables=(
  [FifaDB]="PartidosFutbol LocalidadesPartido Asientos Reservas"
  [BancoDB]="Clientes Cuentas Movimientos Creditos Amortizaciones"
  [TicketPremiumDB]="Paises Estadios Localidades Partidos Asientos Clientes Facturas DetallesFactura Reservas Sesiones"
)
for db in FifaDB BancoDB TicketPremiumDB; do
  if [ "$(query sa "$MSSQL_SA_PASSWORD" "SELECT COUNT(*) FROM sys.databases WHERE name = N'$db'")" = "1" ]; then
    pass "(a) database $db exists"
  else
    fail "(a) database $db exists"
  fi
  for table in ${tables[$db]}; do
    if [ "$(query sa "$MSSQL_SA_PASSWORD" "SELECT CASE WHEN OBJECT_ID(N'$db.dbo.$table', N'U') IS NULL THEN 0 ELSE 1 END")" = "1" ]; then
      pass "(a) table $db.dbo.$table exists"
    else
      fail "(a) table $db.dbo.$table exists"
    fi
  done
done

# (b) Each application login reaches its own database only.
declare -A logins=([FifaDB]=fifa_app [BancoDB]=banco_app [TicketPremiumDB]=ticket_app)
declare -A passwords=([FifaDB]=$FIFA_DB_PASSWORD [BancoDB]=$BANCO_DB_PASSWORD [TicketPremiumDB]=$TICKET_DB_PASSWORD)
for own in FifaDB BancoDB TicketPremiumDB; do
  login=${logins[$own]}
  for db in FifaDB BancoDB TicketPremiumDB; do
    if output=$(query "$login" "${passwords[$own]}" "SELECT COUNT(*) FROM [$db].sys.tables"); then
      allowed=true
    else
      allowed=false
    fi
    if [ "$db" = "$own" ]; then
      if $allowed; then pass "(b) $login can query $db"; else fail "(b) $login can query $db: $output"; fi
    else
      if $allowed; then fail "(b) $login is denied on $db"; else pass "(b) $login is denied on $db"; fi
    fi
  done
done

# (c) FIFA has matches from today on.
upcoming=$(query fifa_app "$FIFA_DB_PASSWORD" "SELECT COUNT(*) FROM FifaDB.dbo.PartidosFutbol WHERE FechaHora >= CAST(GETDATE() AS DATE)" || true)
if [[ "$upcoming" =~ ^[0-9]+$ ]] && [ "$upcoming" -gt 0 ]; then
  pass "(c) FifaDB has $upcoming matches dated today or later"
else
  fail "(c) FifaDB has matches dated today or later (got: $upcoming)"
fi

# (d) The demo customer exists in the bank and in TicketPremium.
for db in BancoDB TicketPremiumDB; do
  if [ "$(query sa "$MSSQL_SA_PASSWORD" "SELECT COUNT(*) FROM [$db].dbo.Clientes WHERE Cedula = N'1718765439'")" = "1" ]; then
    pass "(d) customer 1718765439 exists in $db"
  else
    fail "(d) customer 1718765439 exists in $db"
  fi
done

# (e) A second up on the same project does not fail.
if start; then
  pass "(e) second up on the same project succeeded"
else
  fail "(e) second up on the same project succeeded"
fi

if [ "$failures" -gt 0 ]; then
  echo "$failures assertion(s) failed"
  exit 1
fi
echo "All assertions passed"

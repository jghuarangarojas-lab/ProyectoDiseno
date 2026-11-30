#!/usr/bin/env bash
# ============================================================================
# Restaura un pg_dump lógico en la base primaria del stack ya levantado en Azure/Ubuntu.
# Uso: CONFIRM=YES bash scripts/database/import-on-azure.sh /ruta/backup.dump
# Requiere confirmación explícita porque --clean elimina los esquemas actuales.
# ============================================================================
set -euo pipefail

DUMP="${1:-}"
if [ -z "$DUMP" ] || [ ! -f "$DUMP" ]; then
  echo "[ERROR] Pasa un archivo .dump válido: $0 /ruta/backup.dump" >&2
  exit 1
fi

if [ "${CONFIRM:-}" != "YES" ]; then
  echo "[ERROR] Restauración cancelada. Define CONFIRM=YES para reemplazar la BD actual." >&2
  exit 1
fi

if ! docker compose version >/dev/null 2>&1; then
  echo "[ERROR] Se necesita Docker Compose v2 en la VM Ubuntu de Azure." >&2
  exit 1
fi

PGUSER="${POSTGRES_USER:-postgres}"
DATABASE="${POSTGRES_PRIMARY_DB:-lurin_smart}"

echo "[import] Restaurando '$DUMP' en '$DATABASE' ( usuario $PGUSER )..."
docker compose exec -T postgres pg_restore \
  -U "$PGUSER" \
  -d "$DATABASE" \
  --clean --if-exists --no-owner --no-privileges --single-transaction \
  < "$DUMP"

echo "[import] OK. Esquemas resultantes:"
docker compose exec -T postgres psql -U "$PGUSER" -d "$DATABASE" -c '\dn'

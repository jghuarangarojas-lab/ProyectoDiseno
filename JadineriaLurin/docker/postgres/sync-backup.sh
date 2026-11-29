#!/bin/sh
# ============================================================================
# Sincroniza la base primaria (contenedor `postgres`) hacia la base de respaldo
# (contenedor independiente `postgres-backup`) dentro de lurin_network.
#
# Estrategia: snapshot lógico con pg_dump + restauración limpia con pg_restore.
# Se ejecuta en un contenedor sidecar (`db-backup-sync`) y no publica puertos.
#
# NOTA: si la primaria deja de responder, el ciclo se omite para no destruir
# el último respaldo válido. La promoción a la base de respaldo es manual.
# ============================================================================
set -eu

HOST="${PGHOST:-postgres}"
BACKUP_HOST="${BACKUP_HOST:-postgres-backup}"
PORT="${PGPORT:-5432}"
DB_USER="${PGUSER:-postgres}"
PRIMARY="${PRIMARY_DATABASE:-lurin_smart}"
BACKUP="${BACKUP_DATABASE:-lurin_smart_backup}"
INTERVAL="${SYNC_INTERVAL_SECONDS:-300}"
DUMP="/tmp/lurin_smart_snapshot.dump"

log() {
    echo "$(date -u '+%Y-%m-%dT%H:%M:%SZ') [backup-sync] $*"
}

if [ "$INTERVAL" -lt 30 ] 2>/dev/null; then
    INTERVAL=30
fi

log "Sincronizador iniciado: $PRIMARY -> $BACKUP cada ${INTERVAL}s"

while true; do
    if pg_dump -h "$HOST" -p "$PORT" -U "$DB_USER" -d "$PRIMARY" -Fc -f "$DUMP"; then
        # Cerrar conexiones activas al respaldo antes de restaurar.
        psql -h "$BACKUP_HOST" -p "$PORT" -U "$DB_USER" -d postgres -v ON_ERROR_STOP=1 \
            -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '$BACKUP' AND pid <> pg_backend_pid();" \
            >/dev/null

        if pg_restore -h "$BACKUP_HOST" -p "$PORT" -U "$DB_USER" -d "$BACKUP" \
            --clean --if-exists --no-owner --no-privileges --single-transaction "$DUMP"; then
            log "Respaldo sincronizado correctamente."
        else
            log "ERROR: pg_restore falló; se reintentará en el próximo ciclo."
        fi
    else
        log "ERROR: la base primaria '$PRIMARY' no responde; se conserva el respaldo actual."
    fi

    rm -f "$DUMP"
    sleep "$INTERVAL"
done

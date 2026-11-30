#!/usr/bin/env pwsh
# ============================================================================
# Exporta la base primaria desde el stack Windows/Docker para migrarla a Azure/Ubuntu.
# No modifica ni borra datos: solo hace pg_dump lógico y copia el archivo al host.
# NO usar `docker compose down -v`.
# ============================================================================
[CmdletBinding()]
param(
    [string] $Database = 'lurin_smart'
)

$ErrorActionPreference = 'Stop'

$pgUser = if ([string]::IsNullOrWhiteSpace($env:POSTGRES_USER)) { 'postgres' } else { $env:POSTGRES_USER }
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$output = Join-Path (Get-Location) ("{0}_{1}.dump" -f $Database, $stamp)
$tmpInContainer = '/tmp/lurin_export.dump'

Write-Host "=== Exportando '$Database' desde el contenedor postgres ===" -ForegroundColor Cyan
docker compose exec -T postgres pg_dump -U $pgUser -d $Database -Fc -f $tmpInContainer

try {
    docker compose cp "postgres:$tmpInContainer" $output
}
finally {
    docker compose exec -T postgres rm -f $tmpInContainer | Out-Null
}

Write-Host "Dump creado: $output" -ForegroundColor Green
Write-Host @"
En la VM Ubuntu de Azure:
  install -m 600 "$output" /tmp/lurin_smart_import.dump
  CONFIRM=YES bash scripts/database/import-on-azure.sh /tmp/lurin_smart_import.dump

Después verificar:
  docker compose exec -T postgres psql -U postgres -d lurin_smart -c '\dn'
"@

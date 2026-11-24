#!/usr/bin/env bash
# ============================================================================
# Despliegue en Fedora Cloud / Oracle Cloud (ARM64-aarch64) con Docker Compose
# Proyecto: Jardinería Lurín Smart
# ============================================================================

set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

echo "[deploy-cloud] Validando entorno..."

if [ ! -f ".env" ]; then
  echo "[ERROR] No se encontró .env en la raíz del proyecto."
  echo "        Crea uno con: cp .env.example .env"
  echo "        Luego reemplaza TU_IP_PUBLICA y credenciales antes de desplegar."
  exit 1
fi

if grep -q "TU_IP_PUBLICA" .env; then
  echo "[ERROR] El archivo .env aún contiene 'TU_IP_PUBLICA'."
  echo "        Reemplázalo por la IP pública o dominio real del servidor."
  echo "        Ejemplo: VITE_API_GATEWAY_URL=http://203.0.113.10:5000"
  echo "                 ALLOWED_ORIGINS=http://203.0.113.10"
  exit 1
fi

if grep -Eq "CAMBIAR_PASSWORD_POSTGRES|CAMBIAR_A_UNA_CLAVE_LARGA_Y_SECRETA" .env; then
  echo "[WARN] Se detectaron credenciales/secretos de ejemplo en .env."
  echo "       Recomendado: reemplazarlos antes de un despliegue real."
fi

echo "[deploy-cloud] Construyendo frontend (sin caché) para inyectar VITE_API_GATEWAY_URL..."
docker compose build --no-cache frontend

echo "[deploy-cloud] Levantando stack completo..."
docker compose up -d --build

echo "[deploy-cloud] Estado de contenedores:"
docker compose ps

echo "[deploy-cloud] Despliegue iniciado. Verifica:"
echo "  - Frontend:    http://<IP_PUBLICA>:3000"
echo "  - API Gateway: http://<IP_PUBLICA>:5000/health"
#!/usr/bin/env bash
# ============================================================================
# Despliegue en Ubuntu Server 24.04 / Azure con Docker Compose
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
  echo "                 ALLOWED_ORIGINS=http://203.0.113.10:3000"
  echo "                 CORS_ALLOWED_ORIGIN_0=http://203.0.113.10:3000"
  exit 1
fi

if grep -Eq "CAMBIAR_|DEV_SECRET_KEY|DEV_INTERNAL_SERVICE_TOKEN|=postgre$" .env; then
  echo "[ERROR] Quedan secretos de ejemplo o valores de desarrollo en .env."
  echo "        Reemplaza POSTGRES_PASSWORD, JWT_SECRET_KEY, INTERNAL_SERVICE_TOKEN y el resto de CAMBIAR_*."
  exit 1
fi

for var in VITE_API_GATEWAY_URL FRONTEND_RESET_PASSWORD_URL ALLOWED_ORIGINS CORS_ALLOWED_ORIGIN_0; do
  value="$(grep -E "^${var}=" .env | head -n 1 | cut -d= -f2- || true)"
  if [ -z "$value" ] || printf '%s' "$value" | grep -Eq 'localhost|127\.0\.0\.1|TU_IP_PUBLICA'; then
    echo "[ERROR] $var debe apuntar a la IP/dominio público real (no localhost)."
    exit 1
  fi
done

for var in ALLOWED_ORIGINS CORS_ALLOWED_ORIGIN_0 FRONTEND_RESET_PASSWORD_URL; do
  value="$(grep -E "^${var}=" .env | head -n 1 | cut -d= -f2- || true)"
  if ! printf '%s' "$value" | grep -q ':3000'; then
    echo "[ERROR] $var debe incluir el puerto :3000 del frontend."
    exit 1
  fi
done

for var in MQTT_BACKEND_USER MQTT_BACKEND_PASSWORD; do
  value="$(grep -E "^${var}=" .env | head -n 1 | cut -d= -f2- || true)"
  if [ -z "$value" ]; then
    echo "[ERROR] $var no puede estar vacío: el broker exige autenticación."
    exit 1
  fi
done

if [ ! -f docker/mosquitto/passwd ] || [ ! -f docker/mosquitto/certs/ca.crt ] || \
   [ ! -f docker/mosquitto/certs/broker.crt ] || [ ! -f docker/mosquitto/certs/broker.key ]; then
  echo "[ERROR] Faltan credenciales/certificados de Mosquitto. Generarlos según CP-9."
  exit 1
fi

if ! command -v docker >/dev/null 2>&1 || ! docker compose version >/dev/null 2>&1; then
  echo "[ERROR] Se necesita Docker Engine con el plugin 'docker compose' (v2)."
  echo "        En Ubuntu 24.04: sudo apt install -y docker.io docker-compose-v2"
  exit 1
fi

if ! docker compose config -q; then
  echo "[ERROR] 'docker compose config' no validó la configuración."
  exit 1
fi

echo "[deploy-cloud] Construyendo frontend (sin caché) para inyectar VITE_API_GATEWAY_URL..."
docker compose build --no-cache frontend

echo "[deploy-cloud] Levantando stack completo..."
docker compose up -d --build

echo "[deploy-cloud] Estado de contenedores:"
docker compose ps

echo "[deploy-cloud] Despliegue iniciado. Verifica:"
echo "  - Frontend:    http://<IP_PUBLICA>:3000"
echo "  - API Gateway: http://<IP_PUBLICA>:5000/health/live"
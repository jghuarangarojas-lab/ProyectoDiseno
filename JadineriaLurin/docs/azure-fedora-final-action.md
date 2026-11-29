# Acción final: subir a Azure con Fedora

Este runbook es el **cierre** del despliegue. Se ejecuta después de tener:
subscription, resource group, región, tamaño de VM, usuario SSH, IP pública y
DNS. No reemplaza al despliegue Docker; deja el stack arriba y el ESP32 apuntando
al broker correcto.

> El agente no hace `commit`, `push` ni cambios en hardware. El usuario confirma
> y ejecuta la grabación de los sketches.

## 0. Datos que deben estar definidos

| Variable | Ejemplo | Uso |
| :--- | :--- | :--- |
| `AZURE_SUBSCRIPTION_ID` | `xxxxxxxx-...` | `az account set` |
| `AZURE_RG` | `rg-jardineria-lurin` | Resource group |
| `AZURE_LOCATION` | `eastus` | Región |
| `AZURE_VM_NAME` | `vm-fedora-jardineria` | Nombre de la VM |
| `AZURE_SSH_USER` | `azureuser` | Usuario SSH |
| `AZURE_PUBLIC_IP` | `203.0.113.10` | IP pública de la VM |
| `AZURE_DNS` | `jardineria.example.com` | DNS público (recomendado para MQTT) |
| `MQTT_BROKER_HOST` | `jardineria.example.com` | Valor final de `MQTT_BROKER_IP` en el ESP32 |

## 1. Preparar la VM Fedora

```bash
sudo dnf install -y moby-engine docker-compose-plugin git
sudo systemctl enable --now docker
sudo usermod -aG docker "$USER"      # requiere nueva sesión SSH
docker compose version               # debe ser v2

git clone <URL_DEL_REPO> JadineriaLurin
cd JadineriaLurin
install -m 600 .env.example .env
```

Editar `.env` con valores reales. **No copiar el `.env` de Windows**: contiene
valores de desarrollo (`postgre`, JWT `DEV_...`) y `localhost`.

```dotenv
VITE_API_GATEWAY_URL=http://jardineria.example.com:5000
ALLOWED_ORIGINS=http://jardineria.example.com:3000
CORS_ALLOWED_ORIGIN_0=http://jardineria.example.com:3000
FRONTEND_RESET_PASSWORD_URL=http://jardineria.example.com:3000/reset-password
TRUSTED_PROXY_IPS=
POSTGRES_PASSWORD=<aleatorio>
JWT_SECRET_KEY=<aleatorio_de_al_menos_32_caracteres>
INTERNAL_SERVICE_TOKEN=<aleatorio>
```

`deploy-cloud.sh` valida todo esto y falla si quedan `CAMBIAR_*`, `DEV_*`,
`localhost` o `TU_IP_PUBLICA`.

## 2. Levantar el stack

```bash
chmod +x deploy-cloud.sh
bash deploy-cloud.sh
```

El script construye el frontend con la URL pública inyectada y levanta todos los
servicios. Para migrar los datos desde Windows, ver
`scripts/database/export-for-fedora.ps1` e `import-on-fedora.sh`. **No usar**
`docker compose down -v`.

## 3. Red (NSG de Azure + firewalld)

```bash
sudo firewall-cmd --permanent --add-port=3000/tcp
sudo firewall-cmd --permanent --add-port=5000/tcp
sudo firewall-cmd --reload
```

Abrir `1883/tcp` en el NSG/firewalld **solo si los ESP32 deben alcanzar el
broker**. Antes de hacerlo: `allow_anonymous false` + `password_file` + ACL en
`docker/mosquitto/mosquitto.conf`, y credenciales en `ms-iot`/`ms-irrigation`.
Sin eso, cualquier cliente podría publicar en `vivero/valvulas/+/cmd` y abrir
válvulas.

## 4. Paso final del firmware (en el PC que graba)

`secrets.h` es local, está ignorado por Git y **no se copia a la VM**. Se genera
desde `secrets.example.h`:

```cpp
#define MQTT_BROKER_IP "jardineria.example.com"   // AZURE_DNS / AZURE_PUBLIC_IP
#define MQTT_BROKER_PORT 1883
#define SOIL_DRY_RAW 1023
#define SOIL_WET_RAW 247
```

Después de regrabar ESP32 y UNO, verificar en el monitor:

- `DATA,<raw>,<%>` con calibración `1023/247`.
- `MSG,valvula OPEN ... origen=ManualUsuario` al regar desde la app.
- Telemetría llegando a `iot.telemetry_records` cada 2 s.

## 5. Verificación final

```bash
curl -fsS http://jardineria.example.com:5000/health/live
curl -fsS http://jardineria.example.com:5000/api/auth/health
curl -fsS http://jardineria.example.com:3000/healthz
docker compose ps
docker compose logs --tail=50 db-backup-sync
```

Login en `http://jardineria.example.com:3000` con `admin@JLADMIN` /
`Admin123!` (cambiar la contraseña demo en producción).

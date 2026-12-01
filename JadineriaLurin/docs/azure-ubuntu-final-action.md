# Acción final: subir a Azure con Ubuntu Server 24.04

> Guía completa con puntos de control: `docs/azure-guia-paso-a-paso.md`.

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
| `AZURE_VM_NAME` | `vm-ubuntu-jardineria` | Nombre de la VM |
| `AZURE_SSH_USER` | `azureuser` | Usuario SSH |
| `AZURE_PUBLIC_IP` | `203.0.113.10` | IP pública de la VM |
| `AZURE_DNS` | `jardineria-lurin.eastus.cloudapp.azure.com` | DNS público |
| `MQTT_BROKER_HOST` | `jardineria-lurin.eastus.cloudapp.azure.com` | Valor final de `MQTT_BROKER_IP` |

SO confirmado: **Ubuntu Server 24.04 LTS**. MQTT confirmado: **broker en Azure**
con TLS 8883 + autenticación + ACL (ver CP-9 de la guía). La suscripción es
**Azure for Students**: mismos comandos `az`, pero con regiones y SKU de VM
limitados y crédito de $100 por 12 meses (ver CP-4 de la guía antes de crear la
VM).

## 1. Preparar la VM Ubuntu

```bash
sudo apt update
sudo apt install -y docker.io docker-compose-v2 git curl openssl
sudo systemctl enable --now docker
sudo usermod -aG docker "$USER"      # requiere nueva sesión SSH
docker compose version               # debe ser v2

git clone https://github.com/jghuarangarojas-lab/ProyectoDiseno.git ~/ProyectoDiseno
cd ~/ProyectoDiseno/JadineriaLurin   # el código está en esta subcarpeta
install -m 600 .env.example .env
```

Editar `.env` con valores reales. **No copiar el `.env` de Windows**: contiene
valores de desarrollo (`postgre`, JWT `DEV_...`) y `localhost`.

```dotenv
VITE_API_GATEWAY_URL=http://65.52.15.85:5000
ALLOWED_ORIGINS=http://65.52.15.85:3000
CORS_ALLOWED_ORIGIN_0=http://65.52.15.85:3000
FRONTEND_RESET_PASSWORD_URL=http://65.52.15.85:3000/reset-password
TRUSTED_PROXY_IPS=
POSTGRES_PASSWORD=<aleatorio>
JWT_SECRET_KEY=<aleatorio_de_al_menos_32_caracteres>
INTERNAL_SERVICE_TOKEN=<aleatorio>
MQTT_BACKEND_USER=backend
MQTT_BACKEND_PASSWORD=<aleatorio>
# Correo de recuperación (demo con Mailpit incluido en docker-compose)
SMTP_HOST=mailpit
SMTP_PORT=1025
SMTP_USE_STARTTLS=false
SMTP_FROM=noreply@jardinerialurin.pe
SMTP_FROM_NAME=Jardinería Lurín
```

`deploy-cloud.sh` valida todo esto y falla si quedan `CAMBIAR_*`, `DEV_*`,
`localhost` o `TU_IP_PUBLICA`.

La bandeja de Mailpit se consulta por túnel SSH (no está expuesta a Internet):

```bash
ssh -L 8025:localhost:8025 azureuser@65.52.15.85
# luego abrir http://localhost:8025
```

Para correo real, reemplaza `SMTP_HOST/PORT/USERNAME/PASSWORD` por los del
proveedor y detén `mailpit`.

## 2. Levantar el stack

```bash
chmod +x deploy-cloud.sh
bash deploy-cloud.sh
```

El script construye el frontend con la URL pública inyectada y levanta todos los
servicios. Para migrar los datos desde Windows, ver
`scripts/database/export-for-azure.ps1` e `import-on-azure.sh`. **No usar**
`docker compose down -v`.

## 3. Red (NSG de Azure + ufw)

```bash
sudo ufw allow 22/tcp
sudo ufw allow 3000/tcp
sudo ufw allow 5000/tcp
sudo ufw --force enable
```

`1883` permanece cerrado. Abrir `8883/tcp` **solo después** de configurar TLS,
`allow_anonymous false`, `password_file`, ACL y credenciales en
`ms-iot`/`ms-irrigation`, y restringir la regla del NSG a la IP de los ESP32.
Sin eso, cualquier cliente podría publicar en `vivero/valvulas/+/cmd` y abrir
válvulas.

## 4. Paso final del firmware (en el PC que graba)

`secrets.h` es local, está ignorado por Git y **no se copia a la VM**. Se genera
desde `secrets.example.h`:

```cpp
#define MQTT_BROKER_IP "<FQDN_de_Azure>"
#define MQTT_BROKER_PORT 8883
#define MQTT_USER "esp32"
#define MQTT_PASSWORD "<CLAVE_ESP32>"
#define SOIL_DRY_RAW 1023
#define SOIL_WET_RAW 247
```

El ESP32 usa TLS con el `ca.crt` generado en CP-9. Después de regrabar ESP32 y
UNO, verificar en el monitor:

- `DATA,<raw>,<%>` con calibración `1023/247`.
- `MSG,valvula OPEN ... origen=ManualUsuario` al regar desde la app.
- Telemetría llegando a `iot.telemetry_records`.

## 5. Verificación final

```bash
curl -fsS http://jardineria-lurin.eastus.cloudapp.azure.com:5000/health/live
curl -fsS http://jardineria-lurin.eastus.cloudapp.azure.com:5000/api/auth/health
curl -fsS http://jardineria-lurin.eastus.cloudapp.azure.com:3000/healthz
docker compose ps
docker compose logs --tail=50 db-backup-sync
```

Login en `http://<FQDN>:3000` con `admin@JLADMIN` / `Admin123!` (cambiar la
contraseña demo en producción).

# Azure + Ubuntu Server 24.04: guía paso a paso con puntos de control

**Modo de trabajo acordado:** yo escribo el comando exacto, tú lo ejecutas y me
pegas la salida; yo valido el gate y solo entonces pasamos al siguiente punto.
No ejecuto Azure desde este PC (aquí no está `az`).

Decisiones ya tomadas:

- Suscripción: **Azure for Students** ($100 de crédito por 12 meses, sin tarjeta).
  Es el mismo Azure y los comandos `az` son idénticos, pero hay **regiones y
  tamaños de VM restringidos** y no se pueden solicitar aumentos de cuota.
- Sistema operativo de la VM: **Ubuntu Server 24.04 LTS** (no Fedora).
- MQTT: **broker en Azure** (opción B). Eso obliga a TLS 8883 + usuario/contraseña
  + ACL antes de abrir cualquier puerto. **No se abre 1883 a Internet.**

Cada **CP (Control Point)** es un gate: **no avanzar si falla**. Conserva el stack
de Windows funcionando hasta CP-12. **Nunca** `docker compose down -v`.

Complemento: `docs/azure-ubuntu-final-action.md` (cierre de configuración y
firmware).

---

## Tabla de puntos de control

| CP | Nombre | Gate de salida |
| :--- | :--- | :--- |
| CP-0 | Preflight en Windows | Build/test OK, dump generado, cambios pusheados |
| CP-1 | Identidad Azure | `az account show` devuelve el subscription correcto |
| CP-2 | Resource group y región | `provisioningState: Succeeded` |
| CP-3 | Red, IP pública y DNS | FQDN resuelve a la IP pública; SSH solo desde tu IP |
| CP-3b | Decisión MQTT | Registrado: broker en Azure con TLS 8883 + auth + ACL |
| CP-4 | VM Ubuntu 24.04 | SSH funciona y `/etc/os-release` dice `noble` |
| CP-5 | Base del SO | Docker Compose v2 activo y `ufw` con 3000/5000 |
| CP-6 | Despliegue del stack | Contenedores `healthy` y healthchecks 200 |
| CP-7 | Restauración de datos | Esquemas y filas presentes (o semillas si no hay dump) |
| CP-8 | CORS y navegador | Sin errores CORS, dashboard carga con token |
| CP-9 | MQTT seguro y firmware | Telemetría por 8883 con usuario y `origen=ManualUsuario` |
| CP-10 | Prueba funcional de riego | Los 4 casos de riego pasan |
| CP-11 | Backup externo y operación | Copia fuera de la VM y restore de prueba |
| CP-12 | Go / No-Go | Todos los CP anteriores en verde |

---

## Variables de trabajo (rellenar con datos reales)

```bash
SUB_ID="<subscription-id>"
RG="rg-jardineria-lurin"
LOCATION="eastus"
VM_NAME="vm-ubuntu-jardineria"
VM_SIZE="<SKU_disponible_en_tu_region>"   # elegir en CP-4; NO asumir Standard_B2s
SSH_USER="azureuser"
DNS_LABEL="jardineria-lurin"
MY_IP="<tu-ip-publica>/32"
IMAGE_URN="Canonical:0001-com-ubuntu-server-noble:24_04-lts:latest"
FQDN="$(az network public-ip show -g "$RG" -n pip-jardineria --query dnsSettings.fqdn -o tsv)"
```

> El DNS público de Azure queda `jardineria-lurin.eastus.cloudapp.azure.com`
> (con tu región real). Ese mismo valor va en CORS y en `MQTT_BROKER_IP`.

---

## CP-0 — Preflight en Windows

```powershell
git status --short
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/build-and-test.ps1
docker compose config --quiet
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/database/export-for-azure.ps1
```

**Gate:** `All done.`, `compose exit=0` y un `.dump` creado.

**Estado real ahora:** build/test ya pasó. Docker Desktop estaba apagado y el
daemon quedó en error 500 al arrancar; si el dump no se puede generar, lo
intentamos de nuevo antes de CP-7 o Azure arranca con datos semilla. Tú haces
`git add/commit/push` de los archivos pendientes de las guías.

**Si falla:** corregir en Windows y repetir. No abrir la VM.

---

## CP-1 — Identidad y suscripción

```bash
az login
az account set --subscription "$SUB_ID"
az account show --query id -o tsv
```

**Gate:** el ID devuelto es exactamente `$SUB_ID`.

**Si falla:** revisar permisos `Contributor`/`Owner` en la suscripción.

> Azure for Students no cambia estos comandos: inicia sesión con el correo
> universitario verificado. Si `az login` abre otra cuenta, comprueba cuál está
> activa con `az account list --output table`.

---

## CP-2 — Resource group y región

```bash
az group create --name "$RG" --location "$LOCATION"
az group show --name "$RG" --query provisioningState -o tsv
```

**Gate:** `Succeeded`.

**Azure for Students:** la región debe ser una permitida por la suscripción. Si
la creación de la VM falla con `NotAvailableForSubscription`, cambia `$LOCATION`
a otra región permitida (el portal muestra cuáles). Para listarlas:
`az account list-locations --query "[].name" -o tsv`.

---

## CP-3 — Red, IP pública y DNS

```bash
az network vnet create -g "$RG" -n vnet-jardineria \
  --address-prefix 10.20.0.0/16 --subnet-name app --subnet-prefix 10.20.1.0/24

az network public-ip create -g "$RG" -n pip-jardineria \
  --sku Standard --allocation-method Static --dns-name "$DNS_LABEL"

az network nsg create -g "$RG" -n nsg-jardineria

az network nsg rule create -g "$RG" --nsg-name nsg-jardineria -n allow-ssh \
  --priority 100 --direction Inbound --access Allow --protocol Tcp \
  --source-address-prefixes "$MY_IP" --destination-port-ranges 22

az network nsg rule create -g "$RG" --nsg-name nsg-jardineria -n allow-web-api \
  --priority 110 --direction Inbound --access Allow --protocol Tcp \
  --source-address-prefixes "$MY_IP" --destination-port-ranges 3000 5000

az network nic create -g "$RG" -n nic-jardineria \
  --vnet-name vnet-jardineria --subnet app \
  --public-ip-address pip-jardineria --network-security-group nsg-jardineria

FQDN="$(az network public-ip show -g "$RG" -n pip-jardineria --query dnsSettings.fqdn -o tsv)"
nslookup "$FQDN"
```

**Gate:** el FQDN resuelve a la IP pública creada; SSH solo desde tu IP.

**Regla:** **no crear** regla de 1883 ni 8883 todavía. Ver CP-9.

---

## CP-3b — Registro de la decisión MQTT

Queda registrado: **broker en Azure**, con estas condiciones obligatorias antes
de abrir tráfico MQTT:

1. `allow_anonymous false` + `password_file` + `acl_file` en Mosquitto.
2. TLS en 8883 (certificado del servidor + CA en el ESP32).
3. Credenciales distintas para ESP32 y para los microservicios.
4. NSG restringido a la IP/VPN de los ESP32 (nunca `Internet` → 1883).

> Mosquitto hoy tiene `allow_anonymous true`. Publicar 1883 sin auth permite a
> cualquiera enviar `OPEN` a `vivero/valvulas/+/cmd` y accionar la bomba.

---

## CP-4 — VM Ubuntu Server 24.04 (con SKU de estudiante)

Antes de crear la VM, comprueba qué tamaños permite tu suscripción en la región:

```bash
az vm list-skus --location "$LOCATION" --resource-type virtualMachines \
  --query "[?status.value=='Available'].name" -o tsv | grep -E '^Standard_(B|D)'
az vm list-sizes --location "$LOCATION" --output table
```

El stack lleva ~10 contenedores (Postgres incluido): necesita **≥4 GiB de RAM**.

| SKU | RAM | Uso |
| :--- | :--- | :--- |
| `Standard_D2s_v3` | 8 GiB | Mejor opción si aparece disponible |
| `Standard_B2s` | 4 GiB | Correcto, pero muchas suscripciones de estudiante lo bloquean |
| `Standard_B2ats_v2` / `Standard_B1s` | 1 GiB | 750 h gratis/mes, pero **insuficiente** para el stack completo |

Si solo hay SKU de 1 GiB, **parar y preguntarme**: habría que reducir servicios o
aceptar que el stack no arranca completo. Azure for Students no permite pedir
aumento de cuota.

```bash
VM_SIZE="<SKU_elegido_de_la_lista>"
IMAGE_URN="Canonical:0001-com-ubuntu-server-noble:24_04-lts:latest"

az vm create -g "$RG" -n "$VM_NAME" \
  --image "$IMAGE_URN" --size "$VM_SIZE" \
  --admin-username "$SSH_USER" --generate-ssh-keys \
  --nics nic-jardineria

az vm auto-shutdown -g "$RG" -n "$VM_NAME" --time 2300   # ahorrar crédito

az vm show -d -g "$RG" -n "$VM_NAME" --query powerState -o tsv
ssh "$SSH_USER@$FQDN" 'cat /etc/os-release | grep -E "^(NAME|VERSION_CODENAME)="'
```

**Gate:** `VM running`, salida con `Ubuntu 24.04` / `VERSION_CODENAME=noble` y la
SKU elegida aparece como `Available`. Guarda la clave SSH en lugar seguro.

---

## CP-5 — Preparación base de la VM

```bash
sudo apt update
sudo apt install -y docker.io docker-compose-v2 git curl openssl
sudo systemctl enable --now docker
sudo usermod -aG docker "$USER"
newgrp docker

sudo cp docker/daemon.json /etc/docker/daemon.json   # fusionar si ya existe
sudo systemctl restart docker

sudo ufw allow 22/tcp
sudo ufw allow 3000/tcp
sudo ufw allow 5000/tcp
sudo ufw --force enable

docker compose version
systemctl is-active docker
```

**Gate:** Compose v2 activo y Docker `active`. En Ubuntu no hay SELinux: el flag
`:Z` de los binds del compose se ignora sin problema. Usa UTC en la VM (backend y
BD ya trabajan en UTC): `timedatectl status`.

> `docker.io` de Ubuntu 24.04 trae el motor; `docker-compose-v2` trae el plugin.
> No instalar el paquete antiguo `docker-compose` (v1).

---

## CP-6 — Despliegue del stack

```bash
HOST="65.52.15.85"   # IP pública real de la VM
git clone https://github.com/jghuarangarojas-lab/ProyectoDiseno.git ~/ProyectoDiseno
cd ~/ProyectoDiseno/JadineriaLurin   # el código NO está en la raíz del repo
install -m 600 .env.example .env
sed -i "s|http://TU_IP_PUBLICA|http://$HOST|g" .env
# Reemplazar además los CAMBIAR_* y rellenar MQTT_BACKEND_* (ver CP-9)
bash deploy-cloud.sh
```

Valores mínimos del `.env` (ver `docs/azure-ubuntu-final-action.md`):

```dotenv
VITE_API_GATEWAY_URL=http://65.52.15.85:5000
ALLOWED_ORIGINS=http://65.52.15.85:3000
CORS_ALLOWED_ORIGIN_0=http://65.52.15.85:3000
FRONTEND_RESET_PASSWORD_URL=http://65.52.15.85:3000/reset-password
MQTT_BACKEND_USER=backend
MQTT_BACKEND_PASSWORD=<BACKEND_PASS>
TRUSTED_PROXY_IPS=
```

El script falla si quedan `CAMBIAR_*`, `DEV_*`, `postgre`, `localhost` o
`TU_IP_PUBLICA`, y valida que los orígenes CORS tengan `:3000`.

```bash
docker compose ps
curl -fsS "http://$FQDN:5000/health/live"
curl -fsS "http://$FQDN:5000/api/auth/health"
curl -fsS "http://$FQDN:3000/healthz"
```

**Gate:** contenedores `Up (healthy)` y los tres curl devuelven 200.

**Si falla CORS:** revisar `ALLOWED_ORIGINS` y `CORS_ALLOWED_ORIGIN_0` con
`http://$FQDN:3000`. El `Origin` del navegador incluye el puerto.

---

## CP-7 — Restauración de datos

Si CP-0 generó el dump, desde Windows:

```powershell
scp lurin_smart_*.dump "azureuser@$FQDN:/tmp/lurin_smart_import.dump"
```

En Ubuntu:

```bash
install -m 600 /tmp/lurin_smart_import.dump /tmp/lurin_smart_import.dump
CONFIRM=YES bash scripts/database/import-on-azure.sh /tmp/lurin_smart_import.dump

docker compose exec -T postgres psql -U postgres -d lurin_smart -c '\dn'
docker compose exec -T postgres psql -U postgres -d lurin_smart \
  -c 'SELECT count(*) FROM iot.telemetry_records;'
```

**Gate:** esquemas `auth, inventory, iot, irrigation, commercial, services,
delivery` y conteos > 0. Si no hay dump, el gate se cumple con los datos semilla
de los servicios. **No ejecutar `down -v`.**

---

## CP-8 — Login y CORS reales desde el navegador

1. Abrir `http://$FQDN:3000`.
2. Login: `admin@JLADMIN` / `Admin123!` (cambiar contraseña después).
3. DevTools → Network: llamadas a `/api/auth/...` con 200 y sin
   `Access-Control-Allow-Origin` bloqueado.
4. SignalR: `/hubs/iot/...` negotiate sin 403/405.

**Gate:** dashboard carga y el token se obtiene. Si hay CORS, volver a CP-6.

---

## CP-9 — MQTT seguro en Azure y firmware final

Ya está implementado en el repo: `mosquitto.conf` con dos listeners (1883 solo
interno, 8883 TLS), `acl`, `docker-compose.yml` publicando únicamente 8883 y el
firmware con `PubSubClient` + `WiFiClientSecure`. Falta generar los secretos en la
VM y grabar el ESP32.

**1. Certificados TLS (en la VM, dentro del repo):**

```bash
HOST="65.52.15.85"     # o el FQDN si tienes DNS público
mkdir -p docker/mosquitto/certs
touch docker/mosquitto/passwd
cd docker/mosquitto/certs
openssl req -x509 -newkey rsa:2048 -nodes -days 3650 \
  -keyout ca.key -out ca.crt -subj "/CN=LurinCA"
openssl req -newkey rsa:2048 -nodes \
  -keyout broker.key -out broker.csr -subj "/CN=$HOST"
printf 'subjectAltName=IP:%s\n' "$HOST" > broker.ext
openssl x509 -req -in broker.csr -CA ca.crt -CAkey ca.key -CAcreateserial \
  -out broker.crt -days 3650 -extfile broker.ext
# ca.key no se monta: 600. Los certs sí los lee el contenedor como uid 1883.
chmod 600 ca.key
chmod 644 ca.crt broker.crt broker.key
cd ../../..
```

> Si conectas por FQDN, usa `subjectAltName=DNS:<fqdn>` y el mismo nombre en el
> ESP32. Conectando por IP, el SAN debe ser `IP:<esa IP>`.

**2. Usuarios (en la VM):**

```bash
ESP32_PASS="$(openssl rand -hex 16)"
BACKEND_PASS="$(openssl rand -hex 16)"
docker run --rm --user "$(id -u):$(id -g)" \
  -v "$PWD/docker/mosquitto:/mosquitto/config" \
  --entrypoint mosquitto_passwd eclipse-mosquitto:2 \
  -b /mosquitto/config/passwd esp32 "$ESP32_PASS"
docker run --rm --user "$(id -u):$(id -g)" \
  -v "$PWD/docker/mosquitto:/mosquitto/config" \
  --entrypoint mosquitto_passwd eclipse-mosquitto:2 \
  -b /mosquitto/config/passwd backend "$BACKEND_PASS"
chmod 644 docker/mosquitto/passwd   # el contenedor lo lee como uid 1883
echo "ESP32_PASS=$ESP32_PASS"; echo "BACKEND_PASS=$BACKEND_PASS"
```

El archivo `acl` ya viene en el repo y autoriza a `esp32` solo a sus tópicos y a
`backend` a `vivero/#` más `$SYS/#` (healthcheck).

**3. `.env` (en la VM):**

```dotenv
MQTT_BACKEND_USER=backend
MQTT_BACKEND_PASSWORD=<BACKEND_PASS>
```

El compose usa `Mqtt__Username` (propiedad real del backend, **no** `UserName`).

**4. Red:** solo 8883, nunca 1883.

```bash
sudo ufw allow 8883/tcp
sudo ufw delete allow 1883/tcp 2>/dev/null || true
```

En Azure NSG: regla entrante 8883. Para la demo puede ser desde cualquier IP;
después de la demo, restringirla. 1883 permanece cerrado.

**5. Firmware (en el PC que graba):**

Instalar **`PubSubClient`** (Nick O'Leary) en Arduino IDE. Copiar
`secrets.example.h` como `secrets.h` y rellenar:

```cpp
#define MQTT_BROKER_IP   "65.52.15.85"
#define MQTT_BROKER_PORT 8883
#define MQTT_USER        "esp32"
#define MQTT_PASSWORD    "<ESP32_PASS>"
#define MQTT_CA_CERT \
    "-----BEGIN CERTIFICATE-----\n" \
    "...contenido de ca.crt...\n" \
    "-----END CERTIFICATE-----\n"
```

`secrets.h` es local, está ignorado y **no se copia a la VM ni se commitea**.
Telemetría y ACKs pasan a QoS 0 (PubSubClient no publica QoS 1); las suscripciones
siguen en QoS 1.

**6. Demo con el hotspot del celular:**

1. Encender el hotspot y conectar la laptop y el ESP32 a esa misma Wi-Fi.
2. El ESP32 usa `WIFI_SSID`/`WIFI_PASSWORD` del hotspot y se conecta por TLS a
   `65.52.15.85:8883`.
3. La laptop abre `http://65.52.15.85:3000` y riega desde la app.
4. En el monitor del UNO: `MSG,valvula OPEN ... origen=ManualUsuario`.

**Gate:** filas nuevas en `iot.telemetry_records` y el comando de la app llega al
UNO. Si el monitor muestra `state=-2`, falla el TLS/certificado; si `state=-4`,
fallan usuario/contraseña.

---

## CP-10 — Prueba funcional de riego

| Prueba | Acción | Resultado esperado |
| :--- | :--- | :--- |
| Manual | Regar 5 s con sustrato húmedo | `origen=ManualUsuario`; bomba gira aunque FC-28 lea 100 % |
| Automático | `RiegoAutomaticoHabilitado=t` y 3 lecturas <30 % | Orden `AutomaticoIoT`; el UNO cierra al llegar a ≥45 % |
| Detener/Emergencia | Presionar Detener con FC-28 en 0 % | Cierra igual; cooldown de 5 min para automático |
| Timeout | Orden sin ACK | Watchdog cierra y marca `TimeoutAck` |

```bash
docker compose exec -T postgres psql -U postgres -d lurin_smart \
  -c "SELECT origen, estado_orden, humedad_inicial FROM irrigation.ordenes_riego ORDER BY fecha_solicitud DESC LIMIT 5;"
```

**Gate:** los cuatro casos pasan.

---

## CP-11 — Backup fuera de la VM

El sidecar `db-backup-sync` solo guarda el respaldo dentro del contenedor. Añadir
un cron en Ubuntu que copie un dump lógico a storage externo:

```bash
sudo mkdir -p /var/backups/jardineria
sudo crontab -e
# 0 */6 * * * docker compose -f /home/azureuser/JadineriaLurin/docker-compose.yml exec -T postgres pg_dump -U postgres -d lurin_smart -Fc > /var/backups/jardineria/lurin_smart_$(date +\%Y\%m\%d_\%H\%M).dump
```

**Gate:** existe al menos un dump fuera de la VM y se probó un restore en un
entorno separado. Sin esto, **no** marcar producción.

---

## CP-12 — Go / No-Go

| CP | Estado | Evidencia |
| :--- | :--- | :--- |
| CP-0 … CP-11 | ✅ / ❌ | Logs, capturas, IDs de Azure |

**Go solo si todo está en ✅.** Después: desactivar la demo `admin@JLADMIN` /
`Admin123!`, confirmar que 1883 sigue cerrado y documentar el FQDN final.

---

## Rollback rápido

- El stack de Windows sigue intacto: no se borraron volúmenes.
- Para volver, apuntar el DNS al PC local y regrabar el ESP32 con el broker local.
- No ejecutar `docker compose down -v` en ningún momento del rollback.

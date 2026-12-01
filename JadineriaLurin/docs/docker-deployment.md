# Despliegue Docker — Jardinería Lurín Smart

Documentación de la topología de contenedores, red privada, puertos y enrutamiento
del ecosistema. Todos los artefactos viven en la raíz del proyecto (`JadineriaLurin`).

## 1. Topología

```
                             Host (Windows / Linux)
                        ┌───────────────────────────┐
   Navegador  ────────► │  frontend :3000  (Nginx)  │
                        └─────────────┬─────────────┘
                                      │ lurin_network (bridge)
   Navegador REST/WS ──► ┌────────────▼─────────────┐
                         │ api-gateway :5000 (YARP) │
                         └────────────┬─────────────┘
                                      │
      ┌───────────┬───────────┬───────┼───────┬───────────┬───────────┐
      ▼           ▼           ▼       ▼       ▼           ▼           ▼
   ms-auth    ms-inventory  ms-iot  ms- irr. ms-commercial ms-services ms-delivery
    :8001        :8002      :8003   :8004     :8005        :8006       :8007
      │           │           │       │       │             │           │
      └───────────┴───────────┴───────┼───────┴─────────────┴───────────┘
                                      │
                     ┌────────────────┴────────────────┐
                     ▼                                 ▼
              postgres :5432           mosquitto :1883
              lurin_smart              (ESP32 Wi-Fi local)
                   │
                   ▼
              postgres-backup :5432
              lurin_smart_backup
                   ▲
                   │ db-backup-sync (pg_dump → pg_restore cada 300 s)
```

- **Única red:** `lurin_network` (`driver: bridge`, `name: lurin_network`).
- **Puertos publicados al host:** `frontend` (`3000`), `api-gateway` (`5000`) y
  `mosquitto` (`1883`, necesario para ESP32 físicos).
- El resto de servicios usan exclusivamente `expose:` y resuelven por DNS interno.
- **Dos motores PostgreSQL independientes** con volúmenes distintos: si cae el
  contenedor `postgres`, los microservicios pueden conmutar al contenedor
  `postgres-backup` (no comparten proceso ni almacenamiento).

## 2. Tabla de servicios

| Contenedor / DNS | Puerto interno | Publicado al host | Base de datos | Config de URL |
| :--- | :---: | :---: | :--- | :--- |
| `frontend` | 80 (Nginx) | **3000** | — | `VITE_API_GATEWAY_URL=http://<IP_PUBLICA>:5000` |
| `api-gateway` | 5000 | **5000** | — | `ASPNETCORE_URLS=http://+:5000` |
| `ms-auth` | 8001 | No | `auth` | `http://+:8001` |
| `ms-inventory` | 8002 | No | `inventory` | `http://+:8002` |
| `ms-iot` | 8003 | No | `iot` | `http://+:8003` |
| `ms-irrigation` | 8004 | No | `irrigation` | `http://+:8004` |
| `ms-commercial` | 8005 | No | `commercial` | `http://+:8005` |
| `ms-services` | 8006 | No | `services` | `http://+:8006` |
| `ms-delivery` | 8007 | No | `delivery` | `http://+:8007` |
| `mosquitto` | 1883 | **1883** | — | `listener 1883` (ESP32 Wi-Fi local) |
| `postgres` | 5432 | No | `lurin_smart` (primaria) | `POSTGRES_PORT=5432` |
| `postgres-backup` | 5432 | No | `lurin_smart_backup` (respaldo) | contenedor/volumen independiente |
| `db-backup-sync` | — | No | primaria → respaldo | sidecar `postgres:16-alpine` |

## 3. Archivos relevantes

| Archivo | Propósito |
| :--- | :--- |
| `docker-compose.yml` | Topología completa, red, `ports`/`expose`, healthchecks, volúmenes. |
| `.env` / `.env.example` | Credenciales PostgreSQL, JWT compartido y URL del gateway. |
| `docker/postgres/init-databases.sql` | Crea `lurin_smart` y los 7 esquemas (`auth`, `inventory`, `iot`, `irrigation`, `commercial`, `services`, `delivery`) en la primaria. El respaldo se crea en `postgres-backup` y se puebla por `pg_restore`. |
| `docker/postgres/sync-backup.sh` | Bucle `pg_dump` → `pg_restore` que mantiene actualizado el respaldo (servicio `db-backup-sync`). |
| `docker/mosquitto/mosquitto.conf` | Listener 1883, anónimo (desarrollo), persistencia. |
| `backend/*/Dockerfile` | Imágenes .NET 8 con `EXPOSE` 8001–8007 y 5000. |
| `backend/api-gateway/appsettings.json` | Rutas, clústeres y CORS de YARP. |
| `frontend/lurin-smart-web/Dockerfile` | Build Node 22 + Nginx 1.27 (puerto 80). |
| `frontend/lurin-smart-web/nginx.conf` | Fallback SPA, caché de assets y healthcheck. |

## 4. Puesta en marcha

```powershell
# 1. Crear el archivo de variables (solo la primera vez)
Copy-Item .env.example .env
# Editar .env: POSTGRES_PASSWORD y JWT_SECRET_KEY

# 2. Validar la configuración sin levantar contenedores
docker compose config

# 3. Construir y levantar todo
docker compose up -d --build

# 4. Estado y logs
docker compose ps
docker compose logs -f api-gateway

# 5. Detener (conservando volúmenes)
docker compose down
# Destruir también datos (¡irreversible!)
docker compose down -v
```

> **Migración desde la topología anterior (una BD por servicio):** el script
> `init-databases.sql` solo se ejecuta con el volumen `postgres_data` vacío.
> Para crear `lurin_smart` y `lurin_smart_backup` en una instalación existente,
> ejecute `docker compose down -v` (pierde los datos anteriores) **o** aplique
> manualmente `docker exec -i postgres psql -U postgres < docker/postgres/init-databases.sql`
> y luego `scripts/database/apply-migrations.ps1`.

Accesos (en local usar `localhost`; en Azure/Ubuntu usar la IP o dominio real):

- Frontend: <http://localhost:3000>
- API Gateway: <http://localhost:5000/health/live>
- Swagger por microservicio: a través del gateway, p. ej.
  <http://localhost:5000/api/auth/swagger> (según configuración de cada servicio).

> Despliegue remoto: definir `VITE_API_GATEWAY_URL=http://IP:5000`,
> `ALLOWED_ORIGINS=http://IP:3000` y `CORS_ALLOWED_ORIGIN_0=http://IP:3000` en
> `.env`. El `Origin` del navegador incluye el puerto `:3000`, por lo que un
> valor `http://IP` sin puerto es rechazado por CORS. Cambiar la URL del gateway
> obliga a reconstruir el frontend.

## 5. Rutas del API Gateway (YARP)

| Ruta pública | Destino interno |
| :--- | :--- |
| `/api/auth/{**catch-all}` | `http://ms-auth:8001/` |
| `/api/inventory/{**catch-all}` | `http://ms-inventory:8002/` |
| `/api/iot/{**catch-all}` | `http://ms-iot:8003/` (reescrito a `/api/{**catch-all}`) |
| `/api/irrigation/{**catch-all}` | `http://ms-irrigation:8004/` |
| `/api/commercial/{**catch-all}` | `http://ms-commercial:8005/` |
| `/api/services/{**catch-all}` | `http://ms-services:8006/` |
| `/api/delivery/{**catch-all}` | `http://ms-delivery:8007/` |
| `/hubs/iot/{**catch-all}` | `http://ms-iot:8003/` (SignalR) |
| `/hubs/irrigation/{**catch-all}` | `http://ms-irrigation:8004/` (SignalR) |
| `/hubs/inventory/{**catch-all}` | `http://ms-inventory:8002/` (SignalR) |

CORS del gateway: la configuración se compone de `Cors:AllowedOrigins` más las
variables `ALLOWED_ORIGINS` y `CORS_ALLOWED_ORIGIN_0/1` de `.env`. En local son
`http://localhost:3000` y `http://localhost:5173`; en producción deben ser
`http://IP:3000` (y `http://IP:5000` si se abre Swagger). Se usa `AllowAnyHeader`,
`AllowAnyMethod` y `AllowCredentials` (necesario para SignalR). WebSockets
habilitados con `app.UseWebSockets()`.

`TRUSTED_PROXY_IPS` (CSV de IPs/redes) controla si se aceptan
`X-Forwarded-For`/`X-Forwarded-Proto`. Vacío = no confiar en ellas, que es lo
correcto si el gateway está expuesto directamente. Si se añade un reverse proxy
TLS, declarar aquí su IP para no falsificar el rate limiting.

> Las rutas de SignalR usan `Timeout: "01:00:00"`. YARP rechaza `00:00:00`
> (el timeout debe ser mayor a cero milisegundos).

## 6. Base de datos unificada y resiliencia

Todos los microservicios comparten **una sola base** (`lurin_smart`) y se
aíslan por **esquema**. Cada `DbContext` fija su esquema con
`HasDefaultSchema(...)` y guarda su historial de migraciones en
`<esquema>.__ef_migrations_history`.

| Microservicio | Esquema | Motor de persistencia |
| :--- | :--- | :--- |
| `ms-auth` | `auth` | EF Core + migraciones |
| `ms-inventory` | `inventory` | EF Core + migraciones |
| `ms-iot` | `iot` | EF Core + migraciones |
| `ms-irrigation` | `irrigation` | EF Core + migraciones |
| `ms-commercial` | `commercial` | EF Core + migraciones |
| `ms-services` | `services` | EF Core + migraciones |
| `ms-delivery` | `delivery` | EF Core + migraciones |

Cadenas de conexión:

```
Primaria : Host=postgres;       Port=5432;Database=lurin_smart;...
Respaldo : Host=postgres-backup;Port=5432;Database=lurin_smart_backup;...
```

Cada servicio configura `DatabaseFailover:PrimaryConnection` y
`DatabaseFailover:BackupConnection`. El `DatabaseFailoverMonitor` (en
`LurinSmart.Persistence`) comprueba la primaria cada 15 s: si deja de
responder y `postgres-backup` sí responde, las nuevas peticiones se dirigen al
respaldo. **No hay retorno automático** a la primaria para evitar divergencia
de datos.

Si ambas conexiones fallan (o falla una consulta en vuelo), el middleware
`UseDatabaseFailover()` traduce `NpgsqlException` a **503** con
`{"error":"El servicio de datos no está disponible. Reintente la operación.",
"code":"DATABASE_UNAVAILABLE"}` y sin `Detail`/stack trace. El estado observable
de cada servicio está en `GET /health/database` (`active: primary|backup`).

El servicio `db-backup-sync` ejecuta `docker/postgres/sync-backup.sh` cada
`DB_SYNC_INTERVAL_SECONDS` (300 s por defecto): `pg_dump` desde `postgres`,
cierre de conexiones y `pg_restore --clean` sobre `postgres-backup`. Si la
primaria no responde, el ciclo se omite para conservar el último respaldo
válido. **RPO** = ventana de sincronización; **RTO** ≈
`HealthCheckIntervalSeconds + ConnectTimeoutSeconds` (≈18 s con los defaults).

### Promoción manual del respaldo

1. Detener la sincronización: `docker compose stop db-backup-sync`.
2. Verificar el respaldo en el **otro contenedor**:
   `docker exec postgres-backup psql -U postgres -d lurin_smart_backup -c "\dn"`.
3. Confirmar que los servicios ya están en respaldo:
   `curl http://localhost:5000/api/auth/health/database` → `"active":"backup"`.
4. Repuntar la primaria al respaldo en `.env`/`docker-compose.yml`
   (`Host=postgres-backup;Database=lurin_smart_backup` en
   `DatabaseFailover__PrimaryConnection`) y reiniciar los microservicios. No
   renombrar bases entre contenedores distintos: son motores independientes.
5. Cuando `postgres` esté recuperado, resincronizarlo manualmente y volver a
   habilitar `db-backup-sync`:
   `docker exec -i postgres psql -U postgres < docker/postgres/init-databases.sql`
   y `docker compose start db-backup-sync`.

### Utilidades manuales (host con PostgreSQL instalado)

| Script | Uso |
| :--- | :--- |
| `scripts/database/setup-unified-db.ps1` | Crea `lurin_smart`, `lurin_smart_backup` y los 7 esquemas. |
| `scripts/database/apply-migrations.ps1` | Aplica las migraciones EF (`-Database lurin_smart` o `lurin_smart_backup`). |
| `scripts/database/sync-backup.ps1` | Copia primaria → respaldo desde el host. |

Clientes HTTP internos:

| Origen | Destino | Uso |
| :--- | :--- | :--- |
| `ms-commercial` | `http://ms-inventory:8002` | reserva / descuento de stock |
| `ms-commercial` | `http://ms-delivery:8007` | generación de despacho |
| `ms-iot` | `http://ms-irrigation:8004` | disparo por regla de 3 lecturas (suprimido 5 min tras detención manual) |
| `ms-services` | `http://ms-inventory:8002` | consulta de precios/catálogo |
| `ms-services` | `http://ms-commercial:8005` | registro de cuotas |

MQTT:

- `ms-iot` (suscriptor) y `ms-irrigation` (publicador) usan
  `Mqtt__BrokerHost=mosquitto` y `Mqtt__BrokerPort=1883`.

JWT y autorización:

- Los 7 servicios validan firma, emisor, audiencia y expiración con el mismo
  `Jwt__Issuer`, `Jwt__Audience` y `Jwt__SecretKey` (definidos en `.env`).
- `Jwt__ExpirationMinutes=60` (tokens de acceso de 1 hora). La revocación **no**
  depende de la expiración: antes de aceptar el token, cada servicio (salvo
  ms-auth, que consulta su propia BD) envía `jti` y `sub` a
  `POST /api/auth/token/introspect` con el header
  `X-Internal-Service-Token`. Sólo se cachean decisiones **negativas** (10 min)
  para no retrasar revocaciones nuevas.
- El mismo `INTERNAL_SERVICE_TOKEN` se envía en el header
  `X-Internal-Service-Token` en las llamadas service-to-service
  (ms-commercial → ms-inventory/ms-delivery, ms-iot → ms-irrigation,
  ms-services → ms-inventory). El middleware
  `UseInternalServiceAuthentication()` lo traduce a una identidad de servicio
  con los permisos necesarios, sin requerir un usuario en sesión.
- Un token expirado/ausente devuelve **401**; uno revocado o de usuario
  inactivo devuelve **403** (`TOKEN_REVOKED`). Con
  `PLATFORM_SECURITY_FAIL_CLOSED=true`, si ms-auth no responde se rechaza el
  token (fail-closed).
- Las rutas críticas usan policies por permiso (`pos.read/write`,
  `inventory.read/write`, `iot.read/write`, `irrigation.read/write`,
  `services.read/write`, `delivery.read/write`, `auth.read/write`); ADMIN las
  satisface todas.

## 7. Variables de entorno principales

| Variable | Valor por defecto | Uso |
| :--- | :--- | :--- |
| `POSTGRES_USER` | `postgres` | Usuario de PostgreSQL |
| `POSTGRES_PASSWORD` | `postgre` | Contraseña (cambiar en producción) |
| `POSTGRES_DB` | `postgres` | BD administrativa inicial |
| `POSTGRES_PRIMARY_DB` | `lurin_smart` | Base primaria unificada |
| `POSTGRES_BACKUP_DB` | `lurin_smart_backup` | Base de respaldo (failover) |
| `DB_SYNC_INTERVAL_SECONDS` | `300` | Intervalo de sincronización primaria → respaldo |
| `JWT_ISSUER` | `ms-auth` | Emisor del token |
| `JWT_AUDIENCE` | `jardineria-lurin` | Audiencia del token |
| `JWT_SECRET_KEY` | *clave de desarrollo* | Firma compartida |
| `JWT_EXPIRATION_MINUTES` | `60` | Vigencia del token de acceso |
| `INTERNAL_SERVICE_TOKEN` | *token de desarrollo* | Autoriza introspección entre servicios |
| `PLATFORM_SECURITY_FAIL_CLOSED` | `true` | Rechazar tokens si ms-auth no responde |
| `SUNAT_OSE_ENDPOINT` | *(vacío)* | URL del OSE/PSE; vacío = adaptador mock local |
| `SUNAT_OSE_TOKEN` | *(vacío)* | Credencial del OSE/PSE |
| `SUNAT_FORCE_CONTINGENCY` | `false` | Fuerza contingencia para demostraciones |
| `SMTP_HOST` / `SMTP_PORT` / `SMTP_USE_STARTTLS` | `mailpit` / `1025` / `false` | SMTP de demostración incluido en el stack (ver nota) |
| `SMTP_USERNAME` / `SMTP_PASSWORD` | *(vacíos)* | Credenciales del proveedor real de correo |
| `FRONTEND_RESET_PASSWORD_URL` | `http://IP:3000/reset-password` | URL **pública** del enlace que recibe el usuario por correo |
| `VITE_API_GATEWAY_URL` | `http://localhost:5000` | URL pública del gateway (en remoto `http://IP:5000`); requiere rebuild del frontend |
| `ALLOWED_ORIGINS` / `CORS_ALLOWED_ORIGIN_0` | `http://localhost:3000` | Orígenes exactos del navegador, **con puerto `:3000`** |
| `TRUSTED_PROXY_IPS` | *(vacío)* | IPs/redes autorizadas a enviar `X-Forwarded-*`; vacío si no hay proxy |

### Recuperación de contraseña: Mailpit (demo) vs. SMTP real

El stack incluye **Mailpit** como servidor SMTP de demostración. Captura los
correos de recuperación sin credenciales externas y los muestra en una bandeja
web. El puerto SMTP (`1025`) es interno; la bandeja (`8025`) sólo escucha en
`127.0.0.1` de la VM para no exponer los tokens al público.

```bash
# Desde tu equipo: abrir un túnel SSH y visitar http://localhost:8025
ssh -i "C:\Users\Lenovo\Desktop\DC\claveazure.pem" -L 8025:localhost:8025 azureuser@65.52.15.85 -N
```

No abras `http://65.52.15.85:8025`: el puerto **no está expuesto**, sólo escucha
en el `127.0.0.1` de la VM. Tampoco sirve abrir `http://localhost:8025` sin el
túnel, porque en tu PC `localhost` apunta a tu propia máquina, no a la VM.
Mantén la terminal del túnel abierta mientras uses la bandeja.

Para enviar correos reales, sustituye en `.env` los valores de Mailpit por los
de tu proveedor (Gmail/Workspace, Outlook, SendGrid, SES, etc.) y reinicia
`ms-auth`:

```dotenv
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_USE_STARTTLS=true
SMTP_USERNAME=tu-cuenta@gmail.com
SMTP_PASSWORD=app-password-de-16-caracteres
FRONTEND_RESET_PASSWORD_URL=http://65.52.15.85:3000/reset-password
```

Gmail exige un **App Password** (no la contraseña normal) y que `SMTP_FROM`
coincida con la cuenta autenticada. Si el proveedor no configura credenciales,
deja `SMTP_HOST` vacío para que la API devuelva un error explícito en lugar de
un falso "correo enviado".

## 8. Verificación rápida

```powershell
# Puertos publicados: 3000 (web), 5000 (gateway) y 1883 (MQTT ESP32)
docker compose config | Select-String -Pattern 'published|target'

# Contenedores y red
docker compose ps
docker network inspect lurin_network

# Salud del gateway y del failover
Invoke-RestMethod http://localhost:5000/health/live
Invoke-RestMethod http://localhost:5000/api/auth/health/database

# Equivalente en Ubuntu/Linux
curl -fsS http://localhost:5000/health/live
curl -fsS http://localhost:5000/api/auth/health/database

# Resolución DNS interna (incluye el contenedor de respaldo)
docker exec -it ms-iot sh -c "getent hosts ms-irrigation postgres postgres-backup mosquitto"

# Esquemas en motores distintos
docker exec -it postgres psql -U postgres -d lurin_smart -c "\dn"
docker exec -it postgres-backup psql -U postgres -d lurin_smart_backup -c "\dn"
docker compose logs -f db-backup-sync
```

## 9. Notas y limitaciones

- `ms-commercial` implementa el POS y la facturación electrónica SUNAT (cajas,
  ventas, comprobantes en PDF/XML/QR y reintento de envío). Con
  `SUNAT_OSE_ENDPOINT` vacío se usa el adaptador `MockSunatBillingService`
  (demo, con latencia configurable); con endpoint configurado se usa
  `SunatBillingService` (HTTP real al OSE/PSE con `SUNAT_OSE_TOKEN`, timeout 4 s
  y lectura de CDR). Si el OSE falla, el comprobante queda
  `EnContingencia`, la venta se registra con PDF/QR y `RetrySunatAsync`
  reenvía **el mismo XML** sin regenerarlo.
- `ms-commercial` descuenta stock en `ms-inventory` al registrar la venta y
  crea la orden de entrega en `ms-delivery` (`POST /api/delivery/orders/from-sale`)
  cuando la venta requiere envío. Si el stock es insuficiente, `ms-inventory`
  responde `409` y `ms-commercial` lo devuelve como `400`.
- `Integrations:Inventory:Enabled` está en `false` para `ms-services` porque
  `ms-inventory` aún no expone `/products/{id}/price`.
- En Docker, `DatabaseFailover:PrimaryConnection` apunta al contenedor
  `postgres` (`lurin_smart`) y `BackupConnection` al contenedor
  `postgres-backup` (`lurin_smart_backup`). El respaldo se mantiene con el
  sidecar `db-backup-sync`; la conmutación es automática, la promoción
  definitiva a respaldo es manual (sección 6).
- Q2 (carga vs. facturación): cada servicio tiene `deploy.resources.limits`
  propios. El POS/ms-commercial tiene presupuesto mayor (1 CPU / 1 GB) que
  IoT/riego/delivery (0.5 CPU / 512 MB), de modo que un pico de telemetría o
  de reportes no desplaza la facturación. PDF sigue generándose en
  ms-commercial; no existe microservicio de PDF separado.
- Datos semilla (idempotentes, se aplican al arrancar cada servicio):
  - `auth`: 6 usuarios demo, uno por rol — `admin@JLADMIN` / `Admin123!`,
    `jbotanist@JLBOTANIST` / `Botanico123!`,
    `lgardener@JLGARDENER` / `Jardinero123!`,
    `ccashier@JLCASHIER` / `Cajero123!`,
    `wwarehouse@JLWAREHOUSE` / `Almacen123!`,
    `ddelivery@JLDELIVERY` / `Reparto123!`.
  - `inventory`: 8 productos y entradas de inventario de ejemplo.
  - `services`: 8 servicios del catálogo comercial.
  - `delivery`: 4 repartidores y 5 órdenes de entrega en distintos estados.
- Los archivos estáticos se publican bajo la ruta del gateway:
  `/api/services/files`, `/api/inventory/evidence`, `/api/delivery/files`.
- Las pruebas automatizadas no se incluyen en las imágenes (`.dockerignore`
  excluye `tests/`).

### Rotación de logs en Ubuntu

El driver `json-file` crece sin límite por defecto. Copiar la plantilla
`docker/daemon.json` (o fusionarla con la configuración existente) y reiniciar
Docker:

```bash
sudo cp docker/daemon.json /etc/docker/daemon.json   # o fusionar log-opts
sudo systemctl restart docker
```

### Migración de datos Windows → Azure/Ubuntu

Exportar de forma lógica (nunca copiar `/var/lib/postgresql/data` ni usar
`docker compose down -v`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/database/export-for-azure.ps1
```

Importar en la VM con confirmación explícita:

```bash
CONFIRM=YES bash scripts/database/import-on-azure.sh /tmp/lurin_smart_*.dump
```

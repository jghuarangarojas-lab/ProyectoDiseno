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
              postgres :5432                    mosquitto :1883
              lurin_smart                       (MQTT interno)
              lurin_smart_backup
              (+ db-backup-sync)
```

- **Única red:** `lurin_network` (`driver: bridge`, `name: lurin_network`).
- **Únicos puertos publicados al host:** `frontend` (`3000`) y `api-gateway` (`5000`).
- El resto de servicios usan exclusivamente `expose:` y resuelven por DNS interno.

## 2. Tabla de servicios

| Contenedor / DNS | Puerto interno | Publicado al host | Base de datos | Config de URL |
| :--- | :---: | :---: | :--- | :--- |
| `frontend` | 80 (Nginx) | **3000** | — | `VITE_API_GATEWAY_URL=http://localhost:5000` |
| `api-gateway` | 5000 | **5000** | — | `ASPNETCORE_URLS=http://+:5000` |
| `ms-auth` | 8001 | No | `auth` | `http://+:8001` |
| `ms-inventory` | 8002 | No | `inventory` | `http://+:8002` |
| `ms-iot` | 8003 | No | `iot` | `http://+:8003` |
| `ms-irrigation` | 8004 | No | `irrigation` | `http://+:8004` |
| `ms-commercial` | 8005 | No | `commercial` | `http://+:8005` |
| `ms-services` | 8006 | No | `services` | `http://+:8006` |
| `ms-delivery` | 8007 | No | `delivery` | `http://+:8007` |
| `mosquitto` | 1883 | No | — | `listener 1883` |
| `postgres` | 5432 | No | `lurin_smart` + `lurin_smart_backup` | `POSTGRES_PORT=5432` |
| `db-backup-sync` | — | No | sincroniza primaria → respaldo | sidecar `postgres:16-alpine` |

> `mosquitto` mantiene comentada la línea `# - "1883:1883"` en `docker-compose.yml`
> para habilitarla solo si se conectan nodos físicos ESP32 desde la red Wi-Fi local.

## 3. Archivos relevantes

| Archivo | Propósito |
| :--- | :--- |
| `docker-compose.yml` | Topología completa, red, `ports`/`expose`, healthchecks, volúmenes. |
| `.env` / `.env.example` | Credenciales PostgreSQL, JWT compartido y URL del gateway. |
| `docker/postgres/init-databases.sql` | Crea `lurin_smart`, `lurin_smart_backup` y los 7 esquemas (`auth`, `inventory`, `iot`, `irrigation`, `commercial`, `services`, `delivery`) en ambas. |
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

Accesos:

- Frontend: <http://localhost:3000>
- API Gateway: <http://localhost:5000/health>
- Swagger por microservicio: a través del gateway, p. ej.
  <http://localhost:5000/api/auth/swagger> (según configuración de cada servicio).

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

CORS del gateway: `http://localhost:3000` y `http://localhost:5173`, con
`AllowAnyHeader`, `AllowAnyMethod` y `AllowCredentials` (necesario para SignalR).
WebSockets habilitados con `app.UseWebSockets()`.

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
Primaria : Host=postgres;Port=5432;Database=lurin_smart;...
Respaldo : Host=postgres;Port=5432;Database=lurin_smart_backup;...
```

Cada servicio configura `DatabaseFailover:PrimaryConnection` y
`DatabaseFailover:BackupConnection`. El `DatabaseFailoverMonitor` (en
`LurinSmart.Persistence`) comprueba la primaria cada 15 s: si deja de
responder y el respaldo sí responde, las nuevas operaciones se dirigen al
respaldo. **No hay retorno automático** a la primaria para evitar divergencia
de datos.

El servicio `db-backup-sync` ejecuta `docker/postgres/sync-backup.sh` cada
`DB_SYNC_INTERVAL_SECONDS` (300 s por defecto): `pg_dump` de `lurin_smart`,
cierre de conexiones y `pg_restore --clean` sobre `lurin_smart_backup`. Si la
primaria no responde, el ciclo se omite para conservar el último respaldo
válido.

### Promoción manual del respaldo

1. Detener la sincronización: `docker compose stop db-backup-sync`.
2. Verificar el respaldo:
   `docker exec postgres psql -U postgres -d lurin_smart_backup -c "\dn"`.
3. Repuntar la primaria al respaldo en `.env`/`docker-compose.yml`
   (`Database=lurin_smart_backup` en `DatabaseFailover__PrimaryConnection`) y
   reiniciar los microservicios, **o** renombrar las bases para promover el
   respaldo:
   ```sql
   ALTER DATABASE lurin_smart RENAME TO lurin_smart_down;
   ALTER DATABASE lurin_smart_backup RENAME TO lurin_smart;
   ```
4. Cuando la instancia original esté recuperada, resincronizarla y volver a
   habilitar `db-backup-sync`.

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
| `ms-iot` | `http://ms-irrigation:8004` | disparo por regla de 3 lecturas |
| `ms-services` | `http://ms-inventory:8002` | consulta de precios/catálogo |
| `ms-services` | `http://ms-commercial:8005` | registro de cuotas |

MQTT:

- `ms-iot` (suscriptor) y `ms-irrigation` (publicador) usan
  `Mqtt__BrokerHost=mosquitto` y `Mqtt__BrokerPort=1883`.

JWT:

- Todos los microservicios validan el token emitido por `ms-auth` con el mismo
  `Jwt__Issuer`, `Jwt__Audience` y `Jwt__SecretKey` (definidos en `.env`).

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
| `VITE_API_GATEWAY_URL` | `http://localhost:5000` | URL pública del gateway |

## 8. Verificación rápida

```powershell
# Solo deben aparecer 3000 y 5000 como puertos publicados
docker compose config | Select-String -Pattern 'published|target'

# Contenedores y red
docker compose ps
docker network inspect lurin_network

# Salud del gateway
Invoke-WebRequest http://localhost:5000/health

# Resolución DNS interna (desde cualquier contenedor de la red)
docker exec -it ms-iot sh -c "getent hosts ms-irrigation postgres mosquitto"

# Esquemas y respaldo
docker exec -it postgres psql -U postgres -d lurin_smart -c "\dn"
docker exec -it postgres psql -U postgres -d lurin_smart_backup -c "\dn"
docker compose logs -f db-backup-sync
```

## 9. Notas y limitaciones

- `ms-commercial` implementa el POS y la facturación electrónica SUNAT (cajas,
  ventas, comprobantes en PDF/XML/QR y reintento de envío). La firma digital y
  el envío a SUNAT se simulan con un CDR configurable
  (`Sunat:Simulation:*`), apto para demo; para producción debe reemplazarse
  `ISunatBillingService` por el cliente oficial (SOAP/REST con certificado
  digital).
- `ms-commercial` descuenta stock en `ms-inventory` al registrar la venta y
  crea la orden de entrega en `ms-delivery` (`POST /api/delivery/orders/from-sale`)
  cuando la venta requiere envío. Si el stock es insuficiente, `ms-inventory`
  responde `409` y `ms-commercial` lo devuelve como `400`.
- `Integrations:Inventory:Enabled` está en `false` para `ms-services` porque
  `ms-inventory` aún no expone `/products/{id}/price`.
- En Docker, `DatabaseFailover:PrimaryConnection` apunta a `lurin_smart` y
  `BackupConnection` a `lurin_smart_backup`. El respaldo se mantiene con el
  sidecar `db-backup-sync`; el cambio a la base de respaldo requiere la
  promoción manual descrita en la sección 6.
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

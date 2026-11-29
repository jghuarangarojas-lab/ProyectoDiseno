# Pruebas de resiliencia — Jardinería Lurín Smart

## Objetivo

Validar la capacidad del sistema para **detectar, contener, recuperarse y degradarse de forma controlada** ante fallas de infraestructura, dependencias, seguridad operativa y carga.

## Mejoras implementadas en el código

| Área | Cambio | Archivo(s) | Efecto en resiliencia |
|---|---|---|---|
| API Gateway | Rate limiting por IP (`fixed`: 120 req/min; `auth-strict`: 20 req/min) con respuesta `429` y `Retry-After`. | `backend/api-gateway/Program.cs`, `backend/api-gateway/appsettings.json` | Mitiga saturación/abuso y protege endpoints sensibles de auth. |
| API Gateway | Timeout de actividad por cluster YARP (`30s`). | `backend/api-gateway/appsettings.json` | Evita requests colgados ante servicios lentos/caídos. |
| API Gateway | Endpoints de salud `/health`, `/health/live`, `/health/ready`. | `backend/api-gateway/Program.cs` | Permite probes de orquestación y verificación rápida. |
| API Gateway | Healthcheck Docker con `curl` a `/health/live`. | `backend/api-gateway/Dockerfile`, `docker-compose.yml` | Docker puede detectar gateway no saludable. |
| ms-auth | Validación JWT en `OnTokenValidated`: rechaza tokens con `jti` revocado y usuarios inactivos/bloqueados/inexistentes. | `backend/ms-auth/Auth.Api/Program.cs` | Cierra la ventana de sesión revocada/desactivada en endpoints de ms-auth. |
| ms-auth | Al cambiar estado a `Inactivo`/`Bloqueado`, se revocan sesiones activas no expiradas. | `backend/ms-auth/Auth.Application/Services/AuthManagementService.cs` | Respuesta inmediata ante desactivación administrativa. |
| ms-auth | Endpoints `/health/live` y `/api/auth/health` con verificación de BD. | `backend/ms-auth/Auth.Api/Program.cs` | Permite distinguir proceso vivo vs. dependencia BD degradada. |
| Plataforma (7 servicios) | Healthcheck Docker por puerto TCP (`ms-auth` 8001, `ms-inventory` 8002, `ms-iot` 8003, `ms-irrigation` 8004, `ms-commercial` 8005, `ms-services` 8006, `ms-delivery` 8007) y endpoint `/health/live` en **los siete**. | `docker-compose.yml`, `Program.cs` de los 7 servicios | Docker detecta procesos caídos; `/health/ready` del gateway comprueba el `/health/live` de cada clúster YARP (antes sólo existía en `ms-auth`, por lo que el readiness quedaba degradado). |
| Compose | Todas las dependencias entre servicios usan `condition: service_healthy` (incluido `api-gateway` y `frontend`). | `docker-compose.yml` | Reduce fallos de arranque por dependencia no lista, sin crear ciclos (`ms-delivery` no depende de `ms-commercial`). |
| Plataforma | Caché Redis compartida de `jti` revocados; si Redis cae se continúa con introspección `FailClosed`. | `backend/shared/LurinSmart.Persistence/{IRedisRevocationStore,RedisRevocationStore,TokenRevocationValidator}.cs`, `docker-compose.yml` | Revocación inmediata sin depender de un único proceso en memoria; la caída de Redis no aprueba tokens. |
| ms-commercial | Recibo de idempotencia y outbox en PostgreSQL (`UNIQUE(idempotency_key)`, escritura dentro de la transacción de venta); `FOR UPDATE SKIP LOCKED` para reclamar reintentos. | `backend/ms-commercial/MsCommercial.Infrastructure/Persistence/{PostgresPendingDeliveryOutbox.cs,Migrations/20261127000000_AddIdempotencyReceipts.cs}` | Doble clic y reintentos son correctos **con varias réplicas**, no sólo con un contenedor y un volumen compartido. |
| Plataforma | Introspección de `jti` + estado de usuario en los 7 servicios; caché **sólo negativa** y `FailClosed=true`. Revocado = 403, expirado = 401; tokens de 15 min. | `backend/shared/LurinSmart.Persistence/{PlatformSecurityOptions,ITokenRevocationValidator,TokenRevocationValidator,JwtBearerValidationExtensions}.cs`, `backend/ms-auth/Auth.Api/Controllers/TokenIntrospectionController.cs`, `Program.cs` de los 7 servicios | Una revocación o desactivación deja de ser válida de inmediato en toda la plataforma, sin esperar a la expiración del JWT. |
| Plataforma | Token interno compartido (`X-Internal-Service-Token`) para llamadas service-to-service y para autorizar la introspección; el gateway **elimina** ese header entrante. | `backend/shared/LurinSmart.Persistence/InternalServiceAuthenticationMiddleware.cs`, `backend/api-gateway/Program.cs`, DI de ms-commercial/ms-inventory/ms-iot/ms-services | Las policies no bloquean al POS ni a IoT cuando no hay usuario en sesión, y un cliente externo no puede inyectar identidad `ADMIN`. En `Production`, un secreto placeholder (`DEV_`/`CAMBIAR`) impide el arranque (`fail-fast`). |
| Plataforma | Middleware global `NpgsqlException`/`DbException` → 503 sin `Detail`; endpoint `/health/database`. | `backend/shared/LurinSmart.Persistence/DatabaseFailoverMiddleware.cs`, `Program.cs` de los 7 servicios | Caída de PostgreSQL se traduce en error controlado y observable, sin filtrar stack traces. |
| Compose | `postgres-backup` es un contenedor PostgreSQL independiente con volumen propio; `db-backup-sync` usa `BACKUP_HOST`. | `docker-compose.yml`, `docker/postgres/sync-backup.sh` | La caída total del contenedor `postgres` ya no destruye la única copia de respaldo. |
| ms-inventory | Ruta batch del POS con `SELECT ... FOR UPDATE` + `UPDATE ... WHERE cantidad_actual >= qty ... RETURNING xmin`; token opcional `xmin::text` expuesto en la respuesta. | `backend/ms-inventory/src/MsInventory.Application/Abstractions/StockDeductionSql.cs`, `backend/ms-inventory/src/MsInventory.Infrastructure/Persistence/Repositories/StockDeductionStore.cs`, `backend/ms-inventory/src/MsInventory.Application/Services/InventoryManagementService.cs` | Q4: dos cajeros sobre la última unidad se serializan y sólo uno descuenta; FEFO se aplica sobre lotes bloqueados, sin columnas nuevas. |
| Compose | Límites `deploy.resources.limits` por servicio; ms-commercial (POS/SUNAT) 1 CPU/1 GB, IoT/riego/delivery 0.5 CPU/512 MB. | `docker-compose.yml` | Q2: carga de telemetría y reportes no compite con la facturación; el PDF sigue en ms-commercial. |
| ms-commercial | `Sunat:TimeoutSeconds` configurable (1-120 s) y contingencia que conserva el CDR previo en `ContingenciaMotivo`. | `backend/ms-commercial/MsCommercial.Application/Common/SunatOptions.cs`, `MsCommercial.Domain/Entities/Comprobante.cs` | S3: un OSE lento no cuelga la venta ni borra la evidencia de un envío anterior. |
| ms-commercial | Reintento automático con backoff 1/5/15/30/60 min (máx. 5 intentos) y regeneración de PDF tras aceptación; reclamo con `FOR UPDATE SKIP LOCKED`. | `backend/ms-commercial/MsCommercial.Infrastructure/Workers/SunatRetryWorker.cs`, `MsCommercial.Application/Services/InvoiceService.cs`, `Persistence/Repositories/ComprobanteRepository.cs` | S3: cuando SUNAT vuelve se reenvía el mismo XML sin duplicar comprobante; un fallo de almacenamiento tras aceptar no provoca rollback falso. |
| ms-commercial | Saga de rechazo: `Rechazado` ⇒ rollback de la transacción (incluido el correlativo) y compensación del lote exacto. | `backend/ms-commercial/MsCommercial.Application/Services/SaleService.cs` | Un CDR de rechazo no deja una venta aceptada sin comprobante válido ni stock descontado. |
| ms-auth | Los enlaces de recuperación anteriores se invalidan **sólo después** de enviar el correo; si SMTP falla se borra el token nuevo y los anteriores siguen vigentes. | `backend/ms-auth/Auth.Application/Services/AuthService.cs`, `Auth.Domain/Entities/User.cs` | S5: no se muestra un falso “correo enviado” ni se deja al usuario sin recuperación válida. |
| ms-delivery / ms-services | Magic bytes reales (JPEG/PNG/WEBP/PDF/DWG/DXF) antes de escribir; geofence Haversine al centro del distrito de la orden (`Delivery:PodValidation:DistrictCenters`, `MaxDistanceKm`). | `backend/ms-delivery/src/MsDelivery.Application/Validation/{PodUploadValidator.cs,PodUploadOptions.cs}`, `backend/ms-services/src/MsServices.Application/Validation/TechnicalFileValidator.cs` | S4: un `.exe` renombrado y un GPS válido en Lima pero lejos del distrito se rechazan con 400 sin archivos huérfanos. |

## Limitaciones conocidas (importantes para interpretar pruebas)

- **Failback manual**: el monitor mantiene respaldo activo tras failover para evitar divergencia. La promoción definitiva es manual (ver `docs/docker-deployment.md`, sección 6).
- **Fail-closed**: con `PLATFORM_SECURITY_FAIL_CLOSED=true`, si `ms-auth` está caída, los 6 servicios restantes rechazan tokens aunque sean válidos por firma. Decisión deliberada de seguridad; en staging se puede cambiar temporalmente a `false`.
- **Sin circuit breaker distribuido (R17)**: YARP tiene timeout de actividad de 30 s y rate limit; cada cliente HTTP interno tiene su propio timeout. **No se ha instalado Polly / `Microsoft.Extensions.Http.Resilience`**: los flujos compuestos pueden degradar en cascada. Hoy se contiene con contingencia SUNAT, outbox PostgreSQL y compensación de stock; el siguiente paso es un *standard resilience handler* (retry con jitter + circuit breaker) en los clientes `IInventoryClient`, `IDeliveryClient` e `IIrrigationSectorCatalog`.
- **RPO de respaldo**: `db-backup-sync` corre cada 300 s por defecto; puede haber pérdida de hasta la ventana de sincronización. La sincronización se omite si la primaria falla, para no destruir el último respaldo válido.
- **Dependencias externas pendientes de credenciales**: SMTP real y OSE/SUNAT real requieren valores en `.env`. Sin ellos se usa el adaptador mock o se devuelve 503 controlado en recuperación de contraseña; no es falla de código.
- **SPOF sin HA real**: `api-gateway`, `ms-auth` y `mosquitto` tienen **una sola réplica** en este `docker-compose.yml` (con `container_name` fijo y puertos publicados). No hay balanceador ni clúster MQTT: la alta disponibilidad de estos tres componentes requiere un despliegue con múltiples réplicas detrás de un LB (gateway/auth) y un bridge/cluster de Mosquitto; ver el runbook manual al final de este documento. Los otros 6 microservicios tampoco se escalan aquí, pero **no hay ciclos de dependencia** y su estado compartido (PostgreSQL/Redis) ya permite réplicas.
- **Outbox/idempotencia ya migrados**: el recibo por `Idempotency-Key` y el outbox de entregas pendientes viven en PostgreSQL (`commercial.idempotency_receipts`), con `UNIQUE` y escritura dentro de la transacción de venta. Ya no dependen de archivos JSON en `commercial_storage`; el volumen sólo guarda PDFs/QR. El estado lógico de la venta se persiste en `sale_status` / `delivery_error` y los reintentos los reclama `FOR UPDATE SKIP LOCKED`.
- **Firmware ESP32 no incluido**: el failsafe físico, `durationSeconds` y el temporizador local son un contrato pendiente documentado en `docs/esp32-firmware-contract.md`; no se ha inventado código de firmware.

## Ejecución base

```powershell
# Desde JadineriaLurin/
Copy-Item .env.example .env   # solo primera vez
docker compose up -d --build
docker compose ps
Invoke-RestMethod http://localhost:5000/health
Invoke-RestMethod http://localhost:5000/api/auth/health
```

Para obtener tokens de prueba:

```powershell
$admin = Invoke-RestMethod -Method Post http://localhost:5000/api/auth/login `
  -ContentType 'application/json' `
  -Body '{"usernameOrEmail":"admin@JLADMIN","password":"Admin123!"}'

$cashier = Invoke-RestMethod -Method Post http://localhost:5000/api/auth/login `
  -ContentType 'application/json' `
  -Body '{"usernameOrEmail":"ccashier@JLCASHIER","password":"Cajero123!"}'

$adminToken = $admin.accessToken
$cashierToken = $cashier.accessToken
```

## Matriz de escenarios

| ID | Escenario | Comando / procedimiento | Respuesta esperada | Validación de cumplimiento |
|---|---|---|---|---|
| R1 | Caída de BD primaria (contenedor separado) | `docker compose stop postgres` (o `ALTER DATABASE lurin_smart ALLOW_CONNECTIONS false;`) | `DatabaseFailoverMonitor` detecta la primaria caída; `postgres-backup` sigue vivo y los servicios conmutan a `lurin_smart_backup`. | **Eficaz**: `GET /health/database` → `"active":"backup"`; logs `docker compose logs --tail=200 ms-auth` muestran failover. **Eficiente**: RTO ≈ 18 s (`15 s` health + `3 s` connect). **Criterio**: sin stack traces; error transitorio 503 durante la ventana de detección. |
| R2 | Recuperación de primaria tras failover | `docker compose start postgres` (o `ALTER DATABASE lurin_smart ALLOW_CONNECTIONS true;`) | Primaria vuelve, pero el sistema permanece en respaldo y loguea advertencia de promoción manual. | **Eficaz**: no hay flip-flop entre motores. **Eficiente**: evita divergencia. **Criterio**: logs contienen “se mantiene activa la BD de respaldo”; `/health/database` sigue en `backup` hasta promoción manual. |
| R3 | Caída de **ambos** motores PostgreSQL | `docker compose stop postgres postgres-backup` | No hay destino de failover: peticiones a BD devuelven 503 `DATABASE_UNAVAILABLE` sin `Detail`. Gateway se mantiene vivo. | **Eficaz**: `GET /health` del gateway = 200; `GET /api/auth/health` degrada; cuerpo del 503 sin stack trace. **Eficiente**: falla contenida al plano de datos. **Criterio**: recuperación al iniciar cualquiera de los motores y reiniciar servicios si hace falta. |
| R4 | Usuario desactivado con sesión abierta (revocación en los 7 servicios) | Desactivar usuario con `PATCH /api/auth/users/{id}/status` y reutilizar su token en `GET /api/auth/me` y en un endpoint protegido de cada microservicio. | `UpdateUserStatusAsync` revoca sesiones; ms-auth consulta su BD y los otros 6 servicios consultan `POST /api/auth/token/introspect`. | **Eficaz**: token previo recibe **403** (`TOKEN_REVOKED`) en ms-auth **y** en los 6 servicios restantes; nuevo login recibe 403. **Eficiente**: una sola consulta por jti con caché sólo de decisiones negativas. **Criterio**: denegación inmediata en toda la plataforma, sin esperar 15 min de expiración. |
| R5 | Logout con token revocado | `Invoke-RestMethod -Method Post http://localhost:5000/api/auth/logout -Headers @{Authorization="Bearer $cashierToken"}` y reutilizar el mismo token contra `GET /api/auth/me`. | Logout revoca `jti`; siguiente request autenticada a ms-auth falla por sesión revocada. | **Eficaz**: primer logout 200; segundo uso **403** en ms-auth y en los 6 servicios restantes. **Eficiente**: chequeo por `jti` indexado. **Criterio**: reutilización del token bloqueada en toda la plataforma. |
| R6 | Eliminación física de usuario con sesión abierta (prueba controlada) | En entorno de prueba/staging: `docker exec postgres psql -U postgres -d lurin_smart -c "DELETE FROM auth.\"Users\" WHERE \"Email\"='ccashier@jlcashier';"` (ajustar según esquema real). Luego usar token previo. | La eliminación física puede fallar por FKs o dejar datos huérfanos según modelo; si se elimina, `OnTokenValidated` en ms-auth rechaza porque el usuario no existe/activo. | **Eficaz**: el sistema no debe aceptar sesión de usuario inexistente en ms-auth. **Eficiente**: consulta puntual por `sub/publicId`. **Criterio**: respuesta **403** (`TOKEN_REVOKED`) en los 7 servicios; no 500 no controlado. **Nota**: preferir desactivación lógica (R4) en operación real. |
| R7 | Saturación de peticiones al gateway | `docker run --rm --network lurin_network grafana/k6 run -e BASE_URL=http://api-gateway:5000 - < loadtest.js` o `hey -z 60s -c 200 http://localhost:5000/health`. Para auth: ráfaga a `/api/auth/login`. | Rate limiter devuelve `429` con `Retry-After`; gateway se mantiene vivo; servicios no reciben exceso de la misma IP más allá del límite. | **Eficaz**: observar mezcla controlada de 200/429, no caída total. **Eficiente**: rechazo temprano en gateway, sin consumir recursos de microservicios. **Criterio**: `/health` responde durante carga; porcentaje de 429 acorde al límite; sin OOM/restart. |
| R8 | Caída de un microservicio de dominio | `docker compose stop ms-inventory` y luego consumir `/api/inventory/...` y otro endpoint no dependiente, p.ej. `/api/auth/health`. | Rutas de inventory fallan (502/503 por YARP); rutas de otros dominios siguen. El blast radius se limita al servicio caído y dependencias directas. | **Eficaz**: inventory falla, auth/gateway responden. **Eficiente**: aislamiento por microservicio. **Criterio**: disponibilidad parcial > 0; recuperación al `docker compose start ms-inventory`. |
| R9 | Caída de `ms-auth` | `docker compose stop ms-auth`; probar login nuevo y un endpoint protegido de otro MS con token previamente emitido. | Login nuevo falla (502/503 vía gateway). Con `FailClosed=true`, los 6 servicios rechazan el token porque no pueden verificar la revocación (401/403 controlado). | **Eficaz**: login y validación cross-service fallan de forma determinista; nunca se acepta un token sin verificar. **Eficiente**: introspección con timeout 1.5 s. **Criterio**: sin cuelgues ni 500; al volver ms-auth, el token vuelve a ser aceptado si no fue revocado. Para disponibilidad prioritaria, usar `PLATFORM_SECURITY_FAIL_CLOSED=false` temporalmente en staging. |
| R10 | Caída de `db-backup-sync` | `docker compose stop db-backup-sync`; generar cambios en primaria; revisar respaldo. | Operación principal continúa. Respaldo deja de sincronizar; RPO crece. | **Eficaz**: escrituras en primaria OK; `lurin_smart_backup` no refleja cambios nuevos. **Eficiente**: componente de respaldo no bloquea camino crítico. **Criterio**: detectar por logs/monitoreo; RPO <= ventana aceptada. |
| R11 | Reinicio abrupto de microservicio | `docker kill --signal=SIGKILL ms-commercial`; esperar reinicio; llamar `/api/commercial/health`. | Contenedor reinicia por `restart: unless-stopped`. Requests en vuelo pueden fallar; servicio recupera. | **Eficaz**: `docker compose ps` muestra reinicio/healthy tras arranque. **Eficiente**: recuperación automática. **Criterio**: MTTR < 60s; no requiere intervención manual. |
| R12 | Dependencia externa/servicio interno lento | Simular latencia con proxy/toxiproxy o pausa: `docker compose pause ms-delivery`; llamar endpoint que depende de delivery. | Gateway aplica timeout de actividad (30s) y retorna error controlado; no queda hilo/request colgado indefinidamente. | **Eficaz**: respuesta de error dentro del timeout configurado. **Eficiente**: libera recursos del gateway. **Criterio**: no requests infinitos; error observable en logs. |
| R13 | Agotamiento de conexiones/BD no disponible durante arranque | `docker compose stop postgres && docker compose restart ms-auth`; luego iniciar postgres. | ms-auth puede fallar al iniciar/migrar; con postgres arriba debe recuperar o requerir restart según política. Health debe reportar degraded/unhealthy. | **Eficaz**: `/api/auth/health` no reporta healthy hasta poder conectar. **Eficiente**: señal clara para orquestador. **Criterio**: no falso positivo de salud. |
| R14 | Caída de mosquitto (broker MQTT) | `docker compose stop mosquitto` | ms-iot/ms-irrigation pierden mensajería MQTT; API HTTP puede seguir viva según implementación. No debe tumbar gateway. | **Eficaz**: gateway y APIs HTTP no dependientes responden; funcionalidades IoT/riego en tiempo real degradan. **Eficiente**: falla aislada al dominio IoT. **Criterio**: degradación parcial, logs claros, recuperación al iniciar mosquitto. **SPOF**: no hay broker secundario; ver runbook manual. |
| R15 | Certificado/secret JWT inconsistente | Levantar un servicio con `JWT_SECRET_KEY` distinto (solo en staging controlado). | Tokens emitidos por ms-auth no serán aceptados por el servicio mal configurado (401). | **Eficaz**: rechazo determinista. **Eficiente**: evita aceptación de tokens inválidos. **Criterio**: 401 consistente; detectar por smoke test post-despliegue. |

## Escenarios adicionales

| ID | Escenario | Estado | Qué medir |
|---|---|---|---|
| R16 | Token revocado en servicios no-auth | **Implementado**: introspección en los 6 servicios restantes. | 403 inmediato en los 7 servicios; sin esperar expiración de 15 min. |
| R17 | Circuit breaker en integraciones internas | **Pendiente de implementar**. Hoy: timeouts por cliente, contingencia SUNAT y outbox PostgreSQL; sin Polly. | Errores en cascada cuando ms-inventory o ms-delivery caen; siguiente paso: *standard resilience handler* en los clientes HTTP internos. |
| R18 | Caída total del contenedor PostgreSQL | **Implementado**: `postgres-backup` es un contenedor independiente. | Failover real a otro motor; `/health/database` = `backup`. |
| R19 | Idempotencia en reintentos del POS | **Implementado**: `Idempotency-Key` mapeado al `sale_code` único, claim transaccional temprano, correlativo dentro de la transacción y recibo con hash del payload en **`commercial.idempotency_receipts`** (PostgreSQL). | Doble clic = una sola venta, un solo descuento de stock y un solo correlativo SUNAT; misma clave con otro body o tras compensación = **409**, también con varias réplicas. |
| R20 | Backpressure en colas/eventos | Pendiente. | Picos MQTT: lag, pérdida de mensajes ACK, dead-letter. |
| R21 | Prueba de caos programada | Pendiente. | Fallas aleatorias en staging con observabilidad. |
| R22 | Restauración desde respaldo | Parcial: `db-backup-sync` + runbook de promoción manual. | Ensayo periódico de restore en `postgres-backup`. |
| R23 | Healthchecks y readiness de los 7 servicios | **Implementado**: probe TCP por servicio + `/health/live` en los 7; `depends_on: service_healthy` y `/health/ready` del gateway sondea los 7 clústeres. | `docker compose ps` marca los 7 como `healthy`; `GET /health/ready` = 200 sólo cuando todos responden; al parar uno, readiness degrada sin tumbar a los demás. |
| R24 | SPOF de gateway/auth/Mosquitto | **Sin HA real**: una réplica por contenedor; mitigado con `restart: unless-stopped`, healthchecks y runbook manual. | Caída del gateway = sin entrada HTTP; caída de auth = login y validación fail-closed; caída de Mosquitto = telemetría/riego en tiempo real detenidos. Recuperación manual documentada abajo. |

## Pruebas de las cuatro preguntas difíciles y seguridad/latencia

| ID | Escenario | Procedimiento | Resultado esperado |
|---|---|---|---|
| Q2 | Carga vs. facturación | Generar carga sobre IoT/riego (`hey -z 60s -c 200 http://localhost:5000/api/iot/...`) mientras se emite una venta con comprobante. Revisar `docker stats`. | `ms-commercial` conserva su límite de 1 CPU/1 GB; la latencia del POS no se degrada por la telemetría. No hay PDF como microservicio separado. |
| Q3 | Venta con delivery caído | `docker compose stop ms-delivery`; crear venta con `requiresDelivery=true`; consultar ventas pendientes y reintentar cuando delivery vuelve. | Venta **201**, `estadoVenta=PendienteReintentoDelivery`, `deliveryError` controlado; `POST .../retry-delivery` es idempotente. El outbox de entregas pendientes comparte `commercial.idempotency_receipts`, así que sobrevive al reinicio y funciona con varias réplicas. |
| Q4a | Doble cajero, última unidad | Dos peticiones POS concurrentes con el mismo SKU y stock=1 (distintos cajeros, distinta Idempotency-Key). | Exactamente una 201; la otra 400 por stock insuficiente. La ruta batch del POS bloquea los lotes con `SELECT ... FOR UPDATE` y aplica `UPDATE ... WHERE cantidad_actual >= qty ... RETURNING xmin`. El token de concurrencia (`xmin::text`) se devuelve en `items[].concurrencyToken` y se puede reenviar en `concurrencyToken`. |
| Q4b | FEFO en la ruta POS | Crear dos lotes del mismo producto con vencimientos distintos y vender una unidad. | Se descuenta primero el lote con `fecha_vencimiento` menor y no vencido; el plan FEFO se calcula sobre los lotes ya bloqueados. |
| S1 | Doble clic POS | Enviar dos `POST /api/commercial/sales` con la **misma** `Idempotency-Key`. | Una sola venta, un solo comprobante/correlativo y un solo descuento de stock; la segunda devuelve el mismo detalle. |
| S2 | Manipulación de precios | Enviar `precioUnitario=1` en el JSON de venta para un producto de precio catalogado superior. | El servidor ignora el precio del cliente, recalcula con `IProductPriceProvider` y aplica las reglas de descuento del dominio. |
| S3 | SUNAT/OSE indisponible | Configurar `SUNAT_FORCE_CONTINGENCY=true` o apuntar a un puerto cerrado; emitir comprobante; subir `Sunat:TimeoutSeconds` si el OSE responde lento; esperar el backoff o usar el reenvío manual. | Venta 201 con `EnContingencia`; se conserva el CDR previo en `contingency_reason`; el worker reenvía el mismo XML con backoff 1/5/15/30/60 min (máx. 5) y `FOR UPDATE SKIP LOCKED`, sin duplicar comprobante. |
| S4 | Archivo malicioso / geofence | Subir `.exe` renombrado a `.jpg`, archivo de 25 MB y POD con coordenadas `(0,0)` o en Lima Centro para una orden de Lurín. | Todos rechazados con **400** y mensaje claro antes de guardar archivos (sin huérfanos). El GPS se valida por rectángulo y por distancia Haversine al centro del distrito. |
| S5 | SMTP caído | Dejar `SMTP_HOST` vacío o apuntar a un puerto cerrado; solicitar recuperación de contraseña; repetir con SMTP activo. | **503** controlado; se borra el `TokenRecuperacion` nuevo y los enlaces anteriores siguen vigentes. No se muestra falso “correo enviado”. |
| S6 | Token expirado vs. revocado | Esperar 15 min (o firmar un token con `exp` vencida) y reutilizar un token revocado; repetir con Redis parado. | Expirado = **401**; revocado = **403** `TOKEN_REVOKED`, en los 7 servicios. Con Redis caído se usa introspección `FailClosed`: ningún token queda aprobado por falta de caché. |
| S7 | SUNAT rechaza / PDF no almacenado | Forzar un CDR de rechazo; y separar un fallo de almacenamiento de PDF tras aceptación. | Rechazo = rollback de venta/correlativo y compensación del lote exacto. Fallo de PDF tras aceptar = venta confirmada con `pdf_url` vacío y regeneración por `SunatRetryWorker` o `GetPdfAsync`. |

La evidencia de ejecución (comandos y respuestas) se registra en el informe de
pruebas del despliegue; los tests unitarios de resiliencia viven en los
proyectos `tests/` de ms-commercial, ms-inventory, ms-auth, ms-delivery e
irrigation.

## Runbook manual para los SPOF (sin HA real)

Estos tres contenedores tienen **una sola instancia**. El runbook reduce el MTTR,
pero **no sustituye** a un despliegue con varias réplicas y balanceador.

| Componente | Síntoma | Acción inmediata | Verificación |
|---|---|---|---|
| `api-gateway` | `http://localhost:5000/health` no responde; `docker compose ps` lo marca `unhealthy`. | `docker compose restart api-gateway`. Si no recupera, `docker compose up -d --no-deps --build api-gateway` y revisar `docker compose logs --tail=200 api-gateway`. | `/health/live` = 200 y `/health/ready` = 200 (los 7 clústeres responden `/health/live`). |
| `ms-auth` | Login 502/503; tokens válidos rechazados con `FailClosed=true`. | `docker compose restart ms-auth`; revisar `docker compose logs --tail=200 ms-auth`. Si hay fallo de secrets en `Production`, corregir `JWT_SECRET_KEY` / `INTERNAL_SERVICE_TOKEN` y volver a levantar (fail-fast intencional). | `/health/live` y `/api/auth/health` = 200; login de prueba; introspección desde otro microservicio. |
| `mosquitto` | `ms-iot` y `ms-irrigation` dejan de recibir telemetría/ACK. | `docker compose restart mosquitto`; si el config cambió, `docker compose up -d --no-deps mosquitto`. No reiniciar los 7 servicios salvo que sus workers MQTT sigan desconectados. | Healthcheck del broker OK; logs de `ValveAckSubscriber` y `MqttTelemetryWorker` sin errores de conexión; una orden de riego recibe ACK. |

Para convertir estos tres puntos en HA real haría falta: quitar `container_name`
fijo, publicar el gateway detrás de un balanceador (o `docker compose --scale`
con un proxy delante), eliminar la dependencia de puertos publicados de
`ms-auth`, y desplegar un bridge/cluster de Mosquitto con persistencia
compartida. Mientras tanto, `restart: unless-stopped` + healthchecks cubren la
recuperación automática de procesos, no la caída del host.

## Criterios de aceptación sugeridos

- **Disponibilidad parcial**: la caída de un microservicio no debe tumbar gateway ni dominios no relacionados.
- **RTO**: recuperación automática de contenedor < 60s; failover lógico BD < 20s.
- **RPO**: <= `DB_SYNC_INTERVAL_SECONDS` para datos replicados al respaldo.
- **Degradación controlada**: errores 429/502/503/504 con cuerpo claro, sin cuelgues indefinidos.
- **Seguridad ante adversidad**: usuarios desactivados/bloqueados no pueden reautenticar; sesiones revocadas rechazadas en ms-auth inmediatamente.
- **Observabilidad mínima**: logs de failover, health endpoints, códigos HTTP consistentes y métricas de carga.
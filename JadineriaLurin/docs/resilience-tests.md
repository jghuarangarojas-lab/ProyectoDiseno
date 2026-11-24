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
| ms-auth | Healthcheck Docker por puerto TCP. | `docker-compose.yml` | Arranque/monitoreo básico del contenedor. |
| Compose | `api-gateway` depende de `ms-auth` con `condition: service_healthy`. | `docker-compose.yml` | Reduce fallos de arranque por dependencia no lista. |

## Limitaciones conocidas (importantes para interpretar pruebas)

- **Revocación cross-service**: la validación fuerte de revocación/estado de usuario se implementó en `ms-auth`. Otros microservicios siguen validando JWT por firma/claims; un token ya emitido puede seguir siendo aceptado por ellos hasta expirar, salvo que se agregue introspección centralizada o caché distribuida de revocación.
- **Misma instancia PostgreSQL**: `lurin_smart` y `lurin_smart_backup` viven en el mismo contenedor `postgres`. El failover lógico protege ante caída lógica de la BD primaria o indisponibilidad de conexiones a esa BD; no protege ante caída total del contenedor/host/volumen.
- **Failback manual**: el monitor mantiene respaldo activo tras failover para evitar divergencia. La promoción a primaria es manual.
- **Sin circuit breaker/retry distribuido**: YARP tiene timeout y rate limit; no hay Polly/circuit breaker en clientes HTTP internos. Las dependencias caídas pueden generar errores en cascada en flujos compuestos.
- **RPO de respaldo**: `db-backup-sync` corre cada 300s por defecto; puede haber pérdida de hasta la ventana de sincronización.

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
| R1 | Caída de BD primaria (lógica) | `docker exec postgres psql -U postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname='lurin_smart' AND pid<>pg_backend_pid(); ALTER DATABASE lurin_smart ALLOW_CONNECTIONS false;"` | `DatabaseFailoverMonitor` detecta primaria caída; si respaldo responde, conmuta a `lurin_smart_backup`. No hay failback automático al recuperar. | **Eficaz**: logs `docker compose logs --tail=200 ms-auth` muestran failover; requests nuevos a servicios con failover siguen operando contra respaldo. **Eficiente**: conmutación acotada por `HealthCheckIntervalSeconds + ConnectTimeoutSeconds`; sin intervención manual. **Criterio**: RTO <= 20s aprox.; sin errores persistentes tras conmutación. |
| R2 | Recuperación de primaria tras failover | `docker exec postgres psql -U postgres -c "ALTER DATABASE lurin_smart ALLOW_CONNECTIONS true;"` | Primaria vuelve, pero el sistema permanece en respaldo y loguea advertencia de promoción manual. | **Eficaz**: no hay flip-flop entre BD. **Eficiente**: evita divergencia. **Criterio**: logs contienen advertencia de “mantiene activa la BD de respaldo”; operación estable. |
| R3 | Caída total del contenedor PostgreSQL | `docker compose stop postgres` | Servicios pierden persistencia; failover interno no puede conmutar porque el respaldo está en el mismo contenedor. Health de ms-auth debe degradar. Gateway sigue vivo. | **Eficaz**: `GET /health` del gateway = 200; `GET /api/auth/health` = 503/degraded. **Eficiente**: falla contenida al plano de datos. **Criterio**: no hay caída del gateway; error explícito y recuperable al `docker compose start postgres`. |
| R4 | Usuario desactivado con sesión abierta | Desactivar usuario por API admin: `Invoke-RestMethod -Method Patch http://localhost:5000/api/auth/users/{id}/status -Headers @{Authorization="Bearer $adminToken"} -ContentType 'application/json' -Body '{"estado":"Inactivo"}'`. Luego usar token previo del usuario en `GET /api/auth/me`. | El estado cambia a Inactivo; `UpdateUserStatusAsync` revoca sesiones activas. En ms-auth, `OnTokenValidated` rechaza token revocado/inactivo. | **Eficaz**: token previo recibe 401 en ms-auth; nuevo login recibe 403. **Eficiente**: revocación masiva en la misma transacción de cambio de estado; sin esperar expiración natural. **Criterio**: acceso denegado inmediato en ms-auth. |
| R5 | Logout con token revocado | `Invoke-RestMethod -Method Post http://localhost:5000/api/auth/logout -Headers @{Authorization="Bearer $cashierToken"}` y reutilizar el mismo token contra `GET /api/auth/me`. | Logout revoca `jti`; siguiente request autenticada a ms-auth falla por sesión revocada. | **Eficaz**: primer logout 200; segundo uso 401. **Eficiente**: chequeo por `jti` indexado. **Criterio**: reutilización del token bloqueada en ms-auth. |
| R6 | Eliminación física de usuario con sesión abierta (prueba controlada) | En entorno de prueba/staging: `docker exec postgres psql -U postgres -d lurin_smart -c "DELETE FROM auth.\"Users\" WHERE \"Email\"='ccashier@jlcashier';"` (ajustar según esquema real). Luego usar token previo. | La eliminación física puede fallar por FKs o dejar datos huérfanos según modelo; si se elimina, `OnTokenValidated` en ms-auth rechaza porque el usuario no existe/activo. | **Eficaz**: el sistema no debe aceptar sesión de usuario inexistente en ms-auth. **Eficiente**: consulta puntual por `sub/publicId`. **Criterio**: respuesta 401/403; no 500 no controlado. **Nota**: preferir desactivación lógica (R4) en operación real. |
| R7 | Saturación de peticiones al gateway | `docker run --rm --network lurin_network grafana/k6 run -e BASE_URL=http://api-gateway:5000 - < loadtest.js` o `hey -z 60s -c 200 http://localhost:5000/health`. Para auth: ráfaga a `/api/auth/login`. | Rate limiter devuelve `429` con `Retry-After`; gateway se mantiene vivo; servicios no reciben exceso de la misma IP más allá del límite. | **Eficaz**: observar mezcla controlada de 200/429, no caída total. **Eficiente**: rechazo temprano en gateway, sin consumir recursos de microservicios. **Criterio**: `/health` responde durante carga; porcentaje de 429 acorde al límite; sin OOM/restart. |
| R8 | Caída de un microservicio de dominio | `docker compose stop ms-inventory` y luego consumir `/api/inventory/...` y otro endpoint no dependiente, p.ej. `/api/auth/health`. | Rutas de inventory fallan (502/503 por YARP); rutas de otros dominios siguen. El blast radius se limita al servicio caído y dependencias directas. | **Eficaz**: inventory falla, auth/gateway responden. **Eficiente**: aislamiento por microservicio. **Criterio**: disponibilidad parcial > 0; recuperación al `docker compose start ms-inventory`. |
| R9 | Caída de `ms-auth` | `docker compose stop ms-auth`; probar login nuevo y request a otro MS con token previamente emitido. | Login nuevo falla (502/503 vía gateway). Tokens ya emitidos siguen válidos en otros MS que validan firma localmente, hasta expirar. | **Eficaz**: login = 502/503; endpoint protegido en otro MS con JWT válido = respuesta normal según negocio. **Eficiente**: desacopla autenticación emitida de disponibilidad de auth. **Criterio**: sesiones activas no se invalidan masivamente por caída de auth. |
| R10 | Caída de `db-backup-sync` | `docker compose stop db-backup-sync`; generar cambios en primaria; revisar respaldo. | Operación principal continúa. Respaldo deja de sincronizar; RPO crece. | **Eficaz**: escrituras en primaria OK; `lurin_smart_backup` no refleja cambios nuevos. **Eficiente**: componente de respaldo no bloquea camino crítico. **Criterio**: detectar por logs/monitoreo; RPO <= ventana aceptada. |
| R11 | Reinicio abrupto de microservicio | `docker kill --signal=SIGKILL ms-commercial`; esperar reinicio; llamar `/api/commercial/health`. | Contenedor reinicia por `restart: unless-stopped`. Requests en vuelo pueden fallar; servicio recupera. | **Eficaz**: `docker compose ps` muestra reinicio/healthy tras arranque. **Eficiente**: recuperación automática. **Criterio**: MTTR < 60s; no requiere intervención manual. |
| R12 | Dependencia externa/servicio interno lento | Simular latencia con proxy/toxiproxy o pausa: `docker compose pause ms-delivery`; llamar endpoint que depende de delivery. | Gateway aplica timeout de actividad (30s) y retorna error controlado; no queda hilo/request colgado indefinidamente. | **Eficaz**: respuesta de error dentro del timeout configurado. **Eficiente**: libera recursos del gateway. **Criterio**: no requests infinitos; error observable en logs. |
| R13 | Agotamiento de conexiones/BD no disponible durante arranque | `docker compose stop postgres && docker compose restart ms-auth`; luego iniciar postgres. | ms-auth puede fallar al iniciar/migrar; con postgres arriba debe recuperar o requerir restart según política. Health debe reportar degraded/unhealthy. | **Eficaz**: `/api/auth/health` no reporta healthy hasta poder conectar. **Eficiente**: señal clara para orquestador. **Criterio**: no falso positivo de salud. |
| R14 | Caída de mosquitto (broker MQTT) | `docker compose stop mosquitto` | ms-iot/ms-irrigation pierden mensajería MQTT; API HTTP puede seguir viva según implementación. No debe tumbar gateway. | **Eficaz**: gateway y APIs HTTP no dependientes responden; funcionalidades IoT/riego en tiempo real degradan. **Eficiente**: falla aislada al dominio IoT. **Criterio**: degradación parcial, logs claros, recuperación al iniciar mosquitto. |
| R15 | Certificado/secret JWT inconsistente | Levantar un servicio con `JWT_SECRET_KEY` distinto (solo en staging controlado). | Tokens emitidos por ms-auth no serán aceptados por el servicio mal configurado (401). | **Eficaz**: rechazo determinista. **Eficiente**: evita aceptación de tokens inválidos. **Criterio**: 401 consistente; detectar por smoke test post-despliegue. |

## Escenarios adicionales recomendados (próxima iteración)

| ID | Escenario | Qué medir | Mejora sugerida |
|---|---|---|---|
| R16 | Token revocado en servicios no-auth | Si un token revocado accede a ms-commercial/inventory/etc. | Introspección centralizada en ms-auth o blacklist distribuida (Redis) con TTL = expiración del token. |
| R17 | Circuit breaker en integraciones internas | Errores en cascada cuando ms-inventory o ms-delivery están caídos. | Polly `AddStandardResilienceHandler`/circuit breaker en HttpClients internos. |
| R18 | Réplica física de PostgreSQL | Caída del host/contenedor postgres. | PostgreSQL streaming replication o servicio administrado; failover de infraestructura real. |
| R19 | Idempotencia en reintentos | Duplicado de ventas/despachos ante timeout + retry. | Idempotency-Key en endpoints de creación críticos. |
| R20 | Backpressure en colas/eventos | Picos MQTT o procesamiento IoT. | Cola persistente, límites, dead-letter, métricas de lag. |
| R21 | Prueba de caos programada | Fallas aleatorias en staging. | Chaos Mesh/Litmus/ scripts controlados con observabilidad. |
| R22 | Restauración desde respaldo | Corrupción lógica o pérdida de datos. | Ensayo periódico de restore + verificación de integridad. |

## Criterios de aceptación sugeridos

- **Disponibilidad parcial**: la caída de un microservicio no debe tumbar gateway ni dominios no relacionados.
- **RTO**: recuperación automática de contenedor < 60s; failover lógico BD < 20s.
- **RPO**: <= `DB_SYNC_INTERVAL_SECONDS` para datos replicados al respaldo.
- **Degradación controlada**: errores 429/502/503/504 con cuerpo claro, sin cuelgues indefinidos.
- **Seguridad ante adversidad**: usuarios desactivados/bloqueados no pueden reautenticar; sesiones revocadas rechazadas en ms-auth inmediatamente.
- **Observabilidad mínima**: logs de failover, health endpoints, códigos HTTP consistentes y métricas de carga.
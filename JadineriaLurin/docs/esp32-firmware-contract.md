# Contrato del firmware ESP32 y estado real de implementación

## Estado actual (verificado en este repositorio)

Existe firmware implementado en `firmware/esp32-uno-devkit/` (`esp32_mqtt` y `uno_relay_fc28`). Estado verificado:

- Telemetría MQTT cada **2 s** y keepalive MQTT de **30 s** con LWT en `iot/lastwill/{deviceCode}`.
- Suscripción a `vivero/valvulas/{codigoSector}/cmd` con QoS 1; `OPEN` incluye el campo `origen` (`ManualUsuario` o `AutomaticoIoT`). `CLOSE` siempre corta el relé.
- ACK `OPENED` / `CLOSED` publicado en `vivero/valvulas/{codigoSector}/ack` con `ordenRiegoId`.
- `VALVE_MAX_DURATION_MS` y watchdog local en el UNO: corte físico del relé si falta PING/orden del ESP32.
- **No hay DHT22 ni sensor de batería**: temperatura, humedad de aire, batería y voltaje son constantes documentadas, no mediciones.

El backend implementa el protocolo MQTT (QoS 1, tópicos `vivero/valvulas/{codigoSector}/cmd` y `vivero/valvulas/+/ack`) y la deduplicación de ACKs.

Regla de negocio añadida: tras una **detención manual o de emergencia**, los riegos automáticos quedan suprimidos durante **5 minutos**. Esto evita que un FC-28 en aire seco (0%) dispare una nueva orden con solo 3 lecturas. El riego manual sigue disponible de inmediato.

## Contrato del firmware (implementado y verificado)

| Responsabilidad | Requisito |
|---|---|
| Conectividad Wi-Fi | Reconexión automática con backoff exponencial limitado (p. ej. 1, 2, 4, 8, 16, 30 s). |
| Conectividad MQTT | Reconexión automática con backoff exponencial y `cleanSession=false` para no perder suscripciones. |
| Lectura DHT22 | Descartar `NaN`, `Infinity` y el centinela `-999`; publicar solo si humedad/temperatura están en rangos físicos. |
| Comandos | Suscribirse a `vivero/valvulas/{sector}/cmd` con QoS 1; aceptar `OPEN` con `durationSeconds` y `origen` (`ManualUsuario`/`AutomaticoIoT`), y `CLOSE`. |
| ACK | Publicar `OPENED` / `CLOSED` en `vivero/valvulas/{sector}/ack` con QoS 1 e `ordenRiegoId`. |
| Failsafe local | `valveMaxDurationMs` (por defecto 15 min): al recibir `OPEN`, armar un temporizador **en el dispositivo** que cierra el relé aunque se pierda MQTT o el backend. |
| Estado seguro al arranque | Relé en `OPEN`/cortado al iniciar; nunca arrancar con la válvula energizada. |
| Watchdog | Si el MCU no recibe comandos ni publica telemetría, cortar el relé y reiniciarse. |

## Red de seguridad implementada en backend

`IrrigationControlService.RunScheduledChecksAsync()` revisa cada segundo los riegos activos:

1. Si venció `FechaFinProgramadaActual`, publica `CLOSE`.
2. Si el `CLOSE` ya fue enviado pero no llegó `CLOSED`, reintenta con backoff y, tras agotar los intentos, marca el sector en `FalloHardware` y libera el cupo de la bomba.
3. Si falla el ACK de apertura, marca `TimeoutAck`, publica `CLOSE` forzado y registra el apagado para aplicar enfriamiento.

Esta red de seguridad **no sustituye** al temporizador físico: reduce la ventana de exposición, pero requiere que el nodo esté vivo. Para cumplir el escenario de caída del broker con una válvula abierta, el firmware es obligatorio.

## Robot con ruedas (canal adicional de la tercera app)

El backend **no cambia**: sigue publicando `OPEN`/`CLOSE` en `vivero/valvulas/{sector}/cmd` y leyendo telemetría en `vivero/telemetria/{deviceCode}`. El ESP32 añade tres tópicos para el robot, con el mismo broker y `deviceCode`:

| Tópico | Dirección | Uso |
|---|---|---|
| `vivero/robot/{deviceCode}/cmd` | app → ESP32 | Comandos de ruedas (QoS 1) |
| `vivero/robot/{deviceCode}/ack` | ESP32 → app | Resultado del comando (QoS 1) |
| `vivero/robot/{deviceCode}/status` | ESP32 → app | Distancia, obstáculo y estado cada 2 s (QoS 1) |

Payload de la tercera app (JSON):

```json
{"action":"MOVE","direction":"ADVANCE","speed":180,"durationMs":1500,"commandId":"cmd-1"}
{"action":"STOP","commandId":"cmd-2"}
```

- `direction`: `ADVANCE`, `REVERSE`, `LEFT` o `RIGHT`. `speed`: 0-255 (0 → 180 por defecto). `durationMs`: 100-15000 (por defecto 1000). El UNO para solo al vencer la duración o al recibir `STOP`.
- `commandId` es opcional: si falta, el ESP32 genera `auto-<millis>`. Se sanitiza antes de enviarlo por serie.
- ACK: `{"deviceCode":"ESP32-01","commandId":"cmd-1","status":"OK|BLOQUEADO|RECHAZADO|FIN","distanciaCm":18}`.
- Estado: `{"deviceCode":"ESP32-01","distanciaCm":18,"obstaculo":true,"estado":"OBSTACULO","riegoLocalSugerido":false,"luzIzq":512,"luzDer":300}`.

El ESP32 reenvía al UNO por Serial2 como `WHEELS,<commandId>,MOVE,<dirección>,<velocidad>,<ms>` o `WHEELS,<commandId>,STOP`; el UNO responde `WACK,<commandId>,<estado>,<distanciaCm>`.

Seguridad local en el UNO:

- HC-SR04 (`TRIG=6`, `ECHO=7`): si la distancia es ≤ 20 cm, parada inmediata de motores, ACK `BLOQUEADO` al comando activo y buzzer + LED rojo. Solo se permite `REVERSE` mientras haya obstáculo.
- Tiempo máximo de movimiento por comando remoto: 15 s. Al vencer `durationMs` o al enviar `STOP`, se reanuda la **navegación automática original por LDR** (`A2`/`A3`, tolerancia 60, luz mínima 250, búsqueda de luz y giro). El mando remoto solo tiene prioridad mientras dura; el HC-SR04 siempre puede detenerlo.
- La histeresis original de riego se conserva con **cierre local al ≥45 % solo para riegos `AutomaticoIoT`** (FC-28 húmedo apaga la bomba y publica `CLOSED`). Una orden **`ManualUsuario` gana**: riega durante toda la duración aunque el FC-28 lea 100 %. La **apertura** sigue siendo exclusivamente por `OPEN` del backend para no burlar la gracia de 5 min; el estado `riegoLocalSugerido` sigue en `/status` y en el LCD. El módulo de relé instalado es de lógica inversa (`LOW` enciende, `HIGH` apaga). La válvula mantiene su temporizador físico de 15 min y su ACK.
- El backend publica `origen` en el payload MQTT de `OPEN` con los valores exactos de `OrigenOrden`. El ESP32 lo reenvía al UNO por serie como `OPEN,<ordenRiegoId>,<commandId>,<segundos>,<origen>`; si falta el campo, usa `AutomaticoIoT` por seguridad. El quinto campo es opcional en el UNO para mantener compatibilidad con sketches anteriores.
- Calibración FC-28 verificada: `SOIL_DRY_RAW=1023` (aire seco) y `SOIL_WET_RAW=247` (sustrato húmedo), tanto en el UNO como en `secrets.example.h`.
- LCD I2C `0x27` (16x2): humedad/relé en la línea 1; estado/distancia en la línea 2. LED RGB en `10/11/12` (rojo = obstáculo, azul = riego, verde = normal/remoto) y buzzer en `9` con señal no bloqueante.
- No hay DHT22 ni sensor de batería: los campos `temperaturaAire`, `humedadAire`, `bateriaPorcentaje` y `voltajeBateria` siguen siendo constantes documentadas en `secrets.example.h`.

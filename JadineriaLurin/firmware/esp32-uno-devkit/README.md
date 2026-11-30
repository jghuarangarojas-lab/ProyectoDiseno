# Firmware real: ESP32 DEVKIT V1 + Arduino UNO R3

Esta carpeta deja listo el nodo físico para hablar con el stack desplegado en Azure por MQTT sobre TLS (`:8883`). La configuración de certificados, usuarios y la demo por hotspot están en `docs/azure-guia-paso-a-paso.md`, CP-9.

## Estado y decisiones ya tomadas

| Tema | Decisión |
|---|---|
| Microcontroladores | ESP32 DEVKIT V1 + Arduino UNO R3 |
| Sensor | FC-28 en `A1` del UNO (sin DHT22). Calibración `1023` seco / `247` húmedo |
| LDR | `A2`/`A3`: se conserva la navegación fototáctica original (el remoto solo toma prioridad mientras dura) |
| Riego local | Histeresis 30%/45%: **cierre local al ≥45 % solo para `AutomaticoIoT`**. Una orden `ManualUsuario` riega aunque el FC-28 lea 100 %; la apertura sigue siendo solo por `OPEN` del backend para no burlar el cooldown |
| Relé | 5 V, un canal, en pin `8` del UNO, **LOW enciende / HIGH apaga** (módulo inverso verificado) |
| Ruedas | Driver MX1508: `IN3=2`, `IN4=3` (PWM), `IN2=4`, `IN1=5` (PWM). LDR original + prioridad remota |
| Evasión | HC-SR04: `TRIG=6`, `ECHO=7`; freno a ≤ 20 cm, solo permite retroceder |
| HMI | LCD I2C `0x27` 16x2, buzzer en `9`, LED RGB `R=10`, `G=11`, `B=12` |
| Enlace UNO↔ESP32 | Pins `0` (RX) y `1` (TX) del UNO, conversor de nivel, 9600 baudios |
| Pines ESP32 | `DX2/RX2 = GPIO16`, `TX2 = GPIO17` |
| Robot MQTT | `vivero/robot/ESP32-01/{cmd,ack,status}` (tercera app, QoS 1) |
| Identidad | `ESP32-01`, sector `SEC-01` |
| Broker | Azure `65.52.15.85:8883` (TLS, usuario `esp32`, CA). El puerto `1883` es solo interno para microservicios |
| Campos sin sensor | `temperaturaAire=23.0`, `humedadAire=60.0`, `bateriaPorcentaje=100`, `voltajeBateria=5.00` (referencias, **no mediciones**) |
| Secretos | Tú los pones en `secrets.h`; **ese archivo no se sube a GitHub** |

> ⚠️ Los pines 0/1 del UNO son también el puerto USB. **Desconecta el conversor de nivel antes de grabar el UNO** y vuelve a conectarlo después. Mientras el ESP32 esté conectado, no abras el Monitor Serie del UNO.

---

## Punto de control 0 — Comprobar el broker en Azure

En PowerShell, desde la laptop:

```powershell
Test-NetConnection -ComputerName 65.52.15.85 -Port 8883    # debe dar True
Test-NetConnection -ComputerName 65.52.15.85 -Port 1883    # debe dar False
```

El primer puerto es el único publicado (TLS). Si `8883` da `False`, revisar
`ufw status verbose` y la regla entrante 8883 del NSG en Azure. **No abrir 1883.**
Si vas a probar en local con Docker Desktop, usa la IP LAN de la PC en
`MQTT_BROKER_IP`, pero el broker ahora también exige TLS y usuario: sigue CP-9.

---

## Paso 1 — Instalar Arduino IDE y dependencias

1. Descarga e instala **Arduino IDE 2.x**: https://www.arduino.cc/en/software
2. Abre Arduino IDE → **Tools → Board → Boards Manager**.
3. Busca `esp32` e instala **esp32 by Espressif Systems**.
4. Abre **Tools → Manage Libraries** e instala:
   - `PubSubClient` (Nick O'Leary). Funciona con `WiFiClientSecure`, que ya trae el core ESP32 y soporta TLS en 8883.
   - `LiquidCrystal_I2C` (para el LCD 16x2 por I2C del UNO).
   - No necesitas DHT library, servo library ni ArduinoJson: el parseo va incluido en el sketch.

---

## Paso 2 — Crear `secrets.h`

En esta carpeta hay un archivo `secrets.example.h`.

1. Copia ese archivo como **`secrets.h`** en la misma carpeta.
2. Edita `secrets.h` con el SSID del hotspot (o de tu Wi-Fi) y su contraseña.
3. Confirma estos valores (los secretos `ESP32_PASS` y `ca.crt` se generan en la
   VM según CP-9):

```c
#define MQTT_BROKER_IP   "65.52.15.85"
#define MQTT_BROKER_PORT 8883
#define MQTT_USER        "esp32"
#define MQTT_PASSWORD    "<ESP32_PASS>"
#define MQTT_CA_CERT     /* contenido de docker/mosquitto/certs/ca.crt */
#define DEVICE_CODE      "ESP32-01"
#define CODIGO_SECTOR    "SEC-01"
```

> Si conectas por FQDN en vez de IP, usa ese mismo FQDN en `MQTT_BROKER_IP` y
> genera el certificado con `subjectAltName=DNS:<fqdn>`.

No compartas este archivo por chat. Ya está cubierto por `.gitignore`.

---

## Paso 3 — Cableado

| Módulo | Pin del módulo | Destino |
|---|---|---|
| FC-28 | VCC | UNO 5V |
| FC-28 | GND | UNO GND |
| FC-28 | AOUT | UNO **A1** |
| FC-28 | DOUT | sin uso |
| LDR izquierdo | — | UNO **A2** (navegación original) |
| LDR derecho | — | UNO **A3** (navegación original) |
| Relé 5V | VCC | 5V (mejor fuente externa; **no** desde el ESP32) |
| Relé 5V | GND | GND común con UNO y ESP32 |
| Relé 5V | IN | UNO **pin 8** |
| Conversor | LV | ESP32 **3V3** |
| Conversor | HV | UNO **5V** |
| Conversor | GND | GND común |
| Conversor | LV1 | ESP32 **GPIO16 / DX2** |
| Conversor | HV1 | UNO **pin 1 / TX** |
| Conversor | LV2 | ESP32 **GPIO17 / TX2** |
| Conversor | HV2 | UNO **pin 0 / RX** |
| MX1508 | IN3 / IN4 | UNO **2 / 3 (PWM)** (motor izquierdo) |
| MX1508 | IN2 / IN1 | UNO **4 / 5 (PWM)** (motor derecho) |
| MX1508 | VCC / GND | Fuente de motores (NO la del UNO) / GND común |
| HC-SR04 | VCC / GND / TRIG / ECHO | 5V / GND / UNO **6 / 7** |
| LCD I2C | VCC / GND / SDA / SCL | 5V / GND / UNO **A4 / A5** |
| Buzzer pasivo | + / - | UNO **9** / GND |
| LED RGB | R / G / B | UNO **10 / 11 / 12** (con resistencias; en ánodo común invierte la lógica) |

Todos los GND deben estar unidos (incluida la fuente de los motores). El relé se alimenta con 5 V, nunca con el pin 3V3 del ESP32.

> **El ESP32 necesita su propia alimentación.** Conecta también su cable USB a la laptop (o una fuente 5 V a VIN/5V). El conversor de nivel **no lo alimenta**: sólo traduce TX/RX. Si el ESP32 está apagado no habrá WiFi, ni MQTT, ni telemetría. Aparecerán dos puertos COM: elige el del ESP32 para grabarlo y para el Monitor Serie.

---

## Paso 4 — Grabar el Arduino UNO

1. **Desconecta** los dos cables del conversor que van a UNO pins 0 y 1.
2. Conecta el UNO por USB.
3. Arduino IDE:
   - Board: **Arduino Uno**
   - Port: el puerto COM que aparezca
4. Abre `uno_relay_fc28/uno_relay_fc28.ino` y haz **Upload**.
5. Desconecta el USB, **vuelve a conectar** los cables TX/RX del conversor.
6. Al arrancar, el UNO deja el relé en `HIGH` (apagado en este módulo inverso) y avisa con `MSG,UNO listo...`.

---

## Paso 5 — Grabar el ESP32

1. Conecta el ESP32 por USB (el conversor ya puede estar conectado).
2. Arduino IDE:
   - Board: **ESP32 Dev Module**
   - Upload Speed: `115200`
   - Port: el puerto COM del ESP32
3. Abre `esp32_mqtt/esp32_mqtt.ino` y haz **Upload**.
4. Abre el Monitor Serie del ESP32 a **115200 baudios**.

Deberías ver, en orden:

```text
=== ESP32-01: arrancando ===
Wi-Fi: conectando a '...'
Wi-Fi conectado. IP local: 192.168.x.x
MQTT TLS: conectando a 65.52.15.85:8883 como esp32 (backoff 1000 ms)
MQTT TLS conectado
Suscrito a vivero/valvulas/SEC-01/cmd (QoS 1)
Suscrito a vivero/robot/ESP32-01/cmd (QoS 1)
Telemetría publicada: suelo=XX% -> vivero/telemetria/ESP32-01
```

Si aparece `MQTT desconectado (state=-2)`, falla el TLS/CA; si es `state=-4`,
fallan usuario o contraseña.

---

## Paso 6 — Verificar telemetría real

### Desde el broker

```powershell
docker compose exec -T mosquitto mosquitto_sub -h 127.0.0.1 -p 1883 -u backend -P '<BACKEND_PASS>' -t 'vivero/telemetria/ESP32-01' -v
```

Debe salir un JSON como:

```json
{"macAddress":"AABBCCDDEEFF","codigoSector":"SEC-01","humedadSuelo":42.0,"temperaturaAire":23.0,"humedadAire":60.0,"bateriaPorcentaje":100,"voltajeBateria":5.00,"ipLocal":"192.168.x.x"}
```

### Desde el backend

```powershell
docker compose logs --tail=100 ms-iot | Select-String 'ESP32-01|Telemetr'
```

---

## Paso 7 — Probar el relé (sólo con permiso)

Esto **mueve el relé físicamente**. No lo ejecutes sin confirmar.

```powershell
$payload = @{
  commandId       = [guid]::NewGuid().ToString()
  ordenRiegoId    = [guid]::NewGuid().ToString()
  codigoSector    = 'SEC-01'
  action          = 'OPEN'
  durationSeconds = 5
  origen          = 'ManualUsuario'
  timestamp       = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Compress

docker compose exec -T mosquitto mosquitto_pub -h 127.0.0.1 -p 1883 -u backend -P '<BACKEND_PASS>' -t 'vivero/valvulas/SEC-01/cmd' -m $payload
```

Observa en el monitor del ESP32:

```text
OPEN enviado al UNO: orden=... duración=5 s origen=ManualUsuario
MSG,valvula OPEN 5s (fail-safe local, origen=ManualUsuario)
ACK publicado: OPENED orden=... relay=ON
ACK publicado: CLOSED orden=... relay=OFF
```

El cierre a los 5 s lo hace el **temporizador del UNO**, aunque se corte el Wi-Fi.

---

## Paso 7b — Tercera app: comandos de ruedas

La app de control remoto publica MQTT en el broker de Azure. El ESP32 suscribe `vivero/robot/ESP32-01/cmd` (QoS 1), reenvía la orden al UNO por serie y publica el resultado en `vivero/robot/ESP32-01/ack`:

```powershell
$move = @{
  action    = 'MOVE'
  direction = 'ADVANCE'   # ADVANCE | REVERSE | LEFT | RIGHT
  speed     = 180         # 0..255 (0 = 180)
  durationMs = 1500       # 100..15000
  commandId = 'cmd-1'
} | ConvertTo-Json -Compress
docker compose exec -T mosquitto mosquitto_pub -h 127.0.0.1 -p 1883 -u backend -P '<BACKEND_PASS>' -t 'vivero/robot/ESP32-01/cmd' -m $move

$stop = @{ action = 'STOP'; commandId = 'cmd-2' } | ConvertTo-Json -Compress
docker compose exec -T mosquitto mosquitto_pub -h 127.0.0.1 -p 1883 -u backend -P '<BACKEND_PASS>' -t 'vivero/robot/ESP32-01/cmd' -m $stop
```

Para ver respuestas y estado:

```powershell
docker compose exec -T mosquitto mosquitto_sub -h 127.0.0.1 -p 1883 -u backend -P '<BACKEND_PASS>' -t 'vivero/robot/ESP32-01/#' -v
```

- Con obstáculo a ≤ 20 cm, el UNO detiene las ruedas y responde `BLOQUEADO`; solo acepta `REVERSE`.
- Al vencer `durationMs` responde `FIN`. Si la app desaparece, el movimiento igual termina solo (máx. 15 s).
- El LED RGB pasa a rojo y el buzzer suena al detectar el obstáculo. La telemetría FC-28 sigue llegando a `vivero/telemetria/ESP32-01` y a la app igual que antes.

Estos comandos **no son una secuencia de prueba automática**: son las órdenes que la tercera app envía en tiempo de ejecución. El firmware no ejecuta ningún barrido de motores al arrancar; sin comandos, el robot sigue su navegación original por LDR. Al vencer `durationMs` o al enviar `STOP`, vuelve automáticamente a los LDR.

> **Esto mueve el robot físicamente.** Prueba primero con las ruedas levantadas y `speed` bajo.

---

## Punto de control 7 — GitHub (sin push todavía)

El repositorio ya tiene `.gitignore` creado. Comprueba que `secrets.h` esté ignorado:

```powershell
git check-ignore -v JadineriaLurin/firmware/esp32-uno-devkit/esp32_mqtt/secrets.h
```

Revisa si hay artefactos ya versionados:

```powershell
git ls-files | Select-String '/(bin|obj)/|\.dll$|\.pdb$'
```

Propuesta de commit (espera autorización antes de ejecutarla):

```powershell
git add .gitignore JadineriaLurin/firmware/esp32-uno-devkit JadineriaLurin/backend/ms-services/Dockerfile
git commit -m "Add ESP32+UNO firmware and fix ms-services Docker build"
```

Después decidimos qué otros cambios auditados se incluyen y recién entonces:

```powershell
git push origin main
```

---

## Punto de control 8 — Azure con Ubuntu Server 24.04

Faltan estos datos antes de tocar Azure:

- Subscription ID
- Resource group
- Región
- Tamaño de VM
- Usuario admin y clave SSH
- IP pública / DNS

Cuando estén:

1. Crear VM Ubuntu 24.04
   (`Canonical:0001-com-ubuntu-server-noble:24_04-lts:latest`).
2. SSH:

```bash
ssh azureuser@IP_PUBLICA
```

3. Instalar Docker:

```bash
sudo apt update
sudo apt install -y docker.io docker-compose-v2 git curl openssl
sudo systemctl enable --now docker
```

4. Clonar el repo, copiar `.env.example` a `.env` y cambiar:

```bash
VITE_API_GATEWAY_URL=http://IP_PUBLICA:5000
ALLOWED_ORIGINS=http://IP_PUBLICA:3000
CORS_ALLOWED_ORIGIN_0=http://IP_PUBLICA:3000
```

> El frontend se sirve en `:3000`, por lo que ese puerto debe aparecer en los
> orígenes CORS. `deploy-cloud.sh` valida esto antes de construir. Para el paso
> final en Azure con Ubuntu, ver `docs/azure-ubuntu-final-action.md`.

5. Abrir puertos (aún **sin** MQTT):

```bash
sudo ufw allow 22/tcp
sudo ufw allow 3000/tcp
sudo ufw allow 5000/tcp
sudo ufw --force enable
```

6. Levantar:

```bash
bash deploy-cloud.sh
```

7. Paso final (broker en Azure): configurar TLS 8883 + `allow_anonymous false` +
   `password_file` + ACL (CP-9 de la guía), abrir solo 8883 desde la IP de los
   ESP32, cambiar `MQTT_BROKER_IP`/`MQTT_BROKER_PORT` en `secrets.h` y regrabar
   el ESP32. El runbook está en `docs/azure-ubuntu-final-action.md`. `secrets.h`
   es local y está ignorado por Git: **no se copia al servidor**; se genera desde
   `secrets.example.h`.

> La guía completa con puntos de control está en `docs/azure-guia-paso-a-paso.md`.
> No dejar el broker anónimo público.

---

## Solución rápida de problemas

| Síntoma | Causa probable | Arreglo |
|---|---|---|
| El UNO no graba | Conversor conectado en pins 0/1 | Desconecta TX/RX, graba, vuelve a conectar |
| El UNO da error con `printf` | AVR no tiene `Serial.printf` ni `snprintf` | El sketch usa solo `Serial.print`/`LCD.print`; no reintroducir `printf` en el UNO (en el ESP32 sí es válido) |
| ESP32 no enciende | Falta su cable USB; el conversor no lo alimenta | Conectar ESP32 por USB y elegir su COM |
| No aparece `DATA,...` | FC-28 mal cableado o AOUT en otro pin | VCC 5V, GND común, AOUT → A1 |
| El porcentaje de humedad no coincide | Calibración `1023` seco / `247` húmedo no ajustada | Mira `DATA,<raw>,<pct>` en aire y en agua; ajusta `SOIL_DRY_RAW`/`SOIL_WET_RAW` en el UNO y en `secrets.example.h` |
| El relé hace clic pero la bomba no gira | El FC-28 lee ≥45 % y el cierre local se come la orden automática | Envía `origen: 'ManualUsuario'` en el payload MQTT; el UNO mostrará `origen=ManualUsuario` y respetará la duración. El cierre por humedad sigue activo solo para `AutomaticoIoT` |
| MQTT no conecta | IP del broker equivocada | `Test-NetConnection IP -Port 1883` y corrige `secrets.h` |
| Telemetría no aparece en `ms-iot` | JSON incompleto | El payload debe traer los 8 campos; revisa el monitor del ESP32 |
| Relé no apaga o arranca solo | Lógica del módulo | Este sketch usa **LOW enciende / HIGH apaga**. Si tu módulo es HIGH-enciende, invierte `RELE_ON`/`RELE_OFF` en el UNO |
| Se reinicia el ESP32 | Watchdog por falta de actividad | Revisa WiFi/MQTT; el watchdog es una red de seguridad |
| Las ruedas no responden | Tercera app publica en otro tópico o `direction` en minúsculas | Publica en `vivero/robot/ESP32-01/cmd`; el ESP32 normaliza la dirección |
| Llega `BLOQUEADO` siempre | HC-SR04 midiendo ≤ 20 cm (o cableado TRIG/ECHO invertido) | Revisa `TRIG=6`, `ECHO=7` y el monitor del ESP32 (`Estado robot publicado`) |
| LCD no muestra texto | Dirección I2C distinta | Cambia `0x27` por `0x3F` en `LiquidCrystal_I2C lcd(...)` |
| Motor gira al revés | Sentido del MX1508 | Invierte `ADVANCE`/`REVERSE` en `procesarComando()` del UNO |
| LED RGB con colores invertidos | Módulo de ánodo común | Invierte los `HIGH`/`LOW` en `actualizarLedRGB()` |

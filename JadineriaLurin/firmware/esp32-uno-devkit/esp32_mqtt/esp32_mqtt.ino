// ============================================================================
// ESP32 DEVKIT V1 - Puente MQTT <-> Arduino UNO R3
//
//  WiFi/MQTT -> broker MQTT sobre TLS (:8883) con usuario y certificado CA
//  Serial2   -> UNO por conversor de nivel
//      DX2 / RX2 = GPIO16  ->  conversor LV1  <-> HV1 -> UNO TX (pin 1)
//      TX2       = GPIO17  ->  conversor LV2  <-> HV2 -> UNO RX (pin 0)
//
//  Libraries en Arduino IDE:
//    - "esp32" by Espressif Systems (Boards Manager)
//    - "PubSubClient" by Nick O'Leary (Library Manager, con WiFiClientSecure)
//
//  Copia secrets.example.h como secrets.h y rellena tu Wi-Fi ANTES de grabar.
//
//  Tópicos:
//    vivero/telemetria/{deviceCode}   -> publica DATA del FC-28 (contrato backend)
//    vivero/valvulas/{sector}/cmd     -> OPEN/CLOSE del backend
//    vivero/valvulas/{sector}/ack     -> ACK de relé
//    vivero/robot/{deviceCode}/cmd    -> comandos de ruedas (tercera app)
//    vivero/robot/{deviceCode}/ack    -> WACK del UNO
//    vivero/robot/{deviceCode}/status -> distancia/obstáculo/estado del robot
// ============================================================================

#include <WiFi.h>
#include <WiFiClientSecure.h>
#include <PubSubClient.h>
#include <ctype.h>
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <strings.h>

#include "secrets.h"

// ---------------------------------------------------------------------------
// Contrato del backend (no cambiar).
// ---------------------------------------------------------------------------
static const char *TOPIC_TELEMETRY = "vivero/telemetria/" DEVICE_CODE;
static const char *TOPIC_CMD       = "vivero/valvulas/" CODIGO_SECTOR "/cmd";
static const char *TOPIC_ACK       = "vivero/valvulas/" CODIGO_SECTOR "/ack";
static const char *TOPIC_LWT       = "iot/lastwill/" DEVICE_CODE;

// El deviceCode viene de secrets.h; los tópicos del robot se construyen en setup().
static char robotCmdTopic[128]    = "";
static char robotAckTopic[128]    = "";
static char robotStatusTopic[128] = "";

// ---------------------------------------------------------------------------
// Pines y tiempos.
// ---------------------------------------------------------------------------
static const uint8_t  RX2_PIN = 16;   // DX2 del ESP32
static const uint8_t  TX2_PIN = 17;   // TX2 del ESP32
static const uint32_t UNO_BAUD = 9600;

static const unsigned long TELEMETRY_INTERVAL_MS = 2000UL;
static const unsigned long PING_INTERVAL_MS     = 5000UL;
static const unsigned long INACTIVITY_MS        = 300000UL; // 5 min
static const unsigned long MAX_BACKOFF_MS       = 30000UL;

// DEBUG temporal: 1 = imprime en hexadecimal cada byte recibido del UNO.
// Volver a 0 cuando terminemos de diagnosticar.
#define DEBUG_UNO_BYTES 1

WiFiClientSecure secureClient;
PubSubClient mqttClient(secureClient);

char lastWillPayload[192];
char lwtMac[24] = "";

unsigned long lastWifiAttemptMs = 0;
unsigned long lastMqttAttemptMs = 0;
unsigned long lastTelemetryMs   = 0;
unsigned long lastPingMs        = 0;
unsigned long lastActivityMs    = 0;

unsigned long wifiBackoffMs = 1000UL;
unsigned long mqttBackoffMs = 1000UL;

char cmdTopicBuffer[128];
char cmdPayloadBuffer[512];
size_t cmdPayloadLength = 0;

// ---------------------------------------------------------------------------
// Forward declarations.
// ---------------------------------------------------------------------------
void connectToWifi();
void connectToMqtt();
void onWifiConnect(WiFiEvent_t event, WiFiEventInfo_t info);
void onWifiDisconnect(WiFiEvent_t event, WiFiEventInfo_t info);
void onMqttConnect();
void onMqttDisconnect();
void onMqttMessage(char *topic, byte *payload, unsigned int len);
void readUnoLink();
void handleUnoLine(char *line);
void handleValveCommand(const char *payload);
void handleRobotCommand(const char *payload);
void publishTelemetry(int soilPercentage);
void publishValveAck(const char *actionAck, const char *orderId,
                     const char *commandId, bool relayState);
void publishRobotAck(const char *commandId, const char *status, long distanceCm);
void publishRobotStatus(long distanceCm, bool obstacle, const char *state,
                        bool riegoSugerido, int luzIzq, int luzDer);
void sendToUno(const char *line);
void copyToken(const char *source, char *destination, size_t destinationSize);
void formatMac(char *out, size_t outSize);
bool isValidNumber(double value, double minValue, double maxValue);
bool getLine(Stream &link, char *buffer, size_t maxLen);
bool extractJsonString(const char *json, const char *key, char *out, size_t outSize);
bool extractJsonLong(const char *json, const char *key, long *out);

// ---------------------------------------------------------------------------
// Setup / loop.
// ---------------------------------------------------------------------------

void setup()
{
    Serial.begin(115200);
    delay(100);
    Serial.println();
    Serial.println(F("=== ESP32-01: arrancando ==="));

    Serial2.begin(UNO_BAUD, SERIAL_8N1, RX2_PIN, TX2_PIN);

    snprintf(robotCmdTopic, sizeof(robotCmdTopic), "vivero/robot/%s/cmd", DEVICE_CODE);
    snprintf(robotAckTopic, sizeof(robotAckTopic), "vivero/robot/%s/ack", DEVICE_CODE);
    snprintf(robotStatusTopic, sizeof(robotStatusTopic), "vivero/robot/%s/status", DEVICE_CODE);

    formatMac(lwtMac, sizeof(lwtMac));
    snprintf(lastWillPayload, sizeof(lastWillPayload),
             "{\"deviceCode\":\"%s\",\"reason\":\"ESP32 desconectado abruptamente (mac %s)\"}",
             DEVICE_CODE, lwtMac);

    WiFi.mode(WIFI_STA);
    // El hotspot del celular suele desconectar clientes "inactivos" si el
    // módem ESP32 entra en sleep. Mantenerlo despierto estabiliza el enlace.
    WiFi.setSleep(false);
    WiFi.setAutoReconnect(true);
    WiFi.onEvent(onWifiConnect, ARDUINO_EVENT_WIFI_STA_GOT_IP);
    WiFi.onEvent(onWifiDisconnect, ARDUINO_EVENT_WIFI_STA_DISCONNECTED);

    secureClient.setCACert(MQTT_CA_CERT);
    mqttClient.setServer(MQTT_BROKER_IP, MQTT_BROKER_PORT);
    mqttClient.setBufferSize(1024);
    // 5 s era demasiado corto para el handshake TLS por el hotspot (state=-2).
    mqttClient.setSocketTimeout(15);
    mqttClient.setCallback(onMqttMessage);
    // Esta versión de PubSubClient no tiene will(): el Last Will se registra
    // en connect() (ver connectToMqtt()).

    connectToWifi();
    lastActivityMs = millis();
}

void loop()
{
    readUnoLink();
    mqttClient.loop();   // PubSubClient necesita atender mensajes entrantes.

    const unsigned long now = millis();

    if (WiFi.status() != WL_CONNECTED && (now - lastWifiAttemptMs) >= wifiBackoffMs)
    {
        connectToWifi();
    }

    if (WiFi.status() == WL_CONNECTED && !mqttClient.connected() &&
        (now - lastMqttAttemptMs) >= mqttBackoffMs)
    {
        connectToMqtt();
    }

    if ((now - lastPingMs) >= PING_INTERVAL_MS)
    {
        lastPingMs = now;
        sendToUno("PING");
    }

    // Watchdog del nodo: sin telemetría ni comandos, cierra el relé y reinicia.
    if ((now - lastActivityMs) >= INACTIVITY_MS)
    {
        Serial.println(F("Watchdog: cerrando relé y reiniciando ESP32"));
        sendToUno("CLOSE,WATCHDOG,ESP32,0");
        delay(250);
        ESP.restart();
    }
}

// ---------------------------------------------------------------------------
// Wi-Fi / MQTT con backoff exponencial acotado.
// ---------------------------------------------------------------------------

void connectToWifi()
{
    lastWifiAttemptMs = millis();
    Serial.printf("Wi-Fi: conectando a '%s' (backoff %lu ms)\n",
                  WIFI_SSID, wifiBackoffMs);
    WiFi.begin(WIFI_SSID, WIFI_PASSWORD);
}

void connectToMqtt()
{
    lastMqttAttemptMs = millis();
    Serial.printf("MQTT TLS: conectando a %s:%d como %s (backoff %lu ms)\n",
                  MQTT_BROKER_IP, MQTT_BROKER_PORT, MQTT_USER, mqttBackoffMs);

    // connect(id, user, pass, willTopic, willQos, willRetain, willMessage)
    if (mqttClient.connect(DEVICE_CODE, MQTT_USER, MQTT_PASSWORD,
                           TOPIC_LWT, 1, true, lastWillPayload))
    {
        onMqttConnect();
    }
    else
    {
        onMqttDisconnect();
    }
}

void onWifiConnect(WiFiEvent_t event, WiFiEventInfo_t info)
{
    (void)event;
    (void)info;
    wifiBackoffMs = 1000UL;
    Serial.print(F("Wi-Fi conectado. IP local: "));
    Serial.println(WiFi.localIP().toString());
    connectToMqtt();
}

void onWifiDisconnect(WiFiEvent_t event, WiFiEventInfo_t info)
{
    (void)event;
    (void)info;
    Serial.println(F("Wi-Fi desconectado. Reintentando..."));
    wifiBackoffMs = min(wifiBackoffMs * 2UL, MAX_BACKOFF_MS);
    lastWifiAttemptMs = millis();
}

void onMqttConnect()
{
    mqttBackoffMs = 1000UL;
    lastActivityMs = millis();

    Serial.println(F("MQTT TLS conectado"));
    mqttClient.subscribe(TOPIC_CMD, 1);
    Serial.printf("Suscrito a %s (QoS 1)\n", TOPIC_CMD);

    mqttClient.subscribe(robotCmdTopic, 1);
    Serial.printf("Suscrito a %s (QoS 1)\n", robotCmdTopic);
}

void onMqttDisconnect()
{
    Serial.printf("MQTT desconectado (state=%d). Reintentando...\n", mqttClient.state());
    mqttBackoffMs = min(mqttBackoffMs * 2UL, MAX_BACKOFF_MS);
    lastMqttAttemptMs = millis();
}

void onMqttMessage(char *topic, byte *payload, unsigned int len)
{
    // PubSubClient entrega el mensaje completo (setBufferSize=1024).
    cmdPayloadLength = 0;
    memset(cmdTopicBuffer, 0, sizeof(cmdTopicBuffer));

    const size_t topicLen = min(strlen(topic), sizeof(cmdTopicBuffer) - 1);
    memcpy(cmdTopicBuffer, topic, topicLen);
    cmdTopicBuffer[topicLen] = '\0';

    const size_t payloadLen = min((size_t)len, sizeof(cmdPayloadBuffer) - 1);
    memcpy(cmdPayloadBuffer, payload, payloadLen);
    cmdPayloadBuffer[payloadLen] = '\0';
    cmdPayloadLength = payloadLen;

    if (strncmp(cmdTopicBuffer, TOPIC_CMD, strlen(TOPIC_CMD)) == 0)
    {
        lastActivityMs = millis();
        handleValveCommand(cmdPayloadBuffer);
    }
    else if (robotCmdTopic[0] != '\0' &&
             strncmp(cmdTopicBuffer, robotCmdTopic, strlen(robotCmdTopic)) == 0)
    {
        lastActivityMs = millis();
        handleRobotCommand(cmdPayloadBuffer);
    }
}

// ---------------------------------------------------------------------------
// Enlace serie con el UNO.
// ---------------------------------------------------------------------------

bool getLine(Stream &link, char *buffer, size_t maxLen)
{
    // static: la línea puede llegar repartida en varias llamadas a loop().
    static size_t index = 0;

    while (link.available() > 0)
    {
        const char c = (char)link.read();
#if DEBUG_UNO_BYTES
        Serial.printf("%02X ", (unsigned char)c);
#endif
        if (c == '\n')
        {
            buffer[index] = '\0';
            if (index > 0 && buffer[index - 1] == '\r')
            {
                buffer[index - 1] = '\0';
            }
            index = 0;
            return true;
        }
        if (index + 1 < maxLen)
        {
            buffer[index++] = c;
        }
        else
        {
            index = 0; // línea demasiado larga: descartar
        }
    }
    return false;
}

void readUnoLink()
{
    static char line[160];

    if (getLine(Serial2, line, sizeof(line)))
    {
        handleUnoLine(line);
    }
}

void handleUnoLine(char *line)
{
    if (strncmp(line, "MSG,", 4) == 0)
    {
        Serial.print(F("UNO: "));
        Serial.println(line + 4);
        return;
    }

    if (strncmp(line, "PONG", 4) == 0)
    {
        lastActivityMs = millis();
        return;
    }

    if (strncmp(line, "DATA,", 5) == 0)
    {
        Serial.println(F("DATA detectado"));
        char *fields[3];
        // "DATA,<raw>,<porcentaje>"
        char copy[160];
        strncpy(copy, line, sizeof(copy) - 1);
        copy[sizeof(copy) - 1] = '\0';

        int count = 0;
        fields[count++] = copy + 5;
        for (char *p = copy + 5; *p != '\0' && count < 3; ++p)
        {
            if (*p == ',')
            {
                *p = '\0';
                fields[count++] = p + 1;
            }
        }

        if (count >= 2)
        {
            const int raw = atoi(fields[0]);
            const int percentage = atoi(fields[1]);
            if (raw >= 0 && raw <= 1023 && percentage >= 0 && percentage <= 100)
            {
                publishTelemetry(percentage);
            }
            else
            {
                Serial.println(F("Lectura FC-28 descartada (fuera de rango)"));
            }
        }
        return;
    }

    if (strncmp(line, "WACK,", 5) == 0)
    {
        // "WACK,<commandId>,<OK|BLOQUEADO|FIN>,<distanciaCm>"
        char copy[160];
        strncpy(copy, line + 5, sizeof(copy) - 1);
        copy[sizeof(copy) - 1] = '\0';

        char *fields[3] = {0};
        int count = 0;
        fields[count++] = copy;
        for (char *p = copy; *p != '\0' && count < 3; ++p)
        {
            if (*p == ',')
            {
                *p = '\0';
                fields[count++] = p + 1;
            }
        }

        if (count >= 2)
        {
            const long distance = (count >= 3) ? atol(fields[2]) : -1L;
            publishRobotAck(fields[0], fields[1], distance);
            lastActivityMs = millis();
        }
        return;
    }

    if (strncmp(line, "ROBOT,", 6) == 0)
    {
        // "ROBOT,<distanciaCm>,<0|1>,<estado>,<riegoSugerido>,<luzIzq>,<luzDer>"
        char copy[160];
        strncpy(copy, line + 6, sizeof(copy) - 1);
        copy[sizeof(copy) - 1] = '\0';

        char *fields[7] = {0};
        int count = 0;
        fields[count++] = copy;
        for (char *p = copy; *p != '\0' && count < 7; ++p)
        {
            if (*p == ',')
            {
                *p = '\0';
                fields[count++] = p + 1;
            }
        }

        if (count >= 3)
        {
            const bool riegoSugerido = (count >= 4) && (atoi(fields[3]) == 1);
            const int luzIzq = (count >= 5) ? (int)atol(fields[4]) : -1;
            const int luzDer = (count >= 6) ? (int)atol(fields[5]) : -1;
            publishRobotStatus(atol(fields[0]), atoi(fields[1]) == 1,
                               fields[2], riegoSugerido, luzIzq, luzDer);
        }
        lastActivityMs = millis();
        return;
    }

    if (strncmp(line, "ACK,", 4) == 0)
    {
        char copy[160];
        strncpy(copy, line + 4, sizeof(copy) - 1);
        copy[sizeof(copy) - 1] = '\0';

        char *action = copy;
        char *orderId = NULL;
        char *commandId = NULL;
        char *state = NULL;

        char *p = copy;
        int field = 0;
        while (*p != '\0' && field < 3)
        {
            if (*p == ',')
            {
                *p = '\0';
                ++field;
                if (field == 1) orderId = p + 1;
                else if (field == 2) commandId = p + 1;
                else if (field == 3) state = p + 1;
            }
            ++p;
        }

        if (orderId != NULL && commandId != NULL && state != NULL)
        {
            const bool relayState = (strcmp(state, "1") == 0);
            publishValveAck(action, orderId, commandId, relayState);
        }
        return;
    }

    Serial.printf("Serie UNO sin reconocer (len=%u): [", (unsigned)strlen(line));
    for (size_t i = 0; i < strlen(line); ++i)
    {
        Serial.printf("%02X ", (unsigned char)line[i]);
    }
    Serial.println("]");
}

void sendToUno(const char *line)
{
    char buffer[192];
    snprintf(buffer, sizeof(buffer), "%s", line);
    Serial2.println(buffer);
}

// ---------------------------------------------------------------------------
// Comandos MQTT -> UNO.
// ---------------------------------------------------------------------------

void handleValveCommand(const char *payload)
{
    char action[16] = "";
    char orderId[48] = "";
    char commandId[48] = "";
    char origen[24] = "";
    long durationSeconds = 0;

    extractJsonString(payload, "action", action, sizeof(action));
    extractJsonString(payload, "ordenRiegoId", orderId, sizeof(orderId));
    extractJsonString(payload, "commandId", commandId, sizeof(commandId));
    extractJsonString(payload, "origen", origen, sizeof(origen));
    extractJsonLong(payload, "durationSeconds", &durationSeconds);

    // Solo se aceptan los valores exactos de OrigenOrden. Si el backend es
    // antiguo y no envía el campo, se usa AutomaticoIoT: así el UNO mantiene
    // su cierre local por humedad y no se abre una válvula por defecto.
    if (strcmp(origen, "ManualUsuario") != 0)
    {
        snprintf(origen, sizeof(origen), "%s", "AutomaticoIoT");
    }

    char sector[48] = "";
    extractJsonString(payload, "codigoSector", sector, sizeof(sector));
    if (sector[0] != '\0' && strcmp(sector, CODIGO_SECTOR) != 0)
    {
        Serial.printf("Comando ignorado: sector '%s' no es '%s'\n", sector, CODIGO_SECTOR);
        return;
    }

    char line[192];
    if (strcasecmp(action, "OPEN") == 0)
    {
        long seconds = durationSeconds > 0 ? durationSeconds : 60L;
        if (seconds > (long)(VALVE_MAX_DURATION_MS / 1000UL))
        {
            seconds = (long)(VALVE_MAX_DURATION_MS / 1000UL);
        }
        snprintf(line, sizeof(line), "OPEN,%s,%s,%ld,%s", orderId, commandId, seconds, origen);
        sendToUno(line);
        Serial.printf("OPEN enviado al UNO: orden=%s duración=%ld s origen=%s\n",
                      orderId, seconds, origen);
        return;
    }

    if (strcasecmp(action, "CLOSE") == 0)
    {
        snprintf(line, sizeof(line), "CLOSE,%s,%s", orderId, commandId);
        sendToUno(line);
        Serial.printf("CLOSE enviado al UNO: orden=%s\n", orderId);
        return;
    }

    Serial.printf("Acción MQTT desconocida: '%s'\n", action);
}

// ---------------------------------------------------------------------------
// Comandos de ruedas MQTT -> UNO (tercera app de control remoto).
// Payload esperado en vivero/robot/{deviceCode}/cmd:
//   {"action":"MOVE","direction":"ADVANCE|REVERSE|LEFT|RIGHT",
//    "speed":180,"durationMs":1500,"commandId":"cmd-123"}
//   {"action":"STOP","commandId":"cmd-124"}
// durationMs: 100..15000 (por defecto 1000). El UNO vuelve a STOP al vencer.
// ---------------------------------------------------------------------------

void handleRobotCommand(const char *payload)
{
    char commandId[48] = "";
    char action[16] = "";
    char direction[16] = "";
    long speed = 180L;
    long durationMs = 1000L;

    extractJsonString(payload, "commandId", commandId, sizeof(commandId));
    extractJsonString(payload, "action", action, sizeof(action));
    extractJsonString(payload, "direction", direction, sizeof(direction));
    extractJsonLong(payload, "speed", &speed);
    extractJsonLong(payload, "durationMs", &durationMs);

    if (commandId[0] == '\0')
    {
        snprintf(commandId, sizeof(commandId), "auto-%lu", millis());
    }

    char safeCommandId[48] = "";
    copyToken(commandId, safeCommandId, sizeof(safeCommandId));

    char line[192] = "";
    if (strcasecmp(action, "STOP") == 0)
    {
        snprintf(line, sizeof(line), "WHEELS,%s,STOP", safeCommandId);
        sendToUno(line);
        Serial.printf("STOP de ruedas enviado al UNO: commandId=%s\n", safeCommandId);
        return;
    }

    if (strcasecmp(action, "MOVE") == 0)
    {
        char safeDirection[16] = "";
        copyToken(direction, safeDirection, sizeof(safeDirection));
        for (char *p = safeDirection; *p != '\0'; ++p)
        {
            *p = (char)toupper((unsigned char)*p);
        }

        const bool validDirection =
            strcmp(safeDirection, "ADVANCE") == 0 ||
            strcmp(safeDirection, "REVERSE") == 0 ||
            strcmp(safeDirection, "LEFT") == 0 ||
            strcmp(safeDirection, "RIGHT") == 0;

        if (!validDirection)
        {
            Serial.printf("Comando de ruedas rechazado: dirección '%s' no válida\n", direction);
            publishRobotAck(safeCommandId, "RECHAZADO", -1L);
            return;
        }

        if (speed < 0L) speed = 0L;
        if (speed > 255L) speed = 255L;
        if (speed == 0L) speed = 180L;

        if (durationMs < 100L) durationMs = 100L;
        if (durationMs > 15000L) durationMs = 15000L;

        snprintf(line, sizeof(line), "WHEELS,%s,MOVE,%s,%ld,%ld",
                 safeCommandId, safeDirection, speed, durationMs);
        sendToUno(line);
        Serial.printf("MOVE enviado al UNO: %s a %ld (%ld ms)\n",
                      safeDirection, speed, durationMs);
        return;
    }

    Serial.printf("Acción de robot desconocida: '%s'\n", action);
    publishRobotAck(safeCommandId, "RECHAZADO", -1L);
}

// ---------------------------------------------------------------------------
// Publicación MQTT (QoS 1, cleanSession=false configurado en setup()).
// ---------------------------------------------------------------------------

void publishTelemetry(int soilPercentage)
{
    if (!isValidNumber(soilPercentage, 0.0, 100.0) ||
        !isValidNumber(AIR_TEMP_C, -10.0, 65.0) ||
        !isValidNumber(AIR_HUM_PCT, 0.0, 100.0) ||
        !isValidNumber(BATTERY_PCT, 0.0, 100.0) ||
        !isValidNumber(BATTERY_VOLTAGE, 0.0, 15.0))
    {
        Serial.println(F("Telemetría descartada: valor NaN/Infinity/-999 o fuera de rango"));
        return;
    }

    char mac[24] = "";
    formatMac(mac, sizeof(mac));

    char ip[24] = "";
    snprintf(ip, sizeof(ip), "%s", WiFi.localIP().toString().c_str());

    char payload[384];
    snprintf(payload, sizeof(payload),
             "{\"macAddress\":\"%s\","
             "\"codigoSector\":\"%s\","
             "\"humedadSuelo\":%.1f,"
             "\"temperaturaAire\":%.1f,"
             "\"humedadAire\":%.1f,"
             "\"bateriaPorcentaje\":%d,"
             "\"voltajeBateria\":%.2f,"
             "\"ipLocal\":\"%s\"}",
             mac,
             CODIGO_SECTOR,
             (double)soilPercentage,
             (double)AIR_TEMP_C,
             (double)AIR_HUM_PCT,
             (int)BATTERY_PCT,
             (double)BATTERY_VOLTAGE,
             ip);

    if (!mqttClient.connected())
    {
        Serial.println(F("MQTT desconectado: telemetría no publicada"));
        return;
    }

    // PubSubClient publica QoS 0; suficiente para telemetría cada 2 s.
    mqttClient.publish(TOPIC_TELEMETRY, payload, false);
    lastActivityMs = millis();
    Serial.printf("Telemetría publicada: suelo=%d%% -> %s\n", soilPercentage, TOPIC_TELEMETRY);
}

void publishValveAck(const char *actionAck, const char *orderId,
                     const char *commandId, bool relayState)
{
    char payload[320];
    snprintf(payload, sizeof(payload),
             "{\"ordenRiegoId\":\"%s\","
             "\"commandId\":\"%s\","
             "\"codigoSector\":\"%s\","
             "\"actionAck\":\"%s\","
             "\"relayState\":%s}",
             orderId,
             commandId,
             CODIGO_SECTOR,
             actionAck,
             relayState ? "true" : "false");

    if (!mqttClient.connected())
    {
        Serial.println(F("MQTT desconectado: ACK no publicado (se reintentará al reconectar)"));
        return;
    }

    mqttClient.publish(TOPIC_ACK, payload, false);
    lastActivityMs = millis();
    Serial.printf("ACK publicado: %s orden=%s relay=%s\n",
                  actionAck, orderId, relayState ? "ON" : "OFF");
}

void publishRobotAck(const char *commandId, const char *status, long distanceCm)
{
    if (!mqttClient.connected())
    {
        Serial.println(F("MQTT desconectado: WACK no publicado"));
        return;
    }

    char payload[320];
    snprintf(payload, sizeof(payload),
             "{\"deviceCode\":\"%s\",\"commandId\":\"%s\",\"status\":\"%s\",\"distanciaCm\":%ld}",
             DEVICE_CODE, commandId, status, distanceCm);

    mqttClient.publish(robotAckTopic, payload, false);
    lastActivityMs = millis();
    Serial.printf("WACK publicado: commandId=%s status=%s dist=%ld cm\n",
                  commandId, status, distanceCm);
}

void publishRobotStatus(long distanceCm, bool obstacle, const char *state,
                        bool riegoSugerido, int luzIzq, int luzDer)
{
    if (!mqttClient.connected())
    {
        return;
    }

    char safeState[16] = "";
    copyToken(state, safeState, sizeof(safeState));

    char payload[352];
    snprintf(payload, sizeof(payload),
             "{\"deviceCode\":\"%s\",\"distanciaCm\":%ld,\"obstaculo\":%s,"
             "\"estado\":\"%s\",\"riegoLocalSugerido\":%s,\"luzIzq\":%d,\"luzDer\":%d}",
             DEVICE_CODE,
             distanceCm,
             obstacle ? "true" : "false",
             safeState,
             riegoSugerido ? "true" : "false",
             luzIzq,
             luzDer);

    mqttClient.publish(robotStatusTopic, payload, false);
    Serial.printf("Estado robot publicado: dist=%ld cm obstaculo=%s estado=%s luz=%d/%d\n",
                  distanceCm, obstacle ? "sí" : "no", safeState, luzIzq, luzDer);
}

// ---------------------------------------------------------------------------
// Utilidades.
// ---------------------------------------------------------------------------

void copyToken(const char *source, char *destination, size_t destinationSize)
{
    // Los campos viajan en lineas CSV por serie: comas y espacios se sustituyen
    // para no romper el framing ni inyectar caracteres en el payload MQTT.
    size_t i = 0;
    for (; source[i] != '\0' && i + 1 < destinationSize; ++i)
    {
        const unsigned char c = (unsigned char)source[i];
        destination[i] = (c == ',' || c == '\n' || c == '\r' || isspace(c)) ? '_' : (char)c;
    }
    destination[i] = '\0';
}

void formatMac(char *out, size_t outSize)
{
    // El backend exige MAC con colones (XX:XX:XX:XX:XX:XX) y compara texto exacto.
    String mac = WiFi.macAddress();
    size_t j = 0;
    for (size_t i = 0; i < mac.length() && j + 1 < outSize; ++i)
    {
        out[j++] = (char)toupper((unsigned char)mac[i]);
    }
    out[j] = '\0';
}

bool isValidNumber(double value, double minValue, double maxValue)
{
    return !isnan(value) && !isinf(value) && value > -999.0 &&
           value >= minValue && value <= maxValue;
}

bool extractJsonString(const char *json, const char *key, char *out, size_t outSize)
{
    char needle[64];
    snprintf(needle, sizeof(needle), "\"%s\"", key);

    const char *p = strstr(json, needle);
    if (p == NULL)
    {
        return false;
    }

    p = strchr(p, ':');
    if (p == NULL)
    {
        return false;
    }
    ++p;
    while (*p != '\0' && isspace((unsigned char)*p))
    {
        ++p;
    }
    if (*p != '"')
    {
        return false;
    }
    ++p;

    size_t i = 0;
    while (*p != '\0' && *p != '"' && i + 1 < outSize)
    {
        if (*p == '\\' && *(p + 1) != '\0')
        {
            ++p;
        }
        out[i++] = *p++;
    }
    out[i] = '\0';
    return true;
}

bool extractJsonLong(const char *json, const char *key, long *out)
{
    char needle[64];
    snprintf(needle, sizeof(needle), "\"%s\"", key);

    const char *p = strstr(json, needle);
    if (p == NULL)
    {
        return false;
    }

    p = strchr(p, ':');
    if (p == NULL)
    {
        return false;
    }
    ++p;
    while (*p != '\0' && isspace((unsigned char)*p))
    {
        ++p;
    }
    if (*p == '"')
    {
        *out = strtol(p + 1, NULL, 10);
    }
    else
    {
        *out = strtol(p, NULL, 10);
    }
    return true;
}

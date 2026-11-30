#ifndef SECRETS_H
#define SECRETS_H

// ============================================================================
// COSAS QUE DEBES EDITAR TÚ (nunca subir secrets.h a GitHub)
// Copia este archivo como secrets.h en la misma carpeta del sketch ESP32.
// ============================================================================

#define WIFI_SSID        "TU_NOMBRE_DE_WIFI"
#define WIFI_PASSWORD    "TU_CONTRASENA_DE_WIFI"

// Broker MQTT alcanzable por el ESP32.
//  - Azure: IP pública o DNS de la VM, puerto 8883 con TLS (CP-9 de la guía).
//  - El puerto 1883 NO está publicado: es solo interno para los microservicios.
// No dejes estos placeholders. Copia este archivo como secrets.h (ignorado por Git).
#define MQTT_BROKER_IP   "TU_IP_O_DOMINIO_BROKER"
#define MQTT_BROKER_PORT 8883
#define MQTT_USER        "esp32"
#define MQTT_PASSWORD    "TU_CLAVE_ESP32"

// Certificado CA generado en la VM (contenido de ca.crt). Si conectas por IP,
// el certificado del broker debe tener subjectAltName=IP:<esa IP>.
#define MQTT_CA_CERT \
    "-----BEGIN CERTIFICATE-----\n" \
    "PEGA_AQUI_EL_CONTENIDO_DE_ca.crt\n" \
    "-----END CERTIFICATE-----\n"

// Identidad del nodo (contrato del backend).
#define DEVICE_CODE      "ESP32-01"
#define CODIGO_SECTOR    "SEC-01"

// ============================================================================
// FC-28: calibración medida por el usuario con su módulo real.
// El UNO promedia 5 lecturas y usa ESTOS MISMOS valores
// (SOIL_DRY_RAW/SOIL_WET_RAW de uno_relay_fc28.ino):
// si recalibras, cambia los dos archivos.
// ============================================================================
#define SOIL_DRY_RAW     1023  // medido en aire seco
#define SOIL_WET_RAW     247   // medido con el sustrato húmedo

// ============================================================================
// NO TENEMOS DHT22 NI SENSOR DE BATERÍA.
// El backend exige estos campos, así que son VALORES DE REFERENCIA explícitos,
// NO mediciones reales. Están marcados así también en el README.
// ============================================================================
#define AIR_TEMP_C       23.0    // °C de referencia (sin sensor)
#define AIR_HUM_PCT      60.0    // % de referencia (sin sensor)
#define BATTERY_PCT      100     // alimentado por USB (sin sensor)
#define BATTERY_VOLTAGE  5.00    // V de referencia (sin sensor)

// Cierre físico local: 15 min por defecto, según el contrato.
#define VALVE_MAX_DURATION_MS 900000UL

#endif

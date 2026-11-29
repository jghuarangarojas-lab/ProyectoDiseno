#ifndef SECRETS_H
#define SECRETS_H

// ============================================================================
// COSAS QUE DEBES EDITAR TÚ (nunca subir secrets.h a GitHub)
// Copia este archivo como secrets.h en la misma carpeta del sketch ESP32.
// ============================================================================

#define WIFI_SSID        "TU_NOMBRE_DE_WIFI"
#define WIFI_PASSWORD    "TU_CONTRASENA_DE_WIFI"

// Broker MQTT alcanzable por el ESP32.
//  - Local/Docker Desktop: IP LAN del PC (por ejemplo 192.168.100.31).
//  - Azure con Fedora: IP pública o DNS de la VM (paso final del despliegue,
//    ver docs/azure-fedora-final-action.md). No dejes este placeholder.
#define MQTT_BROKER_IP   "TU_IP_O_DOMINIO_BROKER"
#define MQTT_BROKER_PORT 1883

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

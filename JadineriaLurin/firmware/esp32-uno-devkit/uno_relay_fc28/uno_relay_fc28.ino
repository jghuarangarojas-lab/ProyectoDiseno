// ============================================================================
// ARDUINO UNO R3 - Firmware del robot (LOGICA ORIGINAL + telemetria)
//
// Se conserva la logica del sketch original:
//   - FC-28 con histeresis 30% / 45%: se conserva el CIERRE local al >=45%
//     SOLO para riegos AutomaticoIoT. Una orden ManualUsuario riega aunque
//     el FC-28 lea 100 %. La APERTURA sigue siendo solo por OPEN del backend
//     para no burlar la gracia de 5 min tras una detencion manual.
//   - Navegacion fototactica con LDR en A2/A3 y evasion HC-SR04.
//   - LCD I2C, buzzer y LED RGB.
// Se añade:
//   - Enlace serie con el ESP32 con DATA/ROBOT/ACK/WACK y comandos WHEELS
//     de la tercera app (prioridad temporal; al expirar vuelve la logica LDR).
//
// Enlace serie 9600 baudios con el ESP32 (conversion de nivel):
//   ESP32 -> UNO:
//     PING
//     OPEN,<ordenRiegoId>,<commandId>,<segundos>,<origen>
//       origen = ManualUsuario | AutomaticoIoT (opcional; por defecto AutomaticoIoT)
//     CLOSE,<ordenRiegoId>,<commandId>
//     WHEELS,<commandId>,MOVE,<ADVANCE|REVERSE|LEFT|RIGHT>,<velocidad>,<ms>
//     WHEELS,<commandId>,STOP
//   UNO -> ESP32:
//     MSG,<texto> / PONG
//     DATA,<raw>,<porcentaje>
//     ROBOT,<distancia>,<0|1>,<estado>,<riegoSugerido>,<luzIzq>,<luzDer>
//     ACK,<OPENED|CLOSED>,<orden>,<command>,<1|0>
//     WACK,<commandId>,<OK|BLOQUEADO|FIN>,<distanciaCm>
//
// Libreria Arduino IDE: LiquidCrystal_I2C. LCD 0x27 (probar 0x3F si falla).
// ============================================================================

#include <Wire.h>
#include <LiquidCrystal_I2C.h>

LiquidCrystal_I2C lcd(0x27, 16, 2);

// --- PINES (idénticos al cableado original) ---------------------------------
// Driver MX1508. El pin NO-PWM fija la direccion y el pin PWM regula velocidad:
//   adelante = IN fijo HIGH + PWM (255 - velocidad)
//   atras    = IN fijo LOW  + PWM (velocidad)
// Con velocidad=255 se reproduce exactamente el sentido del sketch original.
static const uint8_t MOTOR_IZQ_DIR_PIN  = 2;   // IN3
static const uint8_t MOTOR_IZQ_PWM_PIN  = 3;   // IN4 (PWM)
static const uint8_t MOTOR_DER_DIR_PIN  = 4;   // IN2
static const uint8_t MOTOR_DER_PWM_PIN  = 5;   // IN1 (PWM)

static const uint8_t TRIG_PIN           = 6;
static const uint8_t ECHO_PIN           = 7;
static const uint8_t RELE_BOMBA_PIN     = 8;   // Modulo inverso verificado
static const int    RELE_ON             = LOW;  // LOW  enciende la bomba
static const int    RELE_OFF            = HIGH; // HIGH apaga la bomba
static const uint8_t BUZZER_PIN         = 9;
static const uint8_t LED_R_PIN          = 10;
static const uint8_t LED_G_PIN          = 11;
static const uint8_t LED_B_PIN          = 12;

static const uint8_t HUMEDAD_PIN        = A1;
static const uint8_t LDR_IZQ_PIN        = A2;  // sensores de luz originales
static const uint8_t LDR_DER_PIN        = A3;

// --- PARAMETROS CALIBRADOS DEL ROBOT (originales) ----------------------------
static const int UMBRAL_HUMEDAD_MIN  = 30;   // histeresis: sugerir riego < 30%
static const int UMBRAL_HUMEDAD_MAX  = 45;   // histeresis: dejar de sugerir >= 45%
static const int DISTANCIA_OBSTACULO  = 20;  // cm
static const int TOLERANCIA_LUZ       = 60;
static const int LUZ_MINIMA_BUSQUEDA  = 250;

// Misma calibracion que secrets.example.h. Si se recalibra, cambiar ambos.
// Valores medidos por el usuario: 1023 en aire seco, 247 con sustrato húmedo.
static const int SOIL_DRY_RAW = 1023;
static const int SOIL_WET_RAW = 247;

static const int VELOCIDAD_AUTONOMA = 180;
static const unsigned long INTERVALO_IOT_MS      = 2000UL;
static const unsigned long INTERVALO_LOOP_MS     = 20UL;
static const unsigned long INTERVALO_LCD_MS      = 200UL;
static const unsigned long VALVE_MAX_MS          = 900000UL; // 15 min fail-safe
static const unsigned long DURACION_RUEDA_MAX_MS = 15000UL;
static const unsigned long DURACION_RUEDA_DEF_MS = 1000UL;
static const unsigned long LINK_WATCHDOG_MS      = 15000UL;
static const unsigned long BEEP_HALF_PERIOD_MS   = 1UL;

// --- ESTADO ----------------------------------------------------------------
bool regando = false;
unsigned long valveUntilMs = 0;
char ordenActiva[40] = "";
char commandIdValvula[40] = "";

// Origen de la orden activa. Solo ManualUsuario ignora el cierre local por
// humedad; AutomaticoIoT (o un OPEN sin origen) lo respeta.
bool ordenEsManual = false;

// Estado del riego local original: se calcula y se informa en telemetria/LCD.
// El cierre fisico por humedad se gestiona mas abajo solo para ordenes automaticas.
bool riegoLocalSugerido = false;

// Mando remoto de la tercera app: tiene prioridad mientras dura.
bool mandoRemotoActivo = false;
unsigned long ruedasUntilMs = 0;
char ultimoWheelsId[40] = "";

// Maquina de evasión del HC-SR04 (equivalente a los delays del original).
uint8_t evasionFase = 0; // 0=inactiva, 1=espera 200 ms, 2=giro 400 ms
unsigned long evasionMs = 0;

int humedadActual = 0;
int rawActual = 0;
long ultimaDistanciaCm = 999;
bool obstaculo = false;
int luzIzq = 0;
int luzDer = 0;
char estadoMov[16] = "QUIETO";

unsigned long ultimoPingMs = 0;
unsigned long ultimoLoopMs = 0;
unsigned long ultimoEnvioIoT = 0;
unsigned long beepUntilMs = 0;
unsigned long beepToggleMs = 0;
bool beepState = false;

// --- PROTOTIPOS ------------------------------------------------------------
void leerComandosESP32();
void procesarComando(char *linea);
void publicarTelemetria();
int leerHumedadPorcentaje(int *rawOut);
long medirDistancia();
void gestionarValvula();
void gestionarRuedas();
void gestionarMovimiento(long distancia, int luzI, int luzD);
void actualizarObstaculo(long distanciaCm);
void avanzar();
void girarIzquierda();
void girarDerecha();
void detenerMotores();
void abrirValvula(const char *orden, const char *commandId, unsigned long ms, bool manual);
void cerrarValvula(const char *orden, const char *commandId, bool enviarAck);
void enviarAck(const char *accion, const char *orden, const char *commandId, bool relayState);
void enviarWack(const char *commandId, const char *estado, long distanciaCm);
void fijarEstado(const char *nuevo);
void copiarToken(const char *origen, char *destino, size_t tamano);
int dividirCsv(char *texto, char *campos[], int maxCampos);
bool direccionValida(const char *direccion);
void activarBeep(unsigned long duracionMs);
void actualizarBuzzer();
void actualizarHMI();
void actualizarLedRGB();
bool parpadeoRemoto();
bool getLine(Stream &enlace, char *buffer, size_t maxLen);

// ===========================================================================
// Setup / loop
// ===========================================================================
void setup()
{
  Serial.begin(9600); // UART con el ESP32 via conversor logico

  pinMode(MOTOR_IZQ_DIR_PIN, OUTPUT);
  pinMode(MOTOR_IZQ_PWM_PIN, OUTPUT);
  pinMode(MOTOR_DER_DIR_PIN, OUTPUT);
  pinMode(MOTOR_DER_PWM_PIN, OUTPUT);
  pinMode(TRIG_PIN, OUTPUT);
  pinMode(ECHO_PIN, INPUT);
  pinMode(RELE_BOMBA_PIN, OUTPUT);
  pinMode(BUZZER_PIN, OUTPUT);
  pinMode(LED_R_PIN, OUTPUT);
  pinMode(LED_G_PIN, OUTPUT);
  pinMode(LED_B_PIN, OUTPUT);

  // Estado seguro: valvula cerrada, motores parados, zumbador apagado.
  // MODULO INVERSO: HIGH apaga. LOW era "apagado" en el sketch anterior y
  // por eso la bomba arrancaba sola al alimentar el UNO.
  digitalWrite(RELE_BOMBA_PIN, RELE_OFF);
  detenerMotores();
  digitalWrite(BUZZER_PIN, LOW);
  actualizarLedRGB();

  lcd.init();
  lcd.backlight();
  lcd.setCursor(0, 0);
  lcd.print("Maceta Robotica");
  lcd.setCursor(0, 1);
  lcd.print("Sistema Listo");
  delay(1200);
  lcd.clear();

  ultimoPingMs = millis();
  Serial.println(F("MSG,UNO listo: LDR + HC-SR04 + telemetria"));
  Serial.print(F("MSG,calibracion FC-28 seco="));
  Serial.print(SOIL_DRY_RAW);
  Serial.print(F(" humedo="));
  Serial.println(SOIL_WET_RAW);
}

void loop()
{
  const unsigned long ahora = millis();
  if (ahora - ultimoLoopMs < INTERVALO_LOOP_MS)
  {
    actualizarBuzzer();
    return;
  }
  ultimoLoopMs = ahora;

  leerComandosESP32();

  humedadActual = leerHumedadPorcentaje(&rawActual);
  // Histeresis original: solo cambia el estado sugerido, nunca el relé.
  if (humedadActual < UMBRAL_HUMEDAD_MIN) riegoLocalSugerido = true;
  else if (humedadActual >= UMBRAL_HUMEDAD_MAX) riegoLocalSugerido = false;

  // Cierre local SOLO para riegos automaticos. La orden manual ganó la
  // decision de negocio: si el usuario envia OPEN se riega durante toda la
  // duracion aunque el FC-28 lea 100 %. La apertura NO vuelve a ser local
  // (<30%) para no burlar el cooldown de 5 min.
  if (regando && !ordenEsManual && humedadActual >= UMBRAL_HUMEDAD_MAX)
  {
    cerrarValvula(ordenActiva, commandIdValvula, true);
  }

  ultimaDistanciaCm = medirDistancia();
  luzIzq = analogRead(LDR_IZQ_PIN);
  luzDer = analogRead(LDR_DER_PIN);

  actualizarObstaculo(ultimaDistanciaCm);
  gestionarValvula();
  gestionarRuedas();

  if (regando)
  {
    // Logica original: mientras riega, el robot no se mueve.
    detenerMotores();
    if (mandoRemotoActivo)
    {
      mandoRemotoActivo = false;
      enviarWack(ultimoWheelsId, "FIN", ultimaDistanciaCm);
    }
    evasionFase = 0;
    fijarEstado("REGANDO");
  }
  else if (mandoRemotoActivo)
  {
    fijarEstado("REMOTO"); // la app manda hasta STOP o vencimiento
  }
  else
  {
    gestionarMovimiento(ultimaDistanciaCm, luzIzq, luzDer); // LDR + evasión
  }

  if (ahora - ultimoPingMs >= LINK_WATCHDOG_MS)
  {
    cerrarValvula(ordenActiva, commandIdValvula, true);
    detenerMotores();
    mandoRemotoActivo = false;
    evasionFase = 0;
    Serial.println(F("MSG,watchdog de enlace: todo a seguro"));
    ultimoPingMs = ahora;
  }

  actualizarHMI();
  actualizarLedRGB();
  actualizarBuzzer();

  if (ahora - ultimoEnvioIoT >= INTERVALO_IOT_MS)
  {
    publicarTelemetria();
    ultimoEnvioIoT = ahora;
  }
}

// ===========================================================================
// Enlace serie
// ===========================================================================
bool getLine(Stream &enlace, char *buffer, size_t maxLen)
{
  static size_t indice = 0;

  while (enlace.available() > 0)
  {
    const char c = (char)enlace.read();
    if (c == '\n')
    {
      buffer[indice] = '\0';
      if (indice > 0 && buffer[indice - 1] == '\r')
      {
        buffer[indice - 1] = '\0';
      }
      indice = 0;
      return true;
    }
    if (indice + 1 < maxLen)
    {
      buffer[indice++] = c;
    }
    else
    {
      indice = 0;
    }
  }
  return false;
}

void leerComandosESP32()
{
  static char linea[160];
  while (getLine(Serial, linea, sizeof(linea)))
  {
    procesarComando(linea);
  }
}

int dividirCsv(char *texto, char *campos[], int maxCampos)
{
  int count = 0;
  campos[count++] = texto;
  for (char *p = texto; *p != '\0' && count < maxCampos; ++p)
  {
    if (*p == ',')
    {
      *p = '\0';
      campos[count++] = p + 1;
    }
  }
  return count;
}

void copiarToken(const char *origen, char *destino, size_t tamano)
{
  size_t i = 0;
  for (; origen[i] != '\0' && i + 1 < tamano; ++i)
  {
    destino[i] = origen[i];
  }
  destino[i] = '\0';
}

void fijarEstado(const char *nuevo)
{
  copiarToken(nuevo, estadoMov, sizeof(estadoMov));
}

bool direccionValida(const char *direccion)
{
  return strcmp(direccion, "ADVANCE") == 0 ||
         strcmp(direccion, "REVERSE") == 0 ||
         strcmp(direccion, "LEFT") == 0 ||
         strcmp(direccion, "RIGHT") == 0;
}

void procesarComando(char *linea)
{
  char *campos[7] = {0};
  const int n = dividirCsv(linea, campos, 7);

  if (strcmp(linea, "PING") == 0)
  {
    ultimoPingMs = millis();
    Serial.println(F("PONG"));
    return;
  }

  if (n >= 4 && strcmp(campos[0], "OPEN") == 0)
  {
    long segundos = atol(campos[3]);
    if (segundos <= 0) segundos = 60;
    if ((unsigned long)segundos > VALVE_MAX_MS / 1000UL)
    {
      segundos = (long)(VALVE_MAX_MS / 1000UL);
    }
    // El quinto campo es opcional para mantener compatibilidad con versiones
    // anteriores del ESP32/backend: sin origen se trata como AutomaticoIoT.
    const bool manual = (n >= 5 && strcmp(campos[4], "ManualUsuario") == 0);
    abrirValvula(campos[1], campos[2], (unsigned long)segundos * 1000UL, manual);
    return;
  }

  if (n >= 3 && strcmp(campos[0], "CLOSE") == 0)
  {
    cerrarValvula(campos[1], campos[2], true);
    return;
  }

  if (n >= 3 && strcmp(campos[0], "WHEELS") == 0)
  {
    char commandId[40] = "";
    copiarToken(campos[1], commandId, sizeof(commandId));

    if (strcmp(campos[2], "STOP") == 0)
    {
      detenerMotores();
      mandoRemotoActivo = false;
      evasionFase = 0;
      enviarWack(commandId, "OK", ultimaDistanciaCm);
      activarBeep(60);
      return; // la navegacion LDR se reanuda en el siguiente loop
    }

    if (n >= 6 && strcmp(campos[2], "MOVE") == 0)
    {
      const char *direccion = campos[3];
      int velocidad = constrain(atoi(campos[4]), 0, 255);
      long duracionMs = atol(campos[5]);
      if (duracionMs <= 0) duracionMs = (long)DURACION_RUEDA_DEF_MS;
      if ((unsigned long)duracionMs > DURACION_RUEDA_MAX_MS)
      {
        duracionMs = (long)DURACION_RUEDA_MAX_MS;
      }

      if (!direccionValida(direccion))
      {
        enviarWack(commandId, "RECHAZADO", ultimaDistanciaCm);
        return;
      }

      // Con obstaculo, el HC-SR04 manda: solo se permite retroceder.
      if (obstaculo && strcmp(direccion, "REVERSE") != 0)
      {
        enviarWack(commandId, "BLOQUEADO", ultimaDistanciaCm);
        activarBeep(150);
        return;
      }

      if (velocidad == 0) velocidad = VELOCIDAD_AUTONOMA;

      if (strcmp(direccion, "ADVANCE") == 0)      aplicarMotores(velocidad, velocidad);
      else if (strcmp(direccion, "REVERSE") == 0) aplicarMotores(-velocidad, -velocidad);
      else if (strcmp(direccion, "LEFT") == 0)    aplicarMotores(-velocidad, velocidad);
      else                                        aplicarMotores(velocidad, -velocidad);

      evasionFase = 0;
      mandoRemotoActivo = true;
      ruedasUntilMs = millis() + (unsigned long)duracionMs;
      copiarToken(commandId, ultimoWheelsId, sizeof(ultimoWheelsId));
      enviarWack(commandId, "OK", ultimaDistanciaCm);
      activarBeep(60);
      return;
    }

    Serial.println(F("MSG,WHEELS: accion desconocida"));
    return;
  }

  Serial.print(F("MSG,comando UNO desconocido: "));
  Serial.println(linea);
}

// ===========================================================================
// Sensores y motores (logica original)
// ===========================================================================
int leerHumedadPorcentaje(int *rawOut)
{
  long suma = 0;
  for (int i = 0; i < 5; ++i)
  {
    suma += analogRead(HUMEDAD_PIN);
    delayMicroseconds(200);
  }
  const int raw = (int)(suma / 5L);
  if (rawOut != NULL) *rawOut = raw;

  int porcentaje = map(raw, SOIL_DRY_RAW, SOIL_WET_RAW, 0, 100);
  return constrain(porcentaje, 0, 100);
}

long medirDistancia()
{
  digitalWrite(TRIG_PIN, LOW);
  delayMicroseconds(2);
  digitalWrite(TRIG_PIN, HIGH);
  delayMicroseconds(10);
  digitalWrite(TRIG_PIN, LOW);

  const long duracion = pulseIn(ECHO_PIN, HIGH, 15000UL);
  if (duracion == 0) return 999;
  return duracion * 0.034L / 2L;
}

void actualizarObstaculo(long distanciaCm)
{
  const bool detectado = (distanciaCm > 0 && distanciaCm <= DISTANCIA_OBSTACULO);
  if (detectado == obstaculo) return;

  obstaculo = detectado;
  if (obstaculo)
  {
    detenerMotores();
    if (mandoRemotoActivo)
    {
      mandoRemotoActivo = false;
      enviarWack(ultimoWheelsId, "BLOQUEADO", distanciaCm);
    }
    activarBeep(200);
    Serial.println(F("MSG,HC-SR04: obstaculo, motores detenidos"));
  }
  else
  {
    Serial.println(F("MSG,HC-SR04: paso despejado"));
  }
}

void gestionarMovimiento(long distancia, int luzI, int luzD)
{
  const unsigned long ahora = millis();

  // Evasion original: parar, esperar 200 ms, girar derecha 400 ms, parar.
  if (evasionFase == 1)
  {
    if (ahora - evasionMs >= 200UL)
    {
      girarDerecha();
      evasionFase = 2;
      evasionMs = ahora;
    }
    fijarEstado("EVADIENDO");
    return;
  }
  if (evasionFase == 2)
  {
    if (ahora - evasionMs >= 400UL)
    {
      detenerMotores();
      evasionFase = 0;
    }
    fijarEstado("EVADIENDO");
    return;
  }

  if (distancia > 0 && distancia <= DISTANCIA_OBSTACULO)
  {
    detenerMotores();
    evasionFase = 1;
    evasionMs = ahora;
    fijarEstado("EVADIENDO");
    return;
  }

  if (luzI < LUZ_MINIMA_BUSQUEDA && luzD < LUZ_MINIMA_BUSQUEDA)
  {
    detenerMotores();
    fijarEstado("REPOSO_NOCHE");
    return;
  }

  const int diferencia = luzI - luzD;
  if (abs(diferencia) <= TOLERANCIA_LUZ)
  {
    avanzar();
    fijarEstado("BUSCANDO_SOL");
  }
  else if (diferencia > TOLERANCIA_LUZ)
  {
    girarIzquierda();
    fijarEstado("GIRO_IZQ");
  }
  else
  {
    girarDerecha();
    fijarEstado("GIRO_DER");
  }
}

void avanzar()      { aplicarMotores(VELOCIDAD_AUTONOMA, VELOCIDAD_AUTONOMA); }
void girarIzquierda(){ aplicarMotores(-VELOCIDAD_AUTONOMA, VELOCIDAD_AUTONOMA); }
void girarDerecha() { aplicarMotores(VELOCIDAD_AUTONOMA, -VELOCIDAD_AUTONOMA); }

void aplicarMotores(int velocidadIzq, int velocidadDer)
{
  aplicarMotor(MOTOR_IZQ_DIR_PIN, MOTOR_IZQ_PWM_PIN, velocidadIzq);
  aplicarMotor(MOTOR_DER_DIR_PIN, MOTOR_DER_PWM_PIN, velocidadDer);
}

void aplicarMotor(uint8_t dirPin, uint8_t pwmPin, int velocidad)
{
  velocidad = constrain(velocidad, -255, 255);
  if (velocidad == 0)
  {
    digitalWrite(dirPin, LOW);
    analogWrite(pwmPin, 0);
    return;
  }
  if (velocidad > 0)
  {
    digitalWrite(dirPin, HIGH);
    analogWrite(pwmPin, 255 - velocidad);
  }
  else
  {
    digitalWrite(dirPin, LOW);
    analogWrite(pwmPin, -velocidad);
  }
}

void detenerMotores()
{
  digitalWrite(MOTOR_IZQ_DIR_PIN, LOW);
  analogWrite(MOTOR_IZQ_PWM_PIN, 0);
  digitalWrite(MOTOR_DER_DIR_PIN, LOW);
  analogWrite(MOTOR_DER_PWM_PIN, 0);
}

// ===========================================================================
// Valvula: apertura solo por OPEN del backend. El cierre local por humedad
// aplica unicamente a ordenes automaticas (ver loop()).
// ===========================================================================
void abrirValvula(const char *orden, const char *commandId, unsigned long duracionMs, bool manual)
{
  copiarToken(orden, ordenActiva, sizeof(ordenActiva));
  copiarToken(commandId, commandIdValvula, sizeof(commandIdValvula));
  ordenEsManual = manual;
  digitalWrite(RELE_BOMBA_PIN, RELE_ON);
  regando = true;
  valveUntilMs = millis() + min(duracionMs, VALVE_MAX_MS);
  enviarAck("OPENED", ordenActiva, commandIdValvula, true);
  activarBeep(80);
  Serial.print(F("MSG,valvula OPEN "));
  Serial.print(valveUntilMs / 1000UL);
  Serial.print(F("s (fail-safe local, origen="));
  Serial.print(ordenEsManual ? F("ManualUsuario") : F("AutomaticoIoT"));
  Serial.println(F(")"));
}

void cerrarValvula(const char *orden, const char *commandId, bool enviarAckFlag)
{
  digitalWrite(RELE_BOMBA_PIN, RELE_OFF);
  regando = false;
  ordenEsManual = false;
  valveUntilMs = 0;
  if (enviarAckFlag)
  {
    enviarAck("CLOSED", orden, commandId, false);
  }
  activarBeep(80);
  Serial.println(F("MSG,valvula CLOSED"));
}

void gestionarValvula()
{
  if (regando && millis() >= valveUntilMs)
  {
    cerrarValvula(ordenActiva, commandIdValvula, true);
  }
}

void gestionarRuedas()
{
  if (!mandoRemotoActivo) return;

  if (millis() >= ruedasUntilMs)
  {
    detenerMotores();
    mandoRemotoActivo = false;
    if (ultimoWheelsId[0] != '\0')
    {
      enviarWack(ultimoWheelsId, "FIN", ultimaDistanciaCm);
    }
    // Sin remoto, el siguiente loop vuelve a la navegacion por LDR.
  }
}

// ===========================================================================
// Publicacion serie (el ESP32 se encarga de MQTT)
// ===========================================================================
void publicarTelemetria()
{
  Serial.print(F("DATA,"));
  Serial.print(rawActual);
  Serial.print(',');
  Serial.println(humedadActual);

  Serial.print(F("ROBOT,"));
  Serial.print(ultimaDistanciaCm);
  Serial.print(',');
  Serial.print(obstaculo ? 1 : 0);
  Serial.print(',');
  Serial.print(estadoMov);
  Serial.print(',');
  Serial.print(riegoLocalSugerido ? 1 : 0);
  Serial.print(',');
  Serial.print(luzIzq);
  Serial.print(',');
  Serial.println(luzDer);
}

void enviarAck(const char *accion, const char *orden, const char *commandId, bool relayState)
{
  Serial.print(F("ACK,"));
  Serial.print(accion);
  Serial.print(',');
  Serial.print(orden);
  Serial.print(',');
  Serial.print(commandId);
  Serial.print(',');
  Serial.println(relayState ? 1 : 0);
}

void enviarWack(const char *commandId, const char *estado, long distanciaCm)
{
  Serial.print(F("WACK,"));
  Serial.print(commandId);
  Serial.print(',');
  Serial.print(estado);
  Serial.print(',');
  Serial.println(distanciaCm);
}

// ===========================================================================
// HMI: LCD I2C, LED RGB y zumbador
// ===========================================================================
void actualizarHMI()
{
  static unsigned long ultimaActualizacion = 0;
  if (millis() - ultimaActualizacion < INTERVALO_LCD_MS) return;
  ultimaActualizacion = millis();

  // Sin printf/sprintf: AVR solo tiene Serial.print y LCD.print.
  lcd.setCursor(0, 0);
  lcd.print(F("                ")); // limpia restos de la lectura anterior
  lcd.setCursor(0, 0);
  lcd.print(F("Hum:"));
  lcd.print(humedadActual);
  lcd.print('%');
  lcd.print(F(" B:"));
  if (regando) lcd.print(F("ON "));
  else         lcd.print(F("OFF"));

  const long dist = ultimaDistanciaCm > 999 ? 999 : ultimaDistanciaCm;
  lcd.setCursor(0, 1);
  lcd.print(F("                "));
  lcd.setCursor(0, 1);
  lcd.print(estadoMov);
  lcd.print(F(" D:"));
  lcd.print(dist);
  lcd.print(obstaculo ? '!' : ' ');
}

void actualizarLedRGB()
{
  if (obstaculo)
  {
    digitalWrite(LED_R_PIN, HIGH);
    digitalWrite(LED_G_PIN, LOW);
    digitalWrite(LED_B_PIN, LOW);
  }
  else if (regando)
  {
    digitalWrite(LED_R_PIN, LOW);
    digitalWrite(LED_G_PIN, LOW);
    digitalWrite(LED_B_PIN, HIGH);
  }
  else if (mandoRemotoActivo)
  {
    // Verde intermitente mientras manda la tercera app.
    digitalWrite(LED_R_PIN, LOW);
    digitalWrite(LED_G_PIN, parpadeoRemoto() ? HIGH : LOW);
    digitalWrite(LED_B_PIN, LOW);
  }
  else
  {
    // Verde fijo: navegacion automatica por LDR.
    digitalWrite(LED_R_PIN, LOW);
    digitalWrite(LED_G_PIN, HIGH);
    digitalWrite(LED_B_PIN, LOW);
  }
}

bool parpadeoRemoto()
{
  return (millis() / 250UL) % 2UL == 0UL;
}

void activarBeep(unsigned long duracionMs)
{
  beepUntilMs = millis() + duracionMs;
  beepToggleMs = millis();
  beepState = false;
}

void actualizarBuzzer()
{
  if (beepUntilMs == 0) return;

  const unsigned long ahora = millis();
  if (ahora >= beepUntilMs)
  {
    digitalWrite(BUZZER_PIN, LOW);
    beepUntilMs = 0;
    return;
  }
  if (ahora - beepToggleMs >= BEEP_HALF_PERIOD_MS)
  {
    beepToggleMs = ahora;
    beepState = !beepState;
    digitalWrite(BUZZER_PIN, beepState ? HIGH : LOW);
  }
}

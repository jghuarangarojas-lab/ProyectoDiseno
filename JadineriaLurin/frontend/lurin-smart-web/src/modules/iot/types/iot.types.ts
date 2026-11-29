/**
 * Contratos del módulo IoT "smart" (endpoints públicos de ms-iot vía YARP).
 *
 * Los tipos del monitoreo legacy se re-exportan desde `src/types/iot.ts` para
 * no duplicar definiciones ni romper a los consumidores existentes.
 */

export type EstadoConexionEsp32 = 'EnLinea' | 'Desconectado' | 'BateriaBaja';

export interface LecturaTelemetricaDto {
  id: string;
  dispositivoId: string;
  sectorId: string;
  humedadSuelo: number;
  temperaturaAire: number;
  humedadAire: number;
  nivelBateriaPorcentaje: number;
  timestamp: string;
}

export interface DispositivoEsp32Dto {
  id: string;
  macAddress: string;
  codigoNodo: string;
  sectorId: string;
  codigoSector: string;
  ipLocal: string;
  nivelBateriaPorcentaje: number;
  voltajeBateria: number;
  estadoConexion: EstadoConexionEsp32;
  ultimaConexion: string | null;
  activo: boolean;
  ultimaLectura: LecturaTelemetricaDto | null;
}

export interface CrearDispositivoRequest {
  macAddress: string;
  codigoNodo: string;
  sectorId: string;
  codigoSector: string;
  ipLocal: string;
}

export interface FiltrosDispositivo {
  sectorId?: string;
  estado?: string;
}

export interface ParametrosHistorialTelemetria {
  sectorId?: string;
  desde?: string;
  hasta?: string;
  limit?: number;
}

export interface SectorTelemetrySummaryDto {
  sectorId: string;
  codigoSector: string;
  humedadSuelo: number;
  temperaturaAire: number;
  humedadAire: number;
  lecturasConsecutivas: number;
  bateriaSensores: number;
  estadoConexion: string;
  umbralHumedadMinima: number;
}

export interface ReglaUmbralSectorDto {
  id: string;
  sectorId: string;
  codigoSector: string;
  umbralHumedadMinima: number;
  umbralHumedadMaxima: number;
  tempAlertaMaxima: number;
  lecturasConsecutivasBajoUmbral: number;
  riegoAutomaticoHabilitado: boolean;
  ultimoDisparoRiego: string | null;
}

export interface ActualizarUmbralRequest {
  umbralHumedadMinima: number;
  umbralHumedadMaxima: number;
  tempAlertaMaxima: number;
  riegoAutomaticoHabilitado: boolean;
}

/** Evento `ReceiveSensorOfflineAlert` / `ReceiveLowBatteryAlert` del hub IoT. */
export interface SensorAlertDto {
  dispositivoId: string;
  codigoNodo: string;
  codigoSector: string;
  tipo: string;
  mensaje: string;
  timestamp: string;
}

/** Evento `ReceiveThresholdTriggered` del hub IoT. */
export interface TriggerEventDto {
  sectorId: string;
  codigoSector: string;
  humedadDetectada: number;
  lecturasConsecutivas: number;
  disparadoEn: string;
  ordenRiegoId: string | null;
}

/** Alertas mostradas en el banner del dashboard (ya normalizadas en frontend). */
export type TipoAlertaVivo = 'offline' | 'bateriaBaja' | 'riego' | 'umbral';

export interface AlertaVivo {
  id: string;
  tipo: TipoAlertaVivo;
  titulo: string;
  mensaje: string;
  timestamp: string;
  /** Id de la alerta persistida en ms-iot, cuando aplica "Marcar como resuelto". */
  serverAlertId?: string;
}

// Tipos legacy reutilizados por las pantallas anteriores y el módulo nuevo.
export type {
  AlertIssueType,
  BatteryChartRow,
  BatterySample,
  BotanicalThreshold,
  DeviceAlert,
  DeviceStatus,
  HumidityLevelSlice,
  IotDevice,
  PotStateMeta,
  PotWaterState,
  RelocateSensorRequest,
  ResolveAlertRequest,
  TelemetryRecord,
  UpdateThresholdRequest,
} from '../../../types/iot';

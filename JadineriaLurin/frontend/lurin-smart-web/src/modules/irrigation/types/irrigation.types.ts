export type EstadoBomba =
  | 'Reposo'
  | 'Operando'
  | 'Enfriamiento'
  | 'ParadaEmergencia';

export type EstadoSectorRiego =
  | 'Reposo'
  | 'EsperandoAckApertura'
  | 'Regando'
  | 'EsperandoAckCierre'
  | 'BloqueadoManual'
  | 'FalloHardware';

export type OrigenOrden = 'AutomaticoIoT' | 'ManualUsuario';

export type EstadoOrdenRiego =
  | 'PendienteAck'
  | 'EnEjecucion'
  | 'Completada'
  | 'TimeoutAck'
  | 'CanceladaEmergencia';

export interface SectorRiegoDto {
  id: string;
  codigoSector: string;
  nombreSector: string;
  duracionDefectoSegundos: number;
  estado: EstadoSectorRiego;
  fechaInicioRiegoActual: string | null;
  fechaFinProgramadaActual: string | null;
  segundosRestantes: number;
  bloqueadoManual: boolean;
  ordenActualId: string | null;
  origenActual: OrigenOrden | null;
  ackAperturaRecibido: boolean;
}

export interface PumpStatusDto {
  id: string;
  nombreBomba: string;
  estadoBomba: EstadoBomba;
  maxValvulasSimultaneas: number;
  tiempoEnfriamientoMinutos: number;
  maxDuracionContinuaSegundos: number;
  timeoutAckSegundos: number;
  ultimoApagado: string | null;
  valvulasActivas: number;
  segundosEnfriamientoRestantes: number;
  puedeRegar: boolean;
}

export interface OrdenRiegoDto {
  id: string;
  sectorId: string;
  codigoSector: string;
  origen: OrigenOrden;
  usuarioId: string | null;
  humedadInicial: number | null;
  duracionSolicitadaSegundos: number;
  duracionRealSegundos: number | null;
  fechaSolicitud: string;
  fechaInicioReal: string | null;
  fechaFinReal: string | null;
  estadoOrden: EstadoOrdenRiego;
  ackAperturaRecibido: boolean;
  ackCierreRecibido: boolean;
  motivoCancelacion: string | null;
}

export interface OrderRequestResultDto {
  id: string;
  sectorId: string;
  codigoSector: string;
  estadoSector: EstadoSectorRiego;
  estadoOrden: EstadoOrdenRiego;
  segundosRestantes: number;
  origen: OrigenOrden;
}

export interface SectorCountdownDto {
  sectorId: string;
  codigoSector: string;
  estado: EstadoSectorRiego;
  segundosRestantes: number;
  totalSegundos: number;
  origen: OrigenOrden | '';
  ordenRiegoId: string;
  fechaFinProgramadaActual: string | null;
}

export interface HardwareAckEventDto {
  ordenRiegoId: string;
  sectorId: string;
  codigoSector: string;
  actionAck: 'OPENED' | 'CLOSED' | string;
  relayState: boolean;
  estadoSector: EstadoSectorRiego;
  segundosRestantes: number;
  receivedAtUtc: string;
}

export interface PumpAlertDto {
  tipoAlerta: string;
  motivo: string;
  sectorId: string | null;
  codigoSector: string | null;
  fechaUtc: string;
}

export interface CreateSectorRiegoDto {
  codigoSector: string;
  nombreSector: string;
  duracionDefectoSegundos: number;
}

export interface TriggerManualIrrigationDto {
  sectorId: string;
  duracionSegundos: number;
}

export interface PumpConfigUpdateDto {
  maxValvulasSimultaneas: number;
  tiempoEnfriamientoMinutos: number;
  maxDuracionContinuaSegundos: number;
  timeoutAckSegundos?: number;
}

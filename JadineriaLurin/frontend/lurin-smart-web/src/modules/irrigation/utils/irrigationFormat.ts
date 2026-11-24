import type {
  EstadoBomba,
  EstadoOrdenRiego,
  EstadoSectorRiego,
  OrigenOrden,
} from '../types/irrigation.types';

export function formatDuration(totalSeconds: number): string {
  const seconds = Math.max(0, Math.floor(totalSeconds));
  const minutes = Math.floor(seconds / 60);
  return `${String(minutes).padStart(2, '0')}:${String(seconds % 60).padStart(2, '0')}`;
}

export const estadoSectorLabel: Record<EstadoSectorRiego, string> = {
  Reposo: 'Reposo',
  EsperandoAckApertura: 'Esperando ACK...',
  Regando: 'Regando',
  EsperandoAckCierre: 'Esperando cierre...',
  BloqueadoManual: 'Bloqueo Mantenimiento',
  FalloHardware: 'Fallo Hardware',
};

export const estadoBombaLabel: Record<EstadoBomba, string> = {
  Reposo: 'Reposo',
  Operando: 'Operando',
  Enfriamiento: 'Enfriamiento',
  ParadaEmergencia: 'Parada de Emergencia',
};

export const origenLabel: Record<OrigenOrden, string> = {
  AutomaticoIoT: 'IoT Automático',
  ManualUsuario: 'Manual',
};

export const estadoOrdenLabel: Record<EstadoOrdenRiego, string> = {
  PendienteAck: 'Pendiente ACK',
  EnEjecucion: 'En ejecución',
  Completada: 'Completada',
  TimeoutAck: 'Timeout ACK',
  CanceladaEmergencia: 'Cancelada (emergencia)',
};

export function estadoSectorColor(estado: EstadoSectorRiego): string {
  switch (estado) {
    case 'Regando':
      return 'bg-emerald-100 text-emerald-700 border-emerald-200';
    case 'EsperandoAckApertura':
    case 'EsperandoAckCierre':
      return 'bg-amber-100 text-amber-700 border-amber-200';
    case 'FalloHardware':
      return 'bg-red-100 text-red-700 border-red-200';
    case 'BloqueadoManual':
      return 'bg-slate-200 text-slate-700 border-slate-300';
    default:
      return 'bg-sky-100 text-sky-700 border-sky-200';
  }
}

export function estadoBombaColor(estado: EstadoBomba): string {
  switch (estado) {
    case 'Operando':
      return 'bg-emerald-500';
    case 'Enfriamiento':
      return 'bg-amber-500';
    case 'ParadaEmergencia':
      return 'bg-red-600';
    default:
      return 'bg-slate-400';
  }
}

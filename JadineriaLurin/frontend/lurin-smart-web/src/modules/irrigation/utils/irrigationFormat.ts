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
  BloqueadoManual: 'Bloqueado',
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

export interface SectorTileStyle {
  frame: string;
  frameHover: string;
  badge: string;
  dot: string;
  text: string;
}

export function estadoSectorTileStyle(estado: EstadoSectorRiego): SectorTileStyle {
  switch (estado) {
    case 'Regando':
      return {
        frame: 'border-emerald-300 bg-emerald-50/70 text-emerald-700',
        frameHover: 'hover:border-emerald-500 hover:bg-emerald-50',
        badge: 'bg-emerald-100 text-emerald-700 ring-emerald-200',
        dot: 'bg-emerald-500',
        text: 'text-emerald-600',
      };
    case 'EsperandoAckApertura':
    case 'EsperandoAckCierre':
      return {
        frame: 'border-amber-300 bg-amber-50/70 text-amber-700',
        frameHover: 'hover:border-amber-500 hover:bg-amber-50',
        badge: 'bg-amber-100 text-amber-700 ring-amber-200',
        dot: 'bg-amber-500',
        text: 'text-amber-600',
      };
    case 'BloqueadoManual':
      return {
        frame: 'border-slate-400 bg-slate-100 text-slate-700',
        frameHover: 'hover:border-slate-600 hover:bg-slate-200/70',
        badge: 'bg-slate-200 text-slate-700 ring-slate-300',
        dot: 'bg-slate-500',
        text: 'text-slate-600',
      };
    case 'FalloHardware':
      return {
        frame: 'border-red-300 bg-red-50/70 text-red-700',
        frameHover: 'hover:border-red-500 hover:bg-red-50',
        badge: 'bg-red-100 text-red-700 ring-red-200',
        dot: 'bg-red-500',
        text: 'text-red-600',
      };
    default:
      return {
        frame: 'border-sky-200 bg-white text-sky-700',
        frameHover: 'hover:border-sky-400 hover:bg-sky-50/60',
        badge: 'bg-sky-50 text-sky-700 ring-sky-200',
        dot: 'bg-sky-500',
        text: 'text-sky-600',
      };
  }
}

export const LEYENDA_ESTADOS_SECTOR: Array<{ label: string; dot: string }> = [
  { label: estadoSectorLabel.Reposo, dot: 'bg-sky-500' },
  { label: 'Esperando ACK', dot: 'bg-amber-500' },
  { label: estadoSectorLabel.Regando, dot: 'bg-emerald-500' },
  { label: 'Bloqueado', dot: 'bg-slate-500' },
  { label: estadoSectorLabel.FalloHardware, dot: 'bg-red-500' },
];

export function estadoOrdenColor(estado: EstadoOrdenRiego): string {
  switch (estado) {
    case 'Completada':
      return 'bg-emerald-50 text-emerald-700 ring-emerald-200';
    case 'EnEjecucion':
      return 'bg-sky-50 text-sky-700 ring-sky-200';
    case 'PendienteAck':
      return 'bg-amber-50 text-amber-700 ring-amber-200';
    case 'TimeoutAck':
    case 'CanceladaEmergencia':
      return 'bg-red-50 text-red-700 ring-red-200';
    default:
      return 'bg-slate-50 text-slate-500 ring-slate-200';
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

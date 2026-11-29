import type { ReactNode } from 'react';
import {
  AlertTriangleIcon,
  ClockIcon,
  DropIcon,
  LeafIcon,
  LockIcon,
} from '../../../components/icons';
import { PlantIrrigationAnimation } from '../../../components/irrigation/PlantIrrigationAnimation';
import type { SectorRiegoDto } from '../types/irrigation.types';
import { estadoSectorLabel, estadoSectorTileStyle } from '../utils/irrigationFormat';

interface SectorValveCardProps {
  sector: SectorRiegoDto;
  sensorCode?: string;
  onSelect: () => void;
}

function iconForState(sector: SectorRiegoDto): ReactNode {
  switch (sector.estado) {
    case 'Regando':
      return <DropIcon className="h-5 w-5" />;
    case 'EsperandoAckApertura':
    case 'EsperandoAckCierre':
      return <ClockIcon className="h-5 w-5 animate-pulse" />;
    case 'BloqueadoManual':
      return <LockIcon className="h-5 w-5" />;
    case 'FalloHardware':
      return <AlertTriangleIcon className="h-5 w-5" />;
    default:
      return <LeafIcon className="h-5 w-5" />;
  }
}

export function SectorValveCard({ sector, sensorCode, onSelect }: SectorValveCardProps) {
  const style = estadoSectorTileStyle(sector.estado);

  return (
    <button
      type="button"
      onClick={onSelect}
      aria-label={`Abrir formulario de riego del sector ${sector.codigoSector}`}
      className={`group relative flex min-h-40 w-full flex-col justify-between overflow-hidden rounded-2xl border-2 p-4 text-left shadow-sm transition duration-150 ease-out hover:-translate-y-0.5 hover:scale-[1.02] hover:shadow-lg focus:outline-none focus-visible:ring-2 focus-visible:ring-emerald-500 ${style.frame} ${style.frameHover}`}
    >
      {sector.estado === 'Regando' && (
        <PlantIrrigationAnimation className="pointer-events-none absolute inset-x-2 bottom-0 h-20 w-[calc(100%-1rem)] opacity-20" />
      )}

      <div className="relative flex items-start justify-between gap-2">
        <span className="truncate font-mono text-base font-extrabold tracking-tight text-slate-900">
          {sector.codigoSector}
        </span>
        <span className={`shrink-0 ${style.text ?? 'text-slate-600'}`}>
          {iconForState(sector)}
        </span>
      </div>

      <p className="relative truncate font-mono text-sm font-semibold text-slate-600">
        {sensorCode ?? 'SIN ESP'}
      </p>

      <span
        className={`relative mt-3 inline-flex w-fit items-center gap-1.5 rounded-full px-2.5 py-1 text-[11px] font-bold ring-1 ring-inset ${style.badge}`}
      >
        <span className={`h-2 w-2 rounded-full ${style.dot}`} />
        {estadoSectorLabel[sector.estado]}
      </span>
    </button>
  );
}

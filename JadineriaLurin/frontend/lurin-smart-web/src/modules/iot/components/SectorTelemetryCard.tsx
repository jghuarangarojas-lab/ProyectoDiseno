import type { SectorTelemetrySummaryDto } from '../types/iot.types';

interface SectorTelemetryCardProps {
  sector: SectorTelemetrySummaryDto;
  isSelected?: boolean;
  onSelect?: (sectorId: string) => void;
}

interface EstadoMeta {
  label: string;
  badgeClassName: string;
  dotClassName: string;
}

const ESTADO_META: Record<string, EstadoMeta> = {
  EnLinea: {
    label: 'En línea',
    badgeClassName: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
    dotClassName: 'bg-emerald-500',
  },
  Desconectado: {
    label: 'Desconectado',
    badgeClassName: 'bg-red-50 text-red-700 ring-red-200',
    dotClassName: 'bg-red-500',
  },
  BateriaBaja: {
    label: 'Batería baja',
    badgeClassName: 'bg-amber-50 text-amber-700 ring-amber-200',
    dotClassName: 'bg-amber-500',
  },
};

const ESTADO_FALLBACK: EstadoMeta = {
  label: 'Sin estado',
  badgeClassName: 'bg-slate-100 text-slate-600 ring-slate-200',
  dotClassName: 'bg-slate-400',
};

function batteryFill(level: number): string {
  if (level < 20) return '#ef4444';
  if (level < 50) return '#f59e0b';
  return '#10b981';
}

function BatteryIcon({ level }: { level: number }) {
  const safeLevel = Math.max(0, Math.min(100, level));

  return (
    <svg
      viewBox="0 0 30 14"
      className="h-3.5 w-7 shrink-0 text-slate-500"
      role="img"
      aria-label={`Batería de sensores: ${Math.round(safeLevel)}%`}
    >
      <rect
        x="0.75"
        y="0.75"
        width="23"
        height="12.5"
        rx="2.5"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.5"
      />
      <rect x="25" y="4.5" width="3" height="5" rx="1" fill="currentColor" />
      <rect
        x="2.5"
        y="2.5"
        width={(safeLevel / 100) * 19}
        height="9"
        rx="1"
        fill={batteryFill(safeLevel)}
      />
    </svg>
  );
}

function Metric({
  label,
  value,
  accent,
}: {
  label: string;
  value: string;
  accent: string;
}) {
  return (
    <div className="rounded-xl bg-slate-50 px-2.5 py-2">
      <p className="text-[10px] font-bold uppercase tracking-wide text-slate-400">
        {label}
      </p>
      <p className={`mt-0.5 text-sm font-extrabold tabular-nums ${accent}`}>
        {value}
      </p>
    </div>
  );
}

export function SectorTelemetryCard({
  sector,
  isSelected = false,
  onSelect,
}: SectorTelemetryCardProps) {
  const estado = ESTADO_META[sector.estadoConexion] ?? ESTADO_FALLBACK;
  const lecturas = Math.max(0, Math.min(3, Math.round(sector.lecturasConsecutivas)));

  return (
    <button
      type="button"
      aria-pressed={isSelected}
      onClick={() => onSelect?.(sector.sectorId)}
      className={`w-full rounded-2xl border bg-white p-5 text-left shadow-sm transition hover:-translate-y-0.5 hover:shadow-md ${
        isSelected
          ? 'border-indigo-400 ring-2 ring-indigo-100'
          : 'border-slate-200 hover:border-indigo-200'
      }`}
    >
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h3 className="truncate text-sm font-extrabold text-slate-800">
            Sector {sector.codigoSector || 'sin código'}
          </h3>
          <p className="mt-0.5 text-[11px] text-slate-400">
            {sector.lecturasConsecutivas} lecturas consecutivas
          </p>
        </div>
        <span
          className={`inline-flex shrink-0 items-center gap-1.5 rounded-full px-2.5 py-1 text-[10px] font-bold ring-1 ring-inset ${estado.badgeClassName}`}
        >
          <span className={`h-1.5 w-1.5 rounded-full ${estado.dotClassName}`} />
          {estado.label}
        </span>
      </div>

      <div className="mt-4 grid grid-cols-3 gap-2">
        <Metric
          label="Humedad suelo"
          value={`${sector.humedadSuelo.toFixed(1)}%`}
          accent="text-sky-600"
        />
        <Metric
          label="Temperatura"
          value={`${sector.temperaturaAire.toFixed(1)}°C`}
          accent="text-slate-800"
        />
        <Metric
          label="Hum. ambiente"
          value={`${sector.humedadAire.toFixed(1)}%`}
          accent="text-indigo-600"
        />
      </div>

      <div className="mt-4 flex items-center justify-between gap-2 border-t border-slate-100 pt-3">
        <div>
          <p className="text-[10px] font-bold uppercase tracking-wide text-slate-400">
            Regla de 3 lecturas
          </p>
          <div
            className="mt-0.5 flex gap-1 text-sm leading-none"
            aria-label={`${lecturas} de 3 lecturas consecutivas bajo umbral`}
          >
            {[0, 1, 2].map((index) => (
              <span
                key={index}
                aria-hidden="true"
                className={index < lecturas ? 'text-indigo-600' : 'text-slate-200'}
              >
                ●
              </span>
            ))}
          </div>
        </div>
        <div className="flex items-center gap-1.5" title="Batería de sensores">
          <BatteryIcon level={sector.bateriaSensores} />
          <span className="text-xs font-bold tabular-nums text-slate-600">
            {Math.round(sector.bateriaSensores)}%
          </span>
        </div>
      </div>
    </button>
  );
}

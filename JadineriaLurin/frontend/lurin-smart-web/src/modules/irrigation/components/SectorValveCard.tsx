import { useEffect, useState } from 'react';
import { useCountdown } from '../../../hooks/useCountdown';
import type { SectorCountdownDto, SectorRiegoDto } from '../types/irrigation.types';
import {
  estadoSectorColor,
  estadoSectorLabel,
  formatDuration,
  origenLabel,
} from '../utils/irrigationFormat';

interface SectorValveCardProps {
  sector: SectorRiegoDto;
  countdown?: SectorCountdownDto;
  busy?: boolean;
  onActivate: (duracionSegundos: number) => void;
  onStop: () => void;
  onToggleLock: (bloquear: boolean) => void;
}

const DURACIONES = [60, 180, 300, 600];

export function SectorValveCard({
  sector,
  countdown,
  busy = false,
  onActivate,
  onStop,
  onToggleLock,
}: SectorValveCardProps) {
  const [duracion, setDuracion] = useState(sector.duracionDefectoSegundos || 300);
  const { remainingSeconds, start, stop, sync } = useCountdown(
    countdown?.segundosRestantes ?? sector.segundosRestantes,
  );

  useEffect(() => {
    sync(countdown?.segundosRestantes ?? sector.segundosRestantes);
  }, [countdown?.segundosRestantes, sector.segundosRestantes, sync]);

  useEffect(() => {
    if (sector.estado === 'Regando') {
      start();
    } else {
      stop();
    }
  }, [sector.estado, start, stop]);

  const activo = sector.estado === 'Regando';
  const esperandoAck = sector.estado.startsWith('EsperandoAck');
  const total = countdown?.totalSegundos || sector.duracionDefectoSegundos || duracion;
  const progreso = total > 0 ? Math.min(100, Math.max(0, (remainingSeconds / total) * 100)) : 0;
  const origen = countdown?.origen || sector.origenActual;
  const ackConfirmado = sector.ackAperturaRecibido && activo;

  return (
    <article className="flex h-full flex-col rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="flex items-start justify-between gap-2">
        <div>
          <h3 className="text-lg font-bold text-slate-900">{sector.nombreSector}</h3>
          <p className="text-xs font-mono text-slate-500">{sector.codigoSector}</p>
        </div>
        <span className={`rounded-full border px-2.5 py-1 text-xs font-semibold ${estadoSectorColor(sector.estado)}`}>
          {estadoSectorLabel[sector.estado]}
        </span>
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-2 text-xs">
        {ackConfirmado && (
          <span className="rounded-full bg-emerald-100 px-2 py-1 font-semibold text-emerald-700">
            ✓ ACK Confirmado
          </span>
        )}
        {esperandoAck && (
          <span className="animate-pulse rounded-full bg-amber-100 px-2 py-1 font-semibold text-amber-700">
            Esperando hardware...
          </span>
        )}
        {origen && (
          <span className={`rounded-full px-2 py-1 font-semibold ${origen === 'AutomaticoIoT' ? 'bg-indigo-100 text-indigo-700' : 'bg-slate-100 text-slate-700'}`}>
            {origenLabel[origen]}
          </span>
        )}
      </div>

      {activo && (
        <div className="mt-4 rounded-xl bg-emerald-50 p-4">
          <div className="flex items-end justify-between">
            <div>
              <p className="text-xs font-medium uppercase tracking-wide text-emerald-700">Cronómetro en vivo</p>
              <p className="font-mono text-4xl font-bold tabular-nums text-emerald-900">
                {formatDuration(remainingSeconds)}
              </p>
            </div>
            <span className="text-xs text-emerald-700">
              {formatDuration(total)} programados
            </span>
          </div>
          <div className="mt-3 h-2 w-full overflow-hidden rounded-full bg-emerald-200">
            <div
              className="h-full rounded-full bg-emerald-600 transition-all duration-1000 ease-linear"
              style={{ width: `${progreso}%` }}
            />
          </div>
        </div>
      )}

      <div className="mt-5">
        <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-500">Duración rápida</p>
        <div className="grid grid-cols-4 gap-1">
          {DURACIONES.map((segundos) => (
            <button
              key={segundos}
              type="button"
              disabled={busy || sector.bloqueadoManual}
              onClick={() => setDuracion(segundos)}
              className={`rounded-lg border px-1 py-2 text-xs font-semibold transition ${
                duracion === segundos
                  ? 'border-emerald-500 bg-emerald-50 text-emerald-700'
                  : 'border-slate-200 text-slate-600 hover:bg-slate-50'
              } disabled:opacity-50`}
            >
              {segundos / 60} min
            </button>
          ))}
        </div>
      </div>

      <div className="mt-4 grid grid-cols-2 gap-2">
        <button
          type="button"
          disabled={busy || sector.bloqueadoManual || activo || esperandoAck}
          onClick={() => onActivate(duracion)}
          className="rounded-lg bg-emerald-600 px-3 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:cursor-not-allowed disabled:bg-slate-300"
        >
          Activar Riego Manual
        </button>
        <button
          type="button"
          disabled={busy || (!activo && !esperandoAck)}
          onClick={onStop}
          className="rounded-lg bg-red-600 px-3 py-2 text-sm font-semibold text-white hover:bg-red-700 disabled:cursor-not-allowed disabled:bg-slate-300"
        >
          Detener Ahora
        </button>
      </div>

      <label className="mt-4 flex items-center justify-between border-t border-slate-100 pt-4 text-sm text-slate-700">
        <span>Bloqueo por mantenimiento</span>
        <input
          type="checkbox"
          checked={sector.bloqueadoManual}
          disabled={busy || activo || esperandoAck}
          onChange={(event) => onToggleLock(event.target.checked)}
          className="h-5 w-5 rounded border-slate-300 accent-emerald-600"
        />
      </label>
    </article>
  );
}

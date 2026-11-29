import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { ClockIcon, DropIcon, LockIcon, StopIcon } from '../../../components/icons';
import { ModalShell } from '../../../components/irrigation/ModalShell';
import { irrigationApi } from '../services/irrigationApi';
import type { OrdenRiegoDto, SectorRiegoDto } from '../types/irrigation.types';
import {
  estadoOrdenColor,
  estadoOrdenLabel,
  estadoSectorColor,
  estadoSectorLabel,
  origenLabel,
} from '../utils/irrigationFormat';

interface SectorValveFormModalProps {
  sector: SectorRiegoDto;
  sensorCode?: string;
  maxSeconds?: number;
  busy?: boolean;
  onActivate: (duracionSegundos: number) => void;
  onStop: () => void;
  onToggleLock: (bloquear: boolean) => void;
  onClose: () => void;
}

const PRESET_SECONDS = [5, 10, 30];

const formatDate = (iso: string): string => {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return '—';
  }

  return date.toLocaleString('es-PE', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  });
};

export function SectorValveFormModal({
  sector,
  sensorCode,
  maxSeconds = 600,
  busy = false,
  onActivate,
  onStop,
  onToggleLock,
  onClose,
}: SectorValveFormModalProps) {
  const [history, setHistory] = useState<OrdenRiegoDto[]>([]);
  const [isHistoryLoading, setIsHistoryLoading] = useState(true);
  const [secondsInput, setSecondsInput] = useState(
    String(Math.min(sector.duracionDefectoSegundos || 30, maxSeconds)),
  );

  const limite = Math.max(1, maxSeconds);
  const bloqueado = sector.bloqueadoManual || sector.estado === 'BloqueadoManual';
  const activo = sector.estado === 'Regando';
  const esperandoAck = sector.estado.startsWith('EsperandoAck');
  const numericSeconds = Number(secondsInput);
  const isValidDuration =
    secondsInput.trim() !== '' &&
    Number.isInteger(numericSeconds) &&
    numericSeconds >= 1 &&
    numericSeconds <= limite;

  useEffect(() => {
    let isMounted = true;
    setIsHistoryLoading(true);

    irrigationApi
      .getOrders({ sectorId: sector.id, limit: 3 })
      .then((orders) => {
        if (isMounted) {
          setHistory(orders);
        }
      })
      .catch(() => {
        if (isMounted) {
          toast.error('No se pudo cargar el historial de riegos de este sector.');
        }
      })
      .finally(() => {
        if (isMounted) {
          setIsHistoryLoading(false);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [sector.id]);

  useEffect(() => {
    setSecondsInput(String(Math.min(sector.duracionDefectoSegundos || 30, limite)));
  }, [sector.id, sector.duracionDefectoSegundos, limite]);

  const handleInputChange = (raw: string) => {
    if (raw.trim() === '') {
      setSecondsInput('');
      return;
    }

    const digits = raw.replace(/[^0-9]/g, '');
    if (digits === '') {
      return;
    }

    const parsed = Number.parseInt(digits, 10);
    if (parsed > limite) {
      setSecondsInput(String(limite));
      toast.error(`Límite de protección de bomba: ${limite} segundos.`);
      return;
    }

    setSecondsInput(String(parsed));
  };

  const handleInputBlur = () => {
    const parsed = Number(secondsInput);
    if (secondsInput.trim() !== '' && (!Number.isFinite(parsed) || parsed < 1)) {
      setSecondsInput('1');
    }
  };

  return (
    <ModalShell
      ariaLabel={`Formulario de riego del sector ${sector.codigoSector}`}
      onClose={onClose}
      maxWidth="max-w-2xl"
    >
      <header className="border-b border-slate-200 bg-slate-50/80 px-5 py-4 pr-12 sm:px-6">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <p className="text-[11px] font-bold uppercase tracking-wider text-slate-400">
              Sector
            </p>
            <h2 className="font-mono text-xl font-extrabold tracking-tight text-slate-900">
              {sector.codigoSector}
            </h2>
            <p className="text-xs text-slate-500">
              {sector.nombreSector} · {sensorCode ?? 'SIN ESP'}
            </p>
          </div>
          <span
            className={`rounded-full border px-2.5 py-1 text-xs font-semibold ${estadoSectorColor(sector.estado)}`}
          >
            {estadoSectorLabel[sector.estado]}
          </span>
        </div>
      </header>

      <div className="space-y-5 px-5 py-5 sm:px-6">
        <section>
          <h3 className="mb-2.5 flex items-center gap-1.5 text-xs font-bold uppercase tracking-wider text-slate-400">
            <ClockIcon className="h-4 w-4" />
            Historial · últimos 3 riegos
          </h3>

          {isHistoryLoading ? (
            <ul className="space-y-2">
              {[0, 1, 2].map((item) => (
                <li key={item} className="h-16 animate-pulse rounded-xl bg-slate-100" />
              ))}
            </ul>
          ) : history.length === 0 ? (
            <p className="rounded-xl border border-dashed border-slate-200 bg-slate-50/60 p-4 text-center text-sm text-slate-500">
              Este sector aún no tiene riegos registrados.
            </p>
          ) : (
            <ul className="space-y-2">
              {history.map((order) => (
                <li
                  key={order.id}
                  className="flex items-start justify-between gap-3 rounded-xl border border-slate-200 bg-slate-50/70 p-3"
                >
                  <div className="min-w-0">
                    <p className="text-xs font-bold text-slate-700">
                      {formatDate(order.fechaSolicitud)}
                    </p>
                    <p className="mt-0.5 text-[11px] text-slate-500">
                      {order.duracionSolicitadaSegundos}s solicitados
                      {order.duracionRealSegundos !== null
                        ? ` · ${order.duracionRealSegundos}s reales`
                        : ''}{' '}
                      · {origenLabel[order.origen]}
                    </p>
                    {order.motivoCancelacion && (
                      <p className="mt-1 truncate text-[11px] font-medium text-red-600">
                        {order.motivoCancelacion}
                      </p>
                    )}
                  </div>
                  <span
                    className={`shrink-0 rounded-full px-2.5 py-1 text-[11px] font-semibold ring-1 ring-inset ${estadoOrdenColor(order.estadoOrden)}`}
                  >
                    {estadoOrdenLabel[order.estadoOrden] ?? order.estadoOrden}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="rounded-2xl border border-emerald-100 bg-emerald-50/50 p-4">
          <h3 className="mb-3 text-xs font-bold uppercase tracking-wider text-emerald-700">
            Control manual
          </h3>

          {bloqueado && (
            <p className="mb-3 rounded-lg border border-slate-300 bg-white px-3 py-2 text-xs font-semibold text-slate-700">
              Sector bloqueado por mantenimiento. Desbloquéalo para volver a regar.
            </p>
          )}

          <fieldset disabled={bloqueado || busy} className="disabled:opacity-50">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-end">
              <div className="flex-1">
                <label
                  htmlFor="irrigation-seconds"
                  className="mb-1.5 block text-xs font-semibold text-slate-600"
                >
                  Duración del riego
                </label>

                <div className="flex items-center gap-2">
                  <input
                    id="irrigation-seconds"
                    type="number"
                    inputMode="numeric"
                    min={1}
                    max={limite}
                    step={1}
                    value={secondsInput}
                    onChange={(event) => handleInputChange(event.target.value)}
                    onBlur={handleInputBlur}
                    className="w-28 rounded-xl border-2 border-slate-200 bg-white px-3 py-2.5 text-center font-mono text-lg font-bold text-slate-900 outline-none transition focus:border-emerald-500 disabled:cursor-not-allowed disabled:bg-slate-100"
                  />
                  <span className="text-sm font-semibold text-slate-500">segundos</span>
                </div>

                <div className="mt-2.5 flex flex-wrap items-center gap-2">
                  {PRESET_SECONDS.map((preset) => {
                    const isActive = numericSeconds === preset;

                    return (
                      <button
                        key={preset}
                        type="button"
                        onClick={() => setSecondsInput(String(preset))}
                        className={`rounded-lg px-3 py-1.5 text-xs font-bold transition ${
                          isActive
                            ? 'bg-emerald-600 text-white shadow-sm'
                            : 'bg-white text-slate-600 ring-1 ring-inset ring-slate-200 hover:bg-slate-100'
                        }`}
                      >
                        {preset}s
                      </button>
                    );
                  })}
                </div>

                <p
                  className={`mt-2 text-[11px] ${
                    isValidDuration || secondsInput.trim() === ''
                      ? 'text-slate-500'
                      : 'font-semibold text-red-600'
                  }`}
                >
                  {isValidDuration || secondsInput.trim() === ''
                    ? `Máximo permitido: ${limite} segundos.`
                    : `Ingresa un valor entero entre 1 y ${limite} segundos.`}
                </p>
              </div>
            </div>
          </fieldset>

          <div className="mt-4 grid gap-2 border-t border-emerald-100 pt-4 sm:grid-cols-3">
            <button
              type="button"
              disabled={busy || bloqueado || activo || esperandoAck || !isValidDuration}
              onClick={() => onActivate(numericSeconds)}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-emerald-600 px-4 py-3 text-sm font-bold text-white shadow-sm transition hover:bg-emerald-700 disabled:cursor-not-allowed disabled:bg-slate-300"
            >
              <DropIcon className="h-5 w-5" />
              Activar
            </button>
            <button
              type="button"
              disabled={busy || (!activo && !esperandoAck)}
              onClick={onStop}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-red-600 px-4 py-3 text-sm font-bold text-white shadow-sm transition hover:bg-red-700 disabled:cursor-not-allowed disabled:bg-slate-300"
            >
              <StopIcon className="h-5 w-5" />
              Detener
            </button>
            <button
              type="button"
              disabled={busy || activo || esperandoAck}
              onClick={() => onToggleLock(!bloqueado)}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-slate-700 px-4 py-3 text-sm font-bold text-white shadow-sm transition hover:bg-slate-800 disabled:cursor-not-allowed disabled:bg-slate-300"
            >
              <LockIcon className="h-5 w-5" />
              {bloqueado ? 'Desbloquear' : 'Bloquear'}
            </button>
          </div>
        </section>
      </div>
    </ModalShell>
  );
}

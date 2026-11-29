import { CloseIcon } from '../../../components/icons';
import { formatDateTime } from '../../../utils/iot';
import type { AlertaVivo, TipoAlertaVivo } from '../types/iot.types';

interface AlertBannerProps {
  alerts: AlertaVivo[];
  onDismiss: (id: string) => void;
  /** Migrado de la página /iot/mapa: resuelve la alerta en el servidor. */
  onResolve?: (serverAlertId: string) => void;
  resolvingId?: string | null;
}

interface AlertaEstilo {
  label: string;
  containerClassName: string;
  badgeClassName: string;
  dotClassName: string;
}

const ESTILO_POR_TIPO: Record<TipoAlertaVivo, AlertaEstilo> = {
  offline: {
    label: 'Desconexión',
    containerClassName: 'border-red-200 bg-red-50',
    badgeClassName: 'bg-red-100 text-red-700 ring-red-200',
    dotClassName: 'bg-red-500',
  },
  bateriaBaja: {
    label: 'Batería baja',
    containerClassName: 'border-amber-200 bg-amber-50',
    badgeClassName: 'bg-amber-100 text-amber-700 ring-amber-200',
    dotClassName: 'bg-amber-500',
  },
  riego: {
    label: 'Riego disparado',
    containerClassName: 'border-emerald-200 bg-emerald-50',
    badgeClassName: 'bg-emerald-100 text-emerald-700 ring-emerald-200',
    dotClassName: 'bg-emerald-500',
  },
  umbral: {
    label: 'Umbral alcanzado',
    containerClassName: 'border-indigo-200 bg-indigo-50',
    badgeClassName: 'bg-indigo-100 text-indigo-700 ring-indigo-200',
    dotClassName: 'bg-indigo-500',
  },
};

export function AlertBanner({
  alerts,
  onDismiss,
  onResolve,
  resolvingId,
}: AlertBannerProps) {
  if (alerts.length === 0) {
    return null;
  }

  return (
    <div className="space-y-2" role="status" aria-live="polite">
      {alerts.map((alert) => {
        const estilo = ESTILO_POR_TIPO[alert.tipo];

        return (
          <div
            key={alert.id}
            className={`flex items-start gap-3 rounded-2xl border px-4 py-3 shadow-sm ${estilo.containerClassName}`}
          >
            <span
              className={`mt-1 h-2.5 w-2.5 shrink-0 rounded-full ${estilo.dotClassName}`}
            />
            <div className="min-w-0 flex-1">
              <div className="flex flex-wrap items-center gap-2">
                <span
                  className={`rounded-full px-2 py-0.5 text-[10px] font-bold ring-1 ring-inset ${estilo.badgeClassName}`}
                >
                  {estilo.label}
                </span>
                <span className="text-sm font-bold text-slate-800">
                  {alert.titulo}
                </span>
              </div>
              <p className="mt-1 text-xs text-slate-600">{alert.mensaje}</p>
              <p className="mt-1 text-[11px] text-slate-400">
                {formatDateTime(alert.timestamp)}
              </p>
            </div>
            <div className="flex shrink-0 flex-col items-end gap-1">
              {alert.serverAlertId && onResolve && (
                <button
                  type="button"
                  onClick={() => onResolve(alert.serverAlertId!)}
                  disabled={resolvingId === alert.serverAlertId}
                  className="rounded-full bg-white px-2.5 py-1 text-[10px] font-bold text-emerald-700 ring-1 ring-inset ring-emerald-200 transition hover:bg-emerald-50 disabled:cursor-not-allowed disabled:opacity-60"
                >
                  {resolvingId === alert.serverAlertId
                    ? 'Resolviendo…'
                    : 'Marcar como resuelto'}
                </button>
              )}
              <button
                type="button"
                onClick={() => onDismiss(alert.id)}
                aria-label="Descartar alerta"
                className="rounded-full p-1.5 text-slate-500 transition hover:bg-white/70 hover:text-slate-700"
              >
                <CloseIcon className="h-4 w-4" />
              </button>
            </div>
          </div>
        );
      })}
    </div>
  );
}

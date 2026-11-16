import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ServicesNav } from '../../components/services/ServicesNav';
import {
  ESTADO_PROYECTO_LABEL,
  ESTADO_PROYECTO_STYLE,
  formatCurrency,
  formatDate,
} from '../../components/services/serviceUtils';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type { EstadoProyecto, ProyectoSummary } from '../../types/services.types';

const ESTADOS: EstadoProyecto[] = [
  'Solicitud',
  'VisitaTecnica',
  'PresupuestoEnviado',
  'DisenoAprobado',
  'Contratado',
  'EnEjecucion',
  'Finalizado',
  'Cancelado',
];

export function ProjectsListPage() {
  const [proyectos, setProyectos] = useState<ProyectoSummary[]>([]);
  const [estado, setEstado] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadProjects = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const data = await servicesApi.listProjects(estado ? { estado } : {});
      setProyectos(data);
    } catch (caught) {
      setError(toServicesUserMessage(caught));
    } finally {
      setIsLoading(false);
    }
  }, [estado]);

  useEffect(() => {
    void loadProjects();
  }, [loadProjects]);

  return (
    <div className="min-h-screen bg-slate-50">
      <ServicesNav />

      <main className="mx-auto max-w-7xl px-4 py-6">
        <header className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">
              Seguimiento
            </p>
            <h1 className="mt-1 text-2xl font-bold text-slate-900 sm:text-3xl">
              Proyectos de paisajismo
            </h1>
            <p className="mt-1 text-sm text-slate-600">
              Del requerimiento inicial a la ejecución de la obra.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <select
              value={estado}
              onChange={(event) => setEstado(event.target.value)}
              className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              aria-label="Filtrar por estado"
            >
              <option value="">Todos los estados</option>
              {ESTADOS.map((item) => (
                <option key={item} value={item}>
                  {ESTADO_PROYECTO_LABEL[item]}
                </option>
              ))}
            </select>

            <Link
              to="/services/catalog"
              className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
            >
              Nueva solicitud
            </Link>
          </div>
        </header>

        {error && (
          <div className="mb-4 flex flex-col gap-2 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700 sm:flex-row sm:items-center sm:justify-between">
            <span>{error}</span>
            <button
              type="button"
              onClick={() => void loadProjects()}
              className="self-start rounded-lg border border-rose-300 px-3 py-1 text-xs font-semibold hover:bg-rose-100"
            >
              Reintentar
            </button>
          </div>
        )}

        {isLoading ? (
          <div className="space-y-3">
            {[0, 1, 2].map((item) => (
              <div key={item} className="h-28 animate-pulse rounded-xl bg-slate-200" />
            ))}
          </div>
        ) : proyectos.length === 0 ? (
          <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
            <p className="text-sm text-slate-500">
              No hay proyectos {estado ? 'en este estado' : 'registrados'} todavía.
            </p>
            <Link
              to="/services/catalog"
              className="mt-3 inline-block rounded-lg border border-emerald-200 px-4 py-2 text-sm font-semibold text-emerald-700 hover:bg-emerald-50"
            >
              Solicitar un servicio
            </Link>
          </div>
        ) : (
          <div className="space-y-3">
            {proyectos.map((proyecto) => {
              const avance =
                proyecto.presupuestoTotal > 0
                  ? Math.min(100, Math.round((proyecto.montoPagado / proyecto.presupuestoTotal) * 100))
                  : 0;

              return (
                <Link
                  key={proyecto.id}
                  to={`/services/projects/${proyecto.id}`}
                  className="block rounded-xl border border-slate-200 bg-white p-4 shadow-sm transition hover:border-emerald-200 hover:shadow-md"
                >
                  <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                    <div className="min-w-0">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className={`rounded-full px-2 py-0.5 text-xs font-semibold ${ESTADO_PROYECTO_STYLE[proyecto.estado]}`}>
                          {ESTADO_PROYECTO_LABEL[proyecto.estado]}
                        </span>
                        <span className="font-mono text-xs text-slate-400">{proyecto.codigoProyecto}</span>
                      </div>
                      <h2 className="mt-1 truncate text-base font-semibold text-slate-900">
                        {proyecto.nombreProyecto}
                      </h2>
                      <p className="truncate text-sm text-slate-500">{proyecto.direccionObra}</p>
                      <p className="mt-1 text-xs text-slate-400">
                        Creado el {formatDate(proyecto.fechaCreacion)} · {proyecto.totalArchivos} archivo(s) ·{' '}
                        {proyecto.totalCuotas} cuota(s)
                      </p>
                    </div>

                    <div className="shrink-0 sm:text-right">
                      <p className="text-xs uppercase tracking-wide text-slate-400">Presupuesto</p>
                      <p className="text-lg font-bold text-slate-900">
                        {formatCurrency(proyecto.presupuestoTotal)}
                      </p>
                      <p className="text-xs text-emerald-700">
                        Pagado {formatCurrency(proyecto.montoPagado)}
                      </p>
                    </div>
                  </div>

                  <div className="mt-3">
                    <div className="h-1.5 overflow-hidden rounded-full bg-slate-100">
                      <div
                        className="h-full rounded-full bg-emerald-500"
                        style={{ width: `${avance}%` }}
                      />
                    </div>
                    <div className="mt-1 flex items-center justify-between text-[11px] text-slate-400">
                      <span>{avance}% pagado</span>
                      {proyecto.tieneContrato && <span className="text-emerald-600">Contrato firmado</span>}
                    </div>
                  </div>
                </Link>
              );
            })}
          </div>
        )}
      </main>
    </div>
  );
}

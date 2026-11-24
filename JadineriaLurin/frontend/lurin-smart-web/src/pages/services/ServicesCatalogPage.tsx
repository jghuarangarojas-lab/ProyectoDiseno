import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { ServicesNav } from '../../components/services/ServicesNav';
import { ServiceRequestModal } from '../../components/services/ServiceRequestModal';
import {
  CATEGORIA_STYLE,
  formatCurrency,
} from '../../components/services/serviceUtils';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type { ServicioCatalogo } from '../../types/services.types';

export function ServicesCatalogPage() {
  const navigate = useNavigate();
  const [servicios, setServicios] = useState<ServicioCatalogo[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [selected, setSelected] = useState<ServicioCatalogo | null>(null);

  const loadCatalog = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const data = await servicesApi.listCatalog();
      setServicios(data.filter((servicio) => servicio.activo));
    } catch (caught) {
      setError(toServicesUserMessage(caught));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadCatalog();
  }, [loadCatalog]);

  return (
    <div className="min-h-screen bg-slate-50">
      <ServicesNav />

      <main className="mx-auto max-w-7xl px-4 py-6">
        <header className="mb-6">
          <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">
            Jardinería Lurín Smart
          </p>
          <h1 className="mt-1 text-2xl font-bold text-slate-900 sm:text-3xl">
            Catálogo de servicios
          </h1>
          <p className="mt-1 max-w-2xl text-sm text-slate-600">
            Diseño de paisajismo, mantenimiento periódico y control de plagas. Solicita un
            servicio y el equipo coordinará la visita técnica.
          </p>
        </header>

        {error && (
          <div className="mb-4 flex flex-col gap-2 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700 sm:flex-row sm:items-center sm:justify-between">
            <span>{error}</span>
            <button
              type="button"
              onClick={() => void loadCatalog()}
              className="self-start rounded-lg border border-rose-300 px-3 py-1 text-xs font-semibold hover:bg-rose-100"
            >
              Reintentar
            </button>
          </div>
        )}

        {isLoading ? (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {[0, 1, 2].map((item) => (
              <div key={item} className="h-72 animate-pulse rounded-xl bg-slate-200" />
            ))}
          </div>
        ) : servicios.length === 0 ? (
          <p className="rounded-xl border border-slate-200 bg-white p-6 text-center text-sm text-slate-500">
            No hay servicios disponibles por el momento.
          </p>
        ) : (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {servicios.map((servicio) => (
              <article
                key={servicio.id}
                className="flex flex-col overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm transition hover:-translate-y-0.5 hover:shadow-md"
              >
                {servicio.imagenUrl ? (
                  <>
                    <img
                      src={servicio.imagenUrl}
                      alt={servicio.nombre}
                      loading="lazy"
                      onError={(event) => {
                        event.currentTarget.style.display = 'none';
                        event.currentTarget.nextElementSibling?.classList.remove('hidden');
                      }}
                      className="h-40 w-full object-cover"
                    />
                    <div className="hidden h-40 items-center justify-center bg-emerald-50 text-4xl">
                      🌿
                    </div>
                  </>
                ) : (
                  <div className="flex h-40 items-center justify-center bg-emerald-50 text-4xl">🌿</div>
                )}

                <div className="flex flex-1 flex-col gap-2 p-4">
                  <span
                    className={`self-start rounded-full px-2 py-0.5 text-xs font-semibold ${CATEGORIA_STYLE[servicio.categoria]}`}
                  >
                    {servicio.categoria === 'ControlPlagas' ? 'Control de plagas' : servicio.categoria}
                  </span>
                  <h2 className="text-base font-semibold text-slate-900">{servicio.nombre}</h2>
                  <p className="flex-1 text-sm text-slate-600">{servicio.descripcion}</p>
                  <div className="mt-1 flex items-center justify-between gap-2">
                    <div>
                      <p className="text-[11px] uppercase tracking-wide text-slate-400">Desde</p>
                      <p className="text-lg font-bold text-emerald-700">
                        {formatCurrency(servicio.precioReferencial)}
                      </p>
                    </div>
                    <button
                      type="button"
                      onClick={() => setSelected(servicio)}
                      className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
                    >
                      Solicitar
                    </button>
                  </div>
                </div>
              </article>
            ))}
          </div>
        )}
      </main>

      <ServiceRequestModal
        isOpen={selected !== null}
        servicio={selected}
        onClose={() => setSelected(null)}
        onCreated={(proyecto) => {
          navigate(`/services/projects/${proyecto.id}`);
        }}
      />
    </div>
  );
}

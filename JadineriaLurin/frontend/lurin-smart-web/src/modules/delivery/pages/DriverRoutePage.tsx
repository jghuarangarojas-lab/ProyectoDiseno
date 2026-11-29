import { useCallback, useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { useLocation, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeftIcon } from '../../../components/icons';
import { FailedDeliveryModal } from '../components/FailedDeliveryModal';
import { PodCaptureModal } from '../components/PodCaptureModal';
import { VehicleCapacityGauge } from '../components/VehicleCapacityGauge';
import { deliveryApi, deliveryApiMessage, resolveDeliveryFileUrl } from '../services/deliveryApi';
import {
  ORDER_STATUS_LABEL,
  ROUTE_STATUS_LABEL,
  type FailedDeliverySubmission,
  type OrdenDespacho,
  type PodSubmission,
  type RutaDetalle,
  type RutaSummary,
} from '../types/delivery.types';

export const DriverRoutePage: React.FC = () => {
  const { routeId } = useParams<{ routeId: string }>();
  const navigate = useNavigate();
  const location = useLocation();

  const [rutas, setRutas] = useState<RutaSummary[]>([]);
  const [selectedRouteId, setSelectedRouteId] = useState(routeId ?? '');
  const [ruta, setRuta] = useState<RutaDetalle | null>(null);
  const [loading, setLoading] = useState(true);
  const [podOrden, setPodOrden] = useState<OrdenDespacho | null>(null);
  const [failOrden, setFailOrden] = useState<OrdenDespacho | null>(null);
  const [actionOrdenId, setActionOrdenId] = useState<string | null>(null);

  useEffect(() => {
    if (routeId) setSelectedRouteId(routeId);
  }, [routeId]);

  useEffect(() => {
    let activo = true;
    const cargarRutas = async () => {
      try {
        const data = await deliveryApi.getRoutes();
        if (!activo) return;
        setRutas(data);
        setSelectedRouteId((actual) => actual || data[0]?.id || '');
      } catch (error) {
        if (activo) toast.error(deliveryApiMessage(error));
      } finally {
        if (activo) setLoading(false);
      }
    };
    void cargarRutas();
    return () => {
      activo = false;
    };
  }, []);

  const loadRuta = useCallback(async () => {
    if (!selectedRouteId) {
      setRuta(null);
      return;
    }
    try {
      setRuta(await deliveryApi.getRoute(selectedRouteId));
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    }
  }, [selectedRouteId]);

  useEffect(() => {
    void loadRuta();
  }, [loadRuta]);

  const handleStartTransit = async (orden: OrdenDespacho) => {
    setActionOrdenId(orden.id);
    try {
      await deliveryApi.startTransit(orden.id);
      toast.success(`Parada de ${orden.clienteNombre} marcada en tránsito.`);
      await loadRuta();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    } finally {
      setActionOrdenId(null);
    }
  };

  const handlePodSubmit = async (payload: PodSubmission) => {
    if (!podOrden) return;
    try {
      await deliveryApi.registerPod(podOrden.id, payload);
      toast.success('Entrega registrada y constancia generada.');
      setPodOrden(null);
      await loadRuta();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    }
  };

  const handleFailSubmit = async (payload: FailedDeliverySubmission) => {
    if (!failOrden) return;
    try {
      await deliveryApi.registerFailure(failOrden.id, payload);
      toast.success(payload.reagendar ? 'Entrega reagendada.' : 'Incidencia registrada.');
      setFailOrden(null);
      await loadRuta();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    }
  };

  const handleGoBack = () => {
    const previousPath = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname;
    if (previousPath && previousPath !== location.pathname) {
      navigate(-1);
      return;
    }
    navigate('/logistics/dispatch');
  };

  const entregadas = ruta?.ordenes.filter((orden) => orden.estado === 'ENTREGADO').length ?? 0;
  const totalParadas = ruta?.ordenes.length ?? 0;
  const progreso = totalParadas > 0 ? Math.round((entregadas / totalParadas) * 100) : 0;

  return (
    <div className="min-h-screen bg-slate-100 pb-10">
      <header className="sticky top-0 z-20 border-b border-slate-200 bg-white px-4 py-3 shadow-sm">
        <div className="mx-auto flex max-w-3xl items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <button
              onClick={handleGoBack}
              className="flex items-center gap-1 rounded-md px-2 py-1.5 text-sm font-medium text-slate-600 ring-1 ring-slate-300 hover:text-slate-900"
            >
              <ArrowLeftIcon className="h-4 w-4" />
              Volver
            </button>
            <div>
              <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">Jardinería Lurín Smart</p>
              <h1 className="text-lg font-bold text-slate-900">Ruta del repartidor</h1>
            </div>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-3xl space-y-5 px-4 pt-5">
        {loading ? (
          <div className="rounded-xl bg-white p-10 text-center text-slate-500">Cargando rutas...</div>
        ) : (
          <>
            <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
              <label className="block text-sm font-medium text-slate-700">Ruta asignada</label>
              <select
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-emerald-500"
                value={selectedRouteId}
                onChange={(event) => setSelectedRouteId(event.target.value)}
              >
                <option value="">Seleccionar ruta</option>
                {rutas.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.codigoRuta} · {item.zonaDestino} ({ROUTE_STATUS_LABEL[item.estadoRuta]})
                  </option>
                ))}
              </select>
              {rutas.length === 0 && (
                <p className="mt-2 text-sm text-slate-500">No hay rutas disponibles en este momento.</p>
              )}
            </div>

            {!ruta && selectedRouteId && (
              <div className="rounded-xl bg-white p-10 text-center text-slate-500">Cargando detalle de la ruta...</div>
            )}

            {ruta && (
              <>
                <section className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                      <h2 className="text-xl font-bold text-slate-900">{ruta.codigoRuta}</h2>
                      <p className="text-sm text-slate-500">
                        {ruta.fechaDespacho} · {ruta.zonaDestino}
                      </p>
                      <p className="mt-1 text-sm text-slate-700">
                        Repartidor: <span className="font-medium">{ruta.repartidor?.nombre ?? '—'}</span>
                      </p>
                    </div>
                    <span className="rounded-full bg-emerald-50 px-3 py-1 text-xs font-semibold text-emerald-800">
                      {ROUTE_STATUS_LABEL[ruta.estadoRuta]}
                    </span>
                  </div>

                  <div className="mt-4">
                    <div className="mb-1 flex justify-between text-xs font-medium text-slate-600">
                      <span>Progreso de entrega</span>
                      <span>
                        {entregadas}/{totalParadas} · {progreso}%
                      </span>
                    </div>
                    <div className="h-2 w-full overflow-hidden rounded-full bg-slate-200">
                      <div className="h-full rounded-full bg-emerald-500" style={{ width: `${progreso}%` }} />
                    </div>
                  </div>

                  {ruta.vehiculo && (
                    <div className="mt-4 rounded-lg bg-slate-50 p-4">
                      <p className="mb-3 text-sm font-medium text-slate-700">
                        Vehículo {ruta.vehiculo.placa} · {ruta.vehiculo.marcaModelo}
                      </p>
                      <VehicleCapacityGauge
                        compact
                        capacidadKg={ruta.vehiculo.capacidadKg}
                        capacidadVolumenM3={ruta.vehiculo.capacidadVolumenM3}
                        pesoActualKg={ruta.pesoTotalAsignadoKg}
                        volumenActualM3={ruta.volumenTotalAsignadoM3}
                      />
                    </div>
                  )}
                </section>

                <section className="space-y-3">
                  <h3 className="text-base font-semibold text-slate-800">Paradas</h3>
                  {ruta.ordenes.map((orden, index) => {
                    const puedeIniciar =
                      orden.estado === 'PENDIENTE_CONSOLIDACION' || orden.estado === 'PROGRAMADO';
                    const puedeEntregar = orden.estado === 'PROGRAMADO' || orden.estado === 'EN_TRANSITO';
                    const puedeFallar = !['ENTREGADO', 'FALLIDO'].includes(orden.estado);

                    return (
                      <article key={orden.id} className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
                        <div className="flex items-start gap-3">
                          <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-emerald-100 text-sm font-bold text-emerald-800">
                            {index + 1}
                          </span>
                          <div className="min-w-0 flex-1">
                            <div className="flex flex-wrap items-center gap-2">
                              <h4 className="font-semibold text-slate-900">{orden.clienteNombre}</h4>
                              <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs text-slate-600">
                                {ORDER_STATUS_LABEL[orden.estado]}
                              </span>
                            </div>
                            <p className="mt-1 text-sm text-slate-600">{orden.direccionEntrega}</p>
                            <p className="text-xs text-slate-500">
                              {orden.distrito}
                              {orden.referenciaUbicacion ? ` · ${orden.referenciaUbicacion}` : ''}
                            </p>
                            <a
                              href={`tel:${orden.clienteTelefono}`}
                              className="mt-1 inline-block text-sm font-medium text-emerald-700"
                            >
                              {orden.clienteTelefono}
                            </a>
                            <p className="mt-1 text-xs text-slate-500">
                              {orden.pesoKg} kg · {orden.volumenM3} m³
                            </p>
                            {orden.notasEspeciales && (
                              <p className="mt-2 rounded bg-amber-50 p-2 text-xs text-amber-900">
                                Nota: {orden.notasEspeciales}
                              </p>
                            )}
                            {orden.motivoFallo && (
                              <p className="mt-2 rounded bg-red-50 p-2 text-xs text-red-800">
                                Incidencia: {orden.motivoFallo}
                              </p>
                            )}
                          </div>
                        </div>

                        <div className="mt-4 flex flex-wrap gap-2">
                          {puedeIniciar && (
                            <button
                              onClick={() => void handleStartTransit(orden)}
                              disabled={actionOrdenId === orden.id}
                              className="rounded-lg bg-slate-800 px-3 py-2 text-sm font-medium text-white disabled:opacity-50"
                            >
                              {actionOrdenId === orden.id ? 'Actualizando...' : 'Iniciar tránsito'}
                            </button>
                          )}
                          {puedeEntregar && (
                            <button
                              onClick={() => setPodOrden(orden)}
                              className="rounded-lg bg-emerald-600 px-3 py-2 text-sm font-medium text-white"
                            >
                              Registrar entrega
                            </button>
                          )}
                          {puedeFallar && (
                            <button
                              onClick={() => setFailOrden(orden)}
                              className="rounded-lg border border-amber-300 bg-white px-3 py-2 text-sm font-medium text-amber-800"
                            >
                              Registrar incidencia
                            </button>
                          )}
                          {orden.pruebaEntrega && (
                            <a
                              href={resolveDeliveryFileUrl(orden.pruebaEntrega.constanciaPdfUrl)}
                              target="_blank"
                              rel="noreferrer"
                              className="rounded-lg border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700"
                            >
                              Ver constancia
                            </a>
                          )}
                        </div>
                      </article>
                    );
                  })}
                </section>
              </>
            )}
          </>
        )}
      </main>

      <PodCaptureModal
        isOpen={podOrden !== null}
        orden={podOrden}
        onClose={() => setPodOrden(null)}
        onSubmit={handlePodSubmit}
      />
      <FailedDeliveryModal
        isOpen={failOrden !== null}
        orden={failOrden}
        onClose={() => setFailOrden(null)}
        onSubmit={handleFailSubmit}
      />
    </div>
  );
};

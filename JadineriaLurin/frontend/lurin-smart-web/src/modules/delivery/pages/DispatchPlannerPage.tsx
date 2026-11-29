import { useEffect, useMemo, useState } from 'react';
import toast from 'react-hot-toast';
import { useNavigate } from 'react-router-dom';
import { FleetModal } from '../components/FleetModal';
import { VehicleCapacityGauge } from '../components/VehicleCapacityGauge';
import { deliveryApi, deliveryApiMessage } from '../services/deliveryApi';
import { commercialApi } from '../../commercial/services/commercialApi';
import type { VentaSummary } from '../../commercial/types/commercial.types';
import {
  ORDER_STATUS_LABEL,
  ROUTE_STATUS_LABEL,
  VEHICLE_STATUS_LABEL,
  type CreateOrdenFromSaleDto,
  type OrdenDespacho,
  type RutaDetalle,
  type RutaSummary,
  type Vehiculo,
  type DriverLegacy,
} from '../types/delivery.types';

const format = (value: number, digits = 2) =>
  new Intl.NumberFormat('es-PE', {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(value);

const today = () => new Date().toISOString().slice(0, 10);

interface SaleForm {
  saleId: string;
  phone: string;
  address: string;
  district: string;
  reference: string;
  notes: string;
  weightKg: string;
  volumeM3: string;
}

const initialSaleForm: SaleForm = {
  saleId: '',
  phone: '',
  address: '',
  district: 'Lurín',
  reference: '',
  notes: '',
  weightKg: '1',
  volumeM3: '0.1',
};

export const DispatchPlannerPage: React.FC = () => {
  const navigate = useNavigate();

  const [vehiculos, setVehiculos] = useState<Vehiculo[]>([]);
  const [ordenes, setOrdenes] = useState<OrdenDespacho[]>([]);
  const [rutas, setRutas] = useState<RutaSummary[]>([]);
  const [repartidores, setRepartidores] = useState<DriverLegacy[]>([]);
  const [rutaDetalle, setRutaDetalle] = useState<RutaDetalle | null>(null);
  const [seleccionadas, setSeleccionadas] = useState<Set<string>>(new Set());
  const [filtroDistrito, setFiltroDistrito] = useState('');
  const [fleetModalOpen, setFleetModalOpen] = useState(false);
  const [loading, setLoading] = useState(true);
  const [creandoRuta, setCreandoRuta] = useState(false);
  const [creandoOrden, setCreandoOrden] = useState(false);
  const [ventas, setVentas] = useState<VentaSummary[]>([]);

  const [rutaForm, setRutaForm] = useState({
    vehiculoId: '',
    repartidorId: '',
    fechaDespacho: today(),
    zonaDestino: 'Lurín',
  });
  const [saleForm, setSaleForm] = useState<SaleForm>(initialSaleForm);

  const load = async () => {
    setLoading(true);
    try {
      const [vehiculosData, ordenesData, rutasData, repartidoresData, ventasData] = await Promise.all([
        deliveryApi.getVehicles(true),
        deliveryApi.getPendingOrders(),
        deliveryApi.getRoutes(),
        deliveryApi.getDrivers(true),
        // Si ms-commercial no responde, la planificación sigue funcionando.
        commercialApi.getSales({ page: 1, pageSize: 100 }).catch(() => [] as VentaSummary[]),
      ]);

      setVentas(ventasData);
      setVehiculos(vehiculosData);
      setOrdenes(ordenesData);
      setRutas(rutasData);
      setRepartidores(repartidoresData);
      setRutaForm((form) => ({
        ...form,
        vehiculoId: form.vehiculoId || vehiculosData[0]?.id || '',
        repartidorId: form.repartidorId || repartidoresData[0]?.id || '',
      }));
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const ordenesFiltradas = useMemo(
    () =>
      filtroDistrito.trim()
        ? ordenes.filter((orden) =>
            orden.distrito.toLocaleLowerCase().includes(filtroDistrito.trim().toLocaleLowerCase()),
          )
        : ordenes,
    [ordenes, filtroDistrito],
  );

  const ordenesSeleccionadas = useMemo(
    () => ordenes.filter((orden) => seleccionadas.has(orden.id)).sort((a, b) => a.ventaId.localeCompare(b.ventaId)),
    [ordenes, seleccionadas],
  );

  const totalPeso = ordenesSeleccionadas.reduce((sum, orden) => sum + orden.pesoKg, 0);
  const totalVolumen = ordenesSeleccionadas.reduce((sum, orden) => sum + orden.volumenM3, 0);
  const vehiculoSeleccionado = vehiculos.find((vehiculo) => vehiculo.id === rutaForm.vehiculoId) ?? null;
  const excedeCapacidad = vehiculoSeleccionado
    ? totalPeso > vehiculoSeleccionado.capacidadKg || totalVolumen > vehiculoSeleccionado.capacidadVolumenM3
    : false;

  const toggleOrden = (ordenId: string) => {
    setSeleccionadas((anterior) => {
      const siguiente = new Set(anterior);
      if (siguiente.has(ordenId)) siguiente.delete(ordenId);
      else siguiente.add(ordenId);
      return siguiente;
    });
  };

  const seleccionarTodas = () => {
    setSeleccionadas(new Set(ordenesFiltradas.map((orden) => orden.id)));
  };

  const limpiarSeleccion = () => setSeleccionadas(new Set());

  const handleCrearRuta = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!rutaForm.vehiculoId || !rutaForm.repartidorId || ordenesSeleccionadas.length === 0) {
      toast.error('Selecciona vehículo, repartidor y al menos una orden.');
      return;
    }
    if (excedeCapacidad) {
      toast.error('La carga seleccionada excede la capacidad del vehículo.');
      return;
    }

    setCreandoRuta(true);
    try {
      const ruta = await deliveryApi.createRoute({
        vehiculoId: rutaForm.vehiculoId,
        repartidorId: rutaForm.repartidorId,
        fechaDespacho: rutaForm.fechaDespacho,
        zonaDestino: rutaForm.zonaDestino.trim(),
        ordenesIds: ordenesSeleccionadas.map((orden) => orden.id),
      });
      toast.success(`Ruta ${ruta.codigoRuta} creada con ${ruta.ordenes.length} paradas.`);
      setRutaDetalle(ruta);
      limpiarSeleccion();
      setRutaForm((form) => ({ ...form, vehiculoId: '' }));
      await load();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    } finally {
      setCreandoRuta(false);
    }
  };

  const handleVerRuta = async (rutaId: string) => {
    try {
      setRutaDetalle(await deliveryApi.getRoute(rutaId));
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    }
  };

  const handleMoverParada = async (index: number, direccion: -1 | 1) => {
    if (!rutaDetalle) return;
    const destino = index + direccion;
    if (destino < 0 || destino >= rutaDetalle.ordenes.length) return;

    const ordenesReordenadas = [...rutaDetalle.ordenes];
    [ordenesReordenadas[index], ordenesReordenadas[destino]] = [
      ordenesReordenadas[destino],
      ordenesReordenadas[index],
    ];

    try {
      const actualizada = await deliveryApi.reorderStops(rutaDetalle.id, {
        paradas: ordenesReordenadas.map((orden, posicion) => ({
          ordenDespachoId: orden.id,
          nuevoOrdenSecuencia: posicion + 1,
        })),
      });
      setRutaDetalle(actualizada);
      await load();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    }
  };

  const ventaCodigo = (ventaId: string): string =>
    ventas.find((venta) => venta.id === ventaId)?.codigoVenta ?? 'Venta no disponible';

  const handleCrearOrden = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!saleForm.saleId.trim() || !saleForm.address.trim() || !saleForm.phone.trim()) {
      toast.error('Selecciona una venta e indica el teléfono y la dirección de entrega.');
      return;
    }
    if (!ventas.some((venta) => venta.id === saleForm.saleId.trim())) {
      toast.error('Selecciona una venta válida de la lista.');
      return;
    }
    if (creandoOrden) return;

    const dto: CreateOrdenFromSaleDto = {
      saleId: saleForm.saleId.trim(),
      phone: saleForm.phone.trim(),
      address: saleForm.address.trim(),
      district: saleForm.district.trim() || undefined,
      reference: saleForm.reference.trim() || undefined,
      notes: saleForm.reference.trim() || undefined,
      weightKg: Number(saleForm.weightKg),
      volumeM3: Number(saleForm.volumeM3),
    };

    setCreandoOrden(true);
    try {
      await deliveryApi.createOrderFromSale(dto);
      toast.success(`Orden de ${ventaCodigo(saleForm.saleId)} creada y pendiente de consolidación.`);
      setSaleForm(initialSaleForm);
      await load();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    } finally {
      setCreandoOrden(false);
    }
  };

  const inputClass =
    'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-emerald-500 focus:ring-2 focus:ring-emerald-100';

  return (
    <div className="min-h-screen bg-slate-50 p-4 lg:p-8">
      <header className="mb-6 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Planificador de despacho</h1>
          <p className="text-sm text-slate-500">
            Consolida ventas, respeta la capacidad de la flota y secuencia las paradas de última milla.
          </p>
        </div>
        <button
          onClick={() => setFleetModalOpen(true)}
          className="rounded-lg bg-slate-900 px-4 py-2 text-sm font-semibold text-white hover:bg-slate-800"
        >
          + Registrar vehículo
        </button>
      </header>

      {loading ? (
        <div className="rounded-xl bg-white p-10 text-center text-slate-500">Cargando datos de logística...</div>
      ) : (
        <div className="grid grid-cols-1 gap-6 xl:grid-cols-3">
          <section className="space-y-6 xl:col-span-2">
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <div className="mb-4 flex items-center justify-between">
                <h2 className="text-lg font-semibold text-slate-800">Órdenes pendientes</h2>
                <div className="flex items-center gap-2">
                  <input
                    className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm"
                    placeholder="Filtrar distrito"
                    value={filtroDistrito}
                    onChange={(event) => setFiltroDistrito(event.target.value)}
                  />
                  <button onClick={seleccionarTodas} className="text-sm font-medium text-emerald-700 hover:underline">
                    Seleccionar todo
                  </button>
                </div>
              </div>

              {ordenesFiltradas.length === 0 ? (
                <p className="rounded-lg bg-slate-50 p-6 text-center text-sm text-slate-500">
                  No hay órdenes pendientes de consolidación.
                </p>
              ) : (
                <div className="max-h-96 space-y-2 overflow-y-auto pr-1">
                  {ordenesFiltradas.map((orden) => (
                    <label
                      key={orden.id}
                      className={`flex cursor-pointer items-start gap-3 rounded-lg border p-3 transition ${
                        seleccionadas.has(orden.id)
                          ? 'border-emerald-400 bg-emerald-50'
                          : 'border-slate-200 hover:border-slate-300'
                      }`}
                    >
                      <input
                        type="checkbox"
                        checked={seleccionadas.has(orden.id)}
                        onChange={() => toggleOrden(orden.id)}
                        className="mt-1 h-4 w-4 rounded border-slate-300 text-emerald-600"
                      />
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-medium text-slate-800">{orden.clienteNombre}</span>
                          <span className="rounded-full bg-indigo-50 px-2 py-0.5 text-xs font-medium text-indigo-700">
                            {ventaCodigo(orden.ventaId)}
                          </span>
                          <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs text-slate-600">
                            {ORDER_STATUS_LABEL[orden.estado]}
                          </span>
                        </div>
                        <p className="truncate text-sm text-slate-600">{orden.direccionEntrega}</p>
                        <p className="text-xs text-slate-500">
                          {format(orden.pesoKg)} kg · {format(orden.volumenM3, 3)} m³ · {orden.distrito}
                        </p>
                      </div>
                    </label>
                  ))}
                </div>
              )}
            </div>

            <form onSubmit={handleCrearRuta} className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <h2 className="mb-4 text-lg font-semibold text-slate-800">Nueva ruta de despacho</h2>
              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <label className="space-y-1">
                  <span className="text-sm font-medium text-slate-700">Vehículo</span>
                  <select
                    className={inputClass}
                    value={rutaForm.vehiculoId}
                    onChange={(event) => setRutaForm({ ...rutaForm, vehiculoId: event.target.value })}
                    required
                  >
                    <option value="">Seleccionar vehículo</option>
                    {vehiculos.map((vehiculo) => (
                      <option key={vehiculo.id} value={vehiculo.id}>
                        {vehiculo.placa} · {vehiculo.marcaModelo} ({VEHICLE_STATUS_LABEL[vehiculo.estado]})
                      </option>
                    ))}
                  </select>
                </label>
                <label className="space-y-1">
                  <span className="text-sm font-medium text-slate-700">Repartidor</span>
                  <select
                    className={inputClass}
                    value={rutaForm.repartidorId}
                    onChange={(event) => setRutaForm({ ...rutaForm, repartidorId: event.target.value })}
                    required
                  >
                    <option value="">Seleccionar repartidor</option>
                    {repartidores.map((repartidor) => (
                      <option key={repartidor.id} value={repartidor.id}>
                        {repartidor.name} · {repartidor.phone}
                      </option>
                    ))}
                  </select>
                </label>
                <label className="space-y-1">
                  <span className="text-sm font-medium text-slate-700">Fecha de despacho</span>
                  <input
                    className={inputClass}
                    type="date"
                    value={rutaForm.fechaDespacho}
                    onChange={(event) => setRutaForm({ ...rutaForm, fechaDespacho: event.target.value })}
                    required
                  />
                </label>
                <label className="space-y-1">
                  <span className="text-sm font-medium text-slate-700">Zona destino</span>
                  <input
                    className={inputClass}
                    value={rutaForm.zonaDestino}
                    onChange={(event) => setRutaForm({ ...rutaForm, zonaDestino: event.target.value })}
                    maxLength={120}
                    required
                  />
                </label>
              </div>

              {vehiculoSeleccionado && (
                <div className="mt-4 rounded-lg border border-slate-200 bg-slate-50 p-4">
                  <VehicleCapacityGauge
                    capacidadKg={vehiculoSeleccionado.capacidadKg}
                    capacidadVolumenM3={vehiculoSeleccionado.capacidadVolumenM3}
                    pesoActualKg={totalPeso}
                    volumenActualM3={totalVolumen}
                  />
                </div>
              )}

              <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 pt-4">
                <p className="text-sm text-slate-600">
                  {ordenesSeleccionadas.length} orden(es) · {format(totalPeso)} kg · {format(totalVolumen, 3)} m³
                </p>
                <div className="flex gap-2">
                  <button
                    type="button"
                    onClick={limpiarSeleccion}
                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                  >
                    Limpiar
                  </button>
                  <button
                    type="submit"
                    disabled={creandoRuta || ordenesSeleccionadas.length === 0 || excedeCapacidad}
                    className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                  >
                    {creandoRuta ? 'Creando...' : 'Crear ruta'}
                  </button>
                </div>
              </div>
            </form>

            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <h2 className="mb-4 text-lg font-semibold text-slate-800">Rutas planificadas</h2>
              {rutas.length === 0 ? (
                <p className="text-sm text-slate-500">Aún no hay rutas registradas.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="w-full text-left text-sm">
                    <thead className="text-xs uppercase tracking-wide text-slate-500">
                      <tr>
                        <th className="py-2">Código</th>
                        <th className="py-2">Fecha</th>
                        <th className="py-2">Zona</th>
                        <th className="py-2">Vehículo</th>
                        <th className="py-2">Estado</th>
                        <th className="py-2 text-right">Paradas</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {rutas.map((ruta) => (
                        <tr
                          key={ruta.id}
                          onClick={() => void handleVerRuta(ruta.id)}
                          className={`cursor-pointer hover:bg-slate-50 ${
                            rutaDetalle?.id === ruta.id ? 'bg-emerald-50' : ''
                          }`}
                        >
                          <td className="py-2 font-medium text-slate-800">{ruta.codigoRuta}</td>
                          <td className="py-2 text-slate-600">{ruta.fechaDespacho}</td>
                          <td className="py-2 text-slate-600">{ruta.zonaDestino}</td>
                          <td className="py-2 text-slate-600">{ruta.placaVehiculo ?? '—'}</td>
                          <td className="py-2 text-slate-600">{ROUTE_STATUS_LABEL[ruta.estadoRuta]}</td>
                          <td className="py-2 text-right text-slate-600">
                            {ruta.paradasCompletadas}/{ruta.totalParadas}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            {rutaDetalle && (
              <div className="rounded-xl border border-emerald-200 bg-white p-5 shadow-sm">
                <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h2 className="text-lg font-semibold text-slate-800">Secuencia de {rutaDetalle.codigoRuta}</h2>
                    <p className="text-sm text-slate-500">
                      {ROUTE_STATUS_LABEL[rutaDetalle.estadoRuta]} · {rutaDetalle.repartidor?.nombre ?? 'Sin repartidor'}
                    </p>
                  </div>
                  <button
                    onClick={() => navigate(`/logistics/driver/route/${rutaDetalle.id}`)}
                    className="rounded-lg bg-slate-900 px-3 py-2 text-sm font-semibold text-white hover:bg-slate-800"
                  >
                    Abrir app del repartidor
                  </button>
                </div>
                <ol className="space-y-2">
                  {rutaDetalle.ordenes.map((orden, index) => (
                    <li
                      key={orden.id}
                      className="flex items-center gap-3 rounded-lg border border-slate-200 p-3 text-sm"
                    >
                      <span className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-emerald-100 text-xs font-bold text-emerald-800">
                        {index + 1}
                      </span>
                      <div className="min-w-0 flex-1">
                        <p className="font-medium text-slate-800">{orden.clienteNombre}</p>
                        <p className="truncate text-slate-500">{orden.direccionEntrega}</p>
                      </div>
                      <span className="text-xs text-slate-500">{ORDER_STATUS_LABEL[orden.estado]}</span>
                      <div className="flex flex-col gap-1">
                        <button
                          onClick={() => void handleMoverParada(index, -1)}
                          disabled={index === 0}
                          className="rounded border border-slate-200 px-2 text-xs text-slate-600 disabled:opacity-30"
                          aria-label="Subir parada"
                        >
                          ↑
                        </button>
                        <button
                          onClick={() => void handleMoverParada(index, 1)}
                          disabled={index === rutaDetalle.ordenes.length - 1}
                          className="rounded border border-slate-200 px-2 text-xs text-slate-600 disabled:opacity-30"
                          aria-label="Bajar parada"
                        >
                          ↓
                        </button>
                      </div>
                    </li>
                  ))}
                </ol>
              </div>
            )}
          </section>

          <aside className="space-y-6">
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <h2 className="mb-4 text-lg font-semibold text-slate-800">Flota disponible</h2>
              <div className="space-y-3">
                {vehiculos.length === 0 && <p className="text-sm text-slate-500">Registra tu primer vehículo.</p>}
                {vehiculos.map((vehiculo) => (
                  <div key={vehiculo.id} className="rounded-lg border border-slate-200 p-3">
                    <div className="flex items-center justify-between">
                      <span className="font-semibold text-slate-800">{vehiculo.placa}</span>
                      <span className="text-xs text-slate-500">{VEHICLE_STATUS_LABEL[vehiculo.estado]}</span>
                    </div>
                    <p className="text-xs text-slate-500">{vehiculo.marcaModelo}</p>
                    <div className="mt-2">
                      <VehicleCapacityGauge
                        compact
                        capacidadKg={vehiculo.capacidadKg}
                        capacidadVolumenM3={vehiculo.capacidadVolumenM3}
                      />
                    </div>
                  </div>
                ))}
              </div>
            </div>

            <form onSubmit={handleCrearOrden} className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <h2 className="mb-1 text-lg font-semibold text-slate-800">Nueva orden desde venta</h2>
              <p className="mb-4 text-xs text-slate-500">
                Selecciona la venta por su código legible; el identificador técnico se envía automáticamente.
              </p>
              <div className="space-y-3">
                <label className="block space-y-1">
                  <span className="text-sm font-medium text-slate-700">Venta de origen</span>
                  <select
                    className={inputClass}
                    value={saleForm.saleId}
                    onChange={(event) => setSaleForm({ ...saleForm, saleId: event.target.value })}
                    required
                  >
                    <option value="">Selecciona una venta...</option>
                    {ventas.map((venta) => (
                      <option key={venta.id} value={venta.id}>
                        {venta.codigoVenta} · {venta.clienteNombre}
                      </option>
                    ))}
                  </select>
                  {ventas.length === 0 && (
                    <p className="text-xs text-amber-600">No se pudieron cargar las ventas de ms-commercial.</p>
                  )}
                </label>
                <label className="block space-y-1">
                  <span className="text-sm font-medium text-slate-700">Teléfono</span>
                  <input
                    className={inputClass}
                    value={saleForm.phone}
                    onChange={(event) => setSaleForm({ ...saleForm, phone: event.target.value })}
                    placeholder="999888777"
                    required
                  />
                </label>
                <label className="block space-y-1">
                  <span className="text-sm font-medium text-slate-700">Dirección</span>
                  <input
                    className={inputClass}
                    value={saleForm.address}
                    onChange={(event) => setSaleForm({ ...saleForm, address: event.target.value })}
                    required
                  />
                </label>
                <div className="grid grid-cols-2 gap-3">
                  <label className="block space-y-1">
                    <span className="text-sm font-medium text-slate-700">Distrito</span>
                    <input
                      className={inputClass}
                      value={saleForm.district}
                      onChange={(event) => setSaleForm({ ...saleForm, district: event.target.value })}
                    />
                  </label>
                  <label className="block space-y-1">
                    <span className="text-sm font-medium text-slate-700">Peso (kg)</span>
                    <input
                      className={inputClass}
                      type="number"
                      min="0.001"
                      step="0.001"
                      value={saleForm.weightKg}
                      onChange={(event) => setSaleForm({ ...saleForm, weightKg: event.target.value })}
                    />
                  </label>
                </div>
                <label className="block space-y-1">
                  <span className="text-sm font-medium text-slate-700">Volumen (m³)</span>
                  <input
                    className={inputClass}
                    type="number"
                    min="0.001"
                    step="0.001"
                    value={saleForm.volumeM3}
                    onChange={(event) => setSaleForm({ ...saleForm, volumeM3: event.target.value })}
                  />
                </label>
                <label className="block space-y-1">
                  <span className="text-sm font-medium text-slate-700">Referencia / notas</span>
                  <textarea
                    className={inputClass}
                    rows={2}
                    value={saleForm.reference}
                    onChange={(event) => setSaleForm({ ...saleForm, reference: event.target.value })}
                  />
                </label>
                <button
                  type="submit"
                  disabled={creandoOrden || !saleForm.saleId}
                  className="w-full rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                >
                  {creandoOrden ? 'Creando...' : 'Crear orden'}
                </button>
              </div>
            </form>
          </aside>
        </div>
      )}

      <FleetModal
        isOpen={fleetModalOpen}
        onClose={() => setFleetModalOpen(false)}
        onCreated={(vehiculo) => setVehiculos((actuales) => [...actuales, vehiculo])}
      />
    </div>
  );
};

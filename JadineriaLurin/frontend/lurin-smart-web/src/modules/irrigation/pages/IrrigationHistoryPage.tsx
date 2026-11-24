import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import toast from 'react-hot-toast';
import { IrrigationApiError, irrigationApi } from '../services/irrigationApi';
import type { OrdenRiegoDto, SectorRiegoDto } from '../types/irrigation.types';
import {
  estadoOrdenLabel,
  formatDuration,
  origenLabel,
} from '../utils/irrigationFormat';

interface Filters {
  sectorId: string;
  origen: string;
  estado: string;
}

export function IrrigationHistoryPage() {
  const [orders, setOrders] = useState<OrdenRiegoDto[]>([]);
  const [sectors, setSectors] = useState<SectorRiegoDto[]>([]);
  const [filters, setFilters] = useState<Filters>({ sectorId: '', origen: '', estado: '' });
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [orderList, sectorList] = await Promise.all([
        irrigationApi.getOrders({
          sectorId: filters.sectorId || undefined,
          origen: filters.origen || undefined,
          estado: filters.estado || undefined,
          limit: 200,
        }),
        irrigationApi.getSectors(),
      ]);
      setOrders(orderList);
      setSectors(sectorList);
    } catch (error) {
      toast.error(
        error instanceof IrrigationApiError ? error.message : 'No se pudo cargar la bitácora de riego.',
      );
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    void load();
  }, [load]);

  const sectorNames = useMemo(() => {
    return new Map(sectors.map((sector) => [sector.id, sector.nombreSector]));
  }, [sectors]);

  const formatDateTime = (value: string | null) => {
    if (!value) {
      return '—';
    }
    return new Date(value).toLocaleString('es-PE', { hour12: false });
  };

  return (
    <div className="mx-auto max-w-7xl space-y-6 px-4 py-8">
      <header className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Bitácora de Riegos y Auditoría de ACKs</h1>
          <p className="mt-1 text-sm text-slate-600">
            Historial de órdenes, origen del disparo y confirmaciones físicas del ESP32.
          </p>
        </div>
        <Link
          to="/irrigation"
          className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
        >
          Volver al centro de control
        </Link>
      </header>

      <section className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:grid-cols-4">
        <FilterSelect
          label="Sector"
          value={filters.sectorId}
          onChange={(value) => setFilters({ ...filters, sectorId: value })}
          options={sectors.map((sector) => ({ value: sector.id, label: sector.nombreSector }))}
          allLabel="Todos los sectores"
        />
        <FilterSelect
          label="Origen"
          value={filters.origen}
          onChange={(value) => setFilters({ ...filters, origen: value })}
          options={[
            { value: 'AutomaticoIoT', label: 'IoT Automático' },
            { value: 'ManualUsuario', label: 'Manual' },
          ]}
          allLabel="Todos los orígenes"
        />
        <FilterSelect
          label="Estado"
          value={filters.estado}
          onChange={(value) => setFilters({ ...filters, estado: value })}
          options={[
            { value: 'PendienteAck', label: 'Pendiente ACK' },
            { value: 'EnEjecucion', label: 'En ejecución' },
            { value: 'Completada', label: 'Completada' },
            { value: 'TimeoutAck', label: 'Timeout ACK' },
            { value: 'CanceladaEmergencia', label: 'Cancelada (emergencia)' },
          ]}
          allLabel="Todos los estados"
        />
        <div className="flex items-end">
          <button
            type="button"
            onClick={() => setFilters({ sectorId: '', origen: '', estado: '' })}
            className="w-full rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
          >
            Limpiar filtros
          </button>
        </div>
      </section>

      <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3">Solicitud</th>
                <th className="px-4 py-3">Sector</th>
                <th className="px-4 py-3">Origen</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3">Solicitada</th>
                <th className="px-4 py-3">Real</th>
                <th className="px-4 py-3">ACK Apertura</th>
                <th className="px-4 py-3">ACK Cierre</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {loading ? (
                <tr>
                  <td colSpan={8} className="px-4 py-8 text-center text-slate-500">
                    Cargando bitácora...
                  </td>
                </tr>
              ) : orders.length === 0 ? (
                <tr>
                  <td colSpan={8} className="px-4 py-8 text-center text-slate-500">
                    No hay órdenes que coincidan con los filtros.
                  </td>
                </tr>
              ) : (
                orders.map((order) => (
                  <tr key={order.id} className="hover:bg-slate-50">
                    <td className="whitespace-nowrap px-4 py-3 font-mono text-xs text-slate-600">
                      {formatDateTime(order.fechaSolicitud)}
                    </td>
                    <td className="px-4 py-3">
                      <span className="font-semibold text-slate-900">{order.codigoSector}</span>
                      <span className="block text-xs text-slate-500">
                        {sectorNames.get(order.sectorId) ?? 'Sector eliminado'}
                      </span>
                    </td>
                    <td className="px-4 py-3">{origenLabel[order.origen] ?? order.origen}</td>
                    <td className="px-4 py-3">
                      <span className={`rounded-full px-2 py-1 text-xs font-semibold ${estadoOrdenBadge(order.estadoOrden)}`}>
                        {estadoOrdenLabel[order.estadoOrden] ?? order.estadoOrden}
                      </span>
                      {order.motivoCancelacion && (
                        <span className="mt-1 block max-w-xs text-xs text-red-600">
                          {order.motivoCancelacion}
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3 font-mono">{formatDuration(order.duracionSolicitadaSegundos)}</td>
                    <td className="px-4 py-3 font-mono">
                      {order.duracionRealSegundos === null ? '—' : formatDuration(order.duracionRealSegundos)}
                    </td>
                    <td className="px-4 py-3"><AckBadge confirmed={order.ackAperturaRecibido} /></td>
                    <td className="px-4 py-3"><AckBadge confirmed={order.ackCierreRecibido} /></td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}

interface FilterSelectProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  options: Array<{ value: string; label: string }>;
  allLabel: string;
}

function FilterSelect({ label, value, onChange, options, allLabel }: FilterSelectProps) {
  return (
    <label className="text-xs font-semibold uppercase tracking-wide text-slate-500">
      {label}
      <select
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm font-normal normal-case tracking-normal text-slate-800"
      >
        <option value="">{allLabel}</option>
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </label>
  );
}

function AckBadge({ confirmed }: { confirmed: boolean }) {
  return (
    <span
      className={`rounded-full px-2 py-1 text-xs font-semibold ${
        confirmed ? 'bg-emerald-100 text-emerald-700' : 'bg-slate-100 text-slate-500'
      }`}
    >
      {confirmed ? '✓ Recibido' : 'Pendiente'}
    </span>
  );
}

function estadoOrdenBadge(estado: string): string {
  switch (estado) {
    case 'Completada':
      return 'bg-emerald-100 text-emerald-700';
    case 'EnEjecucion':
      return 'bg-sky-100 text-sky-700';
    case 'PendienteAck':
      return 'bg-amber-100 text-amber-700';
    case 'TimeoutAck':
    case 'CanceladaEmergencia':
      return 'bg-red-100 text-red-700';
    default:
      return 'bg-slate-100 text-slate-600';
  }
}

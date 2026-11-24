import { useCallback, useEffect, useMemo, useState } from 'react';
import toast from 'react-hot-toast';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import type { DeliveryOrder, Driver } from '../types/logistics';
import { logisticsService, toDeliveryUserMessage } from '../services/logistics.service';

const statusLabel: Record<string, string> = {
  PENDING: 'Pendiente',
  DISPATCHED: 'Despachado',
  DELIVERED: 'Entregado',
  FAILED: 'Fallido',
};

const statusBadge: Record<string, string> = {
  PENDING: 'bg-amber-50 text-amber-700 ring-amber-200',
  DISPATCHED: 'bg-blue-50 text-blue-700 ring-blue-200',
  DELIVERED: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
  FAILED: 'bg-red-50 text-red-700 ring-red-200',
};

const statusColor: Record<string, string> = {
  PENDING: '#f59e0b',
  DISPATCHED: '#3b82f6',
  DELIVERED: '#10b981',
  FAILED: '#ef4444',
};

const capLabel: Record<string, string> = {
  SMALL: 'Pequeño',
  MEDIUM: 'Mediano',
  LARGE: 'Grande',
};

const capColor: Record<string, string> = {
  SMALL: '#a855f7',
  MEDIUM: '#f97316',
  LARGE: '#0891b2',
};

const vehicleLabel: Record<string, string> = {
  MOTORCYCLE: 'Motocicleta',
  VAN: 'Camioneta',
  TRUCK: 'Camión',
};

const STATUSES = ['PENDING', 'DISPATCHED', 'DELIVERED', 'FAILED'] as const;

const formatDate = (value: string): string => {
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString('es-PE', { day: '2-digit', month: 'short' });
};

export const LogisticsDashboard: React.FC = () => {
  const [orders, setOrders] = useState<DeliveryOrder[]>([]);
  const [allOrders, setAllOrders] = useState<DeliveryOrder[]>([]);
  const [drivers, setDrivers] = useState<Driver[]>([]);
  const [loading, setLoading] = useState(true);
  const [reassigning, setReassigning] = useState<string | null>(null);

  const activeDrivers = drivers.filter((d) => d.isActive);

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [porEstado, driverList] = await Promise.all([
        Promise.all(STATUSES.map((status) => logisticsService.getOrders({ status, pageSize: 100 }))),
        logisticsService.getDrivers(),
      ]);

      const todas = porEstado.flatMap((page) => page.items);
      setAllOrders(todas);
      setOrders(todas.filter((order) => order.status === 'PENDING' || order.status === 'DISPATCHED'));
      setDrivers(driverList);
    } catch (error) {
      toast.error(toDeliveryUserMessage(error));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const kpis = useMemo(() => {
    const count = (status: string) => allOrders.filter((order) => order.status === status).length;
    return [
      { label: 'Total de órdenes', value: allOrders.length, color: 'text-slate-800' },
      { label: 'Pendientes', value: count('PENDING'), color: 'text-amber-600' },
      { label: 'Despachadas', value: count('DISPATCHED'), color: 'text-blue-600' },
      { label: 'Entregadas', value: count('DELIVERED'), color: 'text-emerald-600' },
      { label: 'Incidencias', value: count('FAILED'), color: 'text-red-600' },
      { label: 'Repartidores activos', value: activeDrivers.length, color: 'text-indigo-600' },
    ];
  }, [allOrders, activeDrivers.length]);

  const statusChartData = useMemo(
    () =>
      STATUSES.map((status) => ({
        name: statusLabel[status],
        value: allOrders.filter((order) => order.status === status).length,
        color: statusColor[status],
      })),
    [allOrders],
  );

  const capacityChartData = useMemo(
    () =>
      Object.entries(capLabel).map(([key, label]) => ({
        name: label,
        value: allOrders.filter((order) => order.requiredCapacity === key).length,
        color: capColor[key],
      })),
    [allOrders],
  );

  const driverChartData = useMemo(() => {
    const map = new Map<string, number>();
    allOrders.forEach((order) => {
      const name = order.driverName || 'Sin asignar';
      map.set(name, (map.get(name) ?? 0) + 1);
    });
    return Array.from(map, ([name, value]) => ({ name, value })).sort((a, b) => b.value - a.value);
  }, [allOrders]);

  const dailyChartData = useMemo(() => {
    const map = new Map<string, number>();
    allOrders.forEach((order) => {
      const key = order.deliveryDate;
      map.set(key, (map.get(key) ?? 0) + 1);
    });
    return Array.from(map, ([date, value]) => ({ date: formatDate(date), value }))
      .sort((a, b) => a.date.localeCompare(b.date, 'es'))
      .slice(-10);
  }, [allOrders]);

  const exportReport = () => {
    const header = ['Estado', 'Venta', 'Fecha', 'Hora', 'Dirección', 'Capacidad', 'Repartidor'];
    const rows = allOrders.map((order) => [
      statusLabel[order.status] ?? order.status,
      order.saleId,
      order.deliveryDate,
      order.deliveryTime,
      order.address,
      capLabel[order.requiredCapacity] ?? order.requiredCapacity,
      order.driverName || 'Sin asignar',
    ]);
    const csv = [header, ...rows]
      .map((row) => row.map((cell) => `"${String(cell).replace(/"/g, '""')}"`).join(','))
      .join('\r\n');
    const url = URL.createObjectURL(new Blob([`\uFEFF${csv}`], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = `reporte-logistica-${new Date().toISOString().slice(0, 10)}.csv`;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
    toast.success('Reporte CSV generado.');
  };

  const handleReassign = async (orderId: string, driverId: string) => {
    if (!driverId) return;
    setReassigning(orderId);
    try {
      await logisticsService.reassignOrder(orderId, driverId);
      toast.success('Orden reasignada correctamente.');
      await loadData();
    } catch (error) {
      toast.error(toDeliveryUserMessage(error));
      await loadData();
    } finally {
      setReassigning(null);
    }
  };

  return (
    <div className="min-h-screen bg-slate-50 p-4 md:p-6">
      <div className="mx-auto max-w-7xl">
        <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="text-2xl font-bold text-slate-800">Dashboard Logístico - Administración</h1>
            <p className="text-sm text-slate-500">Indicadores y reportes de última milla</p>
          </div>
          <div className="flex gap-2">
            <button
              onClick={exportReport}
              disabled={allOrders.length === 0}
              className="rounded-md bg-emerald-600 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-700 disabled:opacity-50"
            >
              Generar reporte CSV
            </button>
            <button
              onClick={loadData}
              disabled={loading}
              className="rounded-md bg-white px-4 py-2 text-sm font-medium text-slate-700 ring-1 ring-slate-300 hover:bg-slate-100 disabled:opacity-50"
            >
              Actualizar
            </button>
          </div>
        </div>

        {loading ? (
          <p className="text-slate-600">Cargando órdenes y repartidores...</p>
        ) : (
          <div className="space-y-6">
            <div className="grid grid-cols-2 gap-3 md:grid-cols-3 lg:grid-cols-6">
              {kpis.map((kpi) => (
                <div key={kpi.label} className="rounded-lg bg-white p-4 shadow-sm">
                  <p className="text-xs font-medium text-slate-500">{kpi.label}</p>
                  <p className={`mt-1 text-2xl font-bold ${kpi.color}`}>{kpi.value}</p>
                </div>
              ))}
            </div>

            <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
              <div className="rounded-lg bg-white p-4 shadow-sm">
                <h2 className="mb-3 text-sm font-semibold text-slate-700">Órdenes por estado</h2>
                <div className="h-64">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={statusChartData}>
                      <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                      <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                      <YAxis allowDecimals={false} tick={{ fontSize: 11 }} />
                      <Tooltip />
                      <Bar dataKey="value" name="Órdenes" radius={[4, 4, 0, 0]}>
                        {statusChartData.map((entry) => (
                          <Cell key={entry.name} fill={entry.color} />
                        ))}
                      </Bar>
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              </div>

              <div className="rounded-lg bg-white p-4 shadow-sm">
                <h2 className="mb-3 text-sm font-semibold text-slate-700">Distribución por capacidad</h2>
                <div className="h-64">
                  <ResponsiveContainer width="100%" height="100%">
                    <PieChart>
                      <Pie data={capacityChartData} dataKey="value" nameKey="name" outerRadius={80} label>
                        {capacityChartData.map((entry) => (
                          <Cell key={entry.name} fill={entry.color} />
                        ))}
                      </Pie>
                      <Tooltip />
                      <Legend />
                    </PieChart>
                  </ResponsiveContainer>
                </div>
              </div>

              <div className="rounded-lg bg-white p-4 shadow-sm">
                <h2 className="mb-3 text-sm font-semibold text-slate-700">Órdenes por repartidor</h2>
                <div className="h-64">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={driverChartData} layout="vertical" margin={{ left: 20 }}>
                      <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                      <XAxis type="number" allowDecimals={false} tick={{ fontSize: 11 }} />
                      <YAxis type="category" dataKey="name" width={100} tick={{ fontSize: 11 }} />
                      <Tooltip />
                      <Bar dataKey="value" name="Órdenes" fill="#6366f1" radius={[0, 4, 4, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              </div>

              <div className="rounded-lg bg-white p-4 shadow-sm">
                <h2 className="mb-3 text-sm font-semibold text-slate-700">Órdenes por fecha de entrega</h2>
                <div className="h-64">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={dailyChartData}>
                      <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
                      <XAxis dataKey="date" tick={{ fontSize: 11 }} />
                      <YAxis allowDecimals={false} tick={{ fontSize: 11 }} />
                      <Tooltip />
                      <Bar dataKey="value" name="Órdenes" fill="#0ea5e9" radius={[4, 4, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              </div>
            </div>

            <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
              <div className="rounded-lg bg-white shadow-sm">
                <div className="border-b border-slate-200 px-4 py-3">
                  <h2 className="text-lg font-semibold text-slate-800">Órdenes Pendientes/Despachadas</h2>
                </div>
                <div className="divide-y divide-slate-100">
                  {orders.length === 0 ? (
                    <p className="px-4 py-6 text-sm text-slate-500">No hay órdenes pendientes o despachadas</p>
                  ) : (
                    orders.map((order) => (
                      <div key={order.id} className="px-4 py-4">
                        <div className="mb-2 flex flex-wrap items-start justify-between gap-2">
                          <div>
                            <p className="text-sm font-semibold text-slate-800">Venta: {order.saleId.slice(0, 8)}</p>
                            <p className="text-xs text-slate-500">
                              {order.deliveryDate} {order.deliveryTime}
                            </p>
                          </div>
                          <span
                            className={`rounded-full px-2 py-1 text-xs font-medium ring-1 ${statusBadge[order.status]}`}
                          >
                            {statusLabel[order.status]}
                          </span>
                        </div>
                        <p className="text-sm text-slate-700">{order.address}</p>
                        <p className="mt-1 text-xs text-slate-500">Referencia: {order.reference}</p>
                        <p className="mt-1 text-xs text-slate-500">
                          Capacidad requerida: {capLabel[order.requiredCapacity]}
                        </p>
                        <div className="mt-3 flex flex-wrap items-center gap-2">
                          <span className="text-xs text-slate-600">
                            Asignado a: {order.driverName || 'Sin asignar'}
                          </span>
                          <select
                            className="rounded-md border border-slate-300 px-2 py-1 text-xs focus:outline-none focus:ring-2 focus:ring-indigo-500"
                            value=""
                            disabled={reassigning === order.id || activeDrivers.length === 0}
                            onChange={(e) => handleReassign(order.id, e.target.value)}
                          >
                            <option value="">Reasignar...</option>
                            {activeDrivers
                              .filter((d) => d.id !== order.driverId)
                              .map((d) => (
                                <option key={d.id} value={d.id}>
                                  {d.name} ({capLabel[d.maxCapacity]})
                                </option>
                              ))}
                          </select>
                        </div>
                      </div>
                    ))
                  )}
                </div>
              </div>

              <div className="rounded-lg bg-white shadow-sm">
                <div className="border-b border-slate-200 px-4 py-3">
                  <h2 className="text-lg font-semibold text-slate-800">Repartidores Disponibles</h2>
                </div>
                <div className="divide-y divide-slate-100">
                  {activeDrivers.length === 0 ? (
                    <p className="px-4 py-6 text-sm text-slate-500">No hay repartidores activos</p>
                  ) : (
                    activeDrivers.map((d) => (
                      <div key={d.id} className="flex items-center justify-between px-4 py-3">
                        <div>
                          <p className="text-sm font-semibold text-slate-800">{d.name}</p>
                          <p className="text-xs text-slate-500">
                            Vehículo: {vehicleLabel[d.vehicleType] ?? d.vehicleType} | Capacidad máx:{' '}
                            {capLabel[d.maxCapacity]} | Pedidos activos: {d.activeOrders}
                          </p>
                        </div>
                        <span className="rounded-full bg-emerald-100 px-2 py-1 text-xs font-medium text-emerald-800">
                          Activo
                        </span>
                      </div>
                    ))
                  )}
                </div>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};

import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import toast from 'react-hot-toast';
import { RefreshIcon } from '../../../components/icons';
import { formatDateTime } from '../../../utils/iot';
import { DeviceFormModal } from '../components/DeviceFormModal';
import { ThresholdConfigModal } from '../components/ThresholdConfigModal';
import { useIotRealtime } from '../hooks/useIotRealtime';
import { iotApi, toUserMessage } from '../services/iotApi';
import type {
  DispositivoEsp32Dto,
  EstadoConexionEsp32,
  ReglaUmbralSectorDto,
} from '../types/iot.types';

interface SectorRef {
  sectorId: string;
  codigoSector: string;
}

const ESTADO_META: Record<
  EstadoConexionEsp32,
  { label: string; badgeClassName: string }
> = {
  EnLinea: {
    label: 'En línea',
    badgeClassName: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
  },
  BateriaBaja: {
    label: 'Batería baja',
    badgeClassName: 'bg-amber-50 text-amber-700 ring-amber-200',
  },
  Desconectado: {
    label: 'Desconectado',
    badgeClassName: 'bg-red-50 text-red-700 ring-red-200',
  },
};

const ESTADO_FALLBACK = {
  label: 'Sin estado',
  badgeClassName: 'bg-slate-100 text-slate-600 ring-slate-200',
};

function batteryBarClassName(level: number): string {
  if (level < 20) return 'bg-red-500';
  if (level < 50) return 'bg-amber-500';
  return 'bg-emerald-500';
}

export function DevicesConfigPage() {
  const [devices, setDevices] = useState<DispositivoEsp32Dto[]>([]);
  const [thresholds, setThresholds] = useState<ReglaUmbralSectorDto[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [isDeviceModalOpen, setIsDeviceModalOpen] = useState(false);
  const [thresholdSector, setThresholdSector] = useState<SectorRef | null>(null);
  const [togglingId, setTogglingId] = useState<string | null>(null);

  const loadData = useCallback(async (silent = false) => {
    if (!silent) {
      setIsRefreshing(true);
    }

    try {
      const [nextDevices, nextThresholds] = await Promise.all([
        iotApi.getDevices(),
        iotApi.getThresholds(),
      ]);
      setDevices(nextDevices);
      setThresholds(nextThresholds);
    } catch (error) {
      if (!silent) {
        toast.error(toUserMessage(error));
      }
    } finally {
      setIsLoading(false);
      setIsRefreshing(false);
    }
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  // Antes el estado de conexión solo se actualizaba al pulsar "Actualizar".
  // Ahora los cambios del hub se reflejan solos, sin polling agresivo.
  const handleRealtimeStateChange = useCallback(() => {
    void loadData(true);
  }, [loadData]);

  useIotRealtime({
    onDeviceUpdated: handleRealtimeStateChange,
    onSensorOfflineAlert: handleRealtimeStateChange,
    onLowBatteryAlert: handleRealtimeStateChange,
  });

  const handleToggle = async (device: DispositivoEsp32Dto) => {
    setTogglingId(device.id);
    try {
      const updated = await iotApi.toggleActive(device.id);
      setDevices((previous) =>
        previous.map((item) => (item.id === updated.id ? updated : item)),
      );
      toast.success(`${updated.codigoNodo} ${updated.activo ? 'activado' : 'desactivado'}.`);
    } catch (error) {
      toast.error(toUserMessage(error));
    } finally {
      setTogglingId(null);
    }
  };

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-4 py-5 sm:px-8">
          <div>
            <h1 className="text-lg font-extrabold tracking-tight text-slate-900">
              Configuración IoT
            </h1>
            <p className="text-xs font-medium text-slate-500">
              Dispositivos ESP32 vinculados, estado de conexión y umbrales por sector
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <Link
              to="/iot"
              className="rounded-full bg-white px-3 py-1.5 text-[11px] font-bold text-slate-600 ring-1 ring-inset ring-slate-200 transition hover:bg-slate-50"
            >
              Dashboard
            </Link>
            <button
              type="button"
              onClick={() => void loadData()}
              disabled={isRefreshing || isLoading}
              className="inline-flex items-center gap-1.5 rounded-full bg-white px-3 py-1.5 text-[11px] font-bold text-slate-600 ring-1 ring-inset ring-slate-200 transition hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-60"
            >
              <RefreshIcon className="h-3.5 w-3.5" />
              {isRefreshing ? 'Actualizando…' : 'Actualizar'}
            </button>
            <button
              type="button"
              onClick={() => setIsDeviceModalOpen(true)}
              className="rounded-full bg-indigo-600 px-3 py-1.5 text-[11px] font-bold text-white transition hover:bg-indigo-700"
            >
              Vincular ESP32
            </button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-7xl px-4 py-6 sm:px-8">
        <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          {isLoading ? (
            <p className="p-6 text-sm text-slate-500">Cargando dispositivos…</p>
          ) : devices.length === 0 ? (
            <p className="p-6 text-sm text-slate-500">
              No hay dispositivos vinculados. Usa «Vincular ESP32» para registrar el
              primero.
            </p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full min-w-[860px] text-left text-sm">
                <thead className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-3">Dispositivo</th>
                    <th className="px-4 py-3">MAC</th>
                    <th className="px-4 py-3">Sector</th>
                    <th className="px-4 py-3">IP local</th>
                    <th className="px-4 py-3">Batería</th>
                    <th className="px-4 py-3">Última transmisión</th>
                    <th className="px-4 py-3">Estado</th>
                    <th className="px-4 py-3 text-right">Acciones</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {devices.map((device) => {
                    const estado =
                      ESTADO_META[device.estadoConexion] ?? ESTADO_FALLBACK;
                    const bateria = Math.max(
                      0,
                      Math.min(100, device.nivelBateriaPorcentaje),
                    );

                    return (
                      <tr key={device.id} className="hover:bg-slate-50/70">
                        <td className="px-4 py-3">
                          <p className="font-bold text-slate-800">
                            {device.codigoNodo}
                          </p>
                          <p className="text-[11px] text-slate-400">
                            {device.id}
                          </p>
                        </td>
                        <td className="px-4 py-3 font-mono text-xs text-slate-600">
                          {device.macAddress}
                        </td>
                        <td className="px-4 py-3 text-slate-600">
                          {device.codigoSector}
                        </td>
                        <td className="px-4 py-3 font-mono text-xs text-slate-600">
                          {device.ipLocal}
                        </td>
                        <td className="px-4 py-3">
                          <div className="flex items-center gap-2">
                            <div className="h-1.5 w-14 overflow-hidden rounded-full bg-slate-200">
                              <div
                                className={`h-1.5 rounded-full ${batteryBarClassName(bateria)}`}
                                style={{ width: `${bateria}%` }}
                              />
                            </div>
                            <span className="text-xs font-bold tabular-nums text-slate-600">
                              {bateria}%
                            </span>
                          </div>
                        </td>
                        <td className="px-4 py-3 text-xs text-slate-600">
                          {formatDateTime(
                            device.ultimaLectura?.timestamp ??
                              device.ultimaConexion,
                          )}
                        </td>
                        <td className="px-4 py-3">
                          <span
                            className={`inline-flex rounded-full px-2.5 py-1 text-[10px] font-bold ring-1 ring-inset ${estado.badgeClassName}`}
                          >
                            {estado.label}
                          </span>
                        </td>
                        <td className="px-4 py-3">
                          <div className="flex items-center justify-end gap-2">
                            <button
                              type="button"
                              onClick={() => setThresholdSector({
                                sectorId: device.sectorId,
                                codigoSector: device.codigoSector,
                              })}
                              className="rounded-lg border border-slate-200 px-2.5 py-1.5 text-[11px] font-bold text-slate-600 transition hover:bg-slate-50"
                            >
                              Umbrales
                            </button>
                            <button
                              type="button"
                              onClick={() => void handleToggle(device)}
                              disabled={togglingId === device.id}
                              className={`rounded-lg px-2.5 py-1.5 text-[11px] font-bold text-white transition disabled:cursor-not-allowed disabled:opacity-60 ${
                                device.activo
                                  ? 'bg-amber-500 hover:bg-amber-600'
                                  : 'bg-emerald-600 hover:bg-emerald-700'
                              }`}
                            >
                              {togglingId === device.id
                                ? '…'
                                : device.activo
                                  ? 'Desactivar'
                                  : 'Activar'}
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </main>

      <DeviceFormModal
        isOpen={isDeviceModalOpen}
        onClose={() => setIsDeviceModalOpen(false)}
        onCreated={() => {
          void loadData(true);
        }}
      />

      {thresholdSector && (
        <ThresholdConfigModal
          isOpen
          sector={thresholdSector}
          threshold={
            thresholds.find((rule) => rule.sectorId === thresholdSector.sectorId) ??
            null
          }
          onClose={() => setThresholdSector(null)}
          onSaved={(rule) =>
            setThresholds((previous) => [
              ...previous.filter((item) => item.id !== rule.id),
              rule,
            ])
          }
        />
      )}
    </div>
  );
}

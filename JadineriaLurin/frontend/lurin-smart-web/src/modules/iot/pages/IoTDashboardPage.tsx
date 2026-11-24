import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import toast from 'react-hot-toast';
import { RefreshIcon } from '../../../components/icons';
import { AlertBanner } from '../components/AlertBanner';
import { SectorTelemetryCard } from '../components/SectorTelemetryCard';
import { TelemetryLiveChart } from '../components/TelemetryLiveChart';
import { useIotRealtime, type IotRealtimeStatus } from '../hooks/useIotRealtime';
import { iotApi, toUserMessage } from '../services/iotApi';
import type {
  AlertaVivo,
  LecturaTelemetricaDto,
  ReglaUmbralSectorDto,
  SectorTelemetrySummaryDto,
  SensorAlertDto,
  TriggerEventDto,
} from '../types/iot.types';

const MAX_HISTORY = 300;
const MAX_ALERTS = 5;

const STATUS_META: Record<
  IotRealtimeStatus,
  { label: string; classes: string; dot: string }
> = {
  connected: {
    label: 'Tiempo real conectado',
    classes: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
    dot: 'bg-emerald-500',
  },
  connecting: {
    label: 'Conectando…',
    classes: 'bg-amber-50 text-amber-700 ring-amber-200',
    dot: 'bg-amber-500',
  },
  reconnecting: {
    label: 'Reconectando…',
    classes: 'bg-amber-50 text-amber-700 ring-amber-200',
    dot: 'bg-amber-500',
  },
  disconnected: {
    label: 'Sin conexión',
    classes: 'bg-red-50 text-red-700 ring-red-200',
    dot: 'bg-red-500',
  },
};

export function IoTDashboardPage() {
  const [summaries, setSummaries] = useState<SectorTelemetrySummaryDto[]>([]);
  const [thresholds, setThresholds] = useState<ReglaUmbralSectorDto[]>([]);
  const [history, setHistory] = useState<LecturaTelemetricaDto[]>([]);
  const [selectedSectorId, setSelectedSectorId] = useState<string | null>(null);
  const [alerts, setAlerts] = useState<AlertaVivo[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isRefreshing, setIsRefreshing] = useState(false);
  const alertSeqRef = useRef(0);

  const loadData = useCallback(async (silent = false) => {
    if (!silent) {
      setIsRefreshing(true);
    }

    try {
      const [nextSummaries, nextThresholds, nextHistory] = await Promise.all([
        iotApi.getLatestBySector(),
        iotApi.getThresholds(),
        iotApi.getTelemetryHistory({ limit: 200 }),
      ]);
      setSummaries(nextSummaries);
      setThresholds(nextThresholds);
      setHistory(nextHistory);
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

  const pushAlert = useCallback((alert: Omit<AlertaVivo, 'id'>) => {
    alertSeqRef.current += 1;
    const item: AlertaVivo = {
      ...alert,
      id: `${alert.tipo}-${alertSeqRef.current}`,
    };
    setAlerts((previous) => [item, ...previous].slice(0, MAX_ALERTS));
  }, []);

  const handleTelemetryUpdate = useCallback(
    (lectura: LecturaTelemetricaDto) => {
      setHistory((previous) =>
        previous.some((row) => row.id === lectura.id)
          ? previous
          : [...previous, lectura].slice(-MAX_HISTORY),
      );

      setSummaries((previous) =>
        previous.map((sector) => {
          if (sector.sectorId !== lectura.sectorId) {
            return sector;
          }
          const umbral =
            thresholds.find((rule) => rule.sectorId === sector.sectorId)
              ?.umbralHumedadMinima ?? sector.umbralHumedadMinima;
          const lecturasConsecutivas =
            lectura.humedadSuelo < umbral
              ? Math.min(3, sector.lecturasConsecutivas + 1)
              : 0;

          return {
            ...sector,
            humedadSuelo: lectura.humedadSuelo,
            temperaturaAire: lectura.temperaturaAire,
            humedadAire: lectura.humedadAire,
            lecturasConsecutivas,
          };
        }),
      );
    },
    [thresholds],
  );

  const handleOfflineAlert = useCallback(
    (alert: SensorAlertDto) => {
      pushAlert({
        tipo: 'offline',
        titulo: `${alert.codigoNodo} · Sector ${alert.codigoSector}`,
        mensaje: alert.mensaje || alert.tipo,
        timestamp: alert.timestamp,
      });
    },
    [pushAlert],
  );

  const handleLowBatteryAlert = useCallback(
    (alert: SensorAlertDto) => {
      pushAlert({
        tipo: 'bateriaBaja',
        titulo: `${alert.codigoNodo} · Sector ${alert.codigoSector}`,
        mensaje: alert.mensaje || 'Batería por debajo del nivel seguro.',
        timestamp: alert.timestamp,
      });
    },
    [pushAlert],
  );

  const handleThresholdTriggered = useCallback(
    (event: TriggerEventDto) => {
      pushAlert({
        tipo: 'riego',
        titulo: `Riego disparado · Sector ${event.codigoSector}`,
        mensaje: `Humedad detectada ${event.humedadDetectada.toFixed(1)}% tras ${event.lecturasConsecutivas} lecturas consecutivas.`,
        timestamp: event.disparadoEn,
      });
    },
    [pushAlert],
  );

  const { status: socketStatus } = useIotRealtime({
    onTelemetryUpdate: handleTelemetryUpdate,
    onSensorOfflineAlert: handleOfflineAlert,
    onLowBatteryAlert: handleLowBatteryAlert,
    onThresholdTriggered: handleThresholdTriggered,
  });

  const dismissAlert = useCallback((id: string) => {
    setAlerts((previous) => previous.filter((alert) => alert.id !== id));
  }, []);

  const selectedSector = useMemo(
    () =>
      summaries.find((sector) => sector.sectorId === selectedSectorId) ??
      summaries[0] ??
      null,
    [summaries, selectedSectorId],
  );

  const sectorHistory = useMemo(
    () =>
      selectedSector
        ? history.filter((lectura) => lectura.sectorId === selectedSector.sectorId)
        : [],
    [history, selectedSector],
  );

  const umbralSeleccionado = useMemo(() => {
    if (!selectedSector) {
      return 0;
    }
    return (
      thresholds.find((rule) => rule.sectorId === selectedSector.sectorId)
        ?.umbralHumedadMinima ?? selectedSector.umbralHumedadMinima
    );
  }, [thresholds, selectedSector]);

  const connection = STATUS_META[socketStatus];

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-4 py-5 sm:px-8">
          <div>
            <h1 className="text-lg font-extrabold tracking-tight text-slate-900">
              Monitoreo IoT
            </h1>
            <p className="text-xs font-medium text-slate-500">
              Telemetría por sector, regla de 3 lecturas y alertas en tiempo real
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <span
              className={`inline-flex items-center gap-1.5 rounded-full px-3 py-1.5 text-[11px] font-bold ring-1 ring-inset ${connection.classes}`}
            >
              <span className={`h-1.5 w-1.5 rounded-full ${connection.dot}`} />
              {connection.label}
            </span>
            <Link
              to="/iot/devices"
              className="rounded-full bg-white px-3 py-1.5 text-[11px] font-bold text-slate-600 ring-1 ring-inset ring-slate-200 transition hover:bg-slate-50"
            >
              Configuración
            </Link>
            <Link
              to="/iot/mapa"
              className="rounded-full bg-white px-3 py-1.5 text-[11px] font-bold text-slate-600 ring-1 ring-inset ring-slate-200 transition hover:bg-slate-50"
            >
              Mapa
            </Link>
            <button
              type="button"
              onClick={() => void loadData()}
              disabled={isRefreshing || isLoading}
              className="inline-flex items-center gap-1.5 rounded-full bg-indigo-600 px-3 py-1.5 text-[11px] font-bold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
            >
              <RefreshIcon className="h-3.5 w-3.5" />
              {isRefreshing ? 'Actualizando…' : 'Actualizar'}
            </button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-7xl space-y-6 px-4 py-6 sm:px-8">
        <AlertBanner alerts={alerts} onDismiss={dismissAlert} />

        <section>
          <div className="mb-3 flex items-center justify-between gap-2">
            <h2 className="text-sm font-bold text-slate-800">
              Sectores monitoreados
            </h2>
            <span className="text-[11px] font-semibold text-slate-400">
              {summaries.length} sectores
            </span>
          </div>

          {isLoading ? (
            <p className="rounded-2xl border border-slate-200 bg-white p-6 text-sm text-slate-500">
              Cargando telemetría de sensores…
            </p>
          ) : summaries.length === 0 ? (
            <p className="rounded-2xl border border-dashed border-slate-300 bg-white p-6 text-sm text-slate-500">
              Aún no hay sectores con telemetría registrada.
            </p>
          ) : (
            <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
              {summaries.map((sector) => (
                <SectorTelemetryCard
                  key={sector.sectorId}
                  sector={sector}
                  isSelected={sector.sectorId === selectedSector?.sectorId}
                  onSelect={setSelectedSectorId}
                />
              ))}
            </div>
          )}
        </section>

        <section>
          <label className="mb-3 flex flex-wrap items-center gap-2 text-xs font-bold text-slate-600">
            Sector en detalle
            <select
              value={selectedSector?.sectorId ?? ''}
              onChange={(event) => setSelectedSectorId(event.target.value)}
              className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-sm font-semibold text-slate-700 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200"
            >
              {summaries.map((sector) => (
                <option key={sector.sectorId} value={sector.sectorId}>
                  {sector.codigoSector} · {sector.sectorId}
                </option>
              ))}
            </select>
          </label>

          {selectedSector ? (
            <TelemetryLiveChart
              sector={selectedSector.codigoSector || selectedSector.sectorId}
              data={sectorHistory}
              umbral={umbralSeleccionado}
            />
          ) : (
            <p className="py-8 text-center text-sm text-slate-500">
              Selecciona un sector para ver su historial de humedad.
            </p>
          )}
        </section>
      </main>
    </div>
  );
}

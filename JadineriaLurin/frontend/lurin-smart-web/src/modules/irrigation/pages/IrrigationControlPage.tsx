import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import toast from 'react-hot-toast';
import { iotApi } from '../../iot/services/iotApi';
import type { DispositivoEsp32Dto } from '../../iot/types/iot.types';
import { PumpProtectionPanel } from '../components/PumpProtectionPanel';
import { SectorValveCard } from '../components/SectorValveCard';
import { SectorValveFormModal } from '../components/SectorValveFormModal';
import { useIrrigationRealtime } from '../hooks/useIrrigationRealtime';
import { IrrigationApiError, irrigationApi } from '../services/irrigationApi';
import { LEYENDA_ESTADOS_SECTOR } from '../utils/irrigationFormat';
import type {
  PumpConfigUpdateDto,
  PumpStatusDto,
  SectorRiegoDto,
} from '../types/irrigation.types';

function errorMessage(error: unknown): string {
  if (error instanceof IrrigationApiError) {
    return error.message;
  }
  return 'No se pudo completar la operación de riego.';
}

export function IrrigationControlPage() {
  const [sectors, setSectors] = useState<SectorRiegoDto[]>([]);
  const [pump, setPump] = useState<PumpStatusDto | null>(null);
  const [sensorCodes, setSensorCodes] = useState<Record<string, string>>({});
  const [selectedSectorId, setSelectedSectorId] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [newSector, setNewSector] = useState({
    codigoSector: '',
    nombreSector: '',
    duracionDefectoSegundos: 300,
  });

  const load = useCallback(async () => {
    try {
      const [sectorList, pumpStatus, devices] = await Promise.all([
        irrigationApi.getSectors(),
        irrigationApi.getPump(),
        iotApi.getDevices().catch(() => {
          toast.error('No se pudo cargar el código de los sensores ESP.');
          return [] as DispositivoEsp32Dto[];
        }),
      ]);
      setSectors(sectorList);
      setPump(pumpStatus);
      setSensorCodes(
        devices.reduce<Record<string, string>>((codes, device) => {
          if (device.codigoSector) {
            codes[device.codigoSector] = device.codigoNodo;
          }
          return codes;
        }, {}),
      );
    } catch (error) {
      toast.error(errorMessage(error));
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const realtime = useIrrigationRealtime({
    onCountdown: (countdown) => {
      setSectors((previous) =>
        previous.map((sector) =>
          sector.codigoSector === countdown.codigoSector
            ? {
                ...sector,
                estado: countdown.estado,
                segundosRestantes: countdown.segundosRestantes,
                fechaFinProgramadaActual: countdown.fechaFinProgramadaActual,
                origenActual: countdown.origen || sector.origenActual,
              }
            : sector,
        ),
      );
    },
    onHardwareAck: (ack) => {
      if (ack.actionAck === 'OPENED') {
        toast.success(`ACK de apertura confirmado: ${ack.codigoSector}`);
        setSectors((previous) =>
          previous.map((sector) =>
            sector.id === ack.sectorId
              ? { ...sector, ackAperturaRecibido: true, estado: ack.estadoSector }
              : sector,
          ),
        );
      } else if (ack.actionAck === 'CLOSED') {
        toast.success(`ACK de cierre confirmado: ${ack.codigoSector}`);
      }
    },
    onPumpAlert: (alert) => {
      toast.error(alert.motivo, { duration: 6000 });
      void load();
    },
    onReconnected: () => {
      void load();
    },
  });

  const handleActivate = async (sector: SectorRiegoDto, duracionSegundos: number) => {
    setBusy(sector.id);
    try {
      await irrigationApi.triggerManual({ sectorId: sector.id, duracionSegundos });
      toast.success(`Comando OPEN enviado a ${sector.codigoSector}`);
      await load();
    } catch (error) {
      toast.error(errorMessage(error), { duration: 6000 });
    } finally {
      setBusy(null);
    }
  };

  const handleStop = async (sector: SectorRiegoDto) => {
    setBusy(sector.id);
    try {
      await irrigationApi.stopSector(sector.id);
      toast.success(`Comando CLOSE enviado a ${sector.codigoSector}`);
      await load();
    } catch (error) {
      toast.error(errorMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const handleToggleLock = async (sector: SectorRiegoDto, bloquear: boolean) => {
    setBusy(sector.id);
    try {
      await irrigationApi.toggleMaintenanceLock(sector.id, bloquear);
      toast.success(bloquear ? 'Bloqueo de mantenimiento activado' : 'Bloqueo de mantenimiento desactivado');
      await load();
    } catch (error) {
      toast.error(errorMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const handleEmergencyStop = async () => {
    setBusy('pump');
    try {
      await irrigationApi.emergencyStop();
      toast.success('Parada de emergencia activada');
      await load();
    } catch (error) {
      toast.error(errorMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const handleResetEmergency = async () => {
    setBusy('pump');
    try {
      await irrigationApi.resetEmergency();
      toast.success('Bomba restablecida a reposo');
      await load();
    } catch (error) {
      toast.error(errorMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const handleConfigSaved = async (config: PumpConfigUpdateDto) => {
    const updated = await irrigationApi.updatePumpConfig(config);
    setPump(updated);
    toast.success('Configuración de protección actualizada');
  };

  const handleCreateSector = async () => {
    if (!newSector.codigoSector.trim() || !newSector.nombreSector.trim()) {
      toast.error('Código y nombre de sector son obligatorios.');
      return;
    }

    setBusy('new-sector');
    try {
      await irrigationApi.createSector(newSector);
      setNewSector({ codigoSector: '', nombreSector: '', duracionDefectoSegundos: 300 });
      toast.success('Sector registrado correctamente');
      await load();
    } catch (error) {
      toast.error(errorMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const selectedSector = sectors.find((sector) => sector.id === selectedSectorId) ?? null;

  return (
    <div className="mx-auto max-w-7xl space-y-6 px-4 py-8">
      <header className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Centro de Control de Riego</h1>
          <p className="mt-1 text-sm text-slate-600">
            Estado hidráulico, ACKs de hardware y cronómetros en vivo por SignalR.
          </p>
        </div>
        <Link
          to="/irrigation/historial"
          className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
        >
          Ver bitácora de riegos
        </Link>
      </header>

      <PumpProtectionPanel
        pump={pump}
        realtimeStatus={realtime.status}
        onEmergencyStop={handleEmergencyStop}
        onResetEmergency={handleResetEmergency}
        onConfigSaved={handleConfigSaved}
      />

      <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        <h2 className="text-sm font-bold uppercase tracking-wide text-slate-600">Registrar sector</h2>
        <div className="mt-3 grid gap-3 sm:grid-cols-4">
          <input
            aria-label="Código de sector"
            placeholder="SEC-04"
            value={newSector.codigoSector}
            onChange={(event) => setNewSector({ ...newSector, codigoSector: event.target.value })}
            className="rounded-lg border border-slate-300 px-3 py-2 text-sm"
          />
          <input
            aria-label="Nombre de sector"
            placeholder="Sector oeste"
            value={newSector.nombreSector}
            onChange={(event) => setNewSector({ ...newSector, nombreSector: event.target.value })}
            className="rounded-lg border border-slate-300 px-3 py-2 text-sm"
          />
          <input
            aria-label="Duración por defecto"
            type="number"
            min={1}
            value={newSector.duracionDefectoSegundos}
            onChange={(event) =>
              setNewSector({ ...newSector, duracionDefectoSegundos: Number(event.target.value) })
            }
            className="rounded-lg border border-slate-300 px-3 py-2 text-sm"
          />
          <button
            type="button"
            disabled={busy === 'new-sector'}
            onClick={handleCreateSector}
            className="rounded-lg bg-slate-800 px-4 py-2 text-sm font-semibold text-white disabled:opacity-60"
          >
            Agregar sector
          </button>
        </div>
      </section>

      <div>
        <div className="mb-3 flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2 className="text-lg font-bold text-slate-900">Electroválvulas por sector</h2>
            <p className="text-xs text-slate-500">
              Mosaicos ESP × sector. Pasa el cursor y haz clic para abrir el formulario de riego.
            </p>
          </div>
        </div>

        <div className="mb-4 flex flex-wrap items-center gap-x-4 gap-y-2 rounded-xl border border-slate-200 bg-white px-4 py-3 text-xs text-slate-600 shadow-sm">
          <span className="font-bold uppercase tracking-wide text-slate-500">Leyenda</span>
          {LEYENDA_ESTADOS_SECTOR.map((estado) => (
            <span key={estado.label} className="inline-flex items-center gap-1.5">
              <span className={`h-2.5 w-2.5 rounded-full ${estado.dot}`} />
              {estado.label}
            </span>
          ))}
        </div>

        {sectors.length === 0 ? (
          <p className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
            No hay sectores registrados. Registra uno para comenzar.
          </p>
        ) : (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
            {sectors.map((sector) => (
              <SectorValveCard
                key={sector.id}
                sector={sector}
                sensorCode={sensorCodes[sector.codigoSector]}
                onSelect={() => setSelectedSectorId(sector.id)}
              />
            ))}
          </div>
        )}
      </div>

      {selectedSector && (
        <SectorValveFormModal
          sector={selectedSector}
          sensorCode={sensorCodes[selectedSector.codigoSector]}
          maxSeconds={pump?.maxDuracionContinuaSegundos ?? 600}
          busy={busy === selectedSector.id}
          onActivate={(duracion) => handleActivate(selectedSector, duracion)}
          onStop={() => handleStop(selectedSector)}
          onToggleLock={(bloquear) => handleToggleLock(selectedSector, bloquear)}
          onClose={() => setSelectedSectorId(null)}
        />
      )}
    </div>
  );
}

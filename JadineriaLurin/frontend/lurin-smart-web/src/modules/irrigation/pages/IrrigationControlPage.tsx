import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import toast from 'react-hot-toast';
import { PumpProtectionPanel } from '../components/PumpProtectionPanel';
import { SectorValveCard } from '../components/SectorValveCard';
import { useIrrigationRealtime } from '../hooks/useIrrigationRealtime';
import { IrrigationApiError, irrigationApi } from '../services/irrigationApi';
import type {
  PumpConfigUpdateDto,
  PumpStatusDto,
  SectorCountdownDto,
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
  const [countdowns, setCountdowns] = useState<Record<string, SectorCountdownDto>>({});
  const [busy, setBusy] = useState<string | null>(null);
  const [newSector, setNewSector] = useState({
    codigoSector: '',
    nombreSector: '',
    duracionDefectoSegundos: 300,
  });

  const load = useCallback(async () => {
    try {
      const [sectorList, pumpStatus] = await Promise.all([
        irrigationApi.getSectors(),
        irrigationApi.getPump(),
      ]);
      setSectors(sectorList);
      setPump(pumpStatus);
    } catch (error) {
      toast.error(errorMessage(error));
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const realtime = useIrrigationRealtime({
    onCountdown: (countdown) => {
      setCountdowns((previous) => ({
        ...previous,
        [countdown.codigoSector]: countdown,
      }));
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
        <h2 className="mb-3 text-lg font-bold text-slate-900">Electroválvulas por sector</h2>
        {sectors.length === 0 ? (
          <p className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-sm text-slate-500">
            No hay sectores registrados. Registra uno para comenzar.
          </p>
        ) : (
          <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
            {sectors.map((sector) => (
              <SectorValveCard
                key={sector.id}
                sector={sector}
                countdown={countdowns[sector.codigoSector]}
                busy={busy === sector.id}
                onActivate={(duracion) => handleActivate(sector, duracion)}
                onStop={() => handleStop(sector)}
                onToggleLock={(bloquear) => handleToggleLock(sector, bloquear)}
              />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

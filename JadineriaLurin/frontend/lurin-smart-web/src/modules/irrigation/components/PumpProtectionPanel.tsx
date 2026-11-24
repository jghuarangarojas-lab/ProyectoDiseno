import { useEffect, useState } from 'react';
import type { PumpConfigUpdateDto, PumpStatusDto } from '../types/irrigation.types';
import { estadoBombaColor, estadoBombaLabel } from '../utils/irrigationFormat';

interface PumpProtectionPanelProps {
  pump: PumpStatusDto | null;
  realtimeStatus: string;
  onEmergencyStop: () => void;
  onResetEmergency: () => void;
  onConfigSaved: (config: PumpConfigUpdateDto) => Promise<void>;
}

export function PumpProtectionPanel({
  pump,
  realtimeStatus,
  onEmergencyStop,
  onResetEmergency,
  onConfigSaved,
}: PumpProtectionPanelProps) {
  const [isConfigOpen, setIsConfigOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [form, setForm] = useState<PumpConfigUpdateDto>({
    maxValvulasSimultaneas: 2,
    tiempoEnfriamientoMinutos: 10,
    maxDuracionContinuaSegundos: 600,
  });

  useEffect(() => {
    if (!pump) {
      return;
    }

    setForm({
      maxValvulasSimultaneas: pump.maxValvulasSimultaneas,
      tiempoEnfriamientoMinutos: pump.tiempoEnfriamientoMinutos,
      maxDuracionContinuaSegundos: pump.maxDuracionContinuaSegundos,
      timeoutAckSegundos: pump.timeoutAckSegundos,
    });
  }, [pump]);

  const handleSave = async () => {
    setSaving(true);
    try {
      await onConfigSaved(form);
      setIsConfigOpen(false);
    } finally {
      setSaving(false);
    }
  };

  const estado = pump?.estadoBomba ?? 'Reposo';

  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
            Protección hidráulica
          </p>
          <h2 className="mt-1 text-xl font-bold text-slate-900">
            {pump?.nombreBomba ?? 'Bomba principal'}
          </h2>
          <div className="mt-3 flex flex-wrap items-center gap-3">
            <span
              className={`inline-flex items-center gap-2 rounded-full border border-transparent px-3 py-1 text-sm font-semibold text-white ${estadoBombaColor(estado)}`}
            >
              <span className="h-2 w-2 rounded-full bg-white/80" />
              {estadoBombaLabel[estado]}
            </span>
            <span className="text-sm text-slate-600">
              Válvulas abiertas:{' '}
              <strong className="text-slate-900">
                {pump?.valvulasActivas ?? 0} / {pump?.maxValvulasSimultaneas ?? 2}
              </strong>
            </span>
            <span className="text-sm text-slate-600">
              Enfriamiento: {pump?.segundosEnfriamientoRestantes ?? 0}s
            </span>
            <span className="text-xs text-slate-400">SignalR: {realtimeStatus}</span>
          </div>
        </div>

        <div className="flex flex-wrap gap-2">
          <button
            type="button"
            onClick={() => setIsConfigOpen(true)}
            className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
          >
            Configurar protección
          </button>
          {estado === 'ParadaEmergencia' ? (
            <button
              type="button"
              onClick={onResetEmergency}
              className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
            >
              Restablecer bomba
            </button>
          ) : (
            <button
              type="button"
              onClick={onEmergencyStop}
              className="rounded-lg bg-red-600 px-4 py-2 text-sm font-bold text-white shadow hover:bg-red-700"
            >
              PARADA DE EMERGENCIA (CERRAR TODO)
            </button>
          )}
        </div>
      </div>

      {isConfigOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
          <div className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl">
            <h3 className="text-lg font-bold text-slate-900">Configuración de protección</h3>
            <div className="mt-4 space-y-3">
              <NumberField
                label="Máx. válvulas simultáneas"
                value={form.maxValvulasSimultaneas}
                min={1}
                onChange={(value) => setForm({ ...form, maxValvulasSimultaneas: value })}
              />
              <NumberField
                label="Enfriamiento (minutos)"
                value={form.tiempoEnfriamientoMinutos}
                min={0}
                onChange={(value) => setForm({ ...form, tiempoEnfriamientoMinutos: value })}
              />
              <NumberField
                label="Duración continua máxima (segundos)"
                value={form.maxDuracionContinuaSegundos}
                min={1}
                onChange={(value) => setForm({ ...form, maxDuracionContinuaSegundos: value })}
              />
              <NumberField
                label="Timeout de ACK (segundos)"
                value={form.timeoutAckSegundos ?? 15}
                min={1}
                onChange={(value) => setForm({ ...form, timeoutAckSegundos: value })}
              />
            </div>
            <div className="mt-6 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setIsConfigOpen(false)}
                className="rounded-lg border border-slate-300 px-4 py-2 text-sm text-slate-700"
              >
                Cancelar
              </button>
              <button
                type="button"
                disabled={saving}
                onClick={handleSave}
                className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-60"
              >
                {saving ? 'Guardando...' : 'Guardar'}
              </button>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}

interface NumberFieldProps {
  label: string;
  value: number;
  min: number;
  onChange: (value: number) => void;
}

function NumberField({ label, value, min, onChange }: NumberFieldProps) {
  return (
    <label className="block text-sm text-slate-700">
      <span className="mb-1 block font-medium">{label}</span>
      <input
        type="number"
        min={min}
        value={value}
        onChange={(event) => onChange(Number(event.target.value))}
        className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900"
      />
    </label>
  );
}

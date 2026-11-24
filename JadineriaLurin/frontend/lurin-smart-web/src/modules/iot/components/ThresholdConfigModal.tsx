import { useEffect, useState, type FormEvent } from 'react';
import toast from 'react-hot-toast';
import { ModalShell } from '../../../components/irrigation/ModalShell';
import { iotApi, toUserMessage } from '../services/iotApi';
import type { ReglaUmbralSectorDto } from '../types/iot.types';

interface SectorRef {
  sectorId: string;
  codigoSector: string;
}

interface ThresholdConfigModalProps {
  isOpen: boolean;
  sector: SectorRef | null;
  threshold: ReglaUmbralSectorDto | null;
  onClose: () => void;
  onSaved: (rule: ReglaUmbralSectorDto) => void;
}

interface FormState {
  umbralHumedadMinima: string;
  umbralHumedadMaxima: string;
  tempAlertaMaxima: string;
  riegoAutomaticoHabilitado: boolean;
}

const DEFAULT_FORM: FormState = {
  umbralHumedadMinima: '30',
  umbralHumedadMaxima: '80',
  tempAlertaMaxima: '35',
  riegoAutomaticoHabilitado: false,
};

export function ThresholdConfigModal({
  isOpen,
  sector,
  threshold,
  onClose,
  onSaved,
}: ThresholdConfigModalProps) {
  const [form, setForm] = useState<FormState>(DEFAULT_FORM);
  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    if (!isOpen) {
      return;
    }
    setForm({
      umbralHumedadMinima: String(threshold?.umbralHumedadMinima ?? 30),
      umbralHumedadMaxima: String(threshold?.umbralHumedadMaxima ?? 80),
      tempAlertaMaxima: String(threshold?.tempAlertaMaxima ?? 35),
      riegoAutomaticoHabilitado: threshold?.riegoAutomaticoHabilitado ?? false,
    });
    setError(null);
  }, [isOpen, threshold]);

  const sectorId = threshold?.sectorId ?? sector?.sectorId;
  const codigoSector = threshold?.codigoSector ?? sector?.codigoSector ?? '—';

  if (!isOpen || !sectorId) {
    return null;
  }

  const setField = <K extends keyof FormState>(field: K, value: FormState[K]) => {
    setForm((previous) => ({ ...previous, [field]: value }));
    setError(null);
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const minimo = Number(form.umbralHumedadMinima);
    const maximo = Number(form.umbralHumedadMaxima);
    const temperatura = Number(form.tempAlertaMaxima);

    if (
      !Number.isFinite(minimo) ||
      !Number.isFinite(maximo) ||
      !Number.isFinite(temperatura)
    ) {
      setError('Todos los umbrales deben ser valores numéricos.');
      return;
    }
    if (minimo < 0 || maximo > 100 || minimo >= maximo) {
      setError('La humedad mínima debe ser menor que la máxima (0–100%).');
      return;
    }
    if (temperatura < -10 || temperatura > 65) {
      setError('La temperatura de alerta debe estar entre -10 y 65 °C.');
      return;
    }

    setIsSaving(true);
    try {
      const updated = await iotApi.updateThreshold(sectorId, {
        umbralHumedadMinima: minimo,
        umbralHumedadMaxima: maximo,
        tempAlertaMaxima: temperatura,
        riegoAutomaticoHabilitado: form.riegoAutomaticoHabilitado,
      });
      toast.success(`Umbrales del sector ${updated.codigoSector} actualizados.`);
      onSaved(updated);
      onClose();
    } catch (submitError) {
      toast.error(toUserMessage(submitError));
    } finally {
      setIsSaving(false);
    }
  };

  const inputClass =
    'mt-1 w-full rounded-xl border border-slate-300 px-3 py-2 text-sm outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200';

  return (
    <ModalShell
      ariaLabel={`Configurar umbrales del sector ${codigoSector}`}
      onClose={onClose}
      maxWidth="max-w-lg"
    >
      <form onSubmit={handleSubmit}>
        <header className="border-b border-slate-200 px-6 py-5">
          <h2 className="text-lg font-extrabold text-slate-800">
            Umbrales del sector {codigoSector}
          </h2>
          <p className="mt-1 text-xs text-slate-500">
            Define cuándo se dispara la alerta de humedad y el riego automático.
          </p>
        </header>

        <div className="space-y-4 px-6 py-5">
          <div className="grid gap-4 sm:grid-cols-2">
            <label className="block">
              <span className="text-xs font-bold text-slate-600">
                Humedad mínima (%)
              </span>
              <input
                type="number"
                step="0.1"
                min="0"
                max="100"
                value={form.umbralHumedadMinima}
                onChange={(event) =>
                  setField('umbralHumedadMinima', event.target.value)
                }
                className={inputClass}
              />
            </label>
            <label className="block">
              <span className="text-xs font-bold text-slate-600">
                Humedad máxima (%)
              </span>
              <input
                type="number"
                step="0.1"
                min="0"
                max="100"
                value={form.umbralHumedadMaxima}
                onChange={(event) =>
                  setField('umbralHumedadMaxima', event.target.value)
                }
                className={inputClass}
              />
            </label>
          </div>

          <label className="block">
            <span className="text-xs font-bold text-slate-600">
              Temperatura de alerta máxima (°C)
            </span>
            <input
              type="number"
              step="0.1"
              value={form.tempAlertaMaxima}
              onChange={(event) =>
                setField('tempAlertaMaxima', event.target.value)
              }
              className={inputClass}
            />
          </label>

          <label className="flex items-center gap-3 rounded-xl border border-slate-200 p-3">
            <input
              type="checkbox"
              checked={form.riegoAutomaticoHabilitado}
              onChange={(event) =>
                setField('riegoAutomaticoHabilitado', event.target.checked)
              }
              className="h-4 w-4 accent-indigo-600"
            />
            <span>
              <span className="block text-sm font-bold text-slate-700">
                Riego automático habilitado
              </span>
              <span className="block text-[11px] text-slate-500">
                Permite disparar una orden de riego tras 3 lecturas bajo el umbral.
              </span>
            </span>
          </label>

          {error && (
            <p className="rounded-xl bg-red-50 px-3 py-2 text-xs font-semibold text-red-700 ring-1 ring-inset ring-red-200">
              {error}
            </p>
          )}
        </div>

        <footer className="flex items-center justify-end gap-2 border-t border-slate-200 px-6 py-4">
          <button
            type="button"
            onClick={onClose}
            className="rounded-xl border border-slate-200 px-4 py-2 text-sm font-semibold text-slate-600 transition hover:bg-slate-50"
          >
            Cancelar
          </button>
          <button
            type="submit"
            disabled={isSaving}
            className="rounded-xl bg-indigo-600 px-4 py-2 text-sm font-bold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
          >
            {isSaving ? 'Guardando…' : 'Guardar umbrales'}
          </button>
        </footer>
      </form>
    </ModalShell>
  );
}

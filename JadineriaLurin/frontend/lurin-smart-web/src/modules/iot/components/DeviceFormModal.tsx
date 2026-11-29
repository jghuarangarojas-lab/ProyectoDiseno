import { useEffect, useState, type FormEvent } from 'react';
import toast from 'react-hot-toast';
import { ModalShell } from '../../../components/irrigation/ModalShell';
import { irrigationApi } from '../../irrigation/services/irrigationApi';
import type { SectorRiegoDto } from '../../irrigation/types/irrigation.types';
import { iotApi, toUserMessage } from '../services/iotApi';
import type {
  CrearDispositivoRequest,
  DispositivoEsp32Dto,
} from '../types/iot.types';

interface DeviceFormModalProps {
  isOpen: boolean;
  onClose: () => void;
  onCreated: (device: DispositivoEsp32Dto) => void;
}

type FormField = keyof CrearDispositivoRequest;
type FormErrors = Partial<Record<FormField, string>>;

const EMPTY_FORM: CrearDispositivoRequest = {
  macAddress: '',
  codigoNodo: '',
  sectorId: '',
  codigoSector: '',
  ipLocal: '',
};

const MAC_PATTERN = /^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$/;
const IP_PATTERN =
  /^((25[0-5]|2[0-4]\d|1\d{2}|[1-9]?\d)\.){3}(25[0-5]|2[0-4]\d|1\d{2}|[1-9]?\d)$/;

function validate(form: CrearDispositivoRequest): FormErrors {
  const errors: FormErrors = {};

  if (!form.macAddress.trim()) {
    errors.macAddress = 'La dirección MAC es obligatoria.';
  } else if (!MAC_PATTERN.test(form.macAddress.trim())) {
    errors.macAddress = 'Usa el formato AA:BB:CC:DD:EE:FF.';
  }

  if (!form.codigoNodo.trim()) {
    errors.codigoNodo = 'El código de nodo es obligatorio.';
  }

  // El usuario elige un sector por su código legible; el GUID viaja oculto.
  if (!form.sectorId.trim() || !form.codigoSector.trim()) {
    errors.sectorId = 'Selecciona un sector de la lista.';
  }

  if (!form.ipLocal.trim()) {
    errors.ipLocal = 'La IP local es obligatoria.';
  } else if (!IP_PATTERN.test(form.ipLocal.trim())) {
    errors.ipLocal = 'Ingresa una IPv4 válida (por ejemplo 192.168.1.20).';
  }

  return errors;
}

interface FieldProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  error?: string;
  placeholder?: string;
  hint?: string;
}

function Field({
  label,
  value,
  onChange,
  error,
  placeholder,
  hint,
}: FieldProps) {
  return (
    <label className="block">
      <span className="text-xs font-bold text-slate-600">{label}</span>
      <input
        type="text"
        value={value}
        placeholder={placeholder}
        onChange={(event) => onChange(event.target.value)}
        className={`mt-1 w-full rounded-xl border px-3 py-2 font-mono text-sm outline-none transition focus:ring-2 focus:ring-indigo-200 ${
          error
            ? 'border-red-400 focus:border-red-500'
            : 'border-slate-300 focus:border-indigo-500'
        }`}
      />
      {error ? (
        <span className="mt-1 block text-[11px] font-semibold text-red-600">
          {error}
        </span>
      ) : hint ? (
        <span className="mt-1 block text-[11px] text-slate-400">{hint}</span>
      ) : null}
    </label>
  );
}

export function DeviceFormModal({
  isOpen,
  onClose,
  onCreated,
}: DeviceFormModalProps) {
  const [form, setForm] = useState<CrearDispositivoRequest>(EMPTY_FORM);
  const [errors, setErrors] = useState<FormErrors>({});
  const [isSaving, setIsSaving] = useState(false);
  const [sectors, setSectors] = useState<SectorRiegoDto[]>([]);
  const [loadingSectors, setLoadingSectors] = useState(false);

  useEffect(() => {
    if (!isOpen) {
      return;
    }

    setLoadingSectors(true);
    irrigationApi
      .getSectors()
      .then(setSectors)
      .catch((error: unknown) => {
        setSectors([]);
        toast.error(toUserMessage(error));
      })
      .finally(() => setLoadingSectors(false));
  }, [isOpen]);

  if (!isOpen) {
    return null;
  }

  const setField = (field: FormField, value: string) => {
    setForm((previous) => ({ ...previous, [field]: value }));
    setErrors((previous) => ({ ...previous, [field]: undefined }));
  };

  const handleSectorChange = (sectorId: string) => {
    const selected = sectors.find((sector) => sector.id === sectorId);
    setForm((previous) => ({
      ...previous,
      sectorId: selected?.id ?? '',
      codigoSector: selected?.codigoSector ?? '',
    }));
    setErrors((previous) => ({ ...previous, sectorId: undefined }));
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const nextErrors = validate(form);
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      return;
    }

    setIsSaving(true);
    try {
      const device = await iotApi.createDevice({
        macAddress: form.macAddress.trim(),
        codigoNodo: form.codigoNodo.trim(),
        sectorId: form.sectorId,
        codigoSector: form.codigoSector,
        ipLocal: form.ipLocal.trim(),
      });
      toast.success(`ESP32 ${device.codigoNodo} vinculado correctamente.`);
      onCreated(device);
      setForm(EMPTY_FORM);
      setErrors({});
      onClose();
    } catch (error) {
      toast.error(toUserMessage(error));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <ModalShell ariaLabel="Vincular ESP32" onClose={onClose} maxWidth="max-w-xl">
      <form onSubmit={handleSubmit}>
        <header className="border-b border-slate-200 px-6 py-5">
          <h2 className="text-lg font-extrabold text-slate-800">
            Vincular ESP32
          </h2>
          <p className="mt-1 text-xs text-slate-500">
            Registra un nuevo dispositivo y asígnalo a un sector del vivero.
          </p>
        </header>

        <div className="grid gap-4 px-6 py-5 sm:grid-cols-2">
          <Field
            label="Dirección MAC"
            value={form.macAddress}
            onChange={(value) => setField('macAddress', value)}
            error={errors.macAddress}
            placeholder="AA:BB:CC:DD:EE:FF"
            hint="Separada por dos puntos (AA:BB:CC:DD:EE:FF)."
          />
          <Field
            label="Código de nodo"
            value={form.codigoNodo}
            onChange={(value) => setField('codigoNodo', value)}
            error={errors.codigoNodo}
            placeholder="NODO-01"
          />
          <label className="block sm:col-span-2">
            <span className="text-xs font-bold text-slate-600">Sector</span>
            <select
              value={form.sectorId}
              onChange={(event) => handleSectorChange(event.target.value)}
              className={`mt-1 w-full rounded-xl border px-3 py-2 text-sm outline-none transition focus:ring-2 focus:ring-indigo-200 ${
                errors.sectorId
                  ? 'border-red-400 focus:border-red-500'
                  : 'border-slate-300 bg-white focus:border-indigo-500'
              }`}
            >
              <option value="">
                {loadingSectors ? 'Cargando sectores…' : 'Selecciona un sector'}
              </option>
              {sectors.map((sector) => (
                <option key={sector.id} value={sector.id}>
                  {sector.codigoSector}
                  {sector.nombreSector ? ` · ${sector.nombreSector}` : ''}
                </option>
              ))}
            </select>
            {errors.sectorId ? (
              <span className="mt-1 block text-[11px] font-semibold text-red-600">
                {errors.sectorId}
              </span>
            ) : (
              <span className="mt-1 block text-[11px] text-slate-400">
                Elige el sector por su código; el identificador técnico se completa solo.
                {sectors.length === 0 && !loadingSectors
                  ? ' Si no aparece, crea el sector en la página de Riego.'
                  : ''}
              </span>
            )}
          </label>
          <div className="sm:col-span-2">
            <Field
              label="IP local"
              value={form.ipLocal}
              onChange={(value) => setField('ipLocal', value)}
              error={errors.ipLocal}
              placeholder="192.168.1.20"
            />
          </div>
        </div>

        <footer className="flex justify-end gap-2 border-t border-slate-200 px-6 py-4">
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg bg-slate-100 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-200"
          >
            Cancelar
          </button>
          <button
            type="submit"
            disabled={isSaving || loadingSectors}
            className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50"
          >
            {isSaving ? 'Vinculando…' : 'Vincular ESP32'}
          </button>
        </footer>
      </form>
    </ModalShell>
  );
}

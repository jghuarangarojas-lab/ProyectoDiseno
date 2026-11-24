import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Modal } from '../../../components/common/Modal';
import type { CausaMerma, CreateMermaPayload, LoteCultivo } from '../types/inventory.types';
import { CAUSAS_MERMA } from '../types/inventory.types';
import { Field, inputClass } from './InventoryUI';

interface Props {
  isOpen: boolean;
  lots: LoteCultivo[];
  initialLotId?: string;
  onClose: () => void;
  onSubmit: (payload: CreateMermaPayload) => Promise<boolean>;
}

const MAX_PHOTO_BYTES = 10 * 1024 * 1024;
const ACCEPTED_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];

export function RegisterLossModal({ isOpen, lots, initialLotId, onClose, onSubmit }: Props) {
  const [loteId, setLoteId] = useState('');
  const [cantidad, setCantidad] = useState('1');
  const [causa, setCausa] = useState<CausaMerma>('Plaga');
  const [observaciones, setObservaciones] = useState('');
  const [photo, setPhoto] = useState<File | null>(null);
  const [preview, setPreview] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const galleryRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (!isOpen) {
      return;
    }
    setLoteId(initialLotId ?? lots[0]?.id ?? '');
    setError(null);
  }, [isOpen, initialLotId, lots]);

  useEffect(() => () => {
    if (preview) {
      URL.revokeObjectURL(preview);
    }
  }, [preview]);

  const selectedLot = lots.find((lot) => lot.id === loteId);

  const applyPhoto = (file?: File) => {
    if (!file) {
      return;
    }
    if (!ACCEPTED_TYPES.includes(file.type)) {
      setError('La evidencia debe ser una imagen JPG, PNG, WEBP o GIF.');
      return;
    }
    if (file.size > MAX_PHOTO_BYTES) {
      setError('La foto no puede superar los 10 MB.');
      return;
    }
    if (preview) {
      URL.revokeObjectURL(preview);
    }
    setPhoto(file);
    setPreview(URL.createObjectURL(file));
    setError(null);
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);

    if (!loteId) {
      setError('Selecciona el lote afectado.');
      return;
    }
    const valor = Number(cantidad);
    if (!Number.isInteger(valor) || valor <= 0) {
      setError('Ingresa una cantidad entera mayor a cero.');
      return;
    }
    if (selectedLot && valor > selectedLot.cantidadActual) {
      setError(`El lote solo tiene ${selectedLot.cantidadActual} unidades disponibles.`);
      return;
    }
    if (!photo) {
      setError('La fotografía de respaldo es obligatoria por trazabilidad fitosanitaria.');
      return;
    }

    setSaving(true);
    const ok = await onSubmit({ loteId, cantidadAfectada: valor, causa, observaciones, evidenciaFoto: photo });
    setSaving(false);
    if (ok) {
      setPhoto(null);
      setPreview(null);
      setObservaciones('');
      onClose();
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="Registrar merma en campo" maxWidth="max-w-lg">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="rounded-xl bg-amber-50 px-3 py-2 text-xs text-amber-800">
          📷 La baja de inventario vivo requiere fotografía de respaldo y tu usuario queda registrado como responsable.
        </div>

        <Field label="Lote afectado">
          <select className={inputClass} value={loteId} onChange={(e) => setLoteId(e.target.value)}>
            {lots.map((lot) => (
              <option key={lot.id} value={lot.id}>
                {lot.codigoLote} · {lot.especieNombre} · {lot.cantidadActual} und.
              </option>
            ))}
          </select>
        </Field>

        <div className="grid grid-cols-2 gap-3">
          <Field label="Cantidad afectada">
            <input
              type="number"
              min={1}
              className={inputClass}
              value={cantidad}
              onChange={(e) => setCantidad(e.target.value)}
            />
          </Field>
          <Field label="Motivo">
            <select className={inputClass} value={causa} onChange={(e) => setCausa(e.target.value as CausaMerma)}>
              {CAUSAS_MERMA.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
          </Field>
        </div>

        <Field label="Observaciones">
          <textarea
            className={inputClass}
            rows={2}
            value={observaciones}
            placeholder="Detalles de lo observado en campo..."
            onChange={(e) => setObservaciones(e.target.value)}
          />
        </Field>

        <div>
          <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-500">Evidencia fotográfica *</p>
          <input
            ref={galleryRef}
            type="file"
            accept="image/*"
            capture="environment"
            className="hidden"
            onChange={(e) => applyPhoto(e.target.files?.[0])}
          />
          {preview ? (
            <div className="relative overflow-hidden rounded-2xl border border-slate-200">
              <img src={preview} alt="Vista previa de la evidencia" className="h-52 w-full object-cover" />
              <button
                type="button"
                onClick={() => { setPhoto(null); setPreview(null); if (galleryRef.current) galleryRef.current.value = ''; }}
                className="absolute right-2 top-2 rounded-full bg-rose-600 px-3 py-1 text-xs font-bold text-white"
              >
                Quitar
              </button>
            </div>
          ) : (
            <button
              type="button"
              onClick={() => galleryRef.current?.click()}
              className="flex h-40 w-full flex-col items-center justify-center gap-2 rounded-2xl border-2 border-dashed border-emerald-300 bg-emerald-50 text-emerald-700"
            >
              <span className="text-4xl">📸</span>
              <span className="text-sm font-semibold">Abrir cámara / seleccionar foto</span>
              <span className="text-xs text-emerald-500">JPG, PNG, WEBP o GIF · máx. 10 MB</span>
            </button>
          )}
        </div>

        {error && <p className="rounded-lg bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>}

        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <button type="button" onClick={onClose} className="rounded-xl px-4 py-3 text-sm font-semibold text-slate-600 hover:bg-slate-100">
            Cancelar
          </button>
          <button
            type="submit"
            disabled={saving}
            className="rounded-xl bg-rose-600 px-5 py-3 text-sm font-bold text-white transition hover:bg-rose-700 disabled:opacity-50"
          >
            {saving ? 'Guardando merma...' : 'Confirmar baja'}
          </button>
        </div>
      </form>
    </Modal>
  );
}

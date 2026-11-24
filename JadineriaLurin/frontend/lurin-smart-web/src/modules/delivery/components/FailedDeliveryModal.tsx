import { useState } from 'react';
import toast from 'react-hot-toast';
import { Modal } from '../../../components/common/Modal';
import type { FailedDeliverySubmission, OrdenDespacho } from '../types/delivery.types';

interface FailedDeliveryModalProps {
  isOpen: boolean;
  orden: OrdenDespacho | null;
  onClose: () => void;
  onSubmit: (payload: FailedDeliverySubmission) => Promise<void>;
}

const INITIAL_MOTIVO = 'Cliente no presente en la dirección';

export const FailedDeliveryModal: React.FC<FailedDeliveryModalProps> = ({
  isOpen,
  orden,
  onClose,
  onSubmit,
}) => {
  const [motivoFallo, setMotivoFallo] = useState(INITIAL_MOTIVO);
  const [foto, setFoto] = useState<File | null>(null);
  const [reagendar, setReagendar] = useState(true);
  const [submitting, setSubmitting] = useState(false);

  const reset = () => {
    setMotivoFallo(INITIAL_MOTIVO);
    setFoto(null);
    setReagendar(true);
  };

  const handleClose = () => {
    if (submitting) return;
    reset();
    onClose();
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!orden) return;
    if (!motivoFallo.trim()) {
      toast.error('Indica el motivo de la incidencia.');
      return;
    }

    setSubmitting(true);
    try {
      await onSubmit({
        motivoFallo: motivoFallo.trim(),
        foto,
        reagendar,
      });
      reset();
    } finally {
      setSubmitting(false);
    }
  };

  if (!isOpen || !orden) return null;

  const inputClass =
    'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-amber-500 focus:ring-2 focus:ring-amber-100';

  return (
    <Modal isOpen={isOpen} onClose={handleClose} title="Registrar incidencia de entrega" maxWidth="max-w-lg">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">
          <p className="font-medium">{orden.clienteNombre}</p>
          <p>{orden.direccionEntrega}</p>
        </div>

        <label className="block space-y-1">
          <span className="text-sm font-medium text-slate-700">Motivo del fallo</span>
          <textarea
            className={inputClass}
            rows={3}
            maxLength={500}
            value={motivoFallo}
            onChange={(event) => setMotivoFallo(event.target.value)}
            required
          />
        </label>

        <label className="block space-y-1">
          <span className="text-sm font-medium text-slate-700">Foto de incidencia (opcional)</span>
          <input
            type="file"
            accept="image/*"
            capture="environment"
            onChange={(event) => setFoto(event.target.files?.[0] ?? null)}
            className="block w-full text-sm text-slate-600 file:mr-3 file:rounded-md file:border-0 file:bg-amber-600 file:px-3 file:py-2 file:text-sm file:font-medium file:text-white hover:file:bg-amber-700"
          />
        </label>

        <label className="flex items-start gap-3 rounded-lg border border-slate-200 p-3">
          <input
            type="checkbox"
            checked={reagendar}
            onChange={(event) => setReagendar(event.target.checked)}
            className="mt-0.5 h-4 w-4 rounded border-slate-300 text-emerald-600"
          />
          <span className="text-sm text-slate-700">
            <span className="font-medium">Reagendar entrega</span>
            <br />
            La orden volverá a “Pendiente de consolidación” para incluirla en otra ruta.
          </span>
        </label>

        <div className="flex justify-end gap-2 border-t border-slate-200 pt-4">
          <button
            type="button"
            onClick={handleClose}
            className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Cancelar
          </button>
          <button
            type="submit"
            disabled={submitting}
            className="rounded-lg bg-amber-600 px-4 py-2 text-sm font-semibold text-white hover:bg-amber-700 disabled:opacity-60"
          >
            {submitting ? 'Registrando...' : 'Registrar incidencia'}
          </button>
        </div>
      </form>
    </Modal>
  );
};

import { useRef, useState } from 'react';
import SignatureCanvas from 'react-signature-canvas';
import toast from 'react-hot-toast';
import { Button } from '../common/Button';
import { Modal } from '../common/Modal';
import type { SignContractRequest } from '../../types/services.types';

interface DigitalSignatureModalProps {
  isOpen: boolean;
  proyectoNombre: string;
  isSubmitting: boolean;
  onClose: () => void;
  onConfirm: (payload: SignContractRequest) => Promise<void> | void;
}

export function DigitalSignatureModal({
  isOpen,
  proyectoNombre,
  isSubmitting,
  onClose,
  onConfirm,
}: DigitalSignatureModalProps) {
  const canvasRef = useRef<SignatureCanvas | null>(null);
  const [coordenadasGps, setCoordenadasGps] = useState('');
  const [isLocating, setIsLocating] = useState(false);

  const handleClear = () => {
    canvasRef.current?.clear();
  };

  const handleLocate = () => {
    if (!navigator.geolocation) {
      toast.error('Este dispositivo no permite obtener la ubicación.');
      return;
    }

    setIsLocating(true);
    navigator.geolocation.getCurrentPosition(
      (position) => {
        setCoordenadasGps(
          `${position.coords.latitude.toFixed(6)},${position.coords.longitude.toFixed(6)}`,
        );
        setIsLocating(false);
        toast.success('Ubicación registrada para la firma.');
      },
      () => {
        setIsLocating(false);
        toast.error('No se pudo obtener la ubicación. Puedes firmar sin GPS.');
      },
      { enableHighAccuracy: true, timeout: 8000 },
    );
  };

  const handleConfirm = () => {
    const canvas = canvasRef.current;

    if (!canvas || canvas.isEmpty()) {
      toast.error('Dibuja tu firma antes de confirmar.');
      return;
    }

    const firmaClienteBase64 = canvas.getTrimmedCanvas().toDataURL('image/png');

    void onConfirm({
      firmaClienteBase64,
      coordenadasGps: coordenadasGps.trim() || null,
    });
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title="Firma digital del contrato"
      maxWidth="max-w-lg"
    >
      <div className="space-y-4">
        <p className="text-sm text-slate-600">
          Al firmar, aceptas el contrato de diseño, ejecución y mantenimiento de{' '}
          <strong className="text-slate-900">{proyectoNombre}</strong>. La firma, la IP y la
          ubicación (si la autorizas) quedarán registradas como evidencia electrónica.
        </p>

        <div>
          <div className="flex items-center justify-between">
            <span className="text-sm font-medium text-slate-700">Firma del cliente</span>
            <button
              type="button"
              onClick={handleClear}
              className="text-xs font-semibold text-rose-600 hover:underline"
            >
              Limpiar
            </button>
          </div>
          <div className="mt-1 overflow-hidden rounded-lg border-2 border-dashed border-slate-300 bg-white">
            <SignatureCanvas
              ref={canvasRef}
              penColor="#0f172a"
              canvasProps={{
                className: 'h-44 w-full touch-none',
                width: 640,
                height: 180,
              }}
            />
          </div>
          <p className="mt-1 text-xs text-slate-500">Firma con el dedo o el mouse dentro del recuadro.</p>
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="firma-gps">
            Coordenadas GPS (opcional)
          </label>
          <div className="flex gap-2">
            <input
              id="firma-gps"
              value={coordenadasGps}
              onChange={(event) => setCoordenadasGps(event.target.value)}
              placeholder="-12.216700,-76.933300"
              maxLength={100}
              className="min-w-0 flex-1 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
            />
            <Button type="button" variant="secondary" size="sm" onClick={handleLocate} disabled={isLocating}>
              {isLocating ? 'Ubicando…' : 'Usar GPS'}
            </Button>
          </div>
        </div>

        <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
          <Button type="button" variant="secondary" onClick={onClose} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button type="button" onClick={handleConfirm} disabled={isSubmitting}>
            {isSubmitting ? 'Firmando…' : 'Firmar contrato'}
          </Button>
        </div>
      </div>
    </Modal>
  );
}

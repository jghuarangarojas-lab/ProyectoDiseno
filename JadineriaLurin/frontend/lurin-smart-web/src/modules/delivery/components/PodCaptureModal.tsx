import { useEffect, useRef, useState } from 'react';
import toast from 'react-hot-toast';
import SignatureCanvas from 'react-signature-canvas';
import { Modal } from '../../../components/common/Modal';
import type { OrdenDespacho, PodSubmission } from '../types/delivery.types';

interface PodCaptureModalProps {
  isOpen: boolean;
  orden: OrdenDespacho | null;
  onClose: () => void;
  onSubmit: (payload: PodSubmission) => Promise<void>;
}

export const PodCaptureModal: React.FC<PodCaptureModalProps> = ({ isOpen, orden, onClose, onSubmit }) => {
  const sigPadRef = useRef<SignatureCanvas | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  const [foto, setFoto] = useState<File | null>(null);
  const [fotoPreview, setFotoPreview] = useState<string | null>(null);
  const [firmaGuardada, setFirmaGuardada] = useState<string | null>(null);
  const [latitud, setLatitud] = useState('');
  const [longitud, setLongitud] = useState('');
  const [gpsMensaje, setGpsMensaje] = useState('');
  const [observaciones, setObservaciones] = useState('');
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (!isOpen) return;

    setGpsMensaje('Obteniendo ubicación GPS...');
    if (!navigator.geolocation) {
      setGpsMensaje('Este navegador no soporta geolocalización. Ingresa las coordenadas manualmente.');
      return;
    }

    navigator.geolocation.getCurrentPosition(
      (position) => {
        setLatitud(position.coords.latitude.toFixed(6));
        setLongitud(position.coords.longitude.toFixed(6));
        setGpsMensaje('Ubicación capturada correctamente.');
      },
      () => {
        setGpsMensaje('No se pudo obtener GPS. Ingresa la latitud y longitud manualmente.');
      },
      { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 },
    );
  }, [isOpen, orden?.id]);

  const reset = () => {
    setFoto(null);
    setFotoPreview(null);
    setFirmaGuardada(null);
    setLatitud('');
    setLongitud('');
    setGpsMensaje('');
    setObservaciones('');
    sigPadRef.current?.clear();
    if (fileInputRef.current) fileInputRef.current.value = '';
  };

  const handleClose = () => {
    if (submitting) return;
    reset();
    onClose();
  };

  const handleFotoChange = (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0] ?? null;
    setFoto(file);
    if (!file) {
      setFotoPreview(null);
      return;
    }
    const reader = new FileReader();
    reader.onloadend = () => setFotoPreview(reader.result as string);
    reader.readAsDataURL(file);
  };

  const guardarFirma = (): string | null => {
    const pad = sigPadRef.current;
    if (!pad || pad.isEmpty()) return firmaGuardada;
    const dataUrl = pad.toDataURL('image/png');
    setFirmaGuardada(dataUrl);
    return dataUrl;
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!orden) return;

    const firma = guardarFirma();
    if (!firma) {
      toast.error('La firma del cliente es obligatoria.');
      return;
    }
    if (!foto) {
      toast.error('La foto de evidencia es obligatoria.');
      return;
    }

    const lat = Number(latitud);
    const lon = Number(longitud);
    if (!Number.isFinite(lat) || lat < -90 || lat > 90 || !Number.isFinite(lon) || lon < -180 || lon > 180) {
      toast.error('Ingresa coordenadas GPS válidas.');
      return;
    }

    setSubmitting(true);
    try {
      await onSubmit({
        firmaBase64: firma,
        foto,
        latitud: lat,
        longitud: lon,
        observaciones: observaciones.trim() || undefined,
      });
      reset();
    } finally {
      setSubmitting(false);
    }
  };

  if (!isOpen || !orden) return null;

  const inputClass =
    'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-emerald-500 focus:ring-2 focus:ring-emerald-100';

  return (
    <Modal
      isOpen={isOpen}
      onClose={handleClose}
      title={`Registrar entrega · ${orden.clienteNombre}`}
      maxWidth="max-w-2xl"
    >
      <form onSubmit={handleSubmit} className="space-y-5">
        <div className="rounded-lg bg-slate-50 p-3 text-sm text-slate-700">
          <p className="font-medium">{orden.direccionEntrega}</p>
          <p className="text-slate-500">
            {orden.distrito} · Venta {orden.ventaId.slice(0, 8)}
          </p>
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700">Foto de evidencia</label>
          <input
            ref={fileInputRef}
            type="file"
            accept="image/*"
            capture="environment"
            onChange={handleFotoChange}
            className="block w-full text-sm text-slate-600 file:mr-3 file:rounded-md file:border-0 file:bg-emerald-600 file:px-3 file:py-2 file:text-sm file:font-medium file:text-white hover:file:bg-emerald-700"
            required
          />
          {fotoPreview && (
            <img src={fotoPreview} alt="Evidencia capturada" className="mt-3 h-48 w-full rounded-lg object-cover" />
          )}
        </div>

        <div>
          <div className="mb-1 flex items-center justify-between">
            <label className="text-sm font-medium text-slate-700">Firma del cliente</label>
            <button
              type="button"
              onClick={() => {
                sigPadRef.current?.clear();
                setFirmaGuardada(null);
              }}
              className="text-xs font-medium text-slate-500 hover:text-slate-800"
            >
              Limpiar
            </button>
          </div>
          <div className="overflow-hidden rounded-lg border border-slate-300 bg-white">
            <SignatureCanvas
              ref={sigPadRef}
              canvasProps={{ className: 'h-40 w-full touch-none', width: 640, height: 160 }}
            />
          </div>
          <button
            type="button"
            onClick={() => {
              if (guardarFirma()) toast.success('Firma guardada.');
              else toast.error('Dibuja la firma antes de guardar.');
            }}
            className="mt-2 rounded-lg bg-slate-200 px-3 py-1.5 text-xs font-medium text-slate-800 hover:bg-slate-300"
          >
            Guardar firma
          </button>
          {firmaGuardada && (
            <img src={firmaGuardada} alt="Firma guardada" className="mt-2 h-20 rounded-lg border border-slate-200 object-contain" />
          )}
        </div>

        <div>
          <div className="mb-1 flex items-center justify-between">
            <label className="text-sm font-medium text-slate-700">Geolocalización</label>
            <button
              type="button"
              onClick={() => {
                setGpsMensaje('Obteniendo ubicación GPS...');
                navigator.geolocation?.getCurrentPosition(
                  (position) => {
                    setLatitud(position.coords.latitude.toFixed(6));
                    setLongitud(position.coords.longitude.toFixed(6));
                    setGpsMensaje('Ubicación capturada correctamente.');
                  },
                  () => setGpsMensaje('No se pudo obtener GPS. Ingresa las coordenadas manualmente.'),
                  { enableHighAccuracy: true, timeout: 10000 },
                );
              }}
              className="text-xs font-medium text-emerald-700 hover:text-emerald-900"
            >
              Usar mi ubicación
            </button>
          </div>
          <div className="grid grid-cols-2 gap-3">
            <input
              className={inputClass}
              value={latitud}
              onChange={(event) => setLatitud(event.target.value)}
              placeholder="Latitud"
              inputMode="decimal"
              required
            />
            <input
              className={inputClass}
              value={longitud}
              onChange={(event) => setLongitud(event.target.value)}
              placeholder="Longitud"
              inputMode="decimal"
              required
            />
          </div>
          {gpsMensaje && <p className="mt-1 text-xs text-slate-500">{gpsMensaje}</p>}
        </div>

        <label className="block space-y-1">
          <span className="text-sm font-medium text-slate-700">Observaciones (opcional)</span>
          <textarea
            className={inputClass}
            rows={2}
            maxLength={500}
            value={observaciones}
            onChange={(event) => setObservaciones(event.target.value)}
            placeholder="Ej. Entregado al vigilante de la obra"
          />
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
            className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-60"
          >
            {submitting ? 'Registrando...' : 'Confirmar entrega'}
          </button>
        </div>
      </form>
    </Modal>
  );
};

import { useEffect, useState, type FormEvent } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../common/Button';
import { Modal } from '../common/Modal';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type { ProyectoDetail, ServicioCatalogo } from '../../types/services.types';
import { formatCurrency, uuid } from './serviceUtils';
import { getCodeInputClass } from '../../utils/codeInputClass';

interface ServiceRequestModalProps {
  isOpen: boolean;
  servicio: ServicioCatalogo | null;
  onClose: () => void;
  onCreated: (proyecto: ProyectoDetail) => void;
}

export function ServiceRequestModal({
  isOpen,
  servicio,
  onClose,
  onCreated,
}: ServiceRequestModalProps) {
  const [clienteId, setClienteId] = useState('');
  const [nombreProyecto, setNombreProyecto] = useState('');
  const [descripcionRequerimiento, setDescripcionRequerimiento] = useState('');
  const [direccionObra, setDireccionObra] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (!isOpen) return;

    setClienteId(uuid());
    setNombreProyecto(servicio?.nombre ?? '');
    setDescripcionRequerimiento('');
    setDireccionObra('');
  }, [isOpen, servicio]);

  if (!servicio) return null;

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!clienteId.trim() || !nombreProyecto.trim() || !descripcionRequerimiento.trim() || !direccionObra.trim()) {
      toast.error('Completa todos los campos para enviar la solicitud.');
      return;
    }

    setIsSubmitting(true);
    try {
      const proyecto = await servicesApi.createProject({
        clienteId: clienteId.trim(),
        servicioCatalogoId: servicio.id,
        nombreProyecto: nombreProyecto.trim(),
        descripcionRequerimiento: descripcionRequerimiento.trim(),
        direccionObra: direccionObra.trim(),
      });

      toast.success('Solicitud registrada. El equipo coordinará la visita técnica.');
      onCreated(proyecto);
      onClose();
    } catch (error) {
      toast.error(toServicesUserMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title="Solicitar servicio"
      maxWidth="max-w-xl"
    >
      <form className="space-y-4" onSubmit={handleSubmit}>
        <div className="rounded-lg bg-emerald-50 p-3 text-sm text-emerald-900">
          <p className="font-semibold">{servicio.nombre}</p>
          <p className="text-xs text-emerald-700">
            Precio referencial {formatCurrency(servicio.precioReferencial)}
          </p>
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="sr-cliente">
            ID de cliente (UUID)
          </label>
          <input
            id="sr-cliente"
            value={clienteId}
            onChange={(event) => setClienteId(event.target.value)}
            className={getCodeInputClass(clienteId, 'w-full rounded-lg border px-3 py-2 text-sm focus:outline-none focus:ring-1')}
            placeholder="00000000-0000-0000-0000-000000000000"
            required
          />
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="sr-nombre">
            Nombre del proyecto
          </label>
          <input
            id="sr-nombre"
            value={nombreProyecto}
            onChange={(event) => setNombreProyecto(event.target.value)}
            maxLength={200}
            className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-1 focus:ring-emerald-500"
            required
          />
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="sr-descripcion">
            ¿Qué necesita?
          </label>
          <textarea
            id="sr-descripcion"
            value={descripcionRequerimiento}
            onChange={(event) => setDescripcionRequerimiento(event.target.value)}
            maxLength={2000}
            rows={3}
            className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-1 focus:ring-emerald-500"
            placeholder="Describe el estado actual del jardín y lo que deseas lograr."
            required
          />
        </div>

        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="sr-direccion">
            Dirección de la obra
          </label>
          <input
            id="sr-direccion"
            value={direccionObra}
            onChange={(event) => setDireccionObra(event.target.value)}
            maxLength={300}
            className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-1 focus:ring-emerald-500"
            required
          />
        </div>

        <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
          <Button type="button" variant="secondary" onClick={onClose} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Enviando…' : 'Enviar solicitud'}
          </Button>
        </div>
      </form>
    </Modal>
  );
}

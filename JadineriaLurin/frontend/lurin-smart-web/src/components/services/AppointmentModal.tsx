import { useEffect, useState, type FormEvent } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../common/Button';
import { Modal } from '../common/Modal';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import { authAdminApi } from '../../modules/auth/services/authAdminApi';
import type { UserLookup } from '../../modules/auth/types/authAdmin.types';
import type {
  CitaCalendario,
  EstadoCita,
  EstadoPagoCita,
  ProyectoSummary,
  TipoServicioMantenimiento,
} from '../../types/services.types';
import {
  ESTADO_CITA_LABEL,
  TIPO_SERVICIO_LABEL,
  toDateTimeLocalValue,
  uuid,
} from './serviceUtils';

interface AppointmentModalProps {
  isOpen: boolean;
  /** Si se entrega una cita, el modal edita su estado; si es null, crea una nueva. */
  cita: CitaCalendario | null;
  initialDate?: Date | null;
  onClose: () => void;
  onSaved: () => Promise<void> | void;
}

const TIPOS: TipoServicioMantenimiento[] = ['Poda', 'Fertilizacion', 'Deshierbe', 'InspeccionTecnica'];
const ESTADOS: EstadoCita[] = ['Programada', 'EnProceso', 'Completada', 'Cancelada'];
const selectClass =
  'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-1 focus:ring-emerald-500';

const atHour = (date: Date, hour: number): Date => {
  const copy = new Date(date);
  copy.setHours(hour, 0, 0, 0);
  return copy;
};

export function AppointmentModal({
  isOpen,
  cita,
  initialDate,
  onClose,
  onSaved,
}: AppointmentModalProps) {
  const [clienteId, setClienteId] = useState('');
  const [jardineroId, setJardineroId] = useState('');
  const [proyectoId, setProyectoId] = useState('');
  const [tipoServicio, setTipoServicio] = useState<TipoServicioMantenimiento>('Poda');
  const [fechaInicio, setFechaInicio] = useState('');
  const [fechaFin, setFechaFin] = useState('');
  const [direccion, setDireccion] = useState('');
  const [estadoPago, setEstadoPago] = useState<EstadoPagoCita>('Pendiente');

  const [estadoCita, setEstadoCita] = useState<EstadoCita>('Programada');
  const [notasCampo, setNotasCampo] = useState('');

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [jardineros, setJardineros] = useState<UserLookup[]>([]);
  const [proyectos, setProyectos] = useState<ProyectoSummary[]>([]);

  useEffect(() => {
    if (!isOpen) return;

    Promise.all([
      authAdminApi.getUsersByRole('GARDENER'),
      servicesApi.listProjects(),
    ])
      .then(([gardeners, projects]) => {
        setJardineros(gardeners);
        setProyectos(projects);
      })
      .catch(() => {
        toast.error('No se pudo cargar el catálogo de jardineros y proyectos.');
      });
  }, [isOpen]);

  useEffect(() => {
    if (!isOpen) return;

    if (cita) {
      setEstadoCita(cita.estadoCita);
      setEstadoPago(cita.estadoPago);
      setNotasCampo(cita.notasCampo ?? '');
      return;
    }

    const base = initialDate ? new Date(initialDate) : new Date();
    if (!initialDate) base.setDate(base.getDate() + 1);

    const inicio = atHour(base, 9);
    const fin = new Date(inicio.getTime() + 2 * 60 * 60 * 1000);

    setClienteId(uuid());
    setJardineroId('');
    setProyectoId('');
    setTipoServicio('Poda');
    setFechaInicio(toDateTimeLocalValue(inicio.toISOString()));
    setFechaFin(toDateTimeLocalValue(fin.toISOString()));
    setDireccion('');
    setEstadoPago('Pendiente');
  }, [isOpen, cita, initialDate]);

  const handleCreate = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!clienteId.trim() || !jardineroId.trim() || !direccion.trim() || !fechaInicio || !fechaFin) {
      toast.error('Completa cliente, jardinero, fechas y dirección.');
      return;
    }

    const inicio = new Date(fechaInicio);
    const fin = new Date(fechaFin);

    if (Number.isNaN(inicio.getTime()) || Number.isNaN(fin.getTime()) || fin <= inicio) {
      toast.error('La fecha y hora de fin debe ser posterior al inicio.');
      return;
    }

    if (inicio.getTime() < Date.now()) {
      toast.error('No se puede agendar una cita en una fecha u hora pasada.');
      return;
    }

    setIsSubmitting(true);
    try {
      await servicesApi.createAppointment({
        clienteId: clienteId.trim(),
        proyectoId: proyectoId.trim() || null,
        jardineroId: jardineroId.trim(),
        tipoServicio,
        fechaInicio: inicio.toISOString(),
        fechaFin: fin.toISOString(),
        direccion: direccion.trim(),
        estadoPago,
      });
      toast.success('Cita de mantenimiento programada.');
      await onSaved();
      onClose();
    } catch (error) {
      toast.error(toServicesUserMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleUpdate = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!cita) return;

    setIsSubmitting(true);
    try {
      await servicesApi.updateAppointmentStatus(cita.id, {
        estadoCita,
        estadoPago,
        notasCampo: notasCampo.trim() || null,
      });
      toast.success('Cita actualizada.');
      await onSaved();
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
      title={cita ? 'Actualizar cita' : 'Nueva cita de mantenimiento'}
      maxWidth="max-w-xl"
    >
      {cita ? (
        <form className="space-y-4" onSubmit={handleUpdate}>
          <div className="rounded-lg bg-slate-50 p-3 text-sm text-slate-700">
            <p className="font-semibold">{TIPO_SERVICIO_LABEL[cita.tipoServicio]}</p>
            <p className="text-xs text-slate-500">{cita.direccion}</p>
            <p className="text-xs text-slate-500">
              Jardinero:{' '}
              {jardineros.find((item) => item.id === cita.jardineroId)?.nombreCompleto
                ?? 'Jardinero asignado'}{' '}
              · {toDateTimeLocalValue(cita.fechaInicio).replace('T', ' ')}
            </p>
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-estado-cita">
                Estado de la cita
              </label>
              <select
                id="am-estado-cita"
                value={estadoCita}
                onChange={(event) => setEstadoCita(event.target.value as EstadoCita)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              >
                {ESTADOS.map((estado) => (
                  <option key={estado} value={estado}>
                    {ESTADO_CITA_LABEL[estado]}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-estado-pago">
                Estado de pago
              </label>
              <select
                id="am-estado-pago"
                value={estadoPago}
                onChange={(event) => setEstadoPago(event.target.value as EstadoPagoCita)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              >
                <option value="Pendiente">Pendiente</option>
                <option value="Pagado">Pagado</option>
              </select>
            </div>
          </div>

          <div>
            <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-notas">
              Notas de campo
            </label>
            <textarea
              id="am-notas"
              value={notasCampo}
              onChange={(event) => setNotasCampo(event.target.value)}
              rows={3}
              maxLength={2000}
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
            />
          </div>

          <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
            <Button type="button" variant="secondary" onClick={onClose} disabled={isSubmitting}>
              Cancelar
            </Button>
            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Guardando…' : 'Guardar cambios'}
            </Button>
          </div>
        </form>
      ) : (
        <form className="space-y-4" onSubmit={handleCreate}>
          <p className="rounded-lg bg-emerald-50 p-3 text-xs text-emerald-800">
            El identificador del cliente se genera automáticamente.
          </p>

          <div>
            <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-jardinero">
              Jardinero
            </label>
            <select
              id="am-jardinero"
              value={jardineroId}
              onChange={(event) => setJardineroId(event.target.value)}
              className={selectClass}
              required
            >
              <option value="">Selecciona un jardinero</option>
              {jardineros.map((gardener) => (
                <option key={gardener.id} value={gardener.id}>
                  {gardener.nombreCompleto}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-proyecto">
              Proyecto (opcional)
            </label>
            <select
              id="am-proyecto"
              value={proyectoId}
              onChange={(event) => setProyectoId(event.target.value)}
              className={selectClass}
            >
              <option value="">Mantenimiento independiente</option>
              {proyectos.map((project) => (
                <option key={project.id} value={project.id}>
                  {project.codigoProyecto} · {project.nombreProyecto}
                </option>
              ))}
            </select>
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-tipo">
                Tipo de servicio
              </label>
              <select
                id="am-tipo"
                value={tipoServicio}
                onChange={(event) => setTipoServicio(event.target.value as TipoServicioMantenimiento)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              >
                {TIPOS.map((tipo) => (
                  <option key={tipo} value={tipo}>
                    {TIPO_SERVICIO_LABEL[tipo]}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-pago">
                Estado de pago
              </label>
              <select
                id="am-pago"
                value={estadoPago}
                onChange={(event) => setEstadoPago(event.target.value as EstadoPagoCita)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              >
                <option value="Pendiente">Pendiente</option>
                <option value="Pagado">Pagado</option>
              </select>
            </div>
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-inicio">
                Inicio
              </label>
              <input
                id="am-inicio"
                type="datetime-local"
                value={fechaInicio}
                min={toDateTimeLocalValue(new Date().toISOString())}
                onChange={(event) => setFechaInicio(event.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                required
              />
            </div>

            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-fin">
                Fin
              </label>
              <input
                id="am-fin"
                type="datetime-local"
                value={fechaFin}
                min={toDateTimeLocalValue(new Date().toISOString())}
                onChange={(event) => setFechaFin(event.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                required
              />
            </div>
          </div>

          <div>
            <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="am-direccion">
              Dirección de la visita
            </label>
            <input
              id="am-direccion"
              value={direccion}
              onChange={(event) => setDireccion(event.target.value)}
              maxLength={300}
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              required
            />
          </div>

          <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
            <Button type="button" variant="secondary" onClick={onClose} disabled={isSubmitting}>
              Cancelar
            </Button>
            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Agendando…' : 'Agendar cita'}
            </Button>
          </div>
        </form>
      )}
    </Modal>
  );
}

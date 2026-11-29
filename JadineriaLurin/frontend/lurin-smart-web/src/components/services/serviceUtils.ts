import type {
  CategoriaServicio,
  EstadoCita,
  EstadoPago,
  EstadoPagoCita,
  EstadoProyecto,
  TipoArchivo,
  TipoServicioMantenimiento,
} from '../../types/services.types';

export const ESTADO_PROYECTO_LABEL: Record<EstadoProyecto, string> = {
  Solicitud: 'Solicitud',
  VisitaTecnica: 'Visita técnica',
  PresupuestoEnviado: 'Presupuesto enviado',
  DisenoAprobado: 'Diseño aprobado',
  Contratado: 'Contratado',
  EnEjecucion: 'En ejecución',
  Finalizado: 'Finalizado',
  Cancelado: 'Cancelado',
};

export const ESTADO_PROYECTO_STYLE: Record<EstadoProyecto, string> = {
  Solicitud: 'bg-slate-100 text-slate-700',
  VisitaTecnica: 'bg-sky-100 text-sky-700',
  PresupuestoEnviado: 'bg-amber-100 text-amber-800',
  DisenoAprobado: 'bg-emerald-100 text-emerald-700',
  Contratado: 'bg-green-600 text-white',
  EnEjecucion: 'bg-lime-100 text-lime-800',
  Finalizado: 'bg-teal-100 text-teal-800',
  Cancelado: 'bg-rose-100 text-rose-700',
};

export const TIPO_ARCHIVO_LABEL: Record<TipoArchivo, string> = {
  Plano2D: 'Plano 2D',
  Render3D: 'Render 3D',
  FichaTecnica: 'Ficha técnica',
};

export const ESTADO_PAGO_LABEL: Record<EstadoPago, string> = {
  Pendiente: 'Pendiente',
  Pagado: 'Pagado',
  Vencido: 'Vencido',
};

export const ESTADO_PAGO_STYLE: Record<EstadoPago, string> = {
  Pendiente: 'bg-amber-100 text-amber-800',
  Pagado: 'bg-emerald-100 text-emerald-700',
  Vencido: 'bg-rose-100 text-rose-700',
};

export const TIPO_SERVICIO_LABEL: Record<TipoServicioMantenimiento, string> = {
  Poda: 'Poda',
  Fertilizacion: 'Fertilización',
  Deshierbe: 'Deshierbe',
  InspeccionTecnica: 'Inspección técnica',
};

export const ESTADO_CITA_LABEL: Record<EstadoCita, string> = {
  Programada: 'Programada',
  EnProceso: 'En proceso',
  Completada: 'Completada',
  Cancelada: 'Cancelada',
};

export const ESTADO_CITA_STYLE: Record<EstadoCita, string> = {
  Programada: 'bg-sky-100 text-sky-700 border-sky-200',
  EnProceso: 'bg-amber-100 text-amber-800 border-amber-200',
  Completada: 'bg-emerald-100 text-emerald-700 border-emerald-200',
  Cancelada: 'bg-rose-100 text-rose-700 border-rose-200',
};

export const ESTADO_PAGO_CITA_LABEL: Record<EstadoPagoCita, string> = {
  Pendiente: 'Pendiente',
  Pagado: 'Pagado',
};

export const CATEGORIA_STYLE: Record<CategoriaServicio, string> = {
  Paisajismo: 'bg-emerald-100 text-emerald-700',
  Mantenimiento: 'bg-sky-100 text-sky-700',
  ControlPlagas: 'bg-amber-100 text-amber-800',
};

const currencyFormatter = new Intl.NumberFormat('es-PE', {
  style: 'currency',
  currency: 'PEN',
  minimumFractionDigits: 2,
});

export const formatCurrency = (value: number): string => currencyFormatter.format(value);

export const formatDate = (value: string | null | undefined): string => {
  if (!value) return '—';

  // DateOnly llega como YYYY-MM-DD: se interpreta en horario local para no
  // desplazar el día por la zona horaria.
  const dateOnly = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  if (dateOnly) {
    const [, year, month, day] = dateOnly;
    return new Date(Number(year), Number(month) - 1, Number(day)).toLocaleDateString('es-PE', {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
    });
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return date.toLocaleDateString('es-PE', { day: '2-digit', month: 'short', year: 'numeric' });
};

export const formatDateTime = (value: string | null | undefined): string => {
  if (!value) return '—';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return date.toLocaleString('es-PE', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
};

/** Convierte una fecha ISO a un valor compatible con <input type="datetime-local">. */
export const toDateTimeLocalValue = (value: string | null | undefined): string => {
  if (!value) return '';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const offset = date.getTimezoneOffset() * 60_000;
  return new Date(date.getTime() - offset).toISOString().slice(0, 16);
};

/** Convierte un valor de <input type="datetime-local"> a ISO UTC. */
export const fromDateTimeLocalValue = (value: string): string =>
  value ? new Date(value).toISOString() : '';

export const toDateInputValue = (value: string | null | undefined): string => {
  if (!value) return '';
  return value.slice(0, 10);
};

export const uuid = (): string => {
  if (typeof crypto !== 'undefined' && 'randomUUID' in crypto) {
    return crypto.randomUUID();
  }

  // Fallback para contextos no seguros (p. ej. acceso por IP local) donde
  // crypto.randomUUID no está disponible.
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (char) => {
    const random = Math.floor(Math.random() * 16);
    const value = char === 'x' ? random : (random & 0x3) | 0x8;
    return value.toString(16);
  });
};

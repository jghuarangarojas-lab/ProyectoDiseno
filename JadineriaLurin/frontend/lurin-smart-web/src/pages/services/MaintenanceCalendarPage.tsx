import { useCallback, useEffect, useMemo, useState } from 'react';
import { Button } from '../../components/common/Button';
import { ServicesNav } from '../../components/services/ServicesNav';
import { VisualScheduleCalendar } from '../../components/services/VisualScheduleCalendar';
import { AppointmentModal } from '../../components/services/AppointmentModal';
import {
  ESTADO_CITA_LABEL,
  ESTADO_CITA_STYLE,
  ESTADO_PAGO_CITA_LABEL,
  TIPO_SERVICIO_LABEL,
  formatDateTime,
} from '../../components/services/serviceUtils';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type {
  AppointmentFilters,
  CitaCalendario,
  EstadoPagoCita,
  TipoServicioMantenimiento,
} from '../../types/services.types';

const TIPOS: TipoServicioMantenimiento[] = ['Poda', 'Fertilizacion', 'Deshierbe', 'InspeccionTecnica'];

const startOfMonth = (date: Date): Date => new Date(date.getFullYear(), date.getMonth(), 1);

export function MaintenanceCalendarPage() {
  const [month, setMonth] = useState<Date>(() => startOfMonth(new Date()));
  const [citas, setCitas] = useState<CitaCalendario[]>([]);
  const [tipoServicio, setTipoServicio] = useState('');
  const [estadoPago, setEstadoPago] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [selectedCita, setSelectedCita] = useState<CitaCalendario | null>(null);
  const [selectedDay, setSelectedDay] = useState<Date | null>(null);

  const loadAppointments = useCallback(async () => {
    setIsLoading(true);
    setError(null);

    const start = new Date(month.getFullYear(), month.getMonth(), 1);
    const end = new Date(month.getFullYear(), month.getMonth() + 1, 1);

    const filters: AppointmentFilters = {
      start: start.toISOString(),
      end: end.toISOString(),
    };

    if (tipoServicio) filters.tipoServicio = tipoServicio as TipoServicioMantenimiento;
    if (estadoPago) filters.estadoPago = estadoPago as EstadoPagoCita;

    try {
      const data = await servicesApi.listAppointments(filters);
      setCitas(data);
    } catch (caught) {
      setError(toServicesUserMessage(caught));
    } finally {
      setIsLoading(false);
    }
  }, [month, tipoServicio, estadoPago]);

  useEffect(() => {
    void loadAppointments();
  }, [loadAppointments]);

  const resumen = useMemo(() => {
    const activas = citas.filter((cita) => cita.estadoCita !== 'Cancelada');
    return {
      total: citas.length,
      programadas: citas.filter((cita) => cita.estadoCita === 'Programada').length,
      completadas: citas.filter((cita) => cita.estadoCita === 'Completada').length,
      porCobrar: activas.filter((cita) => cita.estadoPago === 'Pendiente').length,
    };
  }, [citas]);

  const openNewAppointment = (day: Date) => {
    setSelectedCita(null);
    setSelectedDay(day);
    setIsModalOpen(true);
  };

  const openEditAppointment = (cita: CitaCalendario) => {
    setSelectedCita(cita);
    setSelectedDay(new Date(cita.fechaInicio));
    setIsModalOpen(true);
  };

  return (
    <div className="min-h-screen bg-slate-50">
      <ServicesNav />

      <main className="mx-auto max-w-7xl px-4 py-6">
        <header className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">
              Agenda operativa
            </p>
            <h1 className="mt-1 text-2xl font-bold text-slate-900 sm:text-3xl">
              Calendario de mantenimiento
            </h1>
            <p className="mt-1 text-sm text-slate-600">
              Visitas de poda, fertilización, deshierbe e inspección asignadas a la cuadrilla.
            </p>
          </div>

          <Button onClick={() => openNewAppointment(selectedDay ?? new Date())}>
            Nueva cita
          </Button>
        </header>

        <div className="mb-4 grid grid-cols-2 gap-2 sm:grid-cols-4">
          {[
            { label: 'Citas del mes', value: resumen.total, tone: 'text-slate-900' },
            { label: 'Programadas', value: resumen.programadas, tone: 'text-sky-700' },
            { label: 'Completadas', value: resumen.completadas, tone: 'text-emerald-700' },
            { label: 'Por cobrar', value: resumen.porCobrar, tone: 'text-amber-700' },
          ].map((item) => (
            <div key={item.label} className="rounded-xl border border-slate-200 bg-white p-3 shadow-sm">
              <p className="text-[11px] uppercase tracking-wide text-slate-400">{item.label}</p>
              <p className={`text-xl font-bold ${item.tone}`}>{item.value}</p>
            </div>
          ))}
        </div>

        <div className="mb-4 flex flex-wrap gap-2">
          <select
            value={tipoServicio}
            onChange={(event) => setTipoServicio(event.target.value)}
            className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
            aria-label="Filtrar por tipo de servicio"
          >
            <option value="">Todos los servicios</option>
            {TIPOS.map((tipo) => (
              <option key={tipo} value={tipo}>
                {TIPO_SERVICIO_LABEL[tipo]}
              </option>
            ))}
          </select>

          <select
            value={estadoPago}
            onChange={(event) => setEstadoPago(event.target.value)}
            className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
            aria-label="Filtrar por estado de pago"
          >
            <option value="">Todos los pagos</option>
            <option value="Pendiente">Pendiente</option>
            <option value="Pagado">Pagado</option>
          </select>
        </div>

        {error && (
          <div className="mb-4 flex flex-col gap-2 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700 sm:flex-row sm:items-center sm:justify-between">
            <span>{error}</span>
            <button
              type="button"
              onClick={() => void loadAppointments()}
              className="self-start rounded-lg border border-rose-300 px-3 py-1 text-xs font-semibold hover:bg-rose-100"
            >
              Reintentar
            </button>
          </div>
        )}

        {isLoading ? (
          <div className="h-[32rem] animate-pulse rounded-xl bg-slate-200" />
        ) : (
          <VisualScheduleCalendar
            month={month}
            citas={citas}
            onPreviousMonth={() =>
              setMonth((current) => new Date(current.getFullYear(), current.getMonth() - 1, 1))
            }
            onNextMonth={() =>
              setMonth((current) => new Date(current.getFullYear(), current.getMonth() + 1, 1))
            }
            onSelectCita={openEditAppointment}
            onSelectDay={openNewAppointment}
          />
        )}

        <section className="mt-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
          <h2 className="text-base font-semibold text-slate-900">Citas del mes</h2>

          {citas.length === 0 ? (
            <p className="mt-2 rounded-lg bg-slate-50 px-3 py-4 text-sm text-slate-500">
              No hay citas registradas para este mes con los filtros seleccionados.
            </p>
          ) : (
            <ul className="mt-3 divide-y divide-slate-100">
              {[...citas]
                .sort((a, b) => new Date(a.fechaInicio).getTime() - new Date(b.fechaInicio).getTime())
                .map((cita) => (
                  <li key={cita.id} className="flex flex-col gap-2 py-3 sm:flex-row sm:items-center sm:justify-between">
                    <button
                      type="button"
                      onClick={() => openEditAppointment(cita)}
                      className="min-w-0 text-left"
                    >
                      <div className="flex flex-wrap items-center gap-2">
                        <span className={`rounded-full border px-2 py-0.5 text-xs font-semibold ${ESTADO_CITA_STYLE[cita.estadoCita]}`}>
                          {ESTADO_CITA_LABEL[cita.estadoCita]}
                        </span>
                        <span className="text-sm font-semibold text-slate-900">
                          {TIPO_SERVICIO_LABEL[cita.tipoServicio]}
                        </span>
                        <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-600">
                          Pago: {ESTADO_PAGO_CITA_LABEL[cita.estadoPago]}
                        </span>
                      </div>
                      <p className="mt-1 text-xs text-slate-500">
                        {formatDateTime(cita.fechaInicio)} – {formatDateTime(cita.fechaFin)}
                      </p>
                      <p className="truncate text-sm text-slate-600">{cita.direccion}</p>
                      <p className="text-[11px] text-slate-400">
                        Jardinero: {cita.jardineroId.slice(0, 8)}… · Cliente: {cita.clienteId.slice(0, 8)}…
                      </p>
                    </button>

                    <Button size="sm" variant="secondary" onClick={() => openEditAppointment(cita)}>
                      Actualizar
                    </Button>
                  </li>
                ))}
            </ul>
          )}
        </section>

        <div className="mt-4 flex flex-wrap gap-3 text-xs text-slate-500">
          <span className="inline-flex items-center gap-1">
            <span className="h-2.5 w-2.5 rounded-full bg-sky-400" /> Programada
          </span>
          <span className="inline-flex items-center gap-1">
            <span className="h-2.5 w-2.5 rounded-full bg-amber-400" /> En proceso
          </span>
          <span className="inline-flex items-center gap-1">
            <span className="h-2.5 w-2.5 rounded-full bg-emerald-400" /> Completada
          </span>
          <span className="inline-flex items-center gap-1">
            <span className="h-2.5 w-2.5 rounded-full bg-rose-400" /> Cancelada
          </span>
        </div>
      </main>

      <AppointmentModal
        isOpen={isModalOpen}
        cita={selectedCita}
        initialDate={selectedDay}
        onClose={() => setIsModalOpen(false)}
        onSaved={loadAppointments}
      />
    </div>
  );
}

import type { CitaCalendario } from '../../types/services.types';
import {
  ESTADO_CITA_STYLE,
  TIPO_SERVICIO_LABEL,
  formatDateTime,
} from './serviceUtils';

interface VisualScheduleCalendarProps {
  month: Date;
  citas: CitaCalendario[];
  onPreviousMonth: () => void;
  onNextMonth: () => void;
  onSelectCita: (cita: CitaCalendario) => void;
  onSelectDay: (day: Date) => void;
}

const WEEKDAYS = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'];

const isSameDay = (a: Date, b: Date): boolean =>
  a.getFullYear() === b.getFullYear() &&
  a.getMonth() === b.getMonth() &&
  a.getDate() === b.getDate();

export function VisualScheduleCalendar({
  month,
  citas,
  onPreviousMonth,
  onNextMonth,
  onSelectCita,
  onSelectDay,
}: VisualScheduleCalendarProps) {
  const year = month.getFullYear();
  const monthIndex = month.getMonth();
  const firstDay = new Date(year, monthIndex, 1);
  const leading = (firstDay.getDay() + 6) % 7;
  const daysInMonth = new Date(year, monthIndex + 1, 0).getDate();

  const cells: Array<Date | null> = [
    ...Array.from({ length: leading }, () => null),
    ...Array.from({ length: daysInMonth }, (_, index) => new Date(year, monthIndex, index + 1)),
  ];

  while (cells.length % 7 !== 0) cells.push(null);

  const monthLabel = month.toLocaleDateString('es-PE', { month: 'long', year: 'numeric' });
  const today = new Date();

  return (
    <section className="rounded-xl border border-slate-200 bg-white shadow-sm">
      <header className="flex items-center justify-between gap-2 border-b border-slate-100 px-3 py-3">
        <button
          type="button"
          onClick={onPreviousMonth}
          className="rounded-lg border border-slate-200 px-3 py-1.5 text-sm font-semibold text-slate-600 hover:bg-slate-50"
          aria-label="Mes anterior"
        >
          ‹
        </button>
        <h2 className="text-base font-semibold capitalize text-slate-900">{monthLabel}</h2>
        <button
          type="button"
          onClick={onNextMonth}
          className="rounded-lg border border-slate-200 px-3 py-1.5 text-sm font-semibold text-slate-600 hover:bg-slate-50"
          aria-label="Mes siguiente"
        >
          ›
        </button>
      </header>

      <div className="grid grid-cols-7 border-b border-slate-100 bg-slate-50 text-center text-[11px] font-semibold uppercase tracking-wide text-slate-500">
        {WEEKDAYS.map((day) => (
          <div key={day} className="py-2">
            {day}
          </div>
        ))}
      </div>

      <div className="grid grid-cols-7">
        {cells.map((day, index) => {
          if (!day) {
            return <div key={`empty-${index}`} className="min-h-20 border-b border-r border-slate-100 bg-slate-50/40" />;
          }

          const dayAppointments = citas.filter((cita) => isSameDay(new Date(cita.fechaInicio), day));
          const isToday = isSameDay(day, today);

          return (
            <div
              key={day.toISOString()}
              className="min-h-20 border-b border-r border-slate-100 p-1 align-top last:border-r-0"
            >
              <div className="flex items-center justify-between">
                <span
                  className={`inline-flex h-6 w-6 items-center justify-center rounded-full text-xs font-semibold ${
                    isToday ? 'bg-emerald-600 text-white' : 'text-slate-600'
                  }`}
                >
                  {day.getDate()}
                </span>
                <button
                  type="button"
                  onClick={() => onSelectDay(day)}
                  className="text-sm leading-none text-emerald-600 hover:text-emerald-800"
                  aria-label={`Agendar cita el ${day.getDate()}`}
                  title="Agendar cita"
                >
                  +
                </button>
              </div>

              <div className="mt-1 space-y-1">
                {dayAppointments.slice(0, 3).map((cita) => (
                  <button
                    key={cita.id}
                    type="button"
                    onClick={() => onSelectCita(cita)}
                    className={`block w-full truncate rounded border px-1 py-0.5 text-left text-[10px] font-medium ${ESTADO_CITA_STYLE[cita.estadoCita]}`}
                    title={`${TIPO_SERVICIO_LABEL[cita.tipoServicio]} · ${formatDateTime(cita.fechaInicio)}`}
                  >
                    {new Date(cita.fechaInicio).toLocaleTimeString('es-PE', {
                      hour: '2-digit',
                      minute: '2-digit',
                    })}{' '}
                    {TIPO_SERVICIO_LABEL[cita.tipoServicio]}
                  </button>
                ))}

                {dayAppointments.length > 3 && (
                  <span className="block text-[10px] font-medium text-slate-500">
                    +{dayAppointments.length - 3} más
                  </span>
                )}
              </div>
            </div>
          );
        })}
      </div>
    </section>
  );
}

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../common/Button';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type { ProyectoDetail } from '../../types/services.types';
import { formatCurrency, toDateInputValue } from './serviceUtils';

interface InstallmentRow {
  concepto: string;
  monto: string;
  fechaVencimiento: string;
}

interface CustomInstallmentsBuilderProps {
  proyecto: Pick<ProyectoDetail, 'id' | 'presupuestoTotal' | 'cuotas' | 'estado'>;
  onSaved: () => Promise<void> | void;
}

const defaultRows = (presupuestoTotal: number): InstallmentRow[] => {
  const fecha = (dias: number) => {
    const date = new Date();
    date.setDate(date.getDate() + dias);
    return date.toISOString().slice(0, 10);
  };

  if (presupuestoTotal <= 0) {
    return [{ concepto: 'Cuota inicial', monto: '', fechaVencimiento: fecha(30) }];
  }

  const mitad = Math.round((presupuestoTotal / 2) * 100) / 100;
  const resto = Math.round((presupuestoTotal - mitad) * 100) / 100;

  return [
    { concepto: 'Cuota inicial', monto: String(mitad), fechaVencimiento: fecha(30) },
    { concepto: 'Cuota final', monto: String(resto), fechaVencimiento: fecha(60) },
  ];
};

export function CustomInstallmentsBuilder({ proyecto, onSaved }: CustomInstallmentsBuilderProps) {
  const bloqueado = proyecto.cuotas.some((cuota) => cuota.estadoPago === 'Pagado');
  const [rows, setRows] = useState<InstallmentRow[]>(() => defaultRows(proyecto.presupuestoTotal));
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    if (proyecto.cuotas.length > 0) {
      setRows(
        proyecto.cuotas.map((cuota) => ({
          concepto: cuota.concepto,
          monto: String(cuota.monto),
          fechaVencimiento: toDateInputValue(cuota.fechaVencimiento),
        })),
      );
    } else {
      setRows(defaultRows(proyecto.presupuestoTotal));
    }
  }, [proyecto.id, proyecto.cuotas, proyecto.presupuestoTotal]);

  const total = useMemo(
    () => rows.reduce((sum, row) => sum + (Number(row.monto) || 0), 0),
    [rows],
  );

  const diferencia = Math.round((proyecto.presupuestoTotal - total) * 100) / 100;
  const cuadra = Math.abs(diferencia) < 0.005 && total > 0;

  const updateRow = (index: number, patch: Partial<InstallmentRow>) => {
    setRows((current) => current.map((row, i) => (i === index ? { ...row, ...patch } : row)));
  };

  const addRow = () => {
    const fecha = new Date();
    fecha.setDate(fecha.getDate() + 30 * (rows.length + 1));
    setRows((current) => [
      ...current,
      { concepto: `Cuota ${current.length + 1}`, monto: '', fechaVencimiento: fecha.toISOString().slice(0, 10) },
    ]);
  };

  const removeRow = (index: number) => {
    setRows((current) => current.filter((_, i) => i !== index));
  };

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (rows.length === 0) {
      toast.error('Agrega al menos una cuota.');
      return;
    }

    if (rows.some((row) => !row.concepto.trim() || Number(row.monto) <= 0 || !row.fechaVencimiento)) {
      toast.error('Completa concepto, monto y vencimiento de cada cuota.');
      return;
    }

    if (!cuadra) {
      toast.error('La suma de las cuotas debe ser exactamente igual al presupuesto total.');
      return;
    }

    setIsSaving(true);
    try {
      await servicesApi.setInstallments(proyecto.id, {
        cuotas: rows.map((row, index) => ({
          numeroCuota: index + 1,
          concepto: row.concepto.trim(),
          monto: Number(row.monto),
          fechaVencimiento: row.fechaVencimiento,
        })),
      });
      toast.success('Cronograma de cuotas actualizado.');
      await onSaved();
    } catch (error) {
      toast.error(toServicesUserMessage(error));
    } finally {
      setIsSaving(false);
    }
  };

  if (proyecto.estado === 'Contratado' || proyecto.estado === 'EnEjecucion' || proyecto.estado === 'Finalizado') {
    return null;
  }

  return (
    <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-base font-semibold text-slate-900">Cronograma de cuotas</h2>
        <span className="text-xs text-slate-500">
          Presupuesto: <strong className="text-slate-800">{formatCurrency(proyecto.presupuestoTotal)}</strong>
        </span>
      </div>

      {bloqueado && (
        <p className="mb-3 rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-800">
          El cronograma ya tiene cuotas pagadas y no puede reemplazarse.
        </p>
      )}

      <form className="space-y-3" onSubmit={handleSubmit}>
        <div className="space-y-2">
          {rows.map((row, index) => (
            <div
              key={index}
              className="grid gap-2 rounded-lg border border-slate-100 bg-slate-50/60 p-2 sm:grid-cols-[minmax(0,1fr)_7rem_9rem_auto]"
            >
              <input
                aria-label={`Concepto de la cuota ${index + 1}`}
                value={row.concepto}
                onChange={(event) => updateRow(index, { concepto: event.target.value })}
                placeholder={`Cuota ${index + 1}`}
                maxLength={200}
                disabled={bloqueado}
                className="rounded-lg border border-slate-300 px-2 py-1.5 text-sm focus:border-emerald-500 focus:outline-none disabled:bg-slate-100"
              />
              <input
                aria-label={`Monto de la cuota ${index + 1}`}
                type="number"
                min="0.01"
                step="0.01"
                value={row.monto}
                onChange={(event) => updateRow(index, { monto: event.target.value })}
                placeholder="Monto"
                disabled={bloqueado}
                className="rounded-lg border border-slate-300 px-2 py-1.5 text-sm focus:border-emerald-500 focus:outline-none disabled:bg-slate-100"
              />
              <input
                aria-label={`Vencimiento de la cuota ${index + 1}`}
                type="date"
                value={row.fechaVencimiento}
                onChange={(event) => updateRow(index, { fechaVencimiento: event.target.value })}
                disabled={bloqueado}
                className="rounded-lg border border-slate-300 px-2 py-1.5 text-sm focus:border-emerald-500 focus:outline-none disabled:bg-slate-100"
              />
              <button
                type="button"
                onClick={() => removeRow(index)}
                disabled={bloqueado || rows.length === 1}
                className="rounded-lg border border-rose-200 px-2 py-1.5 text-xs font-semibold text-rose-600 hover:bg-rose-50 disabled:cursor-not-allowed disabled:opacity-40"
              >
                Quitar
              </button>
            </div>
          ))}
        </div>

        <div className="flex flex-col gap-2 rounded-lg bg-slate-50 p-3 text-sm sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-wrap gap-x-4 gap-y-1">
            <span className="text-slate-600">
              Suma: <strong className="text-slate-900">{formatCurrency(total)}</strong>
            </span>
            <span className={cuadra ? 'text-emerald-700' : 'text-rose-600'}>
              {cuadra
                ? 'La suma coincide con el presupuesto'
                : `Diferencia: ${formatCurrency(diferencia)}`}
            </span>
          </div>
          <div className="flex gap-2">
            <Button type="button" size="sm" variant="secondary" onClick={addRow} disabled={bloqueado}>
              Agregar cuota
            </Button>
            <Button type="submit" size="sm" disabled={bloqueado || isSaving || !cuadra}>
              {isSaving ? 'Guardando…' : 'Guardar cronograma'}
            </Button>
          </div>
        </div>
      </form>
    </section>
  );
}

import { useEffect, useState, type FormEvent } from 'react';
import { Modal } from '../../../components/common/Modal';
import type { CreateLotePayload, EspecieVegetal, EstadoLote } from '../types/inventory.types';
import { Field, inputClass } from './InventoryUI';

interface Props {
  isOpen: boolean;
  species: EspecieVegetal[];
  onClose: () => void;
  onSubmit: (payload: CreateLotePayload) => Promise<boolean>;
}

const today = () => new Date().toISOString().slice(0, 10);
const inDays = (days: number) => new Date(Date.now() + days * 86_400_000).toISOString().slice(0, 10);

export function CreateLotModal({ isOpen, species, onClose, onSubmit }: Props) {
  const [form, setForm] = useState<CreateLotePayload>({
    codigoLote: '',
    especieId: '',
    cantidadInicial: 1,
    fechaSiembra: today(),
    fechaVencimiento: inDays(45),
    estado: 'DisponibleVenta',
    sector: 'A',
    naveInvernadero: 'Nave 1',
    mesaBancal: 'Mesa 1',
  });
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (isOpen && !form.especieId && species.length > 0) {
      setForm((previous) => ({ ...previous, especieId: species[0].id }));
    }
  }, [isOpen, species, form.especieId]);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);

    if (!form.codigoLote.trim()) {
      setError('Ingresa un código de lote.');
      return;
    }
    if (!form.especieId) {
      setError('Selecciona una especie.');
      return;
    }
    if (form.cantidadInicial <= 0) {
      setError('La cantidad inicial debe ser mayor a cero.');
      return;
    }
    if (form.fechaVencimiento < form.fechaSiembra) {
      setError('El vencimiento no puede ser anterior a la siembra.');
      return;
    }

    setSaving(true);
    const ok = await onSubmit(form);
    setSaving(false);
    if (ok) {
      onClose();
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="Nuevo lote de cultivo" maxWidth="max-w-2xl">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Código de lote">
            <input
              className={inputClass}
              value={form.codigoLote}
              placeholder="Ej. L-V001-2026-01"
              onChange={(e) => setForm({ ...form, codigoLote: e.target.value })}
            />
          </Field>
          <Field label="Especie">
            <select
              className={inputClass}
              value={form.especieId}
              onChange={(e) => setForm({ ...form, especieId: e.target.value })}
            >
              {species.map((specie) => (
                <option key={specie.id} value={specie.id}>
                  {specie.sku} · {specie.nombreComun}
                </option>
              ))}
            </select>
          </Field>
          <Field label="Cantidad inicial">
            <input
              type="number"
              min={1}
              className={inputClass}
              value={form.cantidadInicial}
              onChange={(e) => setForm({ ...form, cantidadInicial: Number(e.target.value) })}
            />
          </Field>
          <Field label="Estado inicial">
            <select
              className={inputClass}
              value={form.estado}
              onChange={(e) => setForm({ ...form, estado: e.target.value as EstadoLote })}
            >
              <option value="EnGerminacion">En germinación</option>
              <option value="Crecimiento">Crecimiento</option>
              <option value="DisponibleVenta">Disponible para venta</option>
              <option value="Cuarentena">Cuarentena</option>
            </select>
          </Field>
          <Field label="Fecha de siembra">
            <input
              type="date"
              className={inputClass}
              value={form.fechaSiembra}
              onChange={(e) => setForm({ ...form, fechaSiembra: e.target.value })}
            />
          </Field>
          <Field label="Fecha de vencimiento">
            <input
              type="date"
              className={inputClass}
              value={form.fechaVencimiento}
              onChange={(e) => setForm({ ...form, fechaVencimiento: e.target.value })}
            />
          </Field>
          <Field label="Sector">
            <input className={inputClass} value={form.sector} onChange={(e) => setForm({ ...form, sector: e.target.value })} />
          </Field>
          <Field label="Nave / invernadero">
            <input className={inputClass} value={form.naveInvernadero} onChange={(e) => setForm({ ...form, naveInvernadero: e.target.value })} />
          </Field>
          <Field label="Mesa / bancal">
            <input className={inputClass} value={form.mesaBancal} onChange={(e) => setForm({ ...form, mesaBancal: e.target.value })} />
          </Field>
        </div>

        {error && <p className="rounded-lg bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>}

        <div className="flex justify-end gap-2 border-t pt-4">
          <button type="button" onClick={onClose} className="rounded-xl px-4 py-2 text-sm font-semibold text-slate-600 hover:bg-slate-100">
            Cancelar
          </button>
          <button
            type="submit"
            disabled={saving}
            className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-emerald-700 disabled:opacity-50"
          >
            {saving ? 'Guardando...' : 'Registrar lote'}
          </button>
        </div>
      </form>
    </Modal>
  );
}

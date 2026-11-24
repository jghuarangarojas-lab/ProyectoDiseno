import { useEffect, useState, type FormEvent } from 'react';
import { Modal } from '../../../components/common/Modal';
import type { ProductoInsumo, RestockPayload } from '../types/inventory.types';
import { Field, inputClass } from './InventoryUI';

interface Props {
  isOpen: boolean;
  supply: ProductoInsumo | null;
  onClose: () => void;
  onSubmit: (id: string, payload: RestockPayload) => Promise<boolean>;
}

const today = () => new Date().toISOString().slice(0, 10);

export function RestockSupplyModal({ isOpen, supply, onClose, onSubmit }: Props) {
  const [cantidad, setCantidad] = useState('1');
  const [fechaVencimiento, setFechaVencimiento] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!isOpen) {
      return;
    }
    setCantidad('1');
    setFechaVencimiento(supply?.fechaVencimiento?.slice(0, 10) ?? '');
    setError(null);
  }, [isOpen, supply]);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!supply) {
      return;
    }

    const valor = Number(cantidad);
    if (!Number.isInteger(valor) || valor <= 0) {
      setError('Ingresa una cantidad entera mayor a cero.');
      return;
    }

    setSaving(true);
    const ok = await onSubmit(supply.id, {
      cantidadIngreso: valor,
      nuevaFechaVencimiento: fechaVencimiento || null,
    });
    setSaving(false);
    if (ok) {
      onClose();
    }
  };

  return (
    <Modal isOpen={isOpen && !!supply} onClose={onClose} title="Registrar ingreso de insumo" maxWidth="max-w-md">
      <form onSubmit={handleSubmit} className="space-y-4">
        {supply && (
          <div className="rounded-xl bg-slate-50 px-3 py-2 text-sm">
            <p className="font-semibold text-slate-800">{supply.nombre}</p>
            <p className="text-xs text-slate-500">
              {supply.sku} · Stock actual: {supply.stockActual} {supply.unidadMedida} · Mínimo: {supply.stockMinimo}
            </p>
          </div>
        )}

        <Field label="Cantidad de ingreso">
          <input
            type="number"
            min={1}
            className={inputClass}
            value={cantidad}
            onChange={(e) => setCantidad(e.target.value)}
          />
        </Field>

        <Field
          label="Nueva fecha de vencimiento"
          hint="Déjala vacía para conservar la fecha vigente. Solo aplica a insumos perecederos."
        >
          <input
            type="date"
            min={today()}
            className={inputClass}
            value={fechaVencimiento}
            onChange={(e) => setFechaVencimiento(e.target.value)}
          />
        </Field>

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
            {saving ? 'Registrando...' : 'Confirmar ingreso'}
          </button>
        </div>
      </form>
    </Modal>
  );
}

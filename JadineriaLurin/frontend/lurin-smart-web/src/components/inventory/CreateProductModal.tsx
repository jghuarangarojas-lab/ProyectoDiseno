import { useEffect, useState, type FormEvent } from 'react';
import { Modal } from '../common/Modal';
import { PRODUCT_CATEGORIES } from '../../constants/mermaReasons';
import { PRODUCT_IMAGES } from '../../constants/productImages';
import type { CreateProductPayload } from '../../types/inventory';

interface CreateProductModalProps {
  isOpen: boolean;
  isSubmitting: boolean;
  onClose: () => void;
  onSubmit: (payload: CreateProductPayload) => Promise<boolean>;
}

const initialForm = (): CreateProductPayload => ({
  sku: '',
  commonName: '',
  category: PRODUCT_CATEGORIES[0],
  imageUrl: PRODUCT_IMAGES[0]?.url ?? null,
  stockAvailable: 1,
  stockMinimum: 0,
});

const inputClass =
  'w-full rounded-xl border border-slate-300 px-3 py-2 text-sm text-slate-800 outline-none transition focus:border-emerald-500 focus:ring-2 focus:ring-emerald-100';

export function CreateProductModal({
  isOpen,
  isSubmitting,
  onClose,
  onSubmit,
}: CreateProductModalProps) {
  const [form, setForm] = useState<CreateProductPayload>(initialForm);
  const [error, setError] = useState('');

  useEffect(() => {
    if (isOpen) {
      setForm(initialForm());
      setError('');
    }
  }, [isOpen]);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError('');

    const sku = form.sku.trim().toUpperCase();
    const commonName = form.commonName.trim();

    if (!/^[A-Z0-9][A-Z0-9-]{0,49}$/.test(sku)) {
      setError('El SKU solo admite letras, números y guiones; debe empezar con letra o número.');
      return;
    }
    if (!commonName || commonName.length > 200) {
      setError('El nombre del producto es obligatorio (máximo 200 caracteres).');
      return;
    }
    if (form.stockAvailable < 0 || form.stockMinimum < 0) {
      setError('El stock y el stock mínimo no pueden ser negativos.');
      return;
    }
    if (!form.imageUrl) {
      setError('Selecciona una imagen del catálogo.');
      return;
    }

    const ok = await onSubmit({
      ...form,
      sku,
      commonName,
      stockAvailable: Number(form.stockAvailable),
      stockMinimum: Number(form.stockMinimum),
    });
    if (ok) {
      onClose();
    }
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={isSubmitting ? () => undefined : onClose}
      title="Nuevo producto"
      maxWidth="max-w-2xl"
    >
      <form onSubmit={(event) => void handleSubmit(event)} className="space-y-4">
        <div className="grid gap-3 sm:grid-cols-2">
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              SKU
            </span>
            <input
              className={inputClass}
              value={form.sku}
              maxLength={50}
              placeholder="Ej. V004"
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  sku: event.target.value.toUpperCase().replace(/[^A-Z0-9-]/g, ''),
                }))
              }
              required
            />
          </label>

          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Categoría
            </span>
            <select
              className={inputClass}
              value={form.category}
              onChange={(event) =>
                setForm((current) => ({ ...current, category: event.target.value }))
              }
            >
              {PRODUCT_CATEGORIES.map((category) => (
                <option key={category} value={category}>
                  {category}
                </option>
              ))}
            </select>
          </label>
        </div>

        <label className="block space-y-1">
          <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
            Nombre del producto
          </span>
          <input
            className={inputClass}
            value={form.commonName}
            maxLength={200}
            placeholder="Ej. Violeta Americana Maceta 15cm"
            onChange={(event) =>
              setForm((current) => ({ ...current, commonName: event.target.value }))
            }
            required
          />
        </label>

        <div className="grid gap-3 sm:grid-cols-2">
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Stock disponible
            </span>
            <input
              type="number"
              min="0"
              step="0.01"
              className={inputClass}
              value={form.stockAvailable}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  stockAvailable: Number(event.target.value),
                }))
              }
              required
            />
          </label>

          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
              Stock mínimo
            </span>
            <input
              type="number"
              min="0"
              step="0.01"
              className={inputClass}
              value={form.stockMinimum}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  stockMinimum: Number(event.target.value),
                }))
              }
              required
            />
          </label>
        </div>

        <fieldset className="space-y-2">
          <legend className="text-xs font-semibold uppercase tracking-wide text-slate-500">
            Imagen del catálogo
          </legend>
          <div className="grid max-h-56 grid-cols-4 gap-2 overflow-y-auto rounded-xl border border-slate-200 p-2 sm:grid-cols-6">
            {PRODUCT_IMAGES.map((image) => {
              const selected = form.imageUrl === image.url;
              return (
                <button
                  key={image.url}
                  type="button"
                  title={image.label}
                  aria-label={image.label}
                  aria-pressed={selected}
                  onClick={() =>
                    setForm((current) => ({ ...current, imageUrl: image.url }))
                  }
                  className={`overflow-hidden rounded-lg border-2 text-left transition ${
                    selected
                      ? 'border-emerald-500 ring-2 ring-emerald-100'
                      : 'border-transparent hover:border-slate-300'
                  }`}
                >
                  <img
                    src={image.url}
                    alt={image.label}
                    className="h-14 w-full bg-slate-50 object-cover"
                  />
                  <span className="block truncate px-1 py-0.5 text-[10px] text-slate-600">
                    {image.label}
                  </span>
                </button>
              );
            })}
          </div>
        </fieldset>

        {error && (
          <p className="rounded-xl bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>
        )}

        <div className="flex justify-end gap-2 border-t pt-3">
          <button
            type="button"
            disabled={isSubmitting}
            onClick={onClose}
            className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50"
          >
            Cancelar
          </button>
          <button
            type="submit"
            disabled={isSubmitting}
            className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
          >
            {isSubmitting ? 'Guardando...' : 'Guardar producto'}
          </button>
        </div>
      </form>
    </Modal>
  );
}

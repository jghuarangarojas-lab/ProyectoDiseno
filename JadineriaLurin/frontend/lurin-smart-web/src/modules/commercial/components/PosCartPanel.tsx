import { CartIcon } from '../../../components/icons';
import type { CartLine, TipoVenta } from '../types/commercial.types';
import {
  calculateCartTotals,
  calculateLine,
  categoryStyle,
  money,
} from '../utils/commercial.utils';

interface PosCartPanelProps {
  lines: CartLine[];
  tipoVenta: TipoVenta;
  wholesaleMinimumQuantity: number;
  wholesaleDiscountPercent: number;
  isProcessing: boolean;
  onChangeQuantity: (productId: string, quantity: number) => void;
  onRemove: (productId: string) => void;
  onClear: () => void;
  onToggleTariff: (tipoVenta: TipoVenta) => void;
  onCheckout: () => void;
  canCheckout: boolean;
}

export function PosCartPanel({
  lines,
  tipoVenta,
  wholesaleMinimumQuantity,
  wholesaleDiscountPercent,
  isProcessing,
  onChangeQuantity,
  onRemove,
  onClear,
  onToggleTariff,
  onCheckout,
  canCheckout,
}: PosCartPanelProps) {
  const totals = calculateCartTotals(
    lines,
    tipoVenta,
    wholesaleMinimumQuantity,
    wholesaleDiscountPercent,
  );

  return (
    <section className="flex h-full min-h-0 flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
      <header className="border-b border-slate-200 px-4 py-3">
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <CartIcon className="h-5 w-5 text-emerald-600" />
            <h2 className="text-base font-bold text-slate-900">Carrito</h2>
            <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-xs font-semibold text-emerald-700">
              {totals.unidades} {totals.unidades === 1 ? 'unidad' : 'unidades'}
            </span>
          </div>
          {lines.length > 0 && (
            <button
              type="button"
              onClick={onClear}
              className="text-xs font-medium text-slate-500 underline-offset-2 hover:text-red-600 hover:underline"
            >
              Vaciar
            </button>
          )}
        </div>

        <div className="mt-3 grid grid-cols-2 gap-1 rounded-lg bg-slate-100 p-1">
          {(['Minorista', 'Mayorista'] as TipoVenta[]).map((tipo) => (
            <button
              key={tipo}
              type="button"
              onClick={() => onToggleTariff(tipo)}
              className={`rounded-md px-3 py-1.5 text-sm font-semibold transition ${
                tipoVenta === tipo
                  ? 'bg-white text-slate-900 shadow-sm'
                  : 'text-slate-500 hover:text-slate-700'
              }`}
            >
              {tipo}
            </button>
          ))}
        </div>

        {tipoVenta === 'Mayorista' && (
          <p className="mt-2 text-[11px] leading-snug text-amber-700">
            Precio mayorista. Desde {wholesaleMinimumQuantity} unidades por línea se aplica{' '}
            {wholesaleDiscountPercent}% adicional.
          </p>
        )}
      </header>

      <div className="min-h-0 flex-1 overflow-y-auto">
        {lines.length === 0 ? (
          <div className="flex h-full flex-col items-center justify-center gap-2 px-6 py-12 text-center">
            <div className="flex h-14 w-14 items-center justify-center rounded-full bg-slate-100">
              <CartIcon className="h-7 w-7 text-slate-400" />
            </div>
            <p className="text-sm font-medium text-slate-600">El carrito está vacío</p>
            <p className="text-xs text-slate-400">
              Busca un producto por nombre o escanea su SKU para agregarlo.
            </p>
          </div>
        ) : (
          <ul className="divide-y divide-slate-100">
            {lines.map((line) => {
              const lineTotals = calculateLine(
                line,
                tipoVenta,
                wholesaleMinimumQuantity,
                wholesaleDiscountPercent,
              );
              const atMaxStock = line.quantity >= line.product.stockDisponible;

              return (
                <li key={line.product.productoId} className="px-4 py-3">
                  <div className="flex items-start justify-between gap-2">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-semibold text-slate-900">
                        {line.product.nombre}
                      </p>
                      <div className="mt-1 flex flex-wrap items-center gap-1.5">
                        <span className="font-mono text-[11px] text-slate-400">
                          {line.product.sku}
                        </span>
                        <span
                          className={`rounded px-1.5 py-0.5 text-[10px] font-semibold ring-1 ${categoryStyle(
                            line.product.categoria,
                          )}`}
                        >
                          {line.product.categoria}
                        </span>
                      </div>
                    </div>
                    <button
                      type="button"
                      onClick={() => onRemove(line.product.productoId)}
                      className="rounded p-1 text-slate-400 transition hover:bg-red-50 hover:text-red-600"
                      aria-label={`Quitar ${line.product.nombre}`}
                    >
                      <svg className="h-4 w-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path
                          strokeLinecap="round"
                          strokeLinejoin="round"
                          strokeWidth={2}
                          d="M6 18L18 6M6 6l12 12"
                        />
                      </svg>
                    </button>
                  </div>

                  <div className="mt-2 flex items-end justify-between gap-3">
                    <div className="flex items-center gap-1">
                      <button
                        type="button"
                        onClick={() =>
                          onChangeQuantity(line.product.productoId, line.quantity - 1)
                        }
                        className="flex h-7 w-7 items-center justify-center rounded-md border border-slate-200 text-slate-600 transition hover:bg-slate-100 disabled:opacity-40"
                        disabled={line.quantity <= 1}
                        aria-label="Disminuir cantidad"
                      >
                        −
                      </button>
                      <input
                        type="number"
                        min={1}
                        max={line.product.stockDisponible}
                        value={line.quantity}
                        onChange={(event) =>
                          onChangeQuantity(
                            line.product.productoId,
                            Number.parseInt(event.target.value, 10) || 1,
                          )
                        }
                        className="h-7 w-12 rounded-md border border-slate-200 text-center text-sm font-semibold text-slate-900 focus:border-emerald-500 focus:outline-none"
                        aria-label={`Cantidad de ${line.product.nombre}`}
                      />
                      <button
                        type="button"
                        onClick={() =>
                          onChangeQuantity(line.product.productoId, line.quantity + 1)
                        }
                        className="flex h-7 w-7 items-center justify-center rounded-md border border-slate-200 text-slate-600 transition hover:bg-slate-100 disabled:opacity-40"
                        disabled={atMaxStock}
                        aria-label="Aumentar cantidad"
                      >
                        +
                      </button>
                    </div>

                    <div className="text-right">
                      <p className="text-sm font-bold text-slate-900">
                        {money(lineTotals.subtotal)}
                      </p>
                      <p className="text-[11px] text-slate-400">
                        {money(lineTotals.unitPrice)} c/u
                      </p>
                    </div>
                  </div>

                  {lineTotals.discount > 0 && (
                    <p className="mt-1 text-[11px] font-medium text-emerald-600">
                      Descuento mayorista: −{money(lineTotals.discount)}
                    </p>
                  )}
                  {atMaxStock && (
                    <p className="mt-1 text-[11px] text-amber-600">
                      Alcanzaste el stock disponible ({line.product.stockDisponible}).
                    </p>
                  )}
                </li>
              );
            })}
          </ul>
        )}
      </div>

      <footer className="border-t border-slate-200 bg-slate-50/80 px-4 py-3">
        <dl className="space-y-1 text-sm">
          <div className="flex justify-between text-slate-500">
            <dt>Op. gravada</dt>
            <dd>{money(totals.opGravada)}</dd>
          </div>
          {totals.descuento > 0 && (
            <div className="flex justify-between text-emerald-600">
              <dt>Descuento</dt>
              <dd>−{money(totals.descuento)}</dd>
            </div>
          )}
          <div className="flex justify-between text-slate-500">
            <dt>IGV (18%)</dt>
            <dd>{money(totals.igv)}</dd>
          </div>
          <div className="mt-2 flex items-baseline justify-between border-t border-slate-200 pt-2">
            <dt className="text-sm font-semibold text-slate-700">Total a pagar</dt>
            <dd className="text-2xl font-extrabold text-emerald-700">{money(totals.total)}</dd>
          </div>
        </dl>

        <button
          type="button"
          onClick={onCheckout}
          disabled={!canCheckout || lines.length === 0 || isProcessing}
          className="mt-3 flex w-full items-center justify-center gap-2 rounded-xl bg-emerald-600 px-4 py-3 text-base font-bold text-white shadow-sm transition hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-50"
        >
          {isProcessing ? 'Procesando venta…' : 'Cobrar (F9)'}
        </button>
      </footer>
    </section>
  );
}

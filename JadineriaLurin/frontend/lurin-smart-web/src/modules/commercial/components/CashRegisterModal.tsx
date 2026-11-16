import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { Modal } from '../../../components/common/Modal';
import { Button } from '../../../components/common/Button';
import type { CajaTurno } from '../types/commercial.types';
import { formatDateTime, money } from '../utils/commercial.utils';

interface CashRegisterModalProps {
  isOpen: boolean;
  action: 'open' | 'close';
  caja: CajaTurno | null;
  isSubmitting: boolean;
  onClose: () => void;
  onOpen: (montoInicial: number) => void | Promise<void>;
  onCloseShift: (cajaId: string, montoFinalReal: number) => void | Promise<void>;
}

const QUICK_AMOUNTS = [0, 100, 200, 300];

export function CashRegisterModal({
  isOpen,
  action,
  caja,
  isSubmitting,
  onClose,
  onOpen,
  onCloseShift,
}: CashRegisterModalProps) {
  const [amount, setAmount] = useState('0');
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!isOpen) return;
    setAmount(action === 'open' ? '0' : '');
    setError(null);
  }, [isOpen, action]);

  const parsedAmount = Number(amount.replace(',', '.'));
  const expectedCash = caja?.montoEsperadoEfectivo ?? 0;
  const difference = useMemo(
    () => (Number.isFinite(parsedAmount) && action === 'close' ? parsedAmount - expectedCash : 0),
    [parsedAmount, expectedCash, action],
  );

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);

    if (!Number.isFinite(parsedAmount) || parsedAmount < 0) {
      setError('Ingresa un monto válido mayor o igual a cero.');
      return;
    }

    try {
      if (action === 'open') {
        await onOpen(parsedAmount);
      } else if (caja) {
        await onCloseShift(caja.id, parsedAmount);
      }
    } catch (submitError) {
      setError(submitError instanceof Error ? submitError.message : 'No se pudo completar la operación.');
    }
  };

  return (
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      maxWidth="max-w-lg"
      title={action === 'open' ? 'Abrir turno de caja' : 'Cerrar turno de caja'}
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        {action === 'open' ? (
          <>
            <p className="text-sm text-slate-600">
              Registra el fondo inicial con el que empieza el turno. Todas las ventas en efectivo se
              acumularán sobre este monto.
            </p>

            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="monto-inicial">
                Monto inicial (S/)
              </label>
              <input
                id="monto-inicial"
                type="number"
                min={0}
                step="0.10"
                value={amount}
                onChange={(event) => setAmount(event.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-lg font-semibold text-slate-900 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                autoFocus
              />
            </div>

            <div className="flex flex-wrap gap-2">
              {QUICK_AMOUNTS.map((value) => (
                <button
                  key={value}
                  type="button"
                  onClick={() => setAmount(String(value))}
                  className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-sm font-medium text-slate-600 transition hover:border-emerald-300 hover:bg-emerald-50 hover:text-emerald-700"
                >
                  {money(value)}
                </button>
              ))}
            </div>
          </>
        ) : (
          <>
            {caja ? (
              <div className="rounded-xl border border-slate-200 bg-slate-50 p-4 text-sm">
                <div className="mb-2 flex items-center justify-between">
                  <span className="font-semibold text-slate-700">Resumen del turno</span>
                  <span className="text-xs text-slate-500">
                    Abierto {formatDateTime(caja.fechaApertura)}
                  </span>
                </div>
                <dl className="space-y-1.5 text-slate-600">
                  <div className="flex justify-between">
                    <dt>Monto inicial</dt>
                    <dd className="font-medium text-slate-800">{money(caja.montoInicial)}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt>Ventas en efectivo</dt>
                    <dd className="font-medium text-slate-800">{money(caja.totalVentasEfectivo)}</dd>
                  </div>
                  <div className="flex justify-between">
                    <dt>Ventas digitales</dt>
                    <dd className="font-medium text-slate-800">{money(caja.totalVentasDigital)}</dd>
                  </div>
                  <div className="flex justify-between border-t border-slate-200 pt-1.5">
                    <dt className="font-semibold text-slate-700">Efectivo esperado</dt>
                    <dd className="font-bold text-slate-900">{money(expectedCash)}</dd>
                  </div>
                </dl>
              </div>
            ) : (
              <p className="rounded-lg bg-amber-50 p-3 text-sm text-amber-800">
                No hay un turno de caja abierto para cerrar.
              </p>
            )}

            <div>
              <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="monto-final">
                Efectivo contado al cierre (S/)
              </label>
              <input
                id="monto-final"
                type="number"
                min={0}
                step="0.10"
                value={amount}
                onChange={(event) => setAmount(event.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-lg font-semibold text-slate-900 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                autoFocus
              />
            </div>

            {Number.isFinite(parsedAmount) && amount.trim() !== '' && (
              <div
                className={`rounded-lg px-3 py-2 text-sm font-medium ${
                  Math.abs(difference) < 0.005
                    ? 'bg-emerald-50 text-emerald-700'
                    : difference > 0
                      ? 'bg-sky-50 text-sky-700'
                      : 'bg-red-50 text-red-700'
                }`}
              >
                {Math.abs(difference) < 0.005
                  ? 'La caja cuadra exactamente.'
                  : difference > 0
                    ? `Sobrante de ${money(difference)} respecto al efectivo esperado.`
                    : `Faltante de ${money(Math.abs(difference))} respecto al efectivo esperado.`}
              </div>
            )}
          </>
        )}

        {error && (
          <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>
        )}

        <div className="flex justify-end gap-2 pt-2">
          <Button type="button" variant="secondary" onClick={onClose} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button
            type="submit"
            variant={action === 'open' ? 'primary' : 'danger'}
            disabled={isSubmitting || (action === 'close' && !caja)}
          >
            {isSubmitting
              ? 'Procesando…'
              : action === 'open'
                ? 'Abrir caja'
                : 'Cerrar caja'}
          </Button>
        </div>
      </form>
    </Modal>
  );
}

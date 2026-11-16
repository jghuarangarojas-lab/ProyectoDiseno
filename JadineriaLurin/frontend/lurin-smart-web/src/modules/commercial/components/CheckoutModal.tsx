import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { ToggleSwitch } from '../../../components/common/ToggleSwitch';
import { Modal } from '../../../components/common/Modal';
import { Button } from '../../../components/common/Button';
import type {
  ClienteTipoDoc,
  CustomerForm,
  DatosEnvioPayload,
  MedioPago,
  TipoComprobante,
} from '../types/commercial.types';
import { money, round2 } from '../utils/commercial.utils';

export interface CheckoutPayload {
  tipoComprobante: TipoComprobante;
  cliente: CustomerForm;
  medioPago: MedioPago;
  montoRecibido: number;
  requiereEnvio: boolean;
  datosEnvio?: DatosEnvioPayload;
}

interface CheckoutModalProps {
  isOpen: boolean;
  total: number;
  isProcessing: boolean;
  onClose: () => void;
  onConfirm: (payload: CheckoutPayload) => void | Promise<void>;
}

const PAYMENT_OPTIONS: Array<{ value: MedioPago; label: string; hint: string }> = [
  { value: 'Efectivo', label: 'Efectivo', hint: 'Calcula el vuelto automáticamente' },
  { value: 'TarjetaPOS', label: 'Tarjeta POS', hint: 'Cobro con terminal físico' },
  { value: 'BilleteraDigital', label: 'Billetera digital', hint: 'Yape / Plin / similar' },
];

const DOC_OPTIONS: Array<{ value: ClienteTipoDoc; label: string }> = [
  { value: 'SinDocumento', label: 'Sin documento' },
  { value: 'DNI', label: 'DNI' },
  { value: 'RUC', label: 'RUC' },
];

const BOLETA_IDENTIFICADA_THRESHOLD = 700;

const onlyDigits = (value: string) => value.replace(/\D/g, '');

export function CheckoutModal({ isOpen, total, isProcessing, onClose, onConfirm }: CheckoutModalProps) {
  const [tipoComprobante, setTipoComprobante] = useState<TipoComprobante>('Boleta');
  const [tipoDoc, setTipoDoc] = useState<ClienteTipoDoc>('SinDocumento');
  const [numeroDoc, setNumeroDoc] = useState('');
  const [nombre, setNombre] = useState('');
  const [medioPago, setMedioPago] = useState<MedioPago>('Efectivo');
  const [montoRecibido, setMontoRecibido] = useState('');
  const [requiereEnvio, setRequiereEnvio] = useState(false);
  const [telefono, setTelefono] = useState('');
  const [direccion, setDireccion] = useState('');
  const [distrito, setDistrito] = useState('');
  const [referencia, setReferencia] = useState('');
  const [notas, setNotas] = useState('');
  const [peso, setPeso] = useState('5');
  const [volumen, setVolumen] = useState('0.1');
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!isOpen) return;

    setTipoComprobante('Boleta');
    setTipoDoc('SinDocumento');
    setNumeroDoc('');
    setNombre('');
    setMedioPago('Efectivo');
    setMontoRecibido(total.toFixed(2));
    setRequiereEnvio(false);
    setTelefono('');
    setDireccion('');
    setDistrito('');
    setReferencia('');
    setNotas('');
    setPeso('5');
    setVolumen('0.1');
    setError(null);
  }, [isOpen, total]);

  const handleDocumentType = (value: TipoComprobante) => {
    setTipoComprobante(value);
    setError(null);

    if (value === 'Factura') {
      setTipoDoc('RUC');
      setNumeroDoc('');
      return;
    }

    setTipoDoc('SinDocumento');
    setNumeroDoc('');
  };

  const handleDocKind = (value: ClienteTipoDoc) => {
    setTipoDoc(value);
    setNumeroDoc('');
    setError(null);
  };

  const received = Number(montoRecibido.replace(',', '.'));
  const change = useMemo(
    () => (Number.isFinite(received) ? round2(received - total) : 0),
    [received, total],
  );

  const quickAmounts = useMemo(() => {
    const candidates = [total, 20, 50, 100, 200, 500]
      .map((value) => round2(value))
      .filter((value) => value >= total);
    return Array.from(new Set(candidates)).slice(0, 5);
  }, [total]);

  const boletaRequiresDni =
    tipoComprobante === 'Boleta' &&
    total > BOLETA_IDENTIFICADA_THRESHOLD &&
    tipoDoc !== 'DNI';

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);

    if (tipoComprobante === 'Factura') {
      if (tipoDoc !== 'RUC') {
        setError('Una factura exige RUC del cliente.');
        return;
      }
      if (numeroDoc.length !== 11) {
        setError('El RUC debe tener exactamente 11 dígitos.');
        return;
      }
    }

    if (tipoDoc === 'DNI' && numeroDoc.length !== 8) {
      setError('El DNI debe tener exactamente 8 dígitos.');
      return;
    }

    if (boletaRequiresDni) {
      setError('Las boletas mayores a S/ 700.00 exigen DNI del cliente.');
      return;
    }

    if ((tipoDoc === 'DNI' || tipoDoc === 'RUC') && nombre.trim().length === 0) {
      setError('Ingresa el nombre o razón social del cliente.');
      return;
    }

    const receivedAmount = medioPago === 'Efectivo' ? received : total;

    if (medioPago === 'Efectivo' && (!Number.isFinite(receivedAmount) || receivedAmount < total)) {
      setError(`El monto recibido debe ser igual o mayor al total (${money(total)}).`);
      return;
    }

    if (requiereEnvio) {
      if (!telefono.trim()) {
        setError('El teléfono de contacto es obligatorio para el envío.');
        return;
      }
      if (!direccion.trim()) {
        setError('La dirección de entrega es obligatoria para el envío.');
        return;
      }
      if (!distrito.trim()) {
        setError('El distrito de entrega es obligatorio para el envío.');
        return;
      }
    }

    const cliente: CustomerForm = {
      tipoDoc,
      numeroDoc: tipoDoc === 'SinDocumento' ? '' : numeroDoc,
      nombre: nombre.trim() || 'Cliente varios',
    };

    const datosEnvio = requiereEnvio
      ? {
          clienteTelefono: telefono.trim(),
          direccionEntrega: direccion.trim(),
          distrito: distrito.trim(),
          referenciaUbicacion: referencia.trim() || undefined,
          notasEspeciales: notas.trim() || undefined,
          pesoTotalKg: Number.isFinite(Number(peso)) ? Number(peso) : 0,
          volumenTotalM3: Number.isFinite(Number(volumen)) ? Number(volumen) : 0,
        }
      : undefined;

    await onConfirm({
      tipoComprobante,
      cliente,
      medioPago,
      montoRecibido: medioPago === 'Efectivo' ? round2(receivedAmount) : total,
      requiereEnvio,
      datosEnvio,
    });
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} maxWidth="max-w-2xl" title="Cobrar venta">
      <form onSubmit={handleSubmit} className="space-y-5">
        <div className="rounded-xl border border-emerald-100 bg-emerald-50 px-4 py-3">
          <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">Total a cobrar</p>
          <p className="text-3xl font-extrabold text-emerald-800">{money(total)}</p>
        </div>

        <section>
          <h3 className="mb-2 text-sm font-semibold text-slate-800">Comprobante</h3>
          <div className="grid grid-cols-2 gap-2">
            {(['Boleta', 'Factura'] as TipoComprobante[]).map((value) => (
              <button
                key={value}
                type="button"
                onClick={() => handleDocumentType(value)}
                className={`rounded-xl border px-3 py-2.5 text-left transition ${
                  tipoComprobante === value
                    ? 'border-emerald-500 bg-emerald-50 ring-1 ring-emerald-200'
                    : 'border-slate-200 bg-white hover:border-slate-300'
                }`}
              >
                <span className="block text-sm font-semibold text-slate-900">
                  {value === 'Boleta' ? 'Boleta electrónica' : 'Factura electrónica'}
                </span>
                <span className="block text-[11px] text-slate-500">
                  Serie {value === 'Boleta' ? 'B001' : 'F001'}
                </span>
              </button>
            ))}
          </div>
        </section>

        <section>
          <h3 className="mb-2 text-sm font-semibold text-slate-800">Datos del cliente</h3>
          <div className="grid gap-3 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="cliente-doc">
                Documento
              </label>
              <select
                id="cliente-doc"
                value={tipoDoc}
                onChange={(event) => handleDocKind(event.target.value as ClienteTipoDoc)}
                disabled={tipoComprobante === 'Factura'}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100 disabled:bg-slate-100"
              >
                {DOC_OPTIONS.map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="cliente-numero">
                Número de documento
              </label>
              <input
                id="cliente-numero"
                type="text"
                inputMode="numeric"
                value={numeroDoc}
                onChange={(event) =>
                  setNumeroDoc(onlyDigits(event.target.value).slice(0, tipoDoc === 'RUC' ? 11 : 8))
                }
                disabled={tipoDoc === 'SinDocumento'}
                placeholder={tipoDoc === 'RUC' ? '11 dígitos' : tipoDoc === 'DNI' ? '8 dígitos' : 'No aplica'}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100 disabled:bg-slate-100"
              />
            </div>

            <div className="sm:col-span-2">
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="cliente-nombre">
                Nombre / razón social
              </label>
              <input
                id="cliente-nombre"
                type="text"
                value={nombre}
                onChange={(event) => setNombre(event.target.value)}
                placeholder="Cliente varios"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
              />
            </div>
          </div>

          {boletaRequiresDni && (
            <p className="mt-2 rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-800">
              Esta boleta supera S/ 700.00. Selecciona <strong>DNI</strong> e ingresa los 8 dígitos
              para cumplir con SUNAT.
            </p>
          )}
        </section>

        <section>
          <h3 className="mb-2 text-sm font-semibold text-slate-800">Medio de pago</h3>
          <div className="grid gap-2 sm:grid-cols-3">
            {PAYMENT_OPTIONS.map((option) => (
              <button
                key={option.value}
                type="button"
                onClick={() => {
                  setMedioPago(option.value);
                  setMontoRecibido(total.toFixed(2));
                  setError(null);
                }}
                className={`rounded-xl border px-3 py-2.5 text-left transition ${
                  medioPago === option.value
                    ? 'border-emerald-500 bg-emerald-50 ring-1 ring-emerald-200'
                    : 'border-slate-200 bg-white hover:border-slate-300'
                }`}
              >
                <span className="block text-sm font-semibold text-slate-900">{option.label}</span>
                <span className="block text-[11px] leading-snug text-slate-500">{option.hint}</span>
              </button>
            ))}
          </div>

          {medioPago === 'Efectivo' ? (
            <div className="mt-3 grid gap-3 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="monto-recibido">
                  Efectivo recibido
                </label>
                <input
                  id="monto-recibido"
                  type="number"
                  min={0}
                  step="0.10"
                  value={montoRecibido}
                  onChange={(event) => setMontoRecibido(event.target.value)}
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-lg font-semibold text-slate-900 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div className="flex flex-col justify-end">
                <span className="text-xs font-medium text-slate-600">Vuelto</span>
                <span
                  className={`text-2xl font-extrabold ${
                    change < 0 ? 'text-red-600' : 'text-emerald-700'
                  }`}
                >
                  {money(Math.max(change, 0))}
                </span>
              </div>
              <div className="sm:col-span-2 flex flex-wrap gap-2">
                {quickAmounts.map((value) => (
                  <button
                    key={value}
                    type="button"
                    onClick={() => setMontoRecibido(value.toFixed(2))}
                    className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs font-medium text-slate-600 transition hover:border-emerald-300 hover:bg-emerald-50 hover:text-emerald-700"
                  >
                    {money(value)}
                  </button>
                ))}
              </div>
            </div>
          ) : (
            <p className="mt-3 rounded-lg bg-sky-50 px-3 py-2 text-xs text-sky-800">
              Se registrará el cobro por {money(total)} en {medioPago === 'TarjetaPOS' ? 'tarjeta' : 'billetera digital'}.
            </p>
          )}
        </section>

        <section className="rounded-xl border border-slate-200 p-3">
          <ToggleSwitch
            checked={requiereEnvio}
            onChange={setRequiereEnvio}
            label="Requiere envío a domicilio"
          />

          {requiereEnvio && (
            <div className="mt-3 grid gap-3 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-telefono">
                  Teléfono de contacto
                </label>
                <input
                  id="envio-telefono"
                  type="tel"
                  value={telefono}
                  onChange={(event) => setTelefono(event.target.value)}
                  placeholder="987 654 321"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-distrito">
                  Distrito
                </label>
                <input
                  id="envio-distrito"
                  type="text"
                  value={distrito}
                  onChange={(event) => setDistrito(event.target.value)}
                  placeholder="Lurín"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div className="sm:col-span-2">
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-direccion">
                  Dirección de entrega
                </label>
                <input
                  id="envio-direccion"
                  type="text"
                  value={direccion}
                  onChange={(event) => setDireccion(event.target.value)}
                  placeholder="Av. San Pedro 450, Mz. B Lt. 12"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-referencia">
                  Referencia
                </label>
                <input
                  id="envio-referencia"
                  type="text"
                  value={referencia}
                  onChange={(event) => setReferencia(event.target.value)}
                  placeholder="Frente al parque"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-peso">
                  Peso total (kg)
                </label>
                <input
                  id="envio-peso"
                  type="number"
                  min={0}
                  step="0.1"
                  value={peso}
                  onChange={(event) => setPeso(event.target.value)}
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-volumen">
                  Volumen (m³)
                </label>
                <input
                  id="envio-volumen"
                  type="number"
                  min={0}
                  step="0.01"
                  value={volumen}
                  onChange={(event) => setVolumen(event.target.value)}
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
              <div className="sm:col-span-2">
                <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="envio-notas">
                  Notas para el repartidor
                </label>
                <input
                  id="envio-notas"
                  type="text"
                  value={notas}
                  onChange={(event) => setNotas(event.target.value)}
                  placeholder="Entregar en horario de tarde"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
                />
              </div>
            </div>
          )}
        </section>

        {error && <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>}

        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={onClose} disabled={isProcessing}>
            Cancelar
          </Button>
          <Button type="submit" disabled={isProcessing}>
            {isProcessing ? 'Emitiendo comprobante…' : 'Confirmar y emitir'}
          </Button>
        </div>
      </form>
    </Modal>
  );
}

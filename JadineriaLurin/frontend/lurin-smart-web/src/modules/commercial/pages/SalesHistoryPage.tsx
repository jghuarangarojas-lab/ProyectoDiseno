import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import toast from 'react-hot-toast';
import { Modal } from '../../../components/common/Modal';
import { Button } from '../../../components/common/Button';
import { RefreshIcon, SpinnerIcon } from '../../../components/icons';
import { commercialApi, toCommercialUserMessage } from '../services/commercialApi';
import type {
  EstadoSunat,
  TipoComprobante,
  VentaDetail,
  VentaSummary,
} from '../types/commercial.types';
import {
  ESTADO_SUNAT_OPTIONS,
  PAYMENT_LABEL,
  SUNAT_BADGE,
  SUNAT_LABEL,
  TIPO_COMPROBANTE_OPTIONS,
  formatDateTime,
  money,
} from '../utils/commercial.utils';

const PAGE_SIZE = 200;

const pad = (value: number) => String(value).padStart(2, '0');

const localIsoDate = (date: Date): string =>
  `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;

const today = new Date();
const sevenDaysAgo = new Date(today.getTime() - 6 * 24 * 60 * 60 * 1000);

export function SalesHistoryPage() {
  const navigate = useNavigate();

  const [fechaInicio, setFechaInicio] = useState(localIsoDate(sevenDaysAgo));
  const [fechaFin, setFechaFin] = useState(localIsoDate(today));
  const [tipoComprobante, setTipoComprobante] = useState<TipoComprobante | ''>('');
  const [estadoSunat, setEstadoSunat] = useState<EstadoSunat | ''>('');

  const [ventas, setVentas] = useState<VentaSummary[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [busy, setBusy] = useState<string | null>(null);

  const [selected, setSelected] = useState<VentaDetail | null>(null);
  const [isDetailLoading, setIsDetailLoading] = useState(false);

  const loadSales = useCallback(async () => {
    setIsLoading(true);
    try {
      const response = await commercialApi.getSales({
        fechaInicio: fechaInicio ? `${fechaInicio}T00:00:00` : undefined,
        fechaFin: fechaFin ? `${fechaFin}T23:59:59` : undefined,
        tipoComprobante: tipoComprobante || undefined,
        estadoSunat: estadoSunat || undefined,
        page: 1,
        pageSize: PAGE_SIZE,
      });
      setVentas(response);
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsLoading(false);
    }
  }, [fechaInicio, fechaFin, tipoComprobante, estadoSunat]);

  useEffect(() => {
    void loadSales();
  }, [loadSales]);

  const summary = useMemo(() => {
    let total = 0;
    let boletas = 0;
    let facturas = 0;
    let contingencia = 0;

    for (const venta of ventas) {
      total += venta.total;
      if (venta.tipoComprobante === 'Factura') facturas += 1;
      if (venta.tipoComprobante === 'Boleta') boletas += 1;
      if (venta.estadoSunat === 'EnContingencia') contingencia += 1;
    }

    return { total, boletas, facturas, contingencia };
  }, [ventas]);

  const applyToday = () => {
    const value = localIsoDate(new Date());
    setFechaInicio(value);
    setFechaFin(value);
  };

  const applyLastSevenDays = () => {
    setFechaInicio(localIsoDate(new Date(Date.now() - 6 * 24 * 60 * 60 * 1000)));
    setFechaFin(localIsoDate(new Date()));
  };

  const clearFilters = () => {
    setFechaInicio('');
    setFechaFin('');
    setTipoComprobante('');
    setEstadoSunat('');
  };

  const openDetail = async (ventaId: string) => {
    setBusy(`detail:${ventaId}`);
    setIsDetailLoading(true);
    try {
      const detail = await commercialApi.getSale(ventaId);
      setSelected(detail);
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsDetailLoading(false);
      setBusy(null);
    }
  };

  const downloadInvoice = async (detail: VentaDetail, kind: 'pdf' | 'xml') => {
    if (!detail.comprobante) {
      toast.error('La venta no tiene un comprobante electrónico asociado.');
      return;
    }

    setBusy(`${kind}:${detail.id}`);
    try {
      if (kind === 'pdf') {
        await commercialApi.getInvoicePdf(
          detail.comprobante.id,
          detail.comprobante.numeroCompleto,
        );
        toast.success('Ticket PDF descargado.');
      } else {
        await commercialApi.getInvoiceXml(
          detail.comprobante.id,
          detail.comprobante.numeroCompleto,
        );
        toast.success('XML UBL 2.1 descargado.');
      }
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const retrySunat = async (ventaId: string) => {
    setBusy(`retry:${ventaId}`);
    try {
      const detail = await commercialApi.getSale(ventaId);
      if (!detail.comprobante) {
        throw new Error('La venta no tiene un comprobante electrónico asociado.');
      }

      await commercialApi.retrySunat(detail.comprobante.id);
      toast.success('Comprobante reenviado a SUNAT.');

      const refreshed = await commercialApi.getSale(ventaId);
      if (selected?.id === ventaId) {
        setSelected(refreshed);
      }
      await loadSales();
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setBusy(null);
    }
  };

  return (
    <div className="min-h-screen bg-slate-50 p-4 md:p-6">
      <div className="mx-auto max-w-7xl space-y-4">
        <header className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-2xl font-extrabold tracking-tight text-slate-900">
              Historial de ventas
            </h1>
            <p className="text-sm text-slate-500">
              Consulta comprobantes electrónicos, descarga PDF/XML y reintenta envíos a SUNAT.
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => navigate('/pos')}
              className="rounded-lg bg-emerald-600 px-3 py-2 text-sm font-semibold text-white shadow-sm transition hover:bg-emerald-700"
            >
              Ir al POS
            </button>
            <button
              type="button"
              onClick={() => void loadSales()}
              className="flex items-center gap-1.5 rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-600 shadow-sm transition hover:border-emerald-300 hover:text-emerald-700"
            >
              <RefreshIcon className="h-4 w-4" />
              Actualizar
            </button>
          </div>
        </header>

        <section className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
          <div className="grid gap-3 md:grid-cols-2 lg:grid-cols-4">
            <div>
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="fecha-inicio">
                Desde
              </label>
              <input
                id="fecha-inicio"
                type="date"
                value={fechaInicio}
                onChange={(event) => setFechaInicio(event.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="fecha-fin">
                Hasta
              </label>
              <input
                id="fecha-fin"
                type="date"
                value={fechaFin}
                onChange={(event) => setFechaFin(event.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="tipo-comprobante">
                Comprobante
              </label>
              <select
                id="tipo-comprobante"
                value={tipoComprobante}
                onChange={(event) => setTipoComprobante(event.target.value as TipoComprobante | '')}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
              >
                <option value="">Todos</option>
                {TIPO_COMPROBANTE_OPTIONS.map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="estado-sunat">
                Estado SUNAT
              </label>
              <select
                id="estado-sunat"
                value={estadoSunat}
                onChange={(event) => setEstadoSunat(event.target.value as EstadoSunat | '')}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-800 focus:border-emerald-500 focus:outline-none focus:ring-2 focus:ring-emerald-100"
              >
                <option value="">Todos</option>
                {ESTADO_SUNAT_OPTIONS.map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="mt-3 flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={applyToday}
              className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs font-medium text-slate-600 transition hover:border-emerald-300 hover:text-emerald-700"
            >
              Hoy
            </button>
            <button
              type="button"
              onClick={applyLastSevenDays}
              className="rounded-lg border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs font-medium text-slate-600 transition hover:border-emerald-300 hover:text-emerald-700"
            >
              Últimos 7 días
            </button>
            <button
              type="button"
              onClick={clearFilters}
              className="rounded-lg border border-slate-200 bg-white px-3 py-1.5 text-xs font-medium text-slate-500 transition hover:border-slate-300 hover:text-slate-700"
            >
              Limpiar filtros
            </button>
          </div>
        </section>

        <section className="grid grid-cols-2 gap-3 lg:grid-cols-4">
          <div className="rounded-xl border border-slate-200 bg-white p-3 shadow-sm">
            <p className="text-xs text-slate-500">Ventas encontradas</p>
            <p className="text-xl font-extrabold text-slate-900">{ventas.length}</p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-white p-3 shadow-sm">
            <p className="text-xs text-slate-500">Total facturado</p>
            <p className="text-xl font-extrabold text-emerald-700">{money(summary.total)}</p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-white p-3 shadow-sm">
            <p className="text-xs text-slate-500">Boletas / facturas</p>
            <p className="text-xl font-extrabold text-slate-900">
              {summary.boletas}
              <span className="mx-1 text-slate-300">/</span>
              {summary.facturas}
            </p>
          </div>
          <div className="rounded-xl border border-slate-200 bg-white p-3 shadow-sm">
            <p className="text-xs text-slate-500">En contingencia</p>
            <p
              className={`text-xl font-extrabold ${
                summary.contingencia > 0 ? 'text-amber-600' : 'text-slate-900'
              }`}
            >
              {summary.contingencia}
            </p>
          </div>
        </section>

        <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50">
                <tr className="text-left text-[11px] uppercase tracking-wide text-slate-500">
                  <th className="px-4 py-3 font-semibold">Fecha</th>
                  <th className="px-4 py-3 font-semibold">Comprobante</th>
                  <th className="px-4 py-3 font-semibold">Cliente</th>
                  <th className="px-4 py-3 font-semibold">Pago</th>
                  <th className="px-4 py-3 text-right font-semibold">Total</th>
                  <th className="px-4 py-3 font-semibold">SUNAT</th>
                  <th className="px-4 py-3 text-right font-semibold">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {isLoading ? (
                  <tr>
                    <td colSpan={7} className="px-4 py-12 text-center text-slate-500">
                      <span className="inline-flex items-center gap-2">
                        <SpinnerIcon className="h-5 w-5 animate-spin" />
                        Cargando ventas…
                      </span>
                    </td>
                  </tr>
                ) : ventas.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="px-4 py-12 text-center text-slate-500">
                      No hay ventas para los filtros seleccionados.
                    </td>
                  </tr>
                ) : (
                  ventas.map((venta) => (
                    <tr key={venta.id} className="hover:bg-slate-50/70">
                      <td className="whitespace-nowrap px-4 py-3 text-xs text-slate-500">
                        {formatDateTime(venta.fechaVenta)}
                      </td>
                      <td className="px-4 py-3">
                        <p className="font-mono text-xs font-semibold text-slate-800">
                          {venta.numeroComprobante ?? '—'}
                        </p>
                        <p className="text-[11px] text-slate-400">
                          {venta.tipoComprobante ?? 'Sin comprobante'}
                        </p>
                      </td>
                      <td className="px-4 py-3">
                        <p className="max-w-[180px] truncate font-medium text-slate-800">
                          {venta.clienteNombre}
                        </p>
                        <p className="text-[11px] text-slate-400">
                          {venta.clienteNumeroDoc
                            ? `${venta.clienteTipoDoc} ${venta.clienteNumeroDoc}`
                            : venta.clienteTipoDoc}
                        </p>
                      </td>
                      <td className="whitespace-nowrap px-4 py-3 text-xs text-slate-600">
                        {PAYMENT_LABEL[venta.medioPago]}
                        <p className="text-[11px] text-slate-400">{venta.tipoVenta}</p>
                      </td>
                      <td className="whitespace-nowrap px-4 py-3 text-right font-semibold text-slate-900">
                        {money(venta.total)}
                      </td>
                      <td className="px-4 py-3">
                        {venta.estadoSunat ? (
                          <span
                            className={`inline-flex rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ${
                              SUNAT_BADGE[venta.estadoSunat]
                            }`}
                          >
                            {SUNAT_LABEL[venta.estadoSunat]}
                          </span>
                        ) : (
                          <span className="text-xs text-slate-400">—</span>
                        )}
                      </td>
                      <td className="whitespace-nowrap px-4 py-3 text-right">
                        <div className="flex items-center justify-end gap-1">
                          <button
                            type="button"
                            onClick={() => void openDetail(venta.id)}
                            disabled={busy !== null}
                            className="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-medium text-slate-600 transition hover:border-emerald-300 hover:text-emerald-700 disabled:opacity-50"
                          >
                            {busy === `detail:${venta.id}` ? 'Abriendo…' : 'Ver detalle'}
                          </button>
                          {venta.estadoSunat === 'EnContingencia' && (
                            <button
                              type="button"
                              onClick={() => void retrySunat(venta.id)}
                              disabled={busy !== null}
                              className="rounded-lg border border-amber-200 bg-amber-50 px-2.5 py-1.5 text-xs font-medium text-amber-700 transition hover:bg-amber-100 disabled:opacity-50"
                            >
                              {busy === `retry:${venta.id}` ? 'Reenviando…' : 'Reintentar'}
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </section>

        <p className="text-center text-[11px] text-slate-400">
          Mostrando hasta {PAGE_SIZE} ventas. Ajusta el rango de fechas para consultar otros periodos.
        </p>
      </div>

      <Modal
        isOpen={selected !== null}
        onClose={() => setSelected(null)}
        maxWidth="max-w-2xl"
        title="Detalle de venta"
      >
        {isDetailLoading && !selected ? (
          <div className="flex items-center justify-center gap-2 py-10 text-sm text-slate-500">
            <SpinnerIcon className="h-5 w-5 animate-spin" />
            Cargando detalle…
          </div>
        ) : selected ? (
          <div className="space-y-4">
            <div className="flex flex-wrap items-start justify-between gap-2 rounded-xl border border-slate-200 bg-slate-50 px-4 py-3">
              <div>
                <p className="text-xs text-slate-500">Venta {selected.codigoVenta}</p>
                <p className="font-mono text-lg font-bold text-slate-900">
                  {selected.comprobante?.numeroCompleto ?? 'Sin comprobante'}
                </p>
                <p className="text-xs text-slate-500">
                  {formatDateTime(selected.fechaVenta)}
                </p>
              </div>
              {selected.comprobante && (
                <span
                  className={`rounded-full px-2.5 py-0.5 text-[11px] font-semibold ring-1 ${
                    SUNAT_BADGE[selected.comprobante.estadoSunat]
                  }`}
                >
                  {SUNAT_LABEL[selected.comprobante.estadoSunat]}
                </span>
              )}
            </div>

            <div className="grid gap-3 text-xs sm:grid-cols-2">
              <div className="rounded-lg border border-slate-200 px-3 py-2">
                <p className="text-slate-400">Cliente</p>
                <p className="font-semibold text-slate-800">{selected.clienteNombre}</p>
                <p className="text-slate-500">
                  {selected.clienteNumeroDoc
                    ? `${selected.clienteTipoDoc} ${selected.clienteNumeroDoc}`
                    : selected.clienteTipoDoc}
                </p>
              </div>
              <div className="rounded-lg border border-slate-200 px-3 py-2">
                <p className="text-slate-400">Pago</p>
                <p className="font-semibold text-slate-800">
                  {PAYMENT_LABEL[selected.medioPago]} · {selected.tipoVenta}
                </p>
                <p className="text-slate-500">
                  Recibido {money(selected.montoRecibido)} · Vuelto {money(selected.vuelto)}
                </p>
              </div>
            </div>

            <div className="overflow-hidden rounded-xl border border-slate-200">
              <table className="min-w-full divide-y divide-slate-100 text-sm">
                <thead className="bg-slate-50">
                  <tr className="text-left text-[11px] uppercase tracking-wide text-slate-500">
                    <th className="px-3 py-2 font-semibold">Producto</th>
                    <th className="px-3 py-2 text-center font-semibold">Cant.</th>
                    <th className="px-3 py-2 text-right font-semibold">P. Unit.</th>
                    <th className="px-3 py-2 text-right font-semibold">Importe</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {selected.items.map((item) => (
                    <tr key={item.id}>
                      <td className="px-3 py-2">
                        <p className="font-medium text-slate-800">{item.productoNombre}</p>
                        <p className="font-mono text-[10px] text-slate-400">{item.sku}</p>
                      </td>
                      <td className="px-3 py-2 text-center text-slate-600">{item.cantidad}</td>
                      <td className="px-3 py-2 text-right text-slate-600">
                        {money(item.precioUnitario)}
                      </td>
                      <td className="px-3 py-2 text-right font-semibold text-slate-900">
                        {money(item.subtotalItem)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <dl className="space-y-1 rounded-xl border border-slate-200 px-4 py-3 text-sm">
              <div className="flex justify-between text-slate-500">
                <dt>Op. gravada</dt>
                <dd>{money(selected.subtotal)}</dd>
              </div>
              {selected.descuentoTotal > 0 && (
                <div className="flex justify-between text-emerald-600">
                  <dt>Descuento</dt>
                  <dd>−{money(selected.descuentoTotal)}</dd>
                </div>
              )}
              <div className="flex justify-between text-slate-500">
                <dt>IGV (18%)</dt>
                <dd>{money(selected.igv)}</dd>
              </div>
              <div className="flex justify-between border-t border-slate-200 pt-1.5 text-base font-bold text-slate-900">
                <dt>Total</dt>
                <dd>{money(selected.total)}</dd>
              </div>
            </dl>

            {selected.requiereEnvio && (
              <p
                className={`rounded-lg px-3 py-2 text-xs ${
                  selected.deliveryOrderId
                    ? 'bg-emerald-50 text-emerald-700'
                    : 'bg-amber-50 text-amber-800'
                }`}
              >
                {selected.deliveryOrderId
                  ? 'Orden de entrega creada y disponible en logística.'
                  : selected.deliveryError ?? 'Envío pendiente de coordinación.'}
              </p>
            )}

            <div className="flex flex-wrap justify-end gap-2">
              {selected.comprobante && (
                <>
                  <Button
                    type="button"
                    variant="secondary"
                    size="sm"
                    onClick={() => void downloadInvoice(selected, 'xml')}
                    disabled={busy !== null}
                  >
                    {busy === `xml:${selected.id}` ? 'Descargando…' : 'Descargar XML'}
                  </Button>
                  <Button
                    type="button"
                    variant="secondary"
                    size="sm"
                    onClick={() => void downloadInvoice(selected, 'pdf')}
                    disabled={busy !== null}
                  >
                    {busy === `pdf:${selected.id}` ? 'Descargando…' : 'Descargar PDF'}
                  </Button>
                </>
              )}
              {selected.comprobante?.estadoSunat === 'EnContingencia' && (
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  onClick={() => void retrySunat(selected.id)}
                  disabled={busy !== null}
                >
                  {busy === `retry:${selected.id}` ? 'Reenviando…' : 'Reintentar SUNAT'}
                </Button>
              )}
              <Button type="button" size="sm" onClick={() => setSelected(null)}>
                Cerrar
              </Button>
            </div>
          </div>
        ) : null}
      </Modal>
    </div>
  );
}

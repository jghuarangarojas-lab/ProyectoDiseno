import { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Modal } from '../../../components/common/Modal';
import { Button } from '../../../components/common/Button';
import { commercialApi, toCommercialUserMessage } from '../services/commercialApi';
import type { VentaDetail } from '../types/commercial.types';
import {
  DOCUMENT_LABEL,
  PAYMENT_LABEL,
  SUNAT_BADGE,
  SUNAT_LABEL,
  formatDateTime,
  money,
} from '../utils/commercial.utils';

interface ReceiptPreviewModalProps {
  isOpen: boolean;
  venta: VentaDetail | null;
  onClose: () => void;
  onNewSale: () => void;
  onRetrySunat?: (comprobanteId: string) => void | Promise<void>;
}

export function ReceiptPreviewModal({
  isOpen,
  venta,
  onClose,
  onNewSale,
  onRetrySunat,
}: ReceiptPreviewModalProps) {
  const [qrUrl, setQrUrl] = useState<string | null>(null);
  const [busy, setBusy] = useState<'pdf' | 'xml' | 'retry' | null>(null);

  const comprobante = venta?.comprobante ?? null;
  const comprobanteId = comprobante?.id ?? null;

  useEffect(() => {
    if (!isOpen || !comprobanteId) {
      setQrUrl(null);
      return;
    }

    let cancelled = false;
    let createdUrl: string | null = null;

    commercialApi
      .getInvoiceQrObjectUrl(comprobanteId)
      .then((url) => {
        if (cancelled) {
          URL.revokeObjectURL(url);
          return;
        }
        createdUrl = url;
        setQrUrl(url);
      })
      .catch(() => {
        if (!cancelled) setQrUrl(null);
      });

    return () => {
      cancelled = true;
      if (createdUrl) URL.revokeObjectURL(createdUrl);
      setQrUrl(null);
    };
  }, [isOpen, comprobanteId]);

  if (!venta) {
    return null;
  }

  const handleDownloadPdf = async () => {
    if (!comprobante) return;
    setBusy('pdf');
    try {
      await commercialApi.getInvoicePdf(comprobante.id, comprobante.numeroCompleto);
      toast.success('Ticket PDF descargado.');
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const handleDownloadXml = async () => {
    if (!comprobante) return;
    setBusy('xml');
    try {
      await commercialApi.getInvoiceXml(comprobante.id, comprobante.numeroCompleto);
      toast.success('XML UBL 2.1 descargado.');
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setBusy(null);
    }
  };

  const handleRetry = async () => {
    if (!comprobante || !onRetrySunat) return;
    setBusy('retry');
    try {
      await onRetrySunat(comprobante.id);
      toast.success('Comprobante reenviado a SUNAT.');
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setBusy(null);
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} maxWidth="max-w-lg" title="Venta registrada">
      <div className="space-y-4">
        {venta.estadoVenta === 'PendienteReintentoDelivery' && (
          <div className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
            <p className="font-semibold">Entrega pendiente</p>
            <p className="mt-1 text-xs">
              La venta y el comprobante ya están registrados. El sistema reintentará
              la orden de entrega automáticamente. {venta.deliveryError}
            </p>
          </div>
        )}

        <div className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-center">
          <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">
            {comprobante ? DOCUMENT_LABEL[comprobante.tipo] : 'Venta'}
          </p>
          <p className="text-2xl font-extrabold text-emerald-800">
            {comprobante?.numeroCompleto ?? venta.codigoVenta}
          </p>
          <p className="text-xs text-emerald-700">{formatDateTime(venta.fechaVenta)}</p>
          {comprobante && (
            <span
              className={`mt-2 inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[11px] font-semibold ring-1 ${
                SUNAT_BADGE[comprobante.estadoSunat]
              }`}
            >
              SUNAT: {SUNAT_LABEL[comprobante.estadoSunat]}
            </span>
          )}
        </div>

        <div className="rounded-xl border border-slate-200">
          <div className="grid grid-cols-2 gap-3 border-b border-slate-100 px-4 py-3 text-xs">
            <div>
              <p className="text-slate-400">Cliente</p>
              <p className="font-semibold text-slate-800">{venta.clienteNombre}</p>
              {venta.clienteNumeroDoc && (
                <p className="text-slate-500">
                  {venta.clienteTipoDoc} {venta.clienteNumeroDoc}
                </p>
              )}
            </div>
            <div className="text-right">
              <p className="text-slate-400">Pago</p>
              <p className="font-semibold text-slate-800">{PAYMENT_LABEL[venta.medioPago]}</p>
              <p className="text-slate-500">Recibido {money(venta.montoRecibido)}</p>
            </div>
          </div>

          <ul className="max-h-48 divide-y divide-slate-100 overflow-y-auto">
            {venta.items.map((item) => (
              <li key={item.id} className="flex items-start justify-between gap-3 px-4 py-2 text-sm">
                <div className="min-w-0">
                  <p className="truncate font-medium text-slate-800">{item.productoNombre}</p>
                  <p className="text-[11px] text-slate-400">
                    {item.cantidad} × {money(item.precioUnitario)}
                    {item.descuentoItem > 0 && ` · desc. ${money(item.descuentoItem)}`}
                  </p>
                </div>
                <span className="font-semibold text-slate-900">{money(item.subtotalItem)}</span>
              </li>
            ))}
          </ul>

          <dl className="space-y-1 border-t border-slate-100 px-4 py-3 text-sm">
            <div className="flex justify-between text-slate-500">
              <dt>Op. gravada</dt>
              <dd>{money(venta.subtotal)}</dd>
            </div>
            {venta.descuentoTotal > 0 && (
              <div className="flex justify-between text-emerald-600">
                <dt>Descuento</dt>
                <dd>−{money(venta.descuentoTotal)}</dd>
              </div>
            )}
            <div className="flex justify-between text-slate-500">
              <dt>IGV (18%)</dt>
              <dd>{money(venta.igv)}</dd>
            </div>
            <div className="flex justify-between border-t border-slate-200 pt-1.5 text-base font-bold text-slate-900">
              <dt>Total</dt>
              <dd>{money(venta.total)}</dd>
            </div>
            {venta.medioPago === 'Efectivo' && (
              <div className="flex justify-between text-xs text-slate-500">
                <dt>Vuelto</dt>
                <dd>{money(venta.vuelto)}</dd>
              </div>
            )}
          </dl>
        </div>

        {comprobante && (
          <div className="flex items-center gap-4 rounded-xl border border-slate-200 px-4 py-3">
            <div className="flex h-24 w-24 shrink-0 items-center justify-center rounded-lg border border-slate-200 bg-white p-1">
              {qrUrl ? (
                <img src={qrUrl} alt="Código QR SUNAT" className="h-full w-full object-contain" />
              ) : (
                <span className="text-center text-[10px] text-slate-400">Cargando QR…</span>
              )}
            </div>
            <div className="min-w-0 text-xs text-slate-500">
              <p className="font-semibold text-slate-700">Código QR SUNAT</p>
              <p className="mt-1 break-all font-mono text-[10px] text-slate-400">
                Digest SHA-256: {comprobante.xmlDigestValue.slice(0, 32)}…
              </p>
              {comprobante.estadoSunat === 'EnContingencia' && (
                <p className="mt-1 text-amber-700">
                  SUNAT no respondió. Puedes reintentar el envío.
                </p>
              )}
              {venta.requiereEnvio && (
                <p className="mt-1">
                  {venta.deliveryOrderId
                    ? 'Orden de entrega creada en logística.'
                    : venta.deliveryError ?? 'Envío pendiente de coordinación.'}
                </p>
              )}
            </div>
          </div>
        )}

        <div className="flex flex-wrap justify-end gap-2">
          {comprobante && (
            <>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={handleDownloadXml}
                disabled={busy !== null}
              >
                {busy === 'xml' ? 'Descargando…' : 'Descargar XML'}
              </Button>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={handleDownloadPdf}
                disabled={busy !== null}
              >
                {busy === 'pdf' ? 'Descargando…' : 'Descargar PDF'}
              </Button>
              {comprobante.estadoSunat === 'EnContingencia' && onRetrySunat && (
                <Button
                  type="button"
                  variant="secondary"
                  size="sm"
                  onClick={handleRetry}
                  disabled={busy !== null}
                >
                  {busy === 'retry' ? 'Reenviando…' : 'Reintentar SUNAT'}
                </Button>
              )}
            </>
          )}
          <Button type="button" size="sm" onClick={onNewSale}>
            Nueva venta
          </Button>
        </div>
      </div>
    </Modal>
  );
}

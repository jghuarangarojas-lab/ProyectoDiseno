import type { AxiosError } from 'axios';
import { COMMERCIAL_API_BASE_URL } from '../../../config/api';
import { createHttpClient } from '../../../lib/httpClient';
import type {
  CajaTurno,
  CatalogResponse,
  EstadoCaja,
  CreateVentaPosPayload,
  PendingDelivery,
  SalesQuery,
  VentaDetail,
  VentaSummary,
} from '../types/commercial.types';

export class CommercialApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = 'CommercialApiError';
  }
}

interface ErrorPayload {
  status?: number;
  title?: string;
  detail?: string;
  message?: string;
}

const client = createHttpClient({
  baseURL: COMMERCIAL_API_BASE_URL,
  timeout: 30000,
  headers: { 'Content-Type': 'application/json' },
});

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ErrorPayload>) => {
    if (!error.response) {
      return Promise.reject(
        new CommercialApiError(
          0,
          'No se pudo conectar con el servicio comercial. Verifica que ms-commercial esté disponible.',
        ),
      );
    }

    const payload = error.response.data;

    return Promise.reject(
      new CommercialApiError(
        error.response.status,
        payload?.detail ??
          payload?.message ??
          payload?.title ??
          'El servicio comercial devolvió una respuesta inesperada.',
      ),
    );
  },
);

const toBlob = (data: BlobPart, type: string): Blob =>
  data instanceof Blob ? data : new Blob([data], { type });

const saveBlob = (blob: Blob, fileName: string): void => {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
};

/** El backend serializa los enums en MAYÚSCULAS; el POS trabaja en Title Case. */
const normalizeEstadoCaja = (estado: string): EstadoCaja => {
  if (estado === 'ABIERTA') return 'Abierta';
  if (estado === 'CERRADA') return 'Cerrada';
  return estado as EstadoCaja;
};

const normalizeCaja = (caja: CajaTurno): CajaTurno => ({
  ...caja,
  estado: normalizeEstadoCaja(caja.estado),
});

export const commercialApi = {
  async getCurrentCashRegister(): Promise<CajaTurno | null> {
    try {
      const response = await client.get<CajaTurno>('/cash-registers/current');
      return normalizeCaja(response.data);
    } catch (error) {
      if (error instanceof CommercialApiError && error.status === 404) {
        return null;
      }
      throw error;
    }
  },

  openCashRegister(montoInicial: number): Promise<CajaTurno> {
    return client
      .post<CajaTurno>('/cash-registers/open', { montoInicial })
      .then((response) => normalizeCaja(response.data));
  },

  closeCashRegister(cajaId: string, montoFinalReal: number): Promise<CajaTurno> {
    return client
      .post<CajaTurno>(`/cash-registers/${cajaId}/close`, { montoFinalReal })
      .then((response) => normalizeCaja(response.data));
  },

  getCatalog(search?: string, category?: string): Promise<CatalogResponse> {
    const query = new URLSearchParams();
    if (search?.trim()) query.set('search', search.trim());
    if (category?.trim()) query.set('category', category.trim());
    const suffix = query.toString();

    return client
      .get<CatalogResponse>(`/catalog${suffix ? `?${suffix}` : ''}`)
      .then((response) => response.data);
  },

  createSale(payload: CreateVentaPosPayload, idempotencyKey?: string): Promise<VentaDetail> {
    return client
      .post<VentaDetail>('/sales', payload, {
        headers: idempotencyKey ? { 'Idempotency-Key': idempotencyKey } : undefined,
      })
      .then((response) => response.data);
  },

  getPendingDeliveries(): Promise<PendingDelivery[]> {
    return client
      .get<PendingDelivery[]>('/sales/pending-delivery')
      .then((response) => response.data);
  },

  retryDelivery(ventaId: string): Promise<VentaDetail> {
    return client
      .post<VentaDetail>(`/sales/${ventaId}/retry-delivery`)
      .then((response) => response.data);
  },

  getSales(query: SalesQuery = {}): Promise<VentaSummary[]> {
    const params = new URLSearchParams();

    if (query.fechaInicio) params.set('fechaInicio', query.fechaInicio);
    if (query.fechaFin) params.set('fechaFin', query.fechaFin);
    if (query.tipoComprobante) params.set('tipoComprobante', query.tipoComprobante);
    if (query.estadoSunat) params.set('estadoSunat', query.estadoSunat);
    params.set('page', String(query.page ?? 1));
    params.set('pageSize', String(query.pageSize ?? 100));

    return client
      .get<VentaSummary[]>(`/sales?${params.toString()}`)
      .then((response) => response.data);
  },

  getSale(ventaId: string): Promise<VentaDetail> {
    return client
      .get<VentaDetail>(`/sales/${ventaId}`)
      .then((response) => response.data);
  },

  async getInvoicePdf(comprobanteId: string, numeroComprobante: string): Promise<void> {
    const response = await client.get(`/invoices/${comprobanteId}/pdf`, {
      responseType: 'blob',
    });
    saveBlob(toBlob(response.data, 'application/pdf'), `${numeroComprobante}.pdf`);
  },

  async getInvoiceXml(comprobanteId: string, numeroComprobante: string): Promise<void> {
    const response = await client.get(`/invoices/${comprobanteId}/xml`, {
      responseType: 'blob',
    });
    saveBlob(toBlob(response.data, 'application/xml'), `${numeroComprobante}.xml`);
  },

  async getInvoiceQrObjectUrl(comprobanteId: string): Promise<string> {
    const response = await client.get(`/invoices/${comprobanteId}/qr`, {
      responseType: 'blob',
    });
    return URL.createObjectURL(toBlob(response.data, 'image/png'));
  },

  retrySunat(comprobanteId: string): Promise<void> {
    return client
      .post(`/invoices/${comprobanteId}/retry-sunat`)
      .then(() => undefined);
  },
};

export const toCommercialUserMessage = (error: unknown): string => {
  if (error instanceof CommercialApiError || error instanceof Error) {
    return error.message;
  }
  return 'Ocurrió un error inesperado. Intenta nuevamente.';
};

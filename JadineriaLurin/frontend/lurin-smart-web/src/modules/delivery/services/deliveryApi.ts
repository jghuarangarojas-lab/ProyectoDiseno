import type { AxiosError } from 'axios';
import { DELIVERY_API_BASE_URL, DELIVERY_API_PREFIX } from '../../../config/api';
import { createHttpClient } from '../../../lib/httpClient';
import type {
  CreateOrdenFromSaleDto,
  CreateRutaDespachoDto,
  CreateVehiculoDto,
  DriverLegacy,
  FailedDeliverySubmission,
  OrdenDespacho,
  PodSubmission,
  ReorderStopsDto,
  RutaDetalle,
  RutaSummary,
  Vehiculo,
} from '../types/delivery.types';

export class DeliveryApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
  ) {
    super(message);
    this.name = 'DeliveryApiError';
  }
}

interface ErrorPayload {
  status?: number;
  title?: string;
  detail?: string;
  message?: string;
  errors?: Record<string, string[] | string>;
}

/** Cliente con interceptor JWT global (createHttpClient) y errores normalizados. */
const client = createHttpClient({
  baseURL: `${DELIVERY_API_BASE_URL}${DELIVERY_API_PREFIX}`,
  timeout: 30000,
});

/**
 * Las constancias se guardan como URL relativa al gateway
 * (`/api/delivery/files/...`). Resolverla contra el origen del SPA hace que
 * nginx/Vite devuelva `index.html` y React Router redirija al POS. Las filas
 * sembradas además usan el prefijo antiguo `/files/...`.
 */
export function resolveDeliveryFileUrl(urlArchivo: string): string {
  if (/^https?:\/\//i.test(urlArchivo)) return urlArchivo;

  const ruta = urlArchivo.startsWith('/files/')
    ? `${DELIVERY_API_PREFIX}${urlArchivo}`
    : urlArchivo.startsWith('/')
      ? urlArchivo
      : `/${urlArchivo}`;

  try {
    return new URL(ruta, new URL(DELIVERY_API_BASE_URL).origin).toString();
  } catch {
    return urlArchivo;
  }
}

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ErrorPayload>) => {
    if (!error.response) {
      return Promise.reject(
        new DeliveryApiError(
          0,
          'NETWORK_ERROR',
          'No se pudo conectar con el servicio de entregas. Verifica que ms-delivery esté disponible.',
        ),
      );
    }

    const payload = error.response.data;
    const code = error.response.status === 409 ? 'CONFLICT' : 'HTTP_ERROR';
    const validationErrors = payload?.errors
      ? Object.values(payload.errors).flat().filter(Boolean).join(' ')
      : '';

    return Promise.reject(
      new DeliveryApiError(
        error.response.status,
        code,
        validationErrors ||
          payload?.detail ||
          payload?.message ||
          payload?.title ||
          'El servicio de entregas devolvió una respuesta inesperada.',
      ),
    );
  },
);

export const deliveryApiMessage = (error: unknown): string =>
  error instanceof Error ? error.message : 'Ocurrió un error inesperado.';

export const deliveryApi = {
  async getVehicles(soloDisponibles?: boolean): Promise<Vehiculo[]> {
    const { data } = await client.get<Vehiculo[]>('/vehicles', {
      params: { soloDisponibles },
    });
    return data;
  },

  async createVehicle(dto: CreateVehiculoDto): Promise<Vehiculo> {
    const { data } = await client.post<Vehiculo>('/vehicles', dto);
    return data;
  },

  async getDrivers(isActive = true): Promise<DriverLegacy[]> {
    const { data } = await client.get<DriverLegacy[]>('/drivers', {
      params: { isActive },
    });
    return data;
  },

  async getPendingOrders(distrito?: string): Promise<OrdenDespacho[]> {
    const { data } = await client.get<OrdenDespacho[]>('/orders/pending', {
      params: { distrito },
    });
    return data;
  },

  async createOrderFromSale(dto: CreateOrdenFromSaleDto): Promise<OrdenDespacho> {
    const { data } = await client.post<OrdenDespacho>('/orders/from-sale', dto);
    return data;
  },

  async createRoute(dto: CreateRutaDespachoDto): Promise<RutaDetalle> {
    const { data } = await client.post<RutaDetalle>('/routes', dto);
    return data;
  },

  async getRoutes(params: { fecha?: string; repartidorId?: string; estado?: string } = {}): Promise<RutaSummary[]> {
    const { data } = await client.get<RutaSummary[]>('/routes', { params });
    return data;
  },

  async getRoute(rutaId: string): Promise<RutaDetalle> {
    const { data } = await client.get<RutaDetalle>(`/routes/${rutaId}`);
    return data;
  },

  async reorderStops(rutaId: string, dto: ReorderStopsDto): Promise<RutaDetalle> {
    const { data } = await client.patch<RutaDetalle>(`/routes/${rutaId}/reorder`, dto);
    return data;
  },

  async startTransit(ordenId: string): Promise<OrdenDespacho> {
    const { data } = await client.patch<OrdenDespacho>(`/orders/${ordenId}/start-transit`);
    return data;
  },

  async registerPod(ordenId: string, payload: PodSubmission): Promise<OrdenDespacho> {
    const form = new FormData();
    form.append('firmaClienteBase64', payload.firmaBase64);
    form.append('fotoEvidencia', payload.foto);
    form.append('latitud', String(payload.latitud));
    form.append('longitud', String(payload.longitud));
    if (payload.observaciones) form.append('observaciones', payload.observaciones);

    const { data } = await client.post<OrdenDespacho>(`/orders/${ordenId}/pod`, form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return data;
  },

  async registerFailure(ordenId: string, payload: FailedDeliverySubmission): Promise<OrdenDespacho> {
    const form = new FormData();
    form.append('motivoFallo', payload.motivoFallo);
    form.append('reagendar', String(payload.reagendar));
    if (payload.foto) form.append('fotoIncidencia', payload.foto);

    const { data } = await client.post<OrdenDespacho>(`/orders/${ordenId}/fail`, form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return data;
  },
};

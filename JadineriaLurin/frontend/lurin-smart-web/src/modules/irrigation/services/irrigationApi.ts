import type { AxiosError } from 'axios';
import { API_BASE_URL, IRRIGATION_API_PREFIX } from '../../../config/api';
import { createHttpClient } from '../../../lib/httpClient';
import type {
  CreateSectorRiegoDto,
  OrdenRiegoDto,
  OrderRequestResultDto,
  PumpConfigUpdateDto,
  PumpStatusDto,
  SectorRiegoDto,
  TriggerManualIrrigationDto,
} from '../types/irrigation.types';

export class IrrigationApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
  ) {
    super(message);
    this.name = 'IrrigationApiError';
  }
}

interface ErrorPayload {
  statusCode?: number;
  code?: string;
  message?: string;
  title?: string;
  detail?: string;
}

const client = createHttpClient({
  baseURL: `${API_BASE_URL}${IRRIGATION_API_PREFIX}`,
  timeout: 15000,
  headers: { 'Content-Type': 'application/json' },
});

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ErrorPayload>) => {
    if (!error.response) {
      return Promise.reject(
        new IrrigationApiError(
          0,
          'NETWORK_ERROR',
          'No se pudo conectar con el servicio de riego. Verifica que ms-irrigation esté disponible.',
        ),
      );
    }

    const payload = error.response.data;
    return Promise.reject(
      new IrrigationApiError(
        error.response.status,
        payload?.code ?? 'HTTP_ERROR',
        payload?.message ?? payload?.detail ?? payload?.title ?? 'El servicio de riego devolvió una respuesta inesperada.',
      ),
    );
  },
);

function query(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== '' && value !== 0) {
      search.set(key, String(value));
    }
  });
  const result = search.toString();
  return result ? `?${result}` : '';
}

export const irrigationApi = {
  getSectors(): Promise<SectorRiegoDto[]> {
    return client.get<SectorRiegoDto[]>('/sectors').then((response) => response.data);
  },

  createSector(payload: CreateSectorRiegoDto): Promise<SectorRiegoDto> {
    return client.post<SectorRiegoDto>('/sectors', payload).then((response) => response.data);
  },

  triggerManual(payload: TriggerManualIrrigationDto): Promise<OrderRequestResultDto> {
    return client
      .post<OrderRequestResultDto>('/orders/manual', payload)
      .then((response) => response.data);
  },

  stopSector(sectorId: string): Promise<void> {
    return client.post(`/sectors/${encodeURIComponent(sectorId)}/stop`).then(() => undefined);
  },

  toggleMaintenanceLock(sectorId: string, bloquear: boolean): Promise<void> {
    return client
      .patch(`/sectors/${encodeURIComponent(sectorId)}/maintenance-lock`, { bloquear })
      .then(() => undefined);
  },

  getPump(): Promise<PumpStatusDto> {
    return client.get<PumpStatusDto>('/pump').then((response) => response.data);
  },

  updatePumpConfig(payload: PumpConfigUpdateDto): Promise<PumpStatusDto> {
    return client.put<PumpStatusDto>('/pump/config', payload).then((response) => response.data);
  },

  emergencyStop(): Promise<void> {
    return client.post('/pump/emergency-stop').then(() => undefined);
  },

  resetEmergency(): Promise<void> {
    return client.post('/pump/reset-emergency').then(() => undefined);
  },

  getOrders(filters: {
    sectorId?: string;
    origen?: string;
    estado?: string;
    limit?: number;
  } = {}): Promise<OrdenRiegoDto[]> {
    return client
      .get<OrdenRiegoDto[]>(`/orders${query({ ...filters, limit: filters.limit ?? 50 })}`)
      .then((response) => response.data);
  },
};

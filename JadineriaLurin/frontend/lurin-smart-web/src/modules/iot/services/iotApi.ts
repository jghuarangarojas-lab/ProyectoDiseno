import type { AxiosError } from 'axios';
import { IOT_API_BASE_URL, IOT_API_PREFIX } from '../../../config/api';
import { createHttpClient } from '../../../lib/httpClient';
import type {
  ActualizarUmbralRequest,
  CrearDispositivoRequest,
  DeviceAlert,
  ResolveAlertRequest,
  DispositivoEsp32Dto,
  FiltrosDispositivo,
  LecturaTelemetricaDto,
  ParametrosHistorialTelemetria,
  ReglaUmbralSectorDto,
  SectorTelemetrySummaryDto,
} from '../types/iot.types';

export class IotApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
  ) {
    super(message);
    this.name = 'IotApiError';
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
  baseURL: `${IOT_API_BASE_URL}${IOT_API_PREFIX}`,
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
});

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ErrorPayload>) => {
    if (!error.response) {
      return Promise.reject(
        new IotApiError(
          0,
          'NETWORK_ERROR',
          'No se pudo conectar con el servicio IoT. Verifica que ms-iot esté disponible.',
        ),
      );
    }

    const payload = error.response.data;

    return Promise.reject(
      new IotApiError(
        error.response.status,
        payload?.code ?? 'HTTP_ERROR',
        payload?.message ??
          payload?.detail ??
          payload?.title ??
          'El servicio IoT devolvió una respuesta inesperada.',
      ),
    );
  },
);

function query<T extends object>(params: T): string {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== '') {
      search.set(key, String(value));
    }
  });
  const result = search.toString();
  return result ? `?${result}` : '';
}

export const iotApi = {
  getDevices(filters: FiltrosDispositivo = {}): Promise<DispositivoEsp32Dto[]> {
    return client
      .get<DispositivoEsp32Dto[]>(`/devices${query(filters)}`)
      .then((response) => response.data);
  },

  createDevice(payload: CrearDispositivoRequest): Promise<DispositivoEsp32Dto> {
    return client
      .post<DispositivoEsp32Dto>('/devices', payload)
      .then((response) => response.data);
  },

  toggleActive(id: string): Promise<DispositivoEsp32Dto> {
    return client
      .patch<DispositivoEsp32Dto>(`/devices/${encodeURIComponent(id)}/toggle-active`)
      .then((response) => response.data);
  },

  getTelemetryHistory(
    params: ParametrosHistorialTelemetria = {},
  ): Promise<LecturaTelemetricaDto[]> {
    return client
      .get<LecturaTelemetricaDto[]>(`/telemetry/history${query(params)}`)
      .then((response) => response.data);
  },

  getLatestBySector(): Promise<SectorTelemetrySummaryDto[]> {
    return client
      .get<SectorTelemetrySummaryDto[]>('/telemetry/latest-by-sector')
      .then((response) => response.data);
  },

  getThresholds(): Promise<ReglaUmbralSectorDto[]> {
    return client
      .get<ReglaUmbralSectorDto[]>('/thresholds')
      .then((response) => response.data);
  },

  updateThreshold(
    sectorId: string,
    payload: ActualizarUmbralRequest,
  ): Promise<ReglaUmbralSectorDto> {
    return client
      .put<ReglaUmbralSectorDto>(
        `/thresholds/${encodeURIComponent(sectorId)}`,
        payload,
      )
      .then((response) => response.data);
  },

  getAlerts(params: { deviceCode?: string; includeResolved?: boolean } = {}): Promise<DeviceAlert[]> {
    return client
      .get<DeviceAlert[]>(`/alerts${query({
        deviceCode: params.deviceCode,
        includeResolved:
          params.includeResolved === undefined
            ? undefined
            : String(params.includeResolved),
      })}`)
      .then((response) => response.data);
  },

  resolveAlert(alertId: string, payload: ResolveAlertRequest = {}): Promise<DeviceAlert> {
    return client
      .put<DeviceAlert>(
        `/alerts/${encodeURIComponent(alertId)}/resolve`,
        payload,
      )
      .then((response) => response.data);
  },
};

export const toUserMessage = (error: unknown): string =>
  error instanceof IotApiError
    ? error.message
    : error instanceof Error && error.message
      ? error.message
      : 'Ocurrió un error inesperado. Intenta nuevamente.';

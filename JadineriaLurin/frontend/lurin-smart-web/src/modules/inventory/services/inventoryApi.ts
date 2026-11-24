import type { AxiosError } from 'axios';
import { INVENTORY_API_BASE_URL, INVENTORY_API_PREFIX } from '../../../config/api';
import { createHttpClient } from '../../../lib/httpClient';
import type {
  Categoria,
  CatalogItem,
  CreateLotePayload,
  CreateMermaPayload,
  EspecieVegetal,
  InventoryDashboard,
  LoteCultivo,
  ProductoInsumo,
  RegistroMerma,
  RestockPayload,
  UpdateLotePayload,
} from '../types/inventory.types';

export class InventoryApiError extends Error {
  constructor(
    readonly status: number,
    readonly title: string,
    message: string,
  ) {
    super(message);
    this.name = 'InventoryApiError';
  }
}

interface ProblemPayload {
  status?: number;
  title?: string;
  detail?: string;
  message?: string;
}

const client = createHttpClient({
  baseURL: `${INVENTORY_API_BASE_URL}${INVENTORY_API_PREFIX}`,
  timeout: 15000,
});

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ProblemPayload>) => {
    if (!error.response) {
      return Promise.reject(
        new InventoryApiError(0, 'Sin conexión', 'No se pudo contactar con ms-inventory.'),
      );
    }

    const payload = error.response.data;
    return Promise.reject(
      new InventoryApiError(
        error.response.status,
        payload?.title ?? 'Error de inventario',
        payload?.detail ?? payload?.message ?? 'La operación no pudo completarse.',
      ),
    );
  },
);

function query(params: Record<string, string | number | boolean | undefined>): string {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== '' && value !== null) {
      search.set(key, String(value));
    }
  });
  const result = search.toString();
  return result ? `?${result}` : '';
}

export const inventoryApi = {
  getCatalog(params: { search?: string; categoriaId?: string; tipo?: string } = {}): Promise<CatalogItem[]> {
    return client.get<CatalogItem[]>(`/catalog${query(params)}`).then((r) => r.data);
  },

  getCategories(): Promise<Categoria[]> {
    return client.get<Categoria[]>('/categories').then((r) => r.data);
  },

  getSpecies(params: { search?: string; categoriaId?: string } = {}): Promise<EspecieVegetal[]> {
    return client.get<EspecieVegetal[]>(`/species${query(params)}`).then((r) => r.data);
  },

  getLots(params: {
    especieId?: string;
    estado?: string;
    sector?: string;
    proximosAVencerDias?: number;
  } = {}): Promise<LoteCultivo[]> {
    return client.get<LoteCultivo[]>(`/lots${query(params)}`).then((r) => r.data);
  },

  createLot(payload: CreateLotePayload): Promise<LoteCultivo> {
    return client.post<LoteCultivo>('/lots', payload).then((r) => r.data);
  },

  updateLot(id: string, payload: UpdateLotePayload): Promise<LoteCultivo> {
    return client.patch<LoteCultivo>(`/lots/${id}/status-location`, payload).then((r) => r.data);
  },

  createLoss(payload: CreateMermaPayload): Promise<RegistroMerma> {
    const form = new FormData();
    form.set('loteId', payload.loteId);
    form.set('cantidadAfectada', String(payload.cantidadAfectada));
    form.set('causa', payload.causa);
    if (payload.observaciones) {
      form.set('observaciones', payload.observaciones);
    }
    form.set('evidenciaFoto', payload.evidenciaFoto);

    return client
      .post<RegistroMerma>('/losses', form, {
        headers: { 'Content-Type': 'multipart/form-data' },
        timeout: 40000,
      })
      .then((r) => r.data);
  },

  getLosses(params: {
    loteId?: string;
    causa?: string;
    fechaInicio?: string;
    fechaFin?: string;
  } = {}): Promise<RegistroMerma[]> {
    return client.get<RegistroMerma[]>(`/losses${query(params)}`).then((r) => r.data);
  },

  getSupplies(params: { tipoInsumo?: string; soloBajoStock?: boolean } = {}): Promise<ProductoInsumo[]> {
    return client.get<ProductoInsumo[]>(`/supplies${query(params)}`).then((r) => r.data);
  },

  restockSupply(id: string, payload: RestockPayload): Promise<ProductoInsumo> {
    return client.patch<ProductoInsumo>(`/supplies/${id}/restock`, payload).then((r) => r.data);
  },

  getDashboard(): Promise<InventoryDashboard> {
    return client.get<InventoryDashboard>('/dashboard').then((r) => r.data);
  },
};

export function inventoryErrorMessage(error: unknown): string {
  if (error instanceof InventoryApiError) {
    return error.message;
  }
  if (error instanceof Error && error.message) {
    return error.message;
  }
  return 'Ocurrió un error inesperado. Intenta nuevamente.';
}

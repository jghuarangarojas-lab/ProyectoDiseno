import type { AxiosError } from 'axios';
import { SERVICES_API_BASE_URL } from '../config/api';
import { createHttpClient } from '../lib/httpClient';
import type {
  AppointmentFilters,
  ArchivoTecnico,
  CitaCalendario,
  Contrato,
  CreateCitaRequest,
  CreateProyectoRequest,
  CuotaPago,
  ProyectoDetail,
  ProyectoSummary,
  ServicioCatalogo,
  SetInstallmentsRequest,
  SignContractRequest,
  TipoArchivo,
  UpdateCitaStatusRequest,
  UpdateProposalRequest,
} from '../types/services.types';

export class ServicesApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
  ) {
    super(message);
    this.name = 'ServicesApiError';
  }
}

interface ErrorPayload {
  status?: number;
  code?: string;
  title?: string;
  detail?: string;
  message?: string;
}

const client = createHttpClient({
  baseURL: SERVICES_API_BASE_URL,
  timeout: 20000,
  headers: { 'Content-Type': 'application/json' },
});

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ErrorPayload>) => {
    if (!error.response) {
      return Promise.reject(
        new ServicesApiError(
          0,
          'NETWORK_ERROR',
          'No se pudo conectar con el módulo de servicios. Verifica que ms-services y el API Gateway estén disponibles.',
        ),
      );
    }

    const payload = error.response.data;

    return Promise.reject(
      new ServicesApiError(
        error.response.status,
        payload?.code ?? 'HTTP_ERROR',
        payload?.detail ??
          payload?.message ??
          payload?.title ??
          'El módulo de servicios devolvió una respuesta inesperada.',
      ),
    );
  },
);

export function resolveServiceFileUrl(urlArchivo: string): string {
  if (/^https?:\/\//i.test(urlArchivo)) return urlArchivo;

  try {
    return new URL(urlArchivo, new URL(SERVICES_API_BASE_URL).origin).toString();
  } catch {
    return urlArchivo;
  }
}

export const servicesApi = {
  listCatalog(): Promise<ServicioCatalogo[]> {
    return client.get<ServicioCatalogo[]>('/catalog').then((r) => r.data);
  },

  listProjects(params: { estado?: string; clienteId?: string } = {}): Promise<ProyectoSummary[]> {
    const query = new URLSearchParams();
    if (params.estado) query.set('estado', params.estado);
    if (params.clienteId) query.set('clienteId', params.clienteId);
    const search = query.toString();
    return client
      .get<ProyectoSummary[]>(`/projects${search ? `?${search}` : ''}`)
      .then((r) => r.data);
  },

  getProject(id: string): Promise<ProyectoDetail> {
    return client.get<ProyectoDetail>(`/projects/${id}`).then((r) => r.data);
  },

  createProject(payload: CreateProyectoRequest): Promise<ProyectoDetail> {
    return client.post<ProyectoDetail>('/projects', payload).then((r) => r.data);
  },

  updateProposal(id: string, payload: UpdateProposalRequest): Promise<ProyectoDetail> {
    return client.patch<ProyectoDetail>(`/projects/${id}/proposal`, payload).then((r) => r.data);
  },

  approveDesign(id: string, comentariosCliente?: string | null): Promise<ProyectoDetail> {
    return client
      .post<ProyectoDetail>(`/projects/${id}/approve-design`, { comentariosCliente })
      .then((r) => r.data);
  },

  listFiles(projectId: string): Promise<ArchivoTecnico[]> {
    return client
      .get<ArchivoTecnico[]>(`/projects/${projectId}/files`)
      .then((r) => r.data);
  },

  uploadFile(
    projectId: string,
    file: File,
    tipoArchivo: TipoArchivo,
    version: string,
  ): Promise<ArchivoTecnico> {
    const form = new FormData();
    form.set('file', file);
    form.set('tipoArchivo', tipoArchivo);
    form.set('version', version);

    return client
      .post<ArchivoTecnico>(`/projects/${projectId}/files`, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
        timeout: 60000,
      })
      .then((r) => r.data);
  },

  getContractPdf(projectId: string): Promise<Blob> {
    return client
      .get<Blob>(`/projects/${projectId}/contract/pdf`, { responseType: 'blob' })
      .then((r) => r.data);
  },

  setInstallments(projectId: string, payload: SetInstallmentsRequest): Promise<CuotaPago[]> {
    return client
      .post<CuotaPago[]>(`/projects/${projectId}/installments`, payload)
      .then((r) => r.data);
  },

  payInstallment(cuotaId: string): Promise<CuotaPago> {
    return client
      .patch<CuotaPago>(`/installments/${cuotaId}/pay`, {})
      .then((r) => r.data);
  },

  signContract(projectId: string, payload: SignContractRequest): Promise<Contrato> {
    return client
      .post<Contrato>(`/projects/${projectId}/contract/sign`, payload)
      .then((r) => r.data);
  },

  listAppointments(filters: AppointmentFilters = {}): Promise<CitaCalendario[]> {
    const query = new URLSearchParams();
    if (filters.start) query.set('start', filters.start);
    if (filters.end) query.set('end', filters.end);
    if (filters.jardineroId) query.set('jardineroId', filters.jardineroId);
    if (filters.tipoServicio) query.set('tipoServicio', filters.tipoServicio);
    if (filters.estadoPago) query.set('estadoPago', filters.estadoPago);
    const search = query.toString();
    return client
      .get<CitaCalendario[]>(`/appointments${search ? `?${search}` : ''}`)
      .then((r) => r.data);
  },

  createAppointment(payload: CreateCitaRequest): Promise<CitaCalendario> {
    return client.post<CitaCalendario>('/appointments', payload).then((r) => r.data);
  },

  updateAppointmentStatus(
    id: string,
    payload: UpdateCitaStatusRequest,
  ): Promise<CitaCalendario> {
    return client
      .patch<CitaCalendario>(`/appointments/${id}/status`, payload)
      .then((r) => r.data);
  },
};

export const toServicesUserMessage = (error: unknown): string =>
  error instanceof ServicesApiError
    ? error.message
    : error instanceof Error && error.message
      ? error.message
      : 'Ocurrió un error inesperado. Intenta nuevamente.';

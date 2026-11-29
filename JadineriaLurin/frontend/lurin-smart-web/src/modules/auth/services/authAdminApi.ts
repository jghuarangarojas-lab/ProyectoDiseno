import type { AxiosError } from 'axios';
import { AUTH_API_BASE_URL } from '../../../config/api';
import { createHttpClient } from '../../../lib/httpClient';
import type {
  CreateUsuarioPayload,
  Permiso,
  RolDetail,
  SesionAuditoria,
  UpdateRolePermissionsPayload,
  UpdateUsuarioPayload,
  UpdateUserStatusPayload,
  UpdateUsuarioPermisosPayload,
  UserLookup,
  UsuarioPermisosDetalle,
  UsuarioSummary,
} from '../types/authAdmin.types';

export class AuthAdminApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = 'AuthAdminApiError';
  }
}

interface ErrorPayload {
  error?: string;
  title?: string;
  detail?: string;
  message?: string;
}

const client = createHttpClient({
  baseURL: AUTH_API_BASE_URL,
  timeout: 15000,
});

client.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ErrorPayload>) => {
    const payload = error.response?.data;
    const message = payload?.error ?? payload?.detail ?? payload?.message ?? payload?.title;

    return Promise.reject(
      new AuthAdminApiError(
        error.response?.status ?? 0,
        message ?? 'No se pudo contactar con ms-auth.',
      ),
    );
  },
);

function query(params: Record<string, string | number | boolean | undefined>): string {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== '') {
      search.set(key, String(value));
    }
  });
  const result = search.toString();
  return result ? `?${result}` : '';
}

function messageOf(error: unknown, fallback: string): string {
  return error instanceof AuthAdminApiError ? error.message : fallback;
}

export { messageOf as authAdminErrorMessage };

export const authAdminApi = {
  listUsers(
    params: { search?: string; rol?: string; estado?: string } = {},
  ): Promise<UsuarioSummary[]> {
    return client.get<UsuarioSummary[]>(`/api/auth/users${query(params)}`).then((r) => r.data);
  },

  getUsersByRole(roleCode: string): Promise<UserLookup[]> {
    return client
      .get<UserLookup[]>(`/api/auth/users/by-role/${encodeURIComponent(roleCode)}`)
      .then((r) => r.data);
  },

  createUser(payload: CreateUsuarioPayload): Promise<void> {
    return client.post('/api/auth/users', payload).then(() => undefined);
  },

  updateUser(id: string, payload: UpdateUsuarioPayload): Promise<void> {
    return client.put(`/api/auth/users/${encodeURIComponent(id)}`, payload).then(() => undefined);
  },

  updateUserStatus(id: string, payload: UpdateUserStatusPayload): Promise<void> {
    return client
      .patch(`/api/auth/users/${encodeURIComponent(id)}/status`, payload)
      .then(() => undefined);
  },

  deleteUser(id: string): Promise<void> {
    return client.delete(`/api/auth/users/${encodeURIComponent(id)}`).then(() => undefined);
  },

  sendPasswordRecovery(id: string): Promise<void> {
    return client
      .post(`/api/auth/users/${encodeURIComponent(id)}/recover-password`)
      .then(() => undefined);
  },

  getUserPermissions(id: string): Promise<UsuarioPermisosDetalle> {
    return client
      .get<UsuarioPermisosDetalle>(`/api/auth/users/${encodeURIComponent(id)}/permissions`)
      .then((r) => r.data);
  },

  updateUserPermissions(id: string, payload: UpdateUsuarioPermisosPayload): Promise<void> {
    return client
      .put(`/api/auth/users/${encodeURIComponent(id)}/permissions`, payload)
      .then(() => undefined);
  },

  getRoles(): Promise<RolDetail[]> {
    return client.get<RolDetail[]>('/api/auth/roles').then((r) => r.data);
  },

  getPermissionsCatalog(): Promise<Permiso[]> {
    return client.get<Permiso[]>('/api/auth/roles/permissions-catalog').then((r) => r.data);
  },

  updateRolePermissions(id: string, payload: UpdateRolePermissionsPayload): Promise<void> {
    return client
      .put(`/api/auth/roles/${encodeURIComponent(id)}/permissions`, payload)
      .then(() => undefined);
  },

  getAuditLogs(
    params: {
      usuarioId?: string;
      exitoso?: boolean;
      fechaInicio?: string;
      fechaFin?: string;
    } = {},
  ): Promise<SesionAuditoria[]> {
    return client
      .get<SesionAuditoria[]>(`/api/auth/audit-logs${query(params)}`)
      .then((r) => r.data);
  },

  revokeAuditLog(id: string): Promise<void> {
    return client
      .patch(`/api/auth/audit-logs/${encodeURIComponent(id)}/revoke`)
      .then(() => undefined);
  },
};

import axios, {
  type AxiosError,
  type AxiosInstance,
  type AxiosRequestConfig,
  type InternalAxiosRequestConfig,
} from 'axios';
import { authStorage } from './authStorage';

/**
 * Endpoint de autenticación: un 401 aquí significa credenciales inválidas,
 * no una sesión expirada, por lo que NO debe provocar logout ni redirección.
 */
const AUTH_PUBLIC_PATHS = [
  '/api/auth/login',
  '/api/auth/forgot-password',
  '/api/auth/reset-password',
];

export function isAuthEndpoint(url?: string): boolean {
  const target = url ?? '';
  return AUTH_PUBLIC_PATHS.some((path) => target.includes(path));
}

/**
 * Logout forzado: borra el JWT almacenado y redirige al Login.
 * Usado por el interceptor de Axios, por fetch y por el control de inactividad.
 */
export function forceLogoutAndRedirect(): void {
  authStorage.clear();

  if (!window.location.pathname.startsWith('/login')) {
    window.location.replace(`${window.location.origin}/login`);
  }
}

/**
 * Detecta la respuesta que emite ms-auth cuando el token sigue siendo válido
 * criptográficamente pero su sesión fue revocada o el usuario fue eliminado.
 * No basta con mirar el 403: un 403 normal (sin permiso) no debe cerrar sesión.
 */
function isRevokedSessionError(error: AxiosError): boolean {
  if (error.response?.status !== 403) return false;

  const payload = error.response.data;
  if (typeof payload === 'string') {
    return payload.includes('TOKEN_REVOKED');
  }

  return (
    typeof payload === 'object' &&
    payload !== null &&
    (payload as { code?: string }).code === 'TOKEN_REVOKED'
  );
}

/**
 * Inyecta `Authorization: Bearer <token>` en TODAS las peticiones del instance
 * y fuerza el logout ante un 401 o una sesión revocada (403 TOKEN_REVOKED).
 */
export function attachAuthInterceptors(instance: AxiosInstance): AxiosInstance {
  instance.interceptors.request.use((config: InternalAxiosRequestConfig) => {
    const token = authStorage.getToken();
    if (token) {
      config.headers.set('Authorization', `Bearer ${token}`);
    }
    return config;
  });

  instance.interceptors.response.use(
    (response) => response,
    (error: AxiosError) => {
      // Los endpoints públicos de auth devuelven 401 por credenciales inválidas:
      // eso no significa que una sesión existente haya expirado.
      if (
        !isAuthEndpoint(error.config?.url) &&
        (error.response?.status === 401 || isRevokedSessionError(error))
      ) {
        forceLogoutAndRedirect();
      }
      return Promise.reject(error);
    },
  );

  return instance;
}

/**
 * Crea un cliente Axios con los interceptores globales de autenticación ya aplicados.
 * Todos los microservicios deben obtener su cliente a través de esta fábrica.
 */
export function createHttpClient(config?: AxiosRequestConfig): AxiosInstance {
  return attachAuthInterceptors(axios.create(config));
}

/** Cliente genérico sin baseURL (las rutas relativas se resuelven con config por servicio). */
export const httpClient = createHttpClient();

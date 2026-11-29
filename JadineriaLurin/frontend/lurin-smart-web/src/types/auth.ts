export type UserRole =
  | 'ADMIN'
  | 'CASHIER'
  | 'BOTANIST'
  | 'GARDENER'
  | 'DRIVER'
  | 'WAREHOUSE'
  | 'DELIVERY';

export interface AuthUser {
  id: string;
  username: string;
  nombreCompleto: string;
  email: string;
  roles: UserRole[];
  permisos: string[];
  /** Rol principal, conservado para la navegación legacy del sidebar. */
  role: UserRole;
  expiresAt: string;
  expiresAtUtc: string;
}

export interface LoginRequest {
  usernameOrEmail: string;
  /** Alias legacy. */
  username?: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: {
    id: string;
    username: string;
    nombreCompleto: string;
    email: string;
    roles: UserRole[];
    permisos: string[];
  };
  /** Campos legacy tolerados por el backend por compatibilidad. */
  token?: string;
  username?: string;
  email?: string;
  role?: UserRole;
  expiresAtUtc?: string;
}

/** Respuesta real de GET /api/auth/me (el backend no devuelve la expiración del token). */
export interface UserProfileResponse {
  id: string;
  username: string;
  nombreCompleto: string;
  email: string;
  roles: UserRole[];
  permisos: string[];
  telefono: string | null;
  estado: string;
}

export interface UpdateOwnProfileRequest {
  nombreCompleto: string;
  email: string;
  telefono?: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  token: string;
  newPassword: string;
}

export interface UsuarioSummary {
  id: string;
  username: string;
  nombreCompleto: string;
  email: string;
  telefono: string | null;
  estado: string;
  roles: string[];
  intentosFallidos: number;
  createdAt: string;
}

export interface UserLookup {
  id: string;
  nombreCompleto: string;
  email: string;
  telefono: string | null;
}

export interface CreateUsuarioPayload {
  username: string;
  nombreCompleto: string;
  email: string;
  telefono?: string;
  password: string;
  rolesIds: string[];
}

export interface UpdateUsuarioPayload {
  nombreCompleto: string;
  email: string;
  telefono?: string;
  rolesIds: string[];
}

export interface UpdateUserStatusPayload {
  estado: 'Activo' | 'Inactivo' | 'Bloqueado';
}

export interface UsuarioPermisoItem {
  permisoId: string;
  tipo: 'Grant' | 'Deny';
}

export interface UpdateUsuarioPermisosPayload {
  items: UsuarioPermisoItem[];
}

export interface UsuarioPermisoDetalle {
  permisoId: string;
  codigoPermiso: string;
  modulo: string;
  tipo: string;
}

export interface UsuarioPermisosDetalle {
  usuarioId: string;
  roles: string[];
  permisosRol: Permiso[];
  ajustes: UsuarioPermisoDetalle[];
  permisosEfectivos: string[];
}

export interface Permiso {
  id: string;
  codigoPermiso: string;
  modulo: string;
  descripcion: string;
}

export interface RolDetail {
  id: string;
  codigo: string;
  nombre: string;
  descripcion: string;
  permisos: Permiso[];
}

export interface UpdateRolePermissionsPayload {
  permisosIds: string[];
}

export interface SesionAuditoria {
  id: string;
  usuarioId: string | null;
  usernameIntentado: string;
  fechaInicio: string;
  fechaExpiracion: string | null;
  direccionIp: string;
  userAgent: string;
  tokenJwtId: string | null;
  exitoso: boolean;
  motivoFallo: string | null;
  revocado: boolean;
}

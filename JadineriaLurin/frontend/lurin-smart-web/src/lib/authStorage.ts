import type { AuthUser } from '../types/auth';

const TOKEN_KEY = 'lurin_auth_token';
const USER_KEY = 'lurin_auth_user';

function readJson<T>(key: string): T | null {
  try {
    const raw = window.localStorage.getItem(key);
    return raw ? (JSON.parse(raw) as T) : null;
  } catch {
    window.localStorage.removeItem(key);
    return null;
  }
}

/** Normaliza sesiones guardadas con el contrato legacy antes de usarlas. */
function normalizeUser(raw: Partial<AuthUser> & { role?: AuthUser['role']; expiresAtUtc?: string }): AuthUser | null {
  const roles = raw.roles?.length ? raw.roles : raw.role ? [raw.role] : [];
  const expiresAt = raw.expiresAt ?? raw.expiresAtUtc;
  const username = raw.username;

  if (!username || !expiresAt || roles.length === 0) {
    return null;
  }

  return {
    id: raw.id ?? '',
    username,
    nombreCompleto: raw.nombreCompleto ?? username,
    email: raw.email ?? '',
    roles,
    permisos: raw.permisos ?? [],
    role: raw.role ?? roles[0],
    expiresAt,
    expiresAtUtc: expiresAt,
  };
}

export const authStorage = {
  getToken(): string | null {
    return window.localStorage.getItem(TOKEN_KEY);
  },

  getUser(): AuthUser | null {
    const user = normalizeUser(readJson<Partial<AuthUser>>(USER_KEY) ?? {});
    if (!user) {
      return null;
    }

    if (new Date(user.expiresAt).getTime() <= Date.now()) {
      authStorage.clear();
      return null;
    }

    return user;
  },

  save(token: string, user: AuthUser): void {
    window.localStorage.setItem(TOKEN_KEY, token);
    window.localStorage.setItem(USER_KEY, JSON.stringify(user));
  },

  clear(): void {
    window.localStorage.removeItem(TOKEN_KEY);
    window.localStorage.removeItem(USER_KEY);
  },
};

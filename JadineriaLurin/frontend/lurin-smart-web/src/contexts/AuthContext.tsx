import React, { createContext, useCallback, useContext, useMemo, useState } from 'react';
import { authStorage } from '../lib/authStorage';
import { authService } from '../services/auth.service';
import type { AuthUser, LoginRequest, UserRole } from '../types/auth';

interface AuthContextType {
  user: AuthUser | null;
  isAuthenticated: boolean;
  login: (request: LoginRequest) => Promise<AuthUser>;
  logout: () => Promise<void>;
  refreshProfile: () => Promise<void>;
  hasRole: (...roles: UserRole[]) => boolean;
  hasPermission: (...permissions: string[]) => boolean;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<AuthUser | null>(() => authStorage.getUser());

  const login = useCallback(async (request: LoginRequest): Promise<AuthUser> => {
    const response = await authService.login(request);
    const profile = response.user;

    const roles = (profile?.roles?.length ? profile.roles : response.role ? [response.role] : []) as UserRole[];
    const expiresAt = response.expiresAt ?? response.expiresAtUtc ?? new Date().toISOString();

    const session: AuthUser = {
      id: profile?.id ?? '',
      username: profile?.username ?? response.username ?? request.usernameOrEmail ?? request.username ?? '',
      nombreCompleto: profile?.nombreCompleto ?? profile?.username ?? response.username ?? 'Usuario',
      email: profile?.email ?? response.email ?? '',
      roles,
      permisos: profile?.permisos ?? [],
      role: roles[0] ?? 'CASHIER',
      expiresAt,
      expiresAtUtc: expiresAt,
    };

    authStorage.save(response.accessToken ?? response.token ?? '', session);
    setUser(session);
    return session;
  }, []);

  const logout = useCallback(async (): Promise<void> => {
    try {
      await authService.logout();
    } catch {
      // La revocación remota es best-effort: la sesión local siempre se limpia.
    } finally {
      authStorage.clear();
      setUser(null);
    }
  }, []);

  const refreshProfile = useCallback(async (): Promise<void> => {
    try {
      const profile = await authService.me();
      const currentSession = authStorage.getUser();
      const expiresAt = currentSession?.expiresAt
        ?? new Date(Date.now() + 8 * 60 * 60 * 1000).toISOString();
      const roles = profile.roles?.length ? profile.roles : [];
      const session: AuthUser = {
        id: profile.id,
        username: profile.username,
        nombreCompleto: profile.nombreCompleto,
        email: profile.email,
        roles,
        permisos: profile.permisos ?? [],
        role: roles[0] ?? currentSession?.role ?? 'CASHIER',
        expiresAt,
        expiresAtUtc: expiresAt,
      };
      authStorage.save(authStorage.getToken() ?? '', session);
      setUser(session);
    } catch {
      // Se conserva la sesión local si no se puede refrescar el perfil.
    }
  }, []);

  const hasRole = useCallback(
    (...roles: UserRole[]) => {
      if (!user) return false;
      if (roles.length === 0) return true;
      return roles.some((role) => user.roles.includes(role) || user.role === role);
    },
    [user],
  );

  const hasPermission = useCallback(
    (...permissions: string[]) => {
      if (!user) return false;
      if (permissions.length === 0) return true;
      return permissions.some((permission) => user.permisos.includes(permission));
    },
    [user],
  );

  const value = useMemo<AuthContextType>(
    () => ({
      user,
      isAuthenticated: user !== null,
      login,
      logout,
      refreshProfile,
      hasRole,
      hasPermission,
    }),
    [user, login, logout, refreshProfile, hasRole, hasPermission],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};

export function useAuth(): AuthContextType {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth debe usarse dentro de <AuthProvider>');
  }
  return context;
}

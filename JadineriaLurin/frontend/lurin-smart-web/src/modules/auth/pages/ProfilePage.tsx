import React, { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../../../components/common/Button';
import { useAuth } from '../../../contexts/AuthContext';
import { authService } from '../../../services/auth.service';
import type { UserProfileResponse } from '../../../types/auth';
import { Field, inputClass, PageHeader, StatusPill, toneForEstado } from '../components/AuthUI';

export const ProfilePage: React.FC = () => {
  const { user } = useAuth();
  const [profile, setProfile] = useState<UserProfileResponse | null>(null);
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    authService
      .me()
      .then(setProfile)
      .catch(() => {
        toast.error('No se pudo cargar el perfil desde ms-auth.');
      });
  }, []);

  const display: UserProfileResponse | null = profile
    ?? (user
      ? {
          id: user.id,
          username: user.username,
          nombreCompleto: user.nombreCompleto,
          email: user.email,
          roles: user.roles,
          permisos: user.permisos,
          telefono: null,
          estado: 'Activo',
        }
      : null);

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (newPassword.length < 8) {
      toast.error('La nueva contraseña debe tener al menos 8 caracteres.');
      return;
    }
    if (newPassword !== confirmPassword) {
      toast.error('La confirmación de contraseña no coincide.');
      return;
    }

    setSaving(true);
    try {
      await authService.changePassword({ currentPassword, newPassword });
      toast.success('Contraseña actualizada correctamente.');
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    } catch (error) {
      const detail =
        (error as { response?: { data?: { error?: string } } })?.response?.data?.error;
      toast.error(detail ?? 'No se pudo actualizar la contraseña.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <PageHeader
        title="Mi perfil"
        subtitle="Consulta tu identidad, roles y permisos, y actualiza tu contraseña."
      />

      <div className="grid gap-6 p-4 sm:p-8 lg:grid-cols-2">
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <h2 className="text-base font-semibold text-slate-900">Datos de la cuenta</h2>
          {!display ? (
            <p className="mt-4 text-sm text-slate-500">Cargando perfil…</p>
          ) : (
            <dl className="mt-4 space-y-4 text-sm">
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">Nombre</dt>
                <dd className="mt-1 font-medium text-slate-900">{display.nombreCompleto}</dd>
              </div>
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">Username</dt>
                <dd className="mt-1 text-slate-700">{display.username}</dd>
              </div>
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">Correo</dt>
                <dd className="mt-1 text-slate-700">{display.email}</dd>
              </div>
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">Teléfono</dt>
                <dd className="mt-1 text-slate-700">{display.telefono ?? 'No registrado'}</dd>
              </div>
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">Estado</dt>
                <dd className="mt-1">
                  <StatusPill tone={toneForEstado(display.estado)}>{display.estado}</StatusPill>
                </dd>
              </div>
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">Roles</dt>
                <dd className="mt-1 flex flex-wrap gap-1">
                  {display.roles.map((role) => (
                    <span
                      key={role}
                      className="rounded bg-emerald-50 px-2 py-0.5 text-xs font-semibold text-emerald-700"
                    >
                      {role}
                    </span>
                  ))}
                </dd>
              </div>
              <div>
                <dt className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                  Permisos ({display.permisos.length})
                </dt>
                <dd className="mt-1 flex flex-wrap gap-1">
                  {display.permisos.length === 0 ? (
                    <span className="text-slate-400">Sin permisos asignados</span>
                  ) : (
                    display.permisos.map((permission) => (
                      <span
                        key={permission}
                        className="rounded bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-600"
                      >
                        {permission}
                      </span>
                    ))
                  )}
                </dd>
              </div>
            </dl>
          )}
        </section>

        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <h2 className="text-base font-semibold text-slate-900">Cambiar contraseña</h2>
          <p className="mt-1 text-sm text-slate-500">
            La nueva contraseña debe tener al menos 8 caracteres.
          </p>

          <form onSubmit={handleSubmit} className="mt-5 space-y-4">
            <Field label="Contraseña actual">
              <input
                type="password"
                autoComplete="current-password"
                className={inputClass}
                value={currentPassword}
                onChange={(event) => setCurrentPassword(event.target.value)}
                required
              />
            </Field>
            <Field label="Nueva contraseña">
              <input
                type="password"
                autoComplete="new-password"
                className={inputClass}
                value={newPassword}
                onChange={(event) => setNewPassword(event.target.value)}
                required
                minLength={8}
              />
            </Field>
            <Field label="Confirmar nueva contraseña">
              <input
                type="password"
                autoComplete="new-password"
                className={inputClass}
                value={confirmPassword}
                onChange={(event) => setConfirmPassword(event.target.value)}
                required
                minLength={8}
              />
            </Field>
            <Button type="submit" disabled={saving}>
              {saving ? 'Actualizando…' : 'Actualizar contraseña'}
            </Button>
          </form>
        </section>
      </div>
    </>
  );
};

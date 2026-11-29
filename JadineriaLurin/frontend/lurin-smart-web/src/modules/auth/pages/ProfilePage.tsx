import React, { useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../../../components/common/Button';
import { useAuth } from '../../../contexts/AuthContext';
import { authService } from '../../../services/auth.service';
import type { UserProfileResponse } from '../../../types/auth';
import { Field, inputClass, PageHeader, StatusPill, toneForEstado } from '../components/AuthUI';

interface ProfileForm {
  nombreCompleto: string;
  email: string;
  telefono: string;
}

function errorMessage(error: unknown, fallback: string): string {
  const detail =
    (error as { response?: { data?: { error?: string; detail?: string } } })?.response?.data;
  return detail?.error ?? detail?.detail ?? fallback;
}

export const ProfilePage: React.FC = () => {
  const { user, refreshProfile } = useAuth();
  const [profile, setProfile] = useState<UserProfileResponse | null>(null);
  const [form, setForm] = useState<ProfileForm>({
    nombreCompleto: '',
    email: '',
    telefono: '',
  });
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [savingProfile, setSavingProfile] = useState(false);
  const [savingPassword, setSavingPassword] = useState(false);

  useEffect(() => {
    authService
      .me()
      .then((data) => {
        setProfile(data);
        setForm({
          nombreCompleto: data.nombreCompleto,
          email: data.email,
          telefono: data.telefono ?? '',
        });
      })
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

  const handleProfileSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!form.nombreCompleto.trim() || !form.email.trim()) {
      toast.error('Completa el nombre y el correo.');
      return;
    }

    setSavingProfile(true);
    try {
      const updated = await authService.updateMyProfile({
        nombreCompleto: form.nombreCompleto.trim(),
        email: form.email.trim(),
        telefono: form.telefono.trim() || undefined,
      });
      setProfile(updated);
      await refreshProfile();
      toast.success('Datos del perfil actualizados.');
    } catch (error) {
      toast.error(errorMessage(error, 'No se pudo actualizar el perfil.'));
    } finally {
      setSavingProfile(false);
    }
  };

  const handlePasswordSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (newPassword.length < 8) {
      toast.error('La nueva contraseña debe tener al menos 8 caracteres.');
      return;
    }
    if (newPassword !== confirmPassword) {
      toast.error('La confirmación de contraseña no coincide.');
      return;
    }

    setSavingPassword(true);
    try {
      await authService.changePassword({ currentPassword, newPassword });
      toast.success('Contraseña actualizada correctamente.');
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    } catch (error) {
      toast.error(errorMessage(error, 'No se pudo actualizar la contraseña.'));
    } finally {
      setSavingPassword(false);
    }
  };

  return (
    <>
      <PageHeader
        title="Mi perfil"
        subtitle="Actualiza tus datos personales y consulta los roles y permisos de tu cuenta."
      />

      <div className="grid gap-6 p-4 sm:p-8 lg:grid-cols-2">
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <h2 className="text-base font-semibold text-slate-900">Datos de la cuenta</h2>
          <p className="mt-1 text-xs text-slate-500">
            Puedes editar tu nombre, correo y teléfono. Tu usuario, rol y estado los administra un
            administrador.
          </p>

          {!display ? (
            <p className="mt-4 text-sm text-slate-500">Cargando perfil…</p>
          ) : (
            <form onSubmit={handleProfileSubmit} className="mt-5 space-y-4">
              <Field label="Nombre completo">
                <input
                  className={inputClass}
                  value={form.nombreCompleto}
                  onChange={(event) =>
                    setForm({ ...form, nombreCompleto: event.target.value })
                  }
                  required
                />
              </Field>

              <Field label="Correo electrónico">
                <input
                  type="email"
                  className={inputClass}
                  value={form.email}
                  onChange={(event) => setForm({ ...form, email: event.target.value })}
                  required
                />
              </Field>

              <Field label="Teléfono">
                <input
                  className={inputClass}
                  value={form.telefono}
                  onChange={(event) => setForm({ ...form, telefono: event.target.value })}
                  placeholder="Opcional"
                />
              </Field>

              <div className="grid gap-4 rounded-xl border border-slate-100 bg-slate-50 p-4 sm:grid-cols-2">
                <div>
                  <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Usuario</p>
                  <p className="mt-1 text-sm text-slate-700">{display.username}</p>
                </div>
                <div>
                  <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Estado</p>
                  <div className="mt-1">
                    <StatusPill tone={toneForEstado(display.estado)}>{display.estado}</StatusPill>
                  </div>
                </div>
                <div className="sm:col-span-2">
                  <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">Roles</p>
                  <div className="mt-1 flex flex-wrap gap-1">
                    {display.roles.map((role) => (
                      <span
                        key={role}
                        className="rounded bg-emerald-50 px-2 py-0.5 text-xs font-semibold text-emerald-700"
                      >
                        {role}
                      </span>
                    ))}
                  </div>
                </div>
                <div className="sm:col-span-2">
                  <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                    Permisos ({display.permisos.length})
                  </p>
                  <div className="mt-1 flex flex-wrap gap-1">
                    {display.permisos.length === 0 ? (
                      <span className="text-sm text-slate-400">Sin permisos asignados</span>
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
                  </div>
                </div>
              </div>

              <div className="flex justify-end border-t pt-4">
                <Button type="submit" disabled={savingProfile}>
                  {savingProfile ? 'Guardando…' : 'Guardar cambios'}
                </Button>
              </div>
            </form>
          )}
        </section>

        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <details className="group">
            <summary className="cursor-pointer list-none text-xs font-semibold uppercase tracking-wide text-slate-400 transition hover:text-slate-600">
              Opciones avanzadas
            </summary>

            <div className="mt-5">
              <h2 className="text-base font-semibold text-slate-900">Cambiar contraseña</h2>
              <p className="mt-1 text-sm text-slate-500">
                La nueva contraseña debe tener al menos 8 caracteres. Si la olvidaste, usa la
                recuperación desde el inicio de sesión.
              </p>

              <form onSubmit={handlePasswordSubmit} className="mt-5 space-y-4">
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
                <Button type="submit" disabled={savingPassword}>
                  {savingPassword ? 'Actualizando…' : 'Actualizar contraseña'}
                </Button>
              </form>
            </div>
          </details>
        </section>
      </div>
    </>
  );
};

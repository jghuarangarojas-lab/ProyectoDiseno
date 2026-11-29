import React, { useCallback, useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { useAuth } from '../../../contexts/AuthContext';
import { Button } from '../../../components/common/Button';
import { Modal } from '../../../components/common/Modal';
import { SearchInput } from '../../../components/common/SearchInput';
import {
  authAdminApi,
  authAdminErrorMessage,
} from '../services/authAdminApi';
import {
  EmptyState,
  Field,
  inputClass,
  PageHeader,
  StatusPill,
  toneForEstado,
} from '../components/AuthUI';
import type {
  CreateUsuarioPayload,
  Permiso,
  RolDetail,
  UpdateUsuarioPayload,
  UpdateUserStatusPayload,
  UpdateUsuarioPermisosPayload,
  UsuarioSummary,
} from '../types/authAdmin.types';

type PermissionMode = 'inherit' | 'grant' | 'deny';

interface PermissionSelection {
  permisoId: string;
  codigoPermiso: string;
  modulo: string;
  heredado: boolean;
  efectivo: boolean;
  modo: PermissionMode;
}

interface UserForm {
  username: string;
  nombreCompleto: string;
  email: string;
  telefono: string;
  password: string;
  rolesIds: string[];
}

const EMPTY_FORM: UserForm = {
  username: '',
  nombreCompleto: '',
  email: '',
  telefono: '',
  password: '',
  rolesIds: [],
};

export const UsersManagementPage: React.FC = () => {
  const { user: currentUser } = useAuth();
  const [users, setUsers] = useState<UsuarioSummary[]>([]);
  const [roles, setRoles] = useState<RolDetail[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [rol, setRol] = useState('');
  const [estado, setEstado] = useState('');
  const [isModalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<UsuarioSummary | null>(null);
  const [form, setForm] = useState<UserForm>(EMPTY_FORM);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState<UsuarioSummary | null>(null);
  const [deletingSaving, setDeletingSaving] = useState(false);
  const [recoveringId, setRecoveringId] = useState<string | null>(null);
  const [permissionsUser, setPermissionsUser] = useState<UsuarioSummary | null>(null);
  const [permissionItems, setPermissionItems] = useState<PermissionSelection[]>([]);
  const [permissionsLoading, setPermissionsLoading] = useState(false);
  const [permissionsSaving, setPermissionsSaving] = useState(false);

  const loadUsers = useCallback(async () => {
    try {
      const data = await authAdminApi.listUsers({
        search: search.trim() || undefined,
        rol: rol || undefined,
        estado: estado || undefined,
      });
      setUsers(data);
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo cargar la lista de usuarios.'));
    } finally {
      setLoading(false);
    }
  }, [search, rol, estado]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadUsers();
    }, 250);
    return () => window.clearTimeout(timer);
  }, [loadUsers]);

  useEffect(() => {
    authAdminApi
      .getRoles()
      .then(setRoles)
      .catch((error: unknown) => {
        toast.error(authAdminErrorMessage(error, 'No se pudo cargar el catálogo de roles.'));
      });
  }, []);

  const openCreate = () => {
    setEditing(null);
    // El usuario debe elegir el rol explícitamente: no asumimos ADMIN ni el primero.
    setForm(EMPTY_FORM);
    setModalOpen(true);
  };

  const openEdit = (user: UsuarioSummary) => {
    setEditing(user);
    setForm({
      username: user.username,
      nombreCompleto: user.nombreCompleto,
      email: user.email,
      telefono: user.telefono ?? '',
      password: '',
      rolesIds: roles
        .filter((role) => user.roles.includes(role.codigo))
        .map((role) => role.id),
    });
    setModalOpen(true);
  };

  const toggleRole = (roleId: string) => {
    setForm((previous) => ({
      ...previous,
      rolesIds: previous.rolesIds.includes(roleId)
        ? previous.rolesIds.filter((id) => id !== roleId)
        : [...previous.rolesIds, roleId],
    }));
  };

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!form.nombreCompleto.trim() || !form.email.trim()) {
      toast.error('Completa el nombre y el correo del usuario.');
      return;
    }
    if (!editing && form.password.length < 8) {
      toast.error('La contraseña inicial debe tener al menos 8 caracteres.');
      return;
    }
    if (form.rolesIds.length === 0) {
      toast.error('Selecciona al menos un rol.');
      return;
    }

    setSaving(true);
    try {
      if (editing) {
        const payload: UpdateUsuarioPayload = {
          nombreCompleto: form.nombreCompleto.trim(),
          email: form.email.trim(),
          telefono: form.telefono.trim() || undefined,
          rolesIds: form.rolesIds,
        };
        await authAdminApi.updateUser(editing.id, payload);
        toast.success('Usuario actualizado correctamente.');
      } else {
        const payload: CreateUsuarioPayload = {
          username: form.username.trim(),
          nombreCompleto: form.nombreCompleto.trim(),
          email: form.email.trim(),
          telefono: form.telefono.trim() || undefined,
          password: form.password,
          rolesIds: form.rolesIds,
        };
        await authAdminApi.createUser(payload);
        toast.success('Usuario creado correctamente.');
      }

      setModalOpen(false);
      await loadUsers();
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo guardar el usuario.'));
    } finally {
      setSaving(false);
    }
  };

  const handleStatus = async (user: UsuarioSummary, estadoNuevo: UpdateUserStatusPayload['estado']) => {
    if (user.estado === estadoNuevo) return;

    try {
      await authAdminApi.updateUserStatus(user.id, { estado: estadoNuevo });
      toast.success(`Estado de ${user.username} actualizado a ${estadoNuevo}.`);
      await loadUsers();
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo actualizar el estado.'));
    }
  };

  const handleRecover = async (user: UsuarioSummary) => {
    setRecoveringId(user.id);
    try {
      await authAdminApi.sendPasswordRecovery(user.id);
      toast.success(`Correo de recuperación enviado a ${user.email}. El enlace vence en 15 minutos.`);
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo enviar la recuperación.'));
    } finally {
      setRecoveringId(null);
    }
  };

  const handleDelete = async () => {
    if (!deleting) return;

    setDeletingSaving(true);
    try {
      await authAdminApi.deleteUser(deleting.id);
      toast.success(`Usuario ${deleting.username} eliminado correctamente.`);
      setDeleting(null);
      await loadUsers();
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo eliminar el usuario.'));
    } finally {
      setDeletingSaving(false);
    }
  };

  const openPermissions = async (user: UsuarioSummary) => {
    setPermissionsUser(user);
    setPermissionsLoading(true);
    try {
      const [detail, catalog] = await Promise.all([
        authAdminApi.getUserPermissions(user.id),
        authAdminApi.getPermissionsCatalog(),
      ]);

      const ajustes = new Map(detail.ajustes.map((item) => [item.permisoId, item.tipo]));
      const heredados = new Set(detail.permisosRol.map((item: Permiso) => item.id));
      const efectivos = new Set(detail.permisosEfectivos.map((code) => code.toLowerCase()));

      setPermissionItems(
        catalog.map((permission) => {
          const override = ajustes.get(permission.id);
          return {
            permisoId: permission.id,
            codigoPermiso: permission.codigoPermiso,
            modulo: permission.modulo,
            heredado: heredados.has(permission.id),
            efectivo: efectivos.has(permission.codigoPermiso.toLowerCase()),
            modo: override === 'Grant' || override === 'Deny'
              ? override.toLowerCase() as PermissionMode
              : 'inherit',
          };
        }),
      );
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo cargar los permisos del usuario.'));
      setPermissionItems([]);
    } finally {
      setPermissionsLoading(false);
    }
  };

  const savePermissions = async () => {
    if (!permissionsUser) return;

    const payload: UpdateUsuarioPermisosPayload = {
      items: permissionItems
        .filter((item) => item.modo !== 'inherit')
        .map((item) => ({
          permisoId: item.permisoId,
          tipo: item.modo === 'grant' ? 'Grant' : 'Deny',
        })),
    };

    setPermissionsSaving(true);
    try {
      await authAdminApi.updateUserPermissions(permissionsUser.id, payload);
      toast.success(
        `Permisos de ${permissionsUser.username} actualizados. El usuario debe volver a iniciar sesión.`,
      );
      setPermissionsUser(null);
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudieron guardar los permisos.'));
    } finally {
      setPermissionsSaving(false);
    }
  };

  return (
    <>
      <PageHeader
        title="Gestión de usuarios"
        subtitle="Administra identidades, roles, permisos concretos y estado de acceso de la plataforma."
        actions={<Button onClick={openCreate}>Nuevo usuario</Button>}
      />

      <div className="space-y-6 p-4 sm:p-8">
        <section className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:grid-cols-[2fr_1fr_1fr]">
          <SearchInput
            value={search}
            onChange={setSearch}
            placeholder="Buscar por usuario, nombre o correo"
          />
          <select
            value={rol}
            onChange={(event) => setRol(event.target.value)}
            className={inputClass}
            aria-label="Filtrar por rol"
          >
            <option value="">Todos los roles</option>
            {roles.map((role) => (
              <option key={role.id} value={role.codigo}>
                {role.codigo}
              </option>
            ))}
          </select>
          <select
            value={estado}
            onChange={(event) => setEstado(event.target.value)}
            className={inputClass}
            aria-label="Filtrar por estado"
          >
            <option value="">Todos los estados</option>
            <option value="Activo">Activo</option>
            <option value="Inactivo">Inactivo</option>
            <option value="Bloqueado">Bloqueado</option>
          </select>
        </section>

        <section className="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
          {loading ? (
            <p className="p-10 text-center text-sm text-slate-500">Cargando usuarios…</p>
          ) : users.length === 0 ? (
            <div className="p-4">
              <EmptyState
                title="No hay usuarios para mostrar"
                description="Ajusta los filtros o crea un nuevo usuario para comenzar."
              />
            </div>
          ) : (
            <table className="w-full min-w-[1080px] text-sm">
              <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                <tr>
                  <th className="px-4 py-3 text-left">Usuario</th>
                  <th className="px-4 py-3 text-left">Nombre</th>
                  <th className="px-4 py-3 text-left">Contacto</th>
                  <th className="px-4 py-3 text-left">Roles</th>
                  <th className="px-4 py-3 text-left">Estado</th>
                  <th className="px-4 py-3 text-left">Intentos</th>
                  <th className="px-4 py-3 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {users.map((user) => (
                  <tr key={user.id} className="hover:bg-slate-50/60">
                    <td className="px-4 py-3 font-medium text-slate-900">{user.username}</td>
                    <td className="px-4 py-3 text-slate-700">{user.nombreCompleto}</td>
                    <td className="px-4 py-3 text-slate-500">
                      <div>{user.email}</div>
                      {user.telefono && <div className="text-xs">{user.telefono}</div>}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-1">
                        {user.roles.map((role) => (
                          <span
                            key={role}
                            className="rounded bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-600"
                          >
                            {role}
                          </span>
                        ))}
                      </div>
                    </td>
                    <td className="px-4 py-3">
                      <StatusPill tone={toneForEstado(user.estado)}>{user.estado}</StatusPill>
                    </td>
                    <td className="px-4 py-3 text-slate-600">{user.intentosFallidos}</td>
                    <td className="px-4 py-3">
                      <div className="flex items-center justify-end gap-2">
                        <select
                          value={user.estado}
                          onChange={(event) =>
                            void handleStatus(
                              user,
                              event.target.value as UpdateUserStatusPayload['estado'],
                            )
                          }
                          className="rounded-lg border border-slate-300 bg-white px-2 py-1.5 text-xs text-slate-700"
                          aria-label={`Cambiar estado de ${user.username}`}
                        >
                          <option value="Activo">Activo</option>
                          <option value="Inactivo">Inactivo</option>
                          <option value="Bloqueado">Bloqueado</option>
                        </select>
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => void openPermissions(user)}
                          title="Ajustar permisos concretos además de los heredados por rol"
                        >
                          Permisos
                        </Button>
                        <Button size="sm" variant="secondary" onClick={() => openEdit(user)}>
                          Editar
                        </Button>
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() => void handleRecover(user)}
                          disabled={recoveringId === user.id}
                          title="Envía un correo con el enlace de restablecimiento (vence en 15 minutos). El usuario debe estar Activo."
                        >
                          {recoveringId === user.id ? 'Enviando…' : 'Recuperar'}
                        </Button>
                        <Button
                          size="sm"
                          variant="danger"
                          onClick={() => setDeleting(user)}
                          disabled={user.id === currentUser?.id}
                          title={
                            user.id === currentUser?.id
                              ? 'No puedes eliminar tu propia cuenta.'
                              : 'Eliminar usuario'
                          }
                        >
                          Eliminar
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      </div>

      <Modal
        isOpen={isModalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Editar usuario' : 'Nuevo usuario'}
        maxWidth="max-w-2xl"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Username">
              <input
                className={inputClass}
                value={form.username}
                onChange={(event) => setForm({ ...form, username: event.target.value })}
                disabled={Boolean(editing)}
                required={!editing}
                placeholder="admin o inicial@JLROL"
              />
            </Field>
            <Field label="Nombre completo">
              <input
                className={inputClass}
                value={form.nombreCompleto}
                onChange={(event) => setForm({ ...form, nombreCompleto: event.target.value })}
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
            {!editing && (
              <Field label="Contraseña inicial" hint="Mínimo 8 caracteres.">
                <input
                  type="password"
                  autoComplete="new-password"
                  className={inputClass}
                  value={form.password}
                  onChange={(event) => setForm({ ...form, password: event.target.value })}
                  required
                  minLength={8}
                />
              </Field>
            )}
          </div>

          <Field label="Roles asignados">
            <div className="grid gap-2 rounded-xl border border-slate-200 bg-slate-50 p-3 sm:grid-cols-2">
              {roles.length === 0 && (
                <p className="text-sm text-slate-500">No hay roles disponibles.</p>
              )}
              {roles.map((role) => (
                <label key={role.id} className="flex items-start gap-2 text-sm text-slate-700">
                  <input
                    type="checkbox"
                    className="mt-1 h-4 w-4 accent-emerald-600"
                    checked={form.rolesIds.includes(role.id)}
                    onChange={() => toggleRole(role.id)}
                  />
                  <span>
                    <strong className="block font-semibold">{role.codigo}</strong>
                    <span className="text-xs text-slate-500">{role.nombre}</span>
                  </span>
                </label>
              ))}
            </div>
          </Field>

          <div className="flex justify-end gap-2 border-t pt-4">
            <Button type="button" variant="secondary" onClick={() => setModalOpen(false)}>
              Cancelar
            </Button>
            <Button type="submit" disabled={saving}>
              {saving ? 'Guardando…' : 'Guardar'}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        isOpen={Boolean(permissionsUser)}
        onClose={() => !permissionsSaving && setPermissionsUser(null)}
        title={`Permisos de ${permissionsUser?.username ?? ''}`}
        maxWidth="max-w-3xl"
      >
        <div className="space-y-4">
          <p className="text-sm text-slate-600">
            Los permisos se heredan de los roles. Puedes concederlos o denegarlos sólo para este
            usuario. Los cambios se aplican cuando la persona vuelve a iniciar sesión.
          </p>

          <div className="max-h-[55vh] overflow-y-auto rounded-xl border border-slate-200">
            {permissionsLoading ? (
              <p className="p-6 text-center text-sm text-slate-500">Cargando permisos…</p>
            ) : permissionItems.length === 0 ? (
              <p className="p-6 text-center text-sm text-slate-500">
                No hay permisos disponibles en el catálogo.
              </p>
            ) : (
              <table className="w-full text-sm">
                <thead className="sticky top-0 bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-2 text-left">Permiso</th>
                    <th className="px-4 py-2 text-left">Origen</th>
                    <th className="px-4 py-2 text-left">Ajuste</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {permissionItems.map((item) => (
                    <tr key={item.permisoId}>
                      <td className="px-4 py-2">
                        <div className="font-medium text-slate-800">{item.codigoPermiso}</div>
                        <div className="text-[11px] text-slate-400">{item.modulo}</div>
                      </td>
                      <td className="px-4 py-2">
                        <span className="text-xs text-slate-500">
                          {item.heredado ? 'Heredado del rol' : 'No heredado'}
                          {item.efectivo ? ' · activo' : ' · inactivo'}
                        </span>
                      </td>
                      <td className="px-4 py-2">
                        <select
                          value={item.modo}
                          onChange={(event) => {
                            const modo = event.target.value as PermissionMode;
                            setPermissionItems((previous) =>
                              previous.map((current) =>
                                current.permisoId === item.permisoId
                                  ? { ...current, modo }
                                  : current,
                              ),
                            );
                          }}
                          className="rounded-lg border border-slate-300 bg-white px-2 py-1 text-xs"
                          aria-label={`Ajuste para ${item.codigoPermiso}`}
                        >
                          <option value="inherit">Predeterminado</option>
                          <option value="grant">Conceder</option>
                          <option value="deny">Denegar</option>
                        </select>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>

          <div className="flex justify-end gap-2 border-t pt-4">
            <Button
              type="button"
              variant="secondary"
              onClick={() => setPermissionsUser(null)}
              disabled={permissionsSaving}
            >
              Cancelar
            </Button>
            <Button type="button" onClick={() => void savePermissions()} disabled={permissionsSaving}>
              {permissionsSaving ? 'Guardando…' : 'Guardar permisos'}
            </Button>
          </div>
        </div>
      </Modal>

      <Modal
        isOpen={Boolean(deleting)}
        onClose={() => !deletingSaving && setDeleting(null)}
        title="Eliminar usuario"
      >
        <div className="space-y-4">
          <p className="text-sm text-slate-600">
            ¿Seguro que deseas eliminar a{' '}
            <strong className="font-semibold text-slate-900">{deleting?.username}</strong>? Esta
            acción no se puede deshacer.
          </p>
          <div className="flex justify-end gap-2 border-t pt-4">
            <Button
              type="button"
              variant="secondary"
              onClick={() => setDeleting(null)}
              disabled={deletingSaving}
            >
              Cancelar
            </Button>
            <Button
              type="button"
              variant="danger"
              onClick={() => void handleDelete()}
              disabled={deletingSaving}
            >
              {deletingSaving ? 'Eliminando…' : 'Eliminar'}
            </Button>
          </div>
        </div>
      </Modal>
    </>
  );
};

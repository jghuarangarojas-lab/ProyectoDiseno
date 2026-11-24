import React, { useCallback, useEffect, useMemo, useState } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../../../components/common/Button';
import { authAdminApi, authAdminErrorMessage } from '../services/authAdminApi';
import { EmptyState, PageHeader } from '../components/AuthUI';
import type { Permiso, RolDetail } from '../types/authAdmin.types';

type PermissionMap = Record<string, string[]>;

function cloneMap(source: PermissionMap): PermissionMap {
  return Object.fromEntries(Object.entries(source).map(([key, value]) => [key, [...value]]));
}

export const RolesPermissionsPage: React.FC = () => {
  const [roles, setRoles] = useState<RolDetail[]>([]);
  const [original, setOriginal] = useState<PermissionMap>({});
  const [draft, setDraft] = useState<PermissionMap>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  const loadRoles = useCallback(async () => {
    try {
      const data = await authAdminApi.getRoles();
      const snapshot: PermissionMap = {};

      data.forEach((role) => {
        snapshot[role.id] = role.permisos.map((permission) => permission.id).sort();
      });

      setRoles(data);
      setOriginal(snapshot);
      setDraft(cloneMap(snapshot));
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo cargar la matriz de permisos.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadRoles();
  }, [loadRoles]);

  const permissions = useMemo<Permiso[]>(() => {
    const byId = new Map<string, Permiso>();
    roles.forEach((role) => {
      role.permisos.forEach((permission) => byId.set(permission.id, permission));
    });
    return Array.from(byId.values()).sort((a, b) =>
      a.codigoPermiso.localeCompare(b.codigoPermiso),
    );
  }, [roles]);

  const dirtyRoles = useMemo(
    () =>
      roles.filter(
        (role) =>
          JSON.stringify(draft[role.id] ?? []) !== JSON.stringify(original[role.id] ?? []),
      ),
    [roles, draft, original],
  );

  const togglePermission = (roleId: string, permissionId: string) => {
    const current = draft[roleId] ?? [];
    const next = current.includes(permissionId)
      ? current.filter((id) => id !== permissionId)
      : [...current, permissionId];

    setDraft((previous) => ({ ...previous, [roleId]: next.sort() }));
  };

  const handleSave = async () => {
    if (dirtyRoles.length === 0) {
      toast.success('No hay cambios pendientes.');
      return;
    }

    setSaving(true);
    try {
      for (const role of dirtyRoles) {
        await authAdminApi.updateRolePermissions(role.id, {
          permisosIds: draft[role.id] ?? [],
        });
      }
      toast.success(`Matriz actualizada para ${dirtyRoles.length} rol(es).`);
      await loadRoles();
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo guardar la matriz de permisos.'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <PageHeader
        title="Roles y permisos"
        subtitle="Matriz granular RBAC por módulo. Los cambios se reflejan en el próximo token emitido."
        actions={
          <Button onClick={handleSave} disabled={saving || dirtyRoles.length === 0}>
            {saving
              ? 'Guardando…'
              : `Guardar cambios${dirtyRoles.length > 0 ? ` (${dirtyRoles.length})` : ''}`}
          </Button>
        }
      />

      <div className="p-4 sm:p-8">
        {loading ? (
          <p className="rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">
            Cargando matriz…
          </p>
        ) : roles.length === 0 || permissions.length === 0 ? (
          <EmptyState
            title="No hay permisos configurados"
            description="Ejecuta el semillero de ms-auth para crear los roles y permisos base."
          />
        ) : (
          <section className="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
            <table className="w-full min-w-[980px] text-sm">
              <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                <tr>
                  <th className="sticky left-0 z-10 bg-slate-50 px-4 py-3 text-left">
                    Permiso / módulo
                  </th>
                  {roles.map((role) => (
                    <th key={role.id} className="px-3 py-3 text-center">
                      <div className="font-semibold text-slate-700">{role.codigo}</div>
                      <div className="mt-0.5 text-[10px] font-normal normal-case text-slate-400">
                        {role.nombre}
                      </div>
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {permissions.map((permission) => (
                  <tr key={permission.id} className="hover:bg-slate-50/60">
                    <td className="sticky left-0 z-10 bg-white px-4 py-3">
                      <div className="font-medium text-slate-900">{permission.codigoPermiso}</div>
                      <div className="text-xs text-slate-500">{permission.descripcion}</div>
                      <span className="mt-1 inline-block rounded bg-slate-100 px-1.5 py-0.5 text-[10px] font-semibold uppercase text-slate-500">
                        {permission.modulo}
                      </span>
                    </td>
                    {roles.map((role) => (
                      <td key={role.id} className="px-3 py-3 text-center">
                        <input
                          type="checkbox"
                          className="h-4 w-4 accent-emerald-600"
                          checked={(draft[role.id] ?? []).includes(permission.id)}
                          onChange={() => togglePermission(role.id, permission.id)}
                          aria-label={`${permission.codigoPermiso} en ${role.codigo}`}
                        />
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        )}
      </div>
    </>
  );
};

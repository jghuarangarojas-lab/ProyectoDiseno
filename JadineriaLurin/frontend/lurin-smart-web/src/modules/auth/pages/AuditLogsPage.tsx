import React, { useCallback, useEffect, useState } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../../../components/common/Button';
import { authAdminApi, authAdminErrorMessage } from '../services/authAdminApi';
import { EmptyState, inputClass, PageHeader, StatusPill } from '../components/AuthUI';
import type { SesionAuditoria, UsuarioSummary } from '../types/authAdmin.types';

function toIsoDate(value: string, endOfDay = false): string | undefined {
  if (!value) return undefined;
  const date = new Date(`${value}T${endOfDay ? '23:59:59' : '00:00:00'}`);
  return Number.isNaN(date.getTime()) ? undefined : date.toISOString();
}

function formatDate(value: string | null): string {
  if (!value) return '—';
  const date = new Date(value);
  return Number.isNaN(date.getTime())
    ? value
    : date.toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' });
}

export const AuditLogsPage: React.FC = () => {
  const [logs, setLogs] = useState<SesionAuditoria[]>([]);
  const [users, setUsers] = useState<UsuarioSummary[]>([]);
  const [usuarioId, setUsuarioId] = useState('');
  const [exitoso, setExitoso] = useState('all');
  const [fechaInicio, setFechaInicio] = useState('');
  const [fechaFin, setFechaFin] = useState('');
  const [loading, setLoading] = useState(true);

  const loadLogs = useCallback(async () => {
    try {
      const data = await authAdminApi.getAuditLogs({
        usuarioId: usuarioId || undefined,
        exitoso: exitoso === 'all' ? undefined : exitoso === 'true',
        fechaInicio: toIsoDate(fechaInicio),
        fechaFin: toIsoDate(fechaFin, true),
      });
      setLogs(data);
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo cargar la bitácora de accesos.'));
    } finally {
      setLoading(false);
    }
  }, [usuarioId, exitoso, fechaInicio, fechaFin]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadLogs();
    }, 200);
    return () => window.clearTimeout(timer);
  }, [loadLogs]);

  useEffect(() => {
    authAdminApi
      .listUsers()
      .then(setUsers)
      .catch((error: unknown) => {
        toast.error(authAdminErrorMessage(error, 'No se pudo cargar el listado de usuarios.'));
      });
  }, []);

  const handleRevoke = async (log: SesionAuditoria) => {
    try {
      await authAdminApi.revokeAuditLog(log.id);
      toast.success('Sesión revocada correctamente.');
      await loadLogs();
    } catch (error) {
      toast.error(authAdminErrorMessage(error, 'No se pudo revocar la sesión.'));
    }
  };

  return (
    <>
      <PageHeader
        title="Bitácora de auditoría"
        subtitle="Registro forense de todos los intentos de inicio de sesión, exitosos o fallidos."
      />

      <div className="space-y-6 p-4 sm:p-8">
        <section className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:grid-cols-2 lg:grid-cols-4">
          <select
            value={usuarioId}
            onChange={(event) => setUsuarioId(event.target.value)}
            className={inputClass}
            aria-label="Filtrar por usuario"
          >
            <option value="">Todos los usuarios</option>
            {users.map((user) => (
              <option key={user.id} value={user.id}>
                {user.username} — {user.nombreCompleto}
              </option>
            ))}
          </select>
          <select
            value={exitoso}
            onChange={(event) => setExitoso(event.target.value)}
            className={inputClass}
            aria-label="Filtrar por resultado"
          >
            <option value="all">Todos los resultados</option>
            <option value="true">Exitosos</option>
            <option value="false">Fallidos</option>
          </select>
          <input
            type="date"
            value={fechaInicio}
            onChange={(event) => setFechaInicio(event.target.value)}
            className={inputClass}
            aria-label="Fecha desde"
          />
          <input
            type="date"
            value={fechaFin}
            onChange={(event) => setFechaFin(event.target.value)}
            className={inputClass}
            aria-label="Fecha hasta"
          />
        </section>

        <section className="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
          {loading ? (
            <p className="p-10 text-center text-sm text-slate-500">Cargando bitácora…</p>
          ) : logs.length === 0 ? (
            <div className="p-4">
              <EmptyState
                title="No hay registros"
                description="No se encontraron sesiones para los filtros seleccionados."
              />
            </div>
          ) : (
            <table className="w-full min-w-[1000px] text-sm">
              <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                <tr>
                  <th className="px-4 py-3 text-left">Fecha inicio</th>
                  <th className="px-4 py-3 text-left">Usuario intentado</th>
                  <th className="px-4 py-3 text-left">Origen</th>
                  <th className="px-4 py-3 text-left">Resultado</th>
                  <th className="px-4 py-3 text-left">Detalle</th>
                  <th className="px-4 py-3 text-right">Acciones</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {logs.map((log) => (
                  <tr key={log.id} className="hover:bg-slate-50/60">
                    <td className="whitespace-nowrap px-4 py-3 text-slate-700">
                      {formatDate(log.fechaInicio)}
                      {log.fechaExpiracion && (
                        <div className="text-[11px] text-slate-400">
                          Expira {formatDate(log.fechaExpiracion)}
                        </div>
                      )}
                    </td>
                    <td className="px-4 py-3">
                      <div className="font-medium text-slate-900">{log.usernameIntentado}</div>
                      {log.usuarioId && (
                        <div className="text-[11px] text-slate-400">ID {log.usuarioId.slice(0, 8)}…</div>
                      )}
                    </td>
                    <td className="px-4 py-3 text-slate-600">
                      <div>{log.direccionIp || '—'}</div>
                      <div className="max-w-[220px] truncate text-[11px] text-slate-400" title={log.userAgent}>
                        {log.userAgent || 'Sin User-Agent'}
                      </div>
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-1">
                        <StatusPill tone={log.exitoso ? 'emerald' : 'rose'}>
                          {log.exitoso ? 'Exitoso' : 'Fallido'}
                        </StatusPill>
                        {log.revocado && <StatusPill tone="amber">Revocado</StatusPill>}
                      </div>
                    </td>
                    <td className="px-4 py-3 text-slate-600">
                      <div>{log.motivoFallo ?? 'Acceso autorizado'}</div>
                      {log.tokenJwtId && (
                        <div className="text-[11px] text-slate-400">jti {log.tokenJwtId.slice(0, 8)}…</div>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">
                      {log.exitoso && !log.revocado ? (
                        <Button size="sm" variant="danger" onClick={() => void handleRevoke(log)}>
                          Revocar
                        </Button>
                      ) : (
                        <span className="text-xs text-slate-400">—</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      </div>
    </>
  );
};

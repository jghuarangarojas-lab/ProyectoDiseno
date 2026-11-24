import { useCallback, useEffect, useMemo, useState } from 'react';
import toast from 'react-hot-toast';
import { inventoryApi, inventoryErrorMessage } from '../services/inventoryApi';
import type { CausaMerma, LoteCultivo, RegistroMerma } from '../types/inventory.types';
import { CAUSAS_MERMA } from '../types/inventory.types';
import { EvidenceModal } from '../components/EvidenceModal';
import { EmptyState, PageHeader, StatusPill, inputClass } from '../components/InventoryUI';

const localIsoDate = (date: Date): string =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

const today = new Date();
const firstOfMonth = new Date(today.getFullYear(), today.getMonth(), 1);

export function LossesHistoryPage() {
  const [records, setRecords] = useState<RegistroMerma[]>([]);
  const [lots, setLots] = useState<LoteCultivo[]>([]);
  const [loteId, setLoteId] = useState('');
  const [causa, setCausa] = useState('');
  const [fechaInicio, setFechaInicio] = useState(localIsoDate(firstOfMonth));
  const [fechaFin, setFechaFin] = useState(localIsoDate(today));
  const [isLoading, setIsLoading] = useState(true);
  const [evidence, setEvidence] = useState<RegistroMerma | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    try {
      const [losses, allLots] = await Promise.all([
        inventoryApi.getLosses({
          loteId: loteId || undefined,
          causa: causa || undefined,
          fechaInicio: fechaInicio ? `${fechaInicio}T00:00:00` : undefined,
          fechaFin: fechaFin ? `${fechaFin}T23:59:59` : undefined,
        }),
        inventoryApi.getLots(),
      ]);
      setRecords(losses);
      setLots(allLots);
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
    } finally {
      setIsLoading(false);
    }
  }, [loteId, causa, fechaInicio, fechaFin]);

  useEffect(() => {
    void load();
  }, [load]);

  const totalUnidades = useMemo(() => records.reduce((sum, item) => sum + item.cantidadAfectada, 0), [records]);

  const causaLabel = (value: CausaMerma) => CAUSAS_MERMA.find((option) => option.value === value)?.label ?? value;

  return (
    <div>
      <PageHeader
        title="Historial de mermas"
        subtitle="Bajas fitosanitarias con responsable, motivo y fotografía de respaldo."
        actions={
          <button
            type="button"
            onClick={() => void load()}
            className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
          >
            Actualizar
          </button>
        }
      />

      <div className="space-y-6 px-4 py-6 sm:px-8">
        <div className="flex flex-wrap items-center gap-3 rounded-2xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-800">
          <span className="text-2xl">📋</span>
          <span>
            <strong>{records.length}</strong> registros en el periodo · <strong>{totalUnidades}</strong> unidades dadas de baja
          </span>
        </div>

        <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-4">
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Lote</span>
            <select className={inputClass} value={loteId} onChange={(e) => setLoteId(e.target.value)}>
              <option value="">Todos</option>
              {lots.map((lot) => (
                <option key={lot.id} value={lot.id}>{lot.codigoLote} · {lot.especieNombre}</option>
              ))}
            </select>
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Causa</span>
            <select className={inputClass} value={causa} onChange={(e) => setCausa(e.target.value)}>
              <option value="">Todas</option>
              {CAUSAS_MERMA.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Desde</span>
            <input type="date" className={inputClass} value={fechaInicio} onChange={(e) => setFechaInicio(e.target.value)} />
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Hasta</span>
            <input type="date" className={inputClass} value={fechaFin} onChange={(e) => setFechaFin(e.target.value)} />
          </label>
        </div>

        {isLoading ? (
          <div className="rounded-2xl bg-white px-6 py-16 text-center text-sm text-slate-500">Cargando mermas...</div>
        ) : records.length === 0 ? (
          <EmptyState title="Sin mermas en el periodo" description="Ajusta los filtros de fecha o consulta el historial completo." />
        ) : (
          <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
            <div className="overflow-x-auto">
              <table className="w-full min-w-[860px] text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-3">Fecha</th>
                    <th className="px-4 py-3">Lote</th>
                    <th className="px-4 py-3">Causa</th>
                    <th className="px-4 py-3 text-right">Cantidad</th>
                    <th className="px-4 py-3">Responsable</th>
                    <th className="px-4 py-3 text-right">Evidencia</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {records.map((record) => (
                    <tr key={record.id} className="hover:bg-slate-50/60">
                      <td className="px-4 py-3 text-slate-600">
                        {new Date(record.fechaRegistro).toLocaleString('es-PE')}
                      </td>
                      <td className="px-4 py-3 font-semibold text-slate-800">{record.codigoLote}</td>
                      <td className="px-4 py-3">
                        <StatusPill tone={record.causa === 'Vencimiento' ? 'amber' : 'rose'}>
                          {causaLabel(record.causa)}
                        </StatusPill>
                      </td>
                      <td className="px-4 py-3 text-right font-black text-rose-600">{record.cantidadAfectada}</td>
                      <td className="max-w-[220px] truncate px-4 py-3 text-xs text-slate-500" title={record.registradoPorUserId}>
                        {record.registradoPorUserId}
                      </td>
                      <td className="px-4 py-3 text-right">
                        <button
                          type="button"
                          onClick={() => setEvidence(record)}
                          className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                        >
                          Ver foto
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      <EvidenceModal registro={evidence} onClose={() => setEvidence(null)} />
    </div>
  );
}

import { useCallback, useEffect, useMemo, useState } from 'react';
import toast from 'react-hot-toast';
import { MERMA_REASONS } from '../../../constants/mermaReasons';
import { inventoryService, toInventoryUserMessage } from '../../../services/inventory.service';
import type { MermaRecord } from '../../../types/inventory';
import { inventoryApi, inventoryErrorMessage } from '../services/inventoryApi';
import type { LoteCultivo, RegistroMerma } from '../types/inventory.types';
import { CAUSAS_MERMA } from '../types/inventory.types';
import type { LossHistoryItem } from '../types/lossHistory.types';
import { EvidenceModal } from '../components/EvidenceModal';
import { EmptyState, PageHeader, StatusPill, inputClass } from '../components/InventoryUI';

const localIsoDate = (date: Date): string =>
  `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

const today = new Date();
const firstOfMonth = new Date(today.getFullYear(), today.getMonth(), 1);

// Se conservan dominios separados: las causas de lote y los motivos del
// catálogo POS no comparten códigos.
const CAUSA_FILTERS = [
  ...CAUSAS_MERMA.map((option) => ({ value: `lote:${option.value}`, label: `Lote · ${option.label}` })),
  ...MERMA_REASONS.map((option) => ({ value: `producto:${option.code}`, label: `Producto · ${option.label}` })),
];

const REVIEW_LABEL: Record<string, string> = {
  PENDING_REVIEW: 'En revisión',
  APPROVED: 'Aprobada',
  REJECTED: 'Rechazada',
};

const toLoteItem = (record: RegistroMerma): LossHistoryItem => ({
  id: `lote:${record.id}`,
  fechaRegistro: record.fechaRegistro,
  referencia: record.codigoLote,
  sku: null,
  causa: record.causa,
  causaLabel: CAUSAS_MERMA.find((option) => option.value === record.causa)?.label ?? record.causa,
  cantidadAfectada: record.cantidadAfectada,
  registradoPor: record.registradoPorUserId,
  evidenciaUrl: record.evidenciaFotograficaUrl ?? null,
  origen: 'lote',
  observaciones: record.observaciones ?? null,
  estado: null,
});

const toProductoItem = (record: MermaRecord): LossHistoryItem => ({
  id: `producto:${record.id}`,
  fechaRegistro: record.createdAt,
  referencia: record.commonName,
  sku: record.sku,
  causa: record.reason,
  causaLabel: MERMA_REASONS.find((option) => option.code === record.reason)?.label ?? record.reason,
  cantidadAfectada: record.quantityLost,
  registradoPor: 'Catálogo de Productos',
  evidenciaUrl: record.evidencePhotoUrl ?? null,
  origen: 'producto',
  observaciones: null,
  estado: REVIEW_LABEL[record.managerReviewStatus] ?? record.managerReviewStatus,
});

export function LossesHistoryPage() {
  const [records, setRecords] = useState<LossHistoryItem[]>([]);
  const [lots, setLots] = useState<LoteCultivo[]>([]);
  const [loteId, setLoteId] = useState('');
  const [causa, setCausa] = useState('');
  const [fechaInicio, setFechaInicio] = useState(localIsoDate(firstOfMonth));
  const [fechaFin, setFechaFin] = useState(localIsoDate(today));
  const [isLoading, setIsLoading] = useState(true);
  const [evidence, setEvidence] = useState<LossHistoryItem | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);

    try {
      const [lossesResult, mermasResult, lotsResult] = await Promise.allSettled([
        inventoryApi.getLosses({
          // ISO con zona horaria: la columna es timestamptz y Npgsql exige UTC.
          fechaInicio: fechaInicio ? new Date(`${fechaInicio}T00:00:00`).toISOString() : undefined,
          fechaFin: fechaFin ? new Date(`${fechaFin}T23:59:59`).toISOString() : undefined,
        }),
        inventoryService.getMermas(),
        inventoryApi.getLots(),
      ]);

      if (lossesResult.status === 'rejected') {
        toast.error(`No se pudo cargar el historial de lotes: ${inventoryErrorMessage(lossesResult.reason)}`);
      }
      if (mermasResult.status === 'rejected') {
        toast.error(`No se pudo cargar el historial del catálogo: ${toInventoryUserMessage(mermasResult.reason)}`);
      }
      if (lotsResult.status === 'rejected') {
        toast.error(`No se pudo cargar el listado de lotes: ${inventoryErrorMessage(lotsResult.reason)}`);
      }

      const items: LossHistoryItem[] = [
        ...(lossesResult.status === 'fulfilled' ? lossesResult.value.map(toLoteItem) : []),
        ...(mermasResult.status === 'fulfilled' ? mermasResult.value.map(toProductoItem) : []),
      ];

      setRecords(items);
      setLots(lotsResult.status === 'fulfilled' ? lotsResult.value : []);
    } finally {
      setIsLoading(false);
    }
  }, [fechaInicio, fechaFin]);

  useEffect(() => {
    void load();
  }, [load]);

  const filteredRecords = useMemo(() => {
    const inicio = fechaInicio ? new Date(`${fechaInicio}T00:00:00`).getTime() : null;
    const fin = fechaFin ? new Date(`${fechaFin}T23:59:59`).getTime() : null;

    return records
      .filter((record) => {
        if (loteId && (record.origen !== 'lote' || !record.referencia)) {
          return false;
        }
        if (loteId) {
          const lote = lots.find((item) => item.id === loteId);
          if (!lote || record.referencia !== lote.codigoLote) {
            return false;
          }
        }

        if (causa.startsWith('lote:')) {
          if (record.origen !== 'lote' || record.causa !== causa.slice(5)) {
            return false;
          }
        } else if (causa.startsWith('producto:')) {
          if (record.origen !== 'producto' || record.causa !== causa.slice(9)) {
            return false;
          }
        }

        const fecha = new Date(record.fechaRegistro).getTime();
        if (inicio !== null && fecha < inicio) {
          return false;
        }
        if (fin !== null && fecha > fin) {
          return false;
        }

        return true;
      })
      .sort((left, right) =>
        new Date(right.fechaRegistro).getTime() - new Date(left.fechaRegistro).getTime());
  }, [records, lots, loteId, causa, fechaInicio, fechaFin]);

  const totalUnidades = useMemo(
    () => filteredRecords.reduce((sum, item) => sum + item.cantidadAfectada, 0),
    [filteredRecords],
  );

  return (
    <div>
      <PageHeader
        title="Historial de mermas"
        subtitle="Mermas de lotes y del catálogo de productos, con motivo, evidencia y estado de revisión."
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
            <strong>{filteredRecords.length}</strong> registros en el periodo · <strong>{totalUnidades}</strong> unidades dadas de baja
          </span>
        </div>

        <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-4">
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Lote</span>
            <select className={inputClass} value={loteId} onChange={(event) => setLoteId(event.target.value)}>
              <option value="">Todos</option>
              {lots.map((lot) => (
                <option key={lot.id} value={lot.id}>
                  {lot.codigoLote} · {lot.especieNombre}
                </option>
              ))}
            </select>
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Causa</span>
            <select className={inputClass} value={causa} onChange={(event) => setCausa(event.target.value)}>
              <option value="">Todas</option>
              {CAUSA_FILTERS.map((option) => (
                <option key={option.value} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Desde</span>
            <input
              type="date"
              className={inputClass}
              value={fechaInicio}
              onChange={(event) => setFechaInicio(event.target.value)}
            />
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Hasta</span>
            <input
              type="date"
              className={inputClass}
              value={fechaFin}
              onChange={(event) => setFechaFin(event.target.value)}
            />
          </label>
        </div>

        {isLoading ? (
          <div className="rounded-2xl bg-white px-6 py-16 text-center text-sm text-slate-500">
            Cargando mermas...
          </div>
        ) : filteredRecords.length === 0 ? (
          <EmptyState
            title="Sin mermas en el periodo"
            description="Ajusta los filtros de fecha, lote o causa para ver más registros."
          />
        ) : (
          <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
            <div className="overflow-x-auto">
              <table className="w-full min-w-[980px] text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-3">Fecha</th>
                    <th className="px-4 py-3">Origen</th>
                    <th className="px-4 py-3">Referencia</th>
                    <th className="px-4 py-3">Causa</th>
                    <th className="px-4 py-3 text-right">Cantidad</th>
                    <th className="px-4 py-3">Responsable</th>
                    <th className="px-4 py-3">Estado</th>
                    <th className="px-4 py-3 text-right">Evidencia</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {filteredRecords.map((record) => (
                    <tr key={record.id} className="hover:bg-slate-50/60">
                      <td className="px-4 py-3 text-slate-600">
                        {new Date(record.fechaRegistro).toLocaleString('es-PE')}
                      </td>
                      <td className="px-4 py-3">
                        <StatusPill tone={record.origen === 'lote' ? 'sky' : 'slate'}>
                          {record.origen === 'lote' ? 'Lote' : 'Producto'}
                        </StatusPill>
                      </td>
                      <td className="px-4 py-3 font-semibold text-slate-800">
                        {record.referencia}
                        {record.sku && <span className="ml-1 text-xs font-normal text-slate-400">{record.sku}</span>}
                      </td>
                      <td className="px-4 py-3">
                        <StatusPill tone={record.causaLabel === 'Vencimiento' ? 'amber' : 'rose'}>
                          {record.causaLabel}
                        </StatusPill>
                      </td>
                      <td className="px-4 py-3 text-right font-black text-rose-600">
                        {record.cantidadAfectada}
                      </td>
                      <td
                        className="max-w-[200px] truncate px-4 py-3 text-xs text-slate-500"
                        title={record.registradoPor}
                      >
                        {record.registradoPor}
                      </td>
                      <td className="px-4 py-3 text-xs text-slate-600">{record.estado ?? '—'}</td>
                      <td className="px-4 py-3 text-right">
                        <button
                          type="button"
                          onClick={() => setEvidence(record)}
                          className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                        >
                          Ver detalle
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

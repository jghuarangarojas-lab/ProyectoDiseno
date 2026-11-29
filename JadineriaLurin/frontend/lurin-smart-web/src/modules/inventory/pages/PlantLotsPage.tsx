import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import toast from 'react-hot-toast';
import { inventoryApi, inventoryErrorMessage } from '../services/inventoryApi';
import { useInventoryAlerts } from '../services/useInventoryAlerts';
import type {
  CreateLotePayload,
  CreateMermaPayload,
  EstadoLote,
  EspecieVegetal,
  InventoryDashboard,
  LoteCultivo,
} from '../types/inventory.types';
import { ESTADO_LOTE_LABEL, ESTADOS_LOTE } from '../types/inventory.types';
import { CreateLotModal } from '../components/CreateLotModal';
import { RegisterLossModal } from '../components/RegisterLossModal';
import { LowStockBanner } from '../components/LowStockBanner';
import { EmptyState, KpiCard, PageHeader, StatusPill, inputClass } from '../components/InventoryUI';

const emptyDashboard: InventoryDashboard = {
  plantasDisponibles: 0,
  lotesPorVencer: 0,
  lotesVencidos: 0,
  mermasDelMes: 0,
  alertasStock: 0,
};

function statusTone(estado: EstadoLote): 'emerald' | 'amber' | 'rose' | 'sky' | 'slate' {
  if (estado === 'DisponibleVenta') return 'emerald';
  if (estado === 'Crecimiento' || estado === 'EnGerminacion') return 'sky';
  if (estado === 'Cuarentena' || estado === 'Vencido') return 'rose';
  return 'slate';
}

export function PlantLotsPage() {
  const navigate = useNavigate();
  const alerts = useInventoryAlerts();

  const [lots, setLots] = useState<LoteCultivo[]>([]);
  const [species, setSpecies] = useState<EspecieVegetal[]>([]);
  const [dashboard, setDashboard] = useState<InventoryDashboard>(emptyDashboard);
  const [isLoading, setIsLoading] = useState(true);
  const [estado, setEstado] = useState('');
  const [especieId, setEspecieId] = useState('');
  const [sector, setSector] = useState('');
  const [dias, setDias] = useState('');

  const [showCreateLot, setShowCreateLot] = useState(false);
  const [lossLotId, setLossLotId] = useState<string | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    try {
      const [lotsResponse, speciesResponse, dashboardResponse] = await Promise.all([
        inventoryApi.getLots({
          estado: estado || undefined,
          especieId: especieId || undefined,
          sector: sector || undefined,
          proximosAVencerDias: dias ? Number(dias) : undefined,
        }),
        inventoryApi.getSpecies(),
        inventoryApi.getDashboard(),
      ]);
      setLots(lotsResponse);
      setSpecies(speciesResponse);
      setDashboard(dashboardResponse);
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
    } finally {
      setIsLoading(false);
    }
  }, [estado, especieId, sector, dias]);

  useEffect(() => {
    void load();
  }, [load]);

  const activeLots = useMemo(() => lots.filter((lot) => lot.cantidadActual > 0), [lots]);

  const createLot = async (payload: CreateLotePayload): Promise<boolean> => {
    try {
      await inventoryApi.createLot(payload);
      toast.success(`Lote ${payload.codigoLote} registrado correctamente.`);
      await load();
      return true;
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
      return false;
    }
  };

  const registerLoss = async (payload: CreateMermaPayload): Promise<boolean> => {
    try {
      await inventoryApi.createLoss(payload);
      toast.success('Merma registrada con evidencia fotográfica.');
      await load();
      return true;
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
      return false;
    }
  };

  const changeStatus = async (lot: LoteCultivo, newStatus: EstadoLote) => {
    try {
      await inventoryApi.updateLot(lot.id, { estado: newStatus });
      toast.success(`Estado del lote ${lot.codigoLote} actualizado.`);
      await load();
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
    }
  };

  return (
    <div>
      <PageHeader
        title="Lotes de cultivo"
        subtitle="Trazabilidad de siembra, FEFO, vencimientos y bajas con evidencia."
        actions={
          <>
            <button
              type="button"
              onClick={() => void load()}
              className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
            >
              Actualizar
            </button>
            <button
              type="button"
              onClick={() => setShowCreateLot(true)}
              className="rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
            >
              + Nuevo lote
            </button>
          </>
        }
      />

      <LowStockBanner
        lowStockAlerts={alerts.lowStockAlerts}
        expirationAlerts={alerts.expirationAlerts}
        onDismissLowStock={alerts.dismissLowStock}
        onDismissExpiration={alerts.dismissExpiration}
        onOpenSupplies={() => navigate('/inventory?categoria=Insumos')}
      />

      <div className="space-y-6 px-4 py-6 sm:px-8">
        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
          <KpiCard label="Plantas disponibles" value={dashboard.plantasDisponibles} detail="Unidades listas para venta" tone="emerald" />
          <KpiCard label="Por vencer" value={dashboard.lotesPorVencer} detail="Lotes en ventana de alerta" tone="amber" />
          <KpiCard label="Vencidos" value={dashboard.lotesVencidos} detail="Requieren baja sanitaria" tone="rose" />
          <KpiCard label="Mermas del mes" value={dashboard.mermasDelMes} detail="Unidades dadas de baja" tone="slate" />
        </div>

        <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-4">
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Estado</span>
            <select className={inputClass} value={estado} onChange={(e) => setEstado(e.target.value)}>
              <option value="">Todos</option>
              {ESTADOS_LOTE.map((value) => (
                <option key={value} value={value}>{ESTADO_LOTE_LABEL[value]}</option>
              ))}
            </select>
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Especie</span>
            <select className={inputClass} value={especieId} onChange={(e) => setEspecieId(e.target.value)}>
              <option value="">Todas</option>
              {species.map((specie) => (
                <option key={specie.id} value={specie.id}>{specie.sku} · {specie.nombreComun}</option>
              ))}
            </select>
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Sector</span>
            <input className={inputClass} value={sector} placeholder="Ej. A" onChange={(e) => setSector(e.target.value)} />
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Vencen en</span>
            <select className={inputClass} value={dias} onChange={(e) => setDias(e.target.value)}>
              <option value="">Cualquier fecha</option>
              <option value="7">Próximos 7 días</option>
              <option value="15">Próximos 15 días</option>
              <option value="30">Próximos 30 días</option>
            </select>
          </label>
        </div>

        {isLoading ? (
          <div className="rounded-2xl bg-white px-6 py-16 text-center text-sm text-slate-500">Cargando lotes...</div>
        ) : lots.length === 0 ? (
          <EmptyState title="No hay lotes con estos filtros" description="Registra un lote o ajusta los filtros para ver la trazabilidad del vivero." />
        ) : (
          <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
            <div className="overflow-x-auto">
              <table className="w-full min-w-[980px] text-left text-sm">
                <thead className="bg-slate-50 text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-4 py-3">Lote / especie</th>
                    <th className="px-4 py-3">Estado</th>
                    <th className="px-4 py-3">Ubicación</th>
                    <th className="px-4 py-3 text-right">Stock</th>
                    <th className="px-4 py-3">Vencimiento</th>
                    <th className="px-4 py-3 text-right">Acciones</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {lots.map((lot) => (
                    <tr key={lot.id} className="hover:bg-slate-50/60">
                      <td className="px-4 py-3">
                        <p className="font-semibold text-slate-800">{lot.codigoLote}</p>
                        <p className="text-xs text-slate-500">{lot.especieSku} · {lot.especieNombre}</p>
                      </td>
                      <td className="px-4 py-3">
                        <StatusPill tone={statusTone(lot.estado)}>{ESTADO_LOTE_LABEL[lot.estado]}</StatusPill>
                      </td>
                      <td className="px-4 py-3 text-xs text-slate-600">
                        Sector {lot.sector || '-'} · {lot.naveInvernadero || '-'} / {lot.mesaBancal || '-'}
                      </td>
                      <td className="px-4 py-3 text-right font-semibold text-slate-800">
                        {lot.cantidadActual}
                        <span className="block text-[11px] font-normal text-slate-400">de {lot.cantidadInicial}</span>
                      </td>
                      <td className="px-4 py-3">
                        <p className="text-slate-700">{lot.fechaVencimiento.slice(0, 10)}</p>
                        {lot.nivelAlerta !== 'Normal' && (
                          <StatusPill tone={lot.nivelAlerta === 'Vencido' ? 'rose' : 'amber'}>
                            {lot.nivelAlerta === 'Vencido' ? 'Vencido' : `${lot.diasRestantes} días`}
                          </StatusPill>
                        )}
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex flex-wrap items-center justify-end gap-2">
                          <select
                            aria-label={`Cambiar estado de ${lot.codigoLote}`}
                            className="rounded-lg border border-slate-300 px-2 py-1.5 text-xs"
                            value={ESTADOS_LOTE.includes(lot.estado) ? lot.estado : ''}
                            onChange={(e) => void changeStatus(lot, e.target.value as EstadoLote)}
                          >
                            {!ESTADOS_LOTE.includes(lot.estado) && <option value="">{ESTADO_LOTE_LABEL[lot.estado]}</option>}
                            {ESTADOS_LOTE.map((value) => (
                              <option key={value} value={value}>{ESTADO_LOTE_LABEL[value]}</option>
                            ))}
                          </select>
                          <button
                            type="button"
                            disabled={lot.cantidadActual <= 0}
                            onClick={() => setLossLotId(lot.id)}
                            className="rounded-lg bg-rose-50 px-2.5 py-1.5 text-xs font-semibold text-rose-700 hover:bg-rose-100 disabled:opacity-40"
                          >
                            Registrar merma
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      <CreateLotModal
        isOpen={showCreateLot}
        species={species}
        onClose={() => setShowCreateLot(false)}
        onSubmit={createLot}
      />
      <RegisterLossModal
        isOpen={!!lossLotId}
        lots={activeLots}
        initialLotId={lossLotId ?? undefined}
        onClose={() => setLossLotId(null)}
        onSubmit={registerLoss}
      />
    </div>
  );
}

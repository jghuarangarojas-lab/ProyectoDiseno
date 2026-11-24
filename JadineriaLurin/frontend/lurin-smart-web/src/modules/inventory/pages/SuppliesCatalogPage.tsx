import { useCallback, useEffect, useMemo, useState } from 'react';
import toast from 'react-hot-toast';
import { inventoryApi, inventoryErrorMessage } from '../services/inventoryApi';
import { useInventoryAlerts } from '../services/useInventoryAlerts';
import type { ProductoInsumo, RestockPayload, TipoInsumo } from '../types/inventory.types';
import { TIPOS_INSUMO, TIPO_INSUMO_LABEL } from '../types/inventory.types';
import { RestockSupplyModal } from '../components/RestockSupplyModal';
import { LowStockBanner } from '../components/LowStockBanner';
import { EmptyState, KpiCard, PageHeader, StatusPill, inputClass } from '../components/InventoryUI';

export function SuppliesCatalogPage() {
  const alerts = useInventoryAlerts();
  const [supplies, setSupplies] = useState<ProductoInsumo[]>([]);
  const [tipoInsumo, setTipoInsumo] = useState('');
  const [soloBajoStock, setSoloBajoStock] = useState(false);
  const [search, setSearch] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [restockTarget, setRestockTarget] = useState<ProductoInsumo | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    try {
      const response = await inventoryApi.getSupplies({
        tipoInsumo: tipoInsumo || undefined,
        soloBajoStock: soloBajoStock || undefined,
      });
      setSupplies(response);
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
    } finally {
      setIsLoading(false);
    }
  }, [tipoInsumo, soloBajoStock]);

  useEffect(() => {
    void load();
  }, [load]);

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    if (!term) return supplies;
    return supplies.filter(
      (item) =>
        item.nombre.toLowerCase().includes(term) ||
        item.sku.toLowerCase().includes(term),
    );
  }, [supplies, search]);

  const summary = useMemo(
    () => ({
      total: supplies.length,
      bajoStock: supplies.filter((item) => item.bajoStock).length,
      unidades: supplies.reduce((sum, item) => sum + item.stockActual, 0),
      porVencer: supplies.filter((item) => item.diasParaVencimiento >= 0 && item.diasParaVencimiento <= 30).length,
    }),
    [supplies],
  );

  const restock = async (id: string, payload: RestockPayload): Promise<boolean> => {
    try {
      await inventoryApi.restockSupply(id, payload);
      toast.success('Ingreso registrado y stock actualizado.');
      await load();
      return true;
    } catch (error) {
      toast.error(inventoryErrorMessage(error));
      return false;
    }
  };

  return (
    <div>
      <PageHeader
        title="Insumos y materiales"
        subtitle="Control de stock mínimo, vencimientos y reposiciones del vivero."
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

      <LowStockBanner
        lowStockAlerts={alerts.lowStockAlerts}
        expirationAlerts={alerts.expirationAlerts}
        onDismissLowStock={alerts.dismissLowStock}
        onDismissExpiration={alerts.dismissExpiration}
      />

      <div className="space-y-6 px-4 py-6 sm:px-8">
        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
          <KpiCard label="Insumos activos" value={summary.total} detail="Referencias registradas" tone="emerald" />
          <KpiCard label="Bajo stock" value={summary.bajoStock} detail="Requieren reposición" tone="rose" />
          <KpiCard label="Unidades en stock" value={summary.unidades} detail="Suma de todas las referencias" tone="slate" />
          <KpiCard label="Por vencer" value={summary.porVencer} detail="Próximos 30 días" tone="amber" />
        </div>

        <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-3">
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Buscar</span>
            <input className={inputClass} placeholder="Nombre o SKU" value={search} onChange={(e) => setSearch(e.target.value)} />
          </label>
          <label className="space-y-1">
            <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">Tipo de insumo</span>
            <select
              className={inputClass}
              value={tipoInsumo}
              onChange={(e) => setTipoInsumo(e.target.value as TipoInsumo | '')}
            >
              <option value="">Todos</option>
              {TIPOS_INSUMO.map((tipo) => (
                <option key={tipo} value={tipo}>{TIPO_INSUMO_LABEL[tipo]}</option>
              ))}
            </select>
          </label>
          <label className="flex items-end gap-2 pb-2.5 text-sm text-slate-700">
            <input
              type="checkbox"
              checked={soloBajoStock}
              onChange={(e) => setSoloBajoStock(e.target.checked)}
              className="h-4 w-4 accent-emerald-600"
            />
            Solo insumos con stock crítico
          </label>
        </div>

        {isLoading ? (
          <div className="rounded-2xl bg-white px-6 py-16 text-center text-sm text-slate-500">Cargando insumos...</div>
        ) : filtered.length === 0 ? (
          <EmptyState title="No hay insumos para mostrar" description="Ajusta los filtros o registra un ingreso para comenzar." />
        ) : (
          <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
            {filtered.map((item) => (
              <div key={item.id} className="flex flex-col rounded-2xl border border-slate-200 bg-white p-4">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="text-xs font-semibold uppercase tracking-wide text-slate-400">{item.sku}</p>
                    <h3 className="mt-0.5 font-bold text-slate-800">{item.nombre}</h3>
                    <p className="text-xs text-slate-500">{TIPO_INSUMO_LABEL[item.tipoInsumo]}</p>
                  </div>
                  {item.bajoStock ? (
                    <StatusPill tone="rose">Stock crítico</StatusPill>
                  ) : (
                    <StatusPill tone="emerald">Normal</StatusPill>
                  )}
                </div>

                <div className="mt-4 grid grid-cols-2 gap-3 text-sm">
                  <div>
                    <p className="text-xs text-slate-400">Stock actual</p>
                    <p className="text-lg font-black text-slate-900">
                      {item.stockActual} <span className="text-xs font-normal text-slate-400">{item.unidadMedida}</span>
                    </p>
                  </div>
                  <div>
                    <p className="text-xs text-slate-400">Mínimo</p>
                    <p className="text-lg font-black text-slate-600">{item.stockMinimo}</p>
                  </div>
                  <div>
                    <p className="text-xs text-slate-400">Precio unitario</p>
                    <p className="font-semibold text-slate-800">S/ {item.precioUnitario.toFixed(2)}</p>
                  </div>
                  <div>
                    <p className="text-xs text-slate-400">Vencimiento</p>
                    <p className={`font-semibold ${item.diasParaVencimiento >= 0 && item.diasParaVencimiento <= 30 ? 'text-amber-600' : 'text-slate-800'}`}>
                      {item.fechaVencimiento
                        ? item.diasParaVencimiento < 0
                          ? 'Vencido'
                          : `${item.fechaVencimiento.slice(0, 10)} (${item.diasParaVencimiento}d)`
                        : 'No aplica'}
                    </p>
                  </div>
                </div>

                <button
                  type="button"
                  onClick={() => setRestockTarget(item)}
                  className="mt-4 w-full rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-emerald-700"
                >
                  Registrar ingreso
                </button>
              </div>
            ))}
          </div>
        )}
      </div>

      <RestockSupplyModal
        isOpen={!!restockTarget}
        supply={restockTarget}
        onClose={() => setRestockTarget(null)}
        onSubmit={restock}
      />
    </div>
  );
}

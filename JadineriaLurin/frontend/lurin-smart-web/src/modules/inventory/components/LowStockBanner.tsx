import { INVENTORY_API_BASE_URL } from '../../../config/api';
import type { ExpirationAlert, LowStockAlert } from '../types/inventory.types';

interface Props {
  lowStockAlerts: LowStockAlert[];
  expirationAlerts: ExpirationAlert[];
  onDismissLowStock: (index: number) => void;
  onDismissExpiration: (index: number) => void;
  onOpenSupplies?: () => void;
}

export function buildEvidenceUrl(path: string): string {
  if (/^https?:\/\//i.test(path)) {
    return path;
  }
  return `${INVENTORY_API_BASE_URL}${path.startsWith('/') ? path : `/${path}`}`;
}

export function LowStockBanner({
  lowStockAlerts,
  expirationAlerts,
  onDismissLowStock,
  onDismissExpiration,
  onOpenSupplies,
}: Props) {
  if (lowStockAlerts.length === 0 && expirationAlerts.length === 0) {
    return null;
  }

  return (
    <div className="space-y-2 border-b border-amber-200 bg-amber-50 px-4 py-3 sm:px-8">
      {lowStockAlerts.map((alert, index) => (
        <div key={`${alert.productId}-${alert.detectedAtUtc}-${index}`} className="flex flex-wrap items-center gap-2 text-sm text-amber-900">
          <span className="text-base">📉</span>
          <span className="font-semibold">
            Stock bajo: {alert.commonName || alert.sku} · quedan {alert.stockAvailable} (mín. {alert.stockMinimum})
          </span>
          <span className="text-xs text-amber-700">Sugerencia de compra: {alert.suggestedOrderQuantity}</span>
          {onOpenSupplies && (
            <button type="button" onClick={onOpenSupplies} className="text-xs font-bold underline underline-offset-2">
              Ver en catálogo
            </button>
          )}
          <button
            type="button"
            onClick={() => onDismissLowStock(index)}
            aria-label="Descartar alerta"
            className="ml-auto rounded-full px-2 text-lg leading-none text-amber-500 hover:bg-amber-100"
          >
            ×
          </button>
        </div>
      ))}

      {expirationAlerts.map((alert, index) => (
        <div key={`${alert.loteId}-${alert.detectedAtUtc}-${index}`} className="flex flex-wrap items-center gap-2 text-sm text-amber-900">
          <span className="text-base">⏳</span>
          <span className="font-semibold">
            {alert.nivelAlerta === 'Vencido' ? 'Lote vencido' : 'Lote próximo a vencer'}: {alert.codigoLote}
          </span>
          <span className="text-xs text-amber-700">
            {alert.nivelAlerta === 'Vencido'
              ? `Venció el ${alert.fechaVencimiento.slice(0, 10)}`
              : `Quedan ${alert.diasRestantes} días (${alert.fechaVencimiento.slice(0, 10)})`}
          </span>
          <button
            type="button"
            onClick={() => onDismissExpiration(index)}
            aria-label="Descartar alerta"
            className="ml-auto rounded-full px-2 text-lg leading-none text-amber-500 hover:bg-amber-100"
          >
            ×
          </button>
        </div>
      ))}
    </div>
  );
}

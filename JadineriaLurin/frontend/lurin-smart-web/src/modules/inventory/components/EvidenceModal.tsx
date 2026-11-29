import { Modal } from '../../../components/common/Modal';
import { buildEvidenceUrl } from './LowStockBanner';
import type { LossHistoryItem } from '../types/lossHistory.types';

interface Props {
  registro: LossHistoryItem | null;
  onClose: () => void;
}

export function EvidenceModal({ registro, onClose }: Props) {
  const url = registro?.evidenciaUrl ? buildEvidenceUrl(registro.evidenciaUrl) : '';

  return (
    <Modal isOpen={!!registro} onClose={onClose} title="Evidencia de la merma" maxWidth="max-w-2xl">
      {registro && (
        <div className="space-y-3">
          {url ? (
            <img
              src={url}
              alt={`Evidencia fotográfica de ${registro.referencia}`}
              className="max-h-[55vh] w-full rounded-xl border border-slate-200 bg-slate-100 object-contain"
            />
          ) : (
            <p className="rounded-xl bg-slate-50 px-3 py-6 text-center text-sm text-slate-500">
              Este registro no tiene fotografía de respaldo.
            </p>
          )}

          <dl className="grid grid-cols-2 gap-3 text-sm sm:grid-cols-3">
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Referencia</dt>
              <dd className="font-semibold text-slate-800">{registro.referencia}</dd>
            </div>
            {registro.sku && (
              <div>
                <dt className="text-xs uppercase tracking-wide text-slate-400">SKU</dt>
                <dd className="font-semibold text-slate-800">{registro.sku}</dd>
              </div>
            )}
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Cantidad</dt>
              <dd className="font-semibold text-slate-800">{registro.cantidadAfectada} und.</dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Causa</dt>
              <dd className="font-semibold text-slate-800">{registro.causaLabel}</dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Registrado</dt>
              <dd className="font-semibold text-slate-800">
                {new Date(registro.fechaRegistro).toLocaleString('es-PE')}
              </dd>
            </div>
            <div className="col-span-2">
              <dt className="text-xs uppercase tracking-wide text-slate-400">Responsable</dt>
              <dd className="truncate font-semibold text-slate-800" title={registro.registradoPor}>
                {registro.registradoPor}
              </dd>
            </div>
          </dl>

          {registro.observaciones && (
            <p className="rounded-xl bg-slate-50 px-3 py-2 text-sm text-slate-600">
              <span className="font-semibold">Observaciones: </span>
              {registro.observaciones}
            </p>
          )}

          {url && (
            <div className="flex justify-end border-t pt-3">
              <a
                href={url}
                target="_blank"
                rel="noreferrer"
                className="rounded-xl border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50"
              >
                Abrir foto en nueva pestaña
              </a>
            </div>
          )}
        </div>
      )}
    </Modal>
  );
}

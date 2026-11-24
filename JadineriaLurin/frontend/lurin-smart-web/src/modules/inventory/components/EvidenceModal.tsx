import { Modal } from '../../../components/common/Modal';
import type { RegistroMerma } from '../types/inventory.types';
import { buildEvidenceUrl } from './LowStockBanner';

interface Props {
  registro: RegistroMerma | null;
  onClose: () => void;
}

const CAUSA_LABEL: Record<string, string> = {
  Plaga: 'Plaga',
  HongoEnfermedad: 'Hongo / enfermedad',
  EstresHidrico: 'Estrés hídrico',
  DanoMecanico: 'Daño mecánico',
  Vencimiento: 'Vencimiento',
};

export function EvidenceModal({ registro, onClose }: Props) {
  const url = registro ? buildEvidenceUrl(registro.evidenciaFotograficaUrl) : '';

  return (
    <Modal isOpen={!!registro} onClose={onClose} title="Evidencia de la merma" maxWidth="max-w-2xl">
      {registro && (
        <div className="space-y-3">
          <img
            src={url}
            alt={`Evidencia fotográfica del lote ${registro.codigoLote}`}
            className="max-h-[55vh] w-full rounded-xl border border-slate-200 bg-slate-100 object-contain"
          />
          <dl className="grid grid-cols-2 gap-3 text-sm sm:grid-cols-3">
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Lote</dt>
              <dd className="font-semibold text-slate-800">{registro.codigoLote}</dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Cantidad</dt>
              <dd className="font-semibold text-slate-800">{registro.cantidadAfectada} und.</dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Causa</dt>
              <dd className="font-semibold text-slate-800">{CAUSA_LABEL[registro.causa] ?? registro.causa}</dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-400">Registrado</dt>
              <dd className="font-semibold text-slate-800">
                {new Date(registro.fechaRegistro).toLocaleString('es-PE')}
              </dd>
            </div>
            <div className="col-span-2">
              <dt className="text-xs uppercase tracking-wide text-slate-400">Responsable</dt>
              <dd className="truncate font-semibold text-slate-800" title={registro.registradoPorUserId}>
                {registro.registradoPorUserId}
              </dd>
            </div>
          </dl>
          {registro.observaciones && (
            <p className="rounded-xl bg-slate-50 px-3 py-2 text-sm text-slate-600">
              <span className="font-semibold">Observaciones: </span>
              {registro.observaciones}
            </p>
          )}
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
        </div>
      )}
    </Modal>
  );
}

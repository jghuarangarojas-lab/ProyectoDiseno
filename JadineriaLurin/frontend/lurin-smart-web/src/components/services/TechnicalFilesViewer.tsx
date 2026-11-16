import { useState, type FormEvent } from 'react';
import toast from 'react-hot-toast';
import { Button } from '../common/Button';
import { resolveServiceFileUrl, servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type { ArchivoTecnico, TipoArchivo } from '../../types/services.types';
import { TIPO_ARCHIVO_LABEL, formatDateTime } from './serviceUtils';

interface TechnicalFilesViewerProps {
  projectId: string;
  files: ArchivoTecnico[];
  onUploaded: () => Promise<void> | void;
}

const ARCHIVO_OPTIONS: TipoArchivo[] = ['Plano2D', 'Render3D', 'FichaTecnica'];

export function TechnicalFilesViewer({ projectId, files, onUploaded }: TechnicalFilesViewerProps) {
  const [tipoArchivo, setTipoArchivo] = useState<TipoArchivo>('Plano2D');
  const [version, setVersion] = useState('v1');
  const [file, setFile] = useState<File | null>(null);
  const [isUploading, setIsUploading] = useState(false);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!file) {
      toast.error('Selecciona un archivo para subir.');
      return;
    }

    if (!version.trim()) {
      toast.error('Indica la versión del archivo.');
      return;
    }

    setIsUploading(true);
    try {
      await servicesApi.uploadFile(projectId, file, tipoArchivo, version.trim());
      toast.success('Archivo técnico cargado correctamente.');
      setFile(null);
      setVersion('v1');
      await onUploaded();
    } catch (error) {
      toast.error(toServicesUserMessage(error));
    } finally {
      setIsUploading(false);
    }
  };

  return (
    <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-base font-semibold text-slate-900">Archivos técnicos</h2>
        <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-600">
          {files.length} archivo(s)
        </span>
      </div>

      {files.length === 0 ? (
        <p className="rounded-lg bg-slate-50 px-3 py-4 text-sm text-slate-500">
          Aún no se han cargado planos, renders ni fichas técnicas.
        </p>
      ) : (
        <ul className="divide-y divide-slate-100">
          {files.map((archivo) => (
            <li key={archivo.id} className="flex flex-col gap-1 py-2 sm:flex-row sm:items-center sm:justify-between">
              <div className="min-w-0">
                <p className="truncate text-sm font-medium text-slate-800">{archivo.nombreArchivo}</p>
                <p className="text-xs text-slate-500">
                  {TIPO_ARCHIVO_LABEL[archivo.tipoArchivo]} · {archivo.version} · {formatDateTime(archivo.fechaSubida)}
                </p>
              </div>
              <a
                href={resolveServiceFileUrl(archivo.urlArchivo)}
                target="_blank"
                rel="noreferrer"
                className="self-start rounded-lg border border-emerald-200 px-3 py-1 text-xs font-semibold text-emerald-700 hover:bg-emerald-50 sm:self-auto"
              >
                Abrir
              </a>
            </li>
          ))}
        </ul>
      )}

      <form className="mt-4 grid gap-3 border-t border-slate-100 pt-4 sm:grid-cols-[1fr_1fr_auto]" onSubmit={handleSubmit}>
        <div>
          <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="tf-tipo">
            Tipo
          </label>
          <select
            id="tf-tipo"
            value={tipoArchivo}
            onChange={(event) => setTipoArchivo(event.target.value as TipoArchivo)}
            className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
          >
            {ARCHIVO_OPTIONS.map((option) => (
              <option key={option} value={option}>
                {TIPO_ARCHIVO_LABEL[option]}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="tf-version">
            Versión
          </label>
          <input
            id="tf-version"
            value={version}
            onChange={(event) => setVersion(event.target.value)}
            maxLength={40}
            className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
          />
        </div>

        <div>
          <label className="mb-1 block text-xs font-medium text-slate-600" htmlFor="tf-file">
            Archivo
          </label>
          <input
            id="tf-file"
            type="file"
            accept=".png,.jpg,.jpeg,.webp,.pdf,.dwg,.dxf"
            onChange={(event) => setFile(event.target.files?.[0] ?? null)}
            className="w-full rounded-lg border border-slate-300 px-2 py-1.5 text-xs file:mr-2 file:rounded file:border-0 file:bg-slate-100 file:px-2 file:py-1 file:text-xs file:font-medium"
          />
        </div>

        <div className="sm:col-span-3 sm:justify-self-end">
          <Button type="submit" size="sm" disabled={isUploading}>
            {isUploading ? 'Subiendo…' : 'Subir archivo'}
          </Button>
        </div>
      </form>
    </section>
  );
}

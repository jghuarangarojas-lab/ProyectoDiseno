import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import toast from 'react-hot-toast';
import { Button } from '../../components/common/Button';
import { ServicesNav } from '../../components/services/ServicesNav';
import { TechnicalFilesViewer } from '../../components/services/TechnicalFilesViewer';
import { CustomInstallmentsBuilder } from '../../components/services/CustomInstallmentsBuilder';
import { DigitalSignatureModal } from '../../components/services/DigitalSignatureModal';
import {
  ESTADO_PAGO_LABEL,
  ESTADO_PAGO_STYLE,
  ESTADO_PROYECTO_LABEL,
  ESTADO_PROYECTO_STYLE,
  formatCurrency,
  formatDate,
  formatDateTime,
} from '../../components/services/serviceUtils';
import { servicesApi, toServicesUserMessage } from '../../services/servicesApi';
import type { ProyectoDetail, SignContractRequest } from '../../types/services.types';

export function ProjectDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [proyecto, setProyecto] = useState<ProyectoDetail | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [presupuesto, setPresupuesto] = useState('');
  const [descripcionTecnica, setDescripcionTecnica] = useState('');
  const [comentariosCliente, setComentariosCliente] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isSigning, setIsSigning] = useState(false);
  const [isSignatureOpen, setIsSignatureOpen] = useState(false);
  const [payingId, setPayingId] = useState<string | null>(null);

  const loadProject = useCallback(async () => {
    if (!id) return;

    setIsLoading(true);
    setError(null);
    try {
      const data = await servicesApi.getProject(id);
      setProyecto(data);
      setPresupuesto(data.presupuestoTotal > 0 ? String(data.presupuestoTotal) : '');
      setDescripcionTecnica(data.descripcionTecnica ?? '');
      setComentariosCliente(data.comentariosCliente ?? '');
    } catch (caught) {
      setError(toServicesUserMessage(caught));
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    void loadProject();
  }, [loadProject]);

  const totalPagado = useMemo(
    () =>
      proyecto
        ? proyecto.cuotas
            .filter((cuota) => cuota.estadoPago === 'Pagado')
            .reduce((sum, cuota) => sum + cuota.monto, 0)
        : 0,
    [proyecto],
  );

  const cuotasTotal = useMemo(
    () => (proyecto ? proyecto.cuotas.reduce((sum, cuota) => sum + cuota.monto, 0) : 0),
    [proyecto],
  );

  const cuotasCuadran =
    proyecto !== null &&
    proyecto.cuotas.length > 0 &&
    Math.abs(cuotasTotal - proyecto.presupuestoTotal) < 0.005;

  const handleProposal = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!proyecto) return;

    const monto = Number(presupuesto);
    if (!descripcionTecnica.trim() || !Number.isFinite(monto) || monto <= 0) {
      toast.error('Ingresa un presupuesto mayor a cero y la propuesta técnica.');
      return;
    }

    setIsSubmitting(true);
    try {
      await servicesApi.updateProposal(proyecto.id, {
        presupuestoTotal: monto,
        descripcionTecnica: descripcionTecnica.trim(),
        avanzarEstado: 'PresupuestoEnviado',
      });
      toast.success('Propuesta registrada y enviada al cliente.');
      await loadProject();
    } catch (caught) {
      toast.error(toServicesUserMessage(caught));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleApproveDesign = async () => {
    if (!proyecto) return;

    setIsSubmitting(true);
    try {
      await servicesApi.approveDesign(proyecto.id, comentariosCliente.trim() || null);
      toast.success('Diseño aprobado. Ya puedes definir las cuotas y firmar el contrato.');
      await loadProject();
    } catch (caught) {
      toast.error(toServicesUserMessage(caught));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleSign = async (payload: SignContractRequest) => {
    if (!proyecto) return;

    setIsSigning(true);
    try {
      await servicesApi.signContract(proyecto.id, payload);
      toast.success('Contrato firmado correctamente.');
      setIsSignatureOpen(false);
      await loadProject();
    } catch (caught) {
      toast.error(toServicesUserMessage(caught));
    } finally {
      setIsSigning(false);
    }
  };

  const handlePay = async (cuotaId: string) => {
    setPayingId(cuotaId);
    try {
      await servicesApi.payInstallment(cuotaId);
      toast.success('Cuota marcada como pagada.');
      await loadProject();
    } catch (caught) {
      toast.error(toServicesUserMessage(caught));
    } finally {
      setPayingId(null);
    }
  };

  const handleDownloadPdf = async () => {
    if (!proyecto) return;

    try {
      const blob = await servicesApi.getContractPdf(proyecto.id);
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = `contrato-${proyecto.codigoProyecto}.pdf`;
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
    } catch (caught) {
      toast.error(toServicesUserMessage(caught));
    }
  };

  if (isLoading) {
    return (
      <div className="min-h-screen bg-slate-50">
        <ServicesNav />
        <div className="mx-auto max-w-5xl space-y-3 px-4 py-6">
          <div className="h-32 animate-pulse rounded-xl bg-slate-200" />
          <div className="h-48 animate-pulse rounded-xl bg-slate-200" />
        </div>
      </div>
    );
  }

  if (error || !proyecto) {
    return (
      <div className="min-h-screen bg-slate-50">
        <ServicesNav />
        <div className="mx-auto max-w-xl px-4 py-10 text-center">
          <p className="text-sm text-rose-600">{error ?? 'No se encontró el proyecto.'}</p>
          <div className="mt-4 flex justify-center gap-2">
            <Button variant="secondary" onClick={() => void loadProject()}>
              Reintentar
            </Button>
            <Button onClick={() => navigate('/services/projects')}>Volver a proyectos</Button>
          </div>
        </div>
      </div>
    );
  }

  const mostrarFormularioPropuesta =
    proyecto.estado === 'Solicitud' || proyecto.estado === 'VisitaTecnica';

  return (
    <div className="min-h-screen bg-slate-50">
      <ServicesNav />

      <main className="mx-auto max-w-5xl px-4 py-6">
        <Link to="/services/projects" className="text-sm font-medium text-emerald-700 hover:underline">
          ← Volver a proyectos
        </Link>

        <header className="mt-3 rounded-xl border border-slate-200 bg-white p-4 shadow-sm sm:p-6">
          <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <span className={`rounded-full px-2.5 py-1 text-xs font-semibold ${ESTADO_PROYECTO_STYLE[proyecto.estado]}`}>
                  {ESTADO_PROYECTO_LABEL[proyecto.estado]}
                </span>
                <span className="font-mono text-xs text-slate-400">{proyecto.codigoProyecto}</span>
              </div>
              <h1 className="mt-2 text-2xl font-bold text-slate-900">{proyecto.nombreProyecto}</h1>
              <p className="text-sm text-slate-500">{proyecto.direccionObra}</p>
              <p className="mt-1 text-xs text-slate-400">
                Cliente: {proyecto.clienteId.slice(0, 8)}… · Servicio: {proyecto.servicioNombre ?? '—'} ·
                Actualizado {formatDate(proyecto.fechaActualizacion)}
              </p>
            </div>

            <div className="shrink-0 rounded-lg bg-emerald-50 px-4 py-3 sm:text-right">
              <p className="text-[11px] uppercase tracking-wide text-emerald-700">Presupuesto total</p>
              <p className="text-2xl font-bold text-emerald-800">
                {formatCurrency(proyecto.presupuestoTotal)}
              </p>
              <p className="text-xs text-emerald-700">
                Pagado {formatCurrency(totalPagado)} · Saldo{' '}
                {formatCurrency(Math.max(0, proyecto.presupuestoTotal - totalPagado))}
              </p>
            </div>
          </div>

          <div className="mt-4 flex flex-wrap gap-2">
            {proyecto.estado === 'PresupuestoEnviado' && (
              <Button onClick={() => void handleApproveDesign()} disabled={isSubmitting}>
                {isSubmitting ? 'Aprobando…' : 'Aprobar diseño'}
              </Button>
            )}

            {proyecto.estado === 'DisenoAprobado' && (
              <Button
                onClick={() => setIsSignatureOpen(true)}
                disabled={!cuotasCuadran}
                title={
                  cuotasCuadran
                    ? 'Firmar contrato'
                    : 'Define un cronograma de cuotas que sume exactamente el presupuesto'
                }
              >
                Firmar contrato digitalmente
              </Button>
            )}

            {proyecto.contrato && (
              <Button variant="secondary" onClick={() => void handleDownloadPdf()}>
                Descargar contrato PDF
              </Button>
            )}
          </div>

          {proyecto.estado === 'DisenoAprobado' && !cuotasCuadran && (
            <p className="mt-2 rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-800">
              Para firmar, registra cuotas cuya suma sea exactamente{' '}
              {formatCurrency(proyecto.presupuestoTotal)}.
            </p>
          )}
        </header>

        <div className="mt-4 grid gap-4 lg:grid-cols-2">
          <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
            <h2 className="text-base font-semibold text-slate-900">Requerimiento del cliente</h2>
            <p className="mt-2 whitespace-pre-line text-sm text-slate-600">
              {proyecto.descripcionRequerimiento}
            </p>
            {proyecto.comentariosCliente && (
              <div className="mt-3 rounded-lg bg-emerald-50 p-3 text-sm text-emerald-900">
                <p className="text-xs font-semibold uppercase tracking-wide text-emerald-700">
                  Comentarios del cliente
                </p>
                <p className="mt-1 whitespace-pre-line">{proyecto.comentariosCliente}</p>
              </div>
            )}
          </section>

          <section className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
            <h2 className="text-base font-semibold text-slate-900">Propuesta técnica</h2>
            {proyecto.descripcionTecnica ? (
              <p className="mt-2 whitespace-pre-line text-sm text-slate-600">
                {proyecto.descripcionTecnica}
              </p>
            ) : (
              <p className="mt-2 text-sm text-slate-500">
                Aún no se ha registrado la propuesta técnica del paisajista.
              </p>
            )}
          </section>
        </div>

        {mostrarFormularioPropuesta && (
          <section className="mt-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
            <h2 className="text-base font-semibold text-slate-900">Registrar propuesta</h2>
            <p className="mt-1 text-xs text-slate-500">
              Define el presupuesto y la propuesta técnica. Al guardar, el proyecto pasa a
              “Presupuesto enviado”.
            </p>
            <form className="mt-3 grid gap-3 sm:grid-cols-[10rem_1fr]" onSubmit={handleProposal}>
              <div>
                <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="pd-presupuesto">
                  Presupuesto (S/)
                </label>
                <input
                  id="pd-presupuesto"
                  type="number"
                  min="0.01"
                  step="0.01"
                  value={presupuesto}
                  onChange={(event) => setPresupuesto(event.target.value)}
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                  required
                />
              </div>
              <div>
                <label className="mb-1 block text-sm font-medium text-slate-700" htmlFor="pd-descripcion">
                  Propuesta técnica
                </label>
                <textarea
                  id="pd-descripcion"
                  value={descripcionTecnica}
                  onChange={(event) => setDescripcionTecnica(event.target.value)}
                  rows={3}
                  maxLength={4000}
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
                  required
                />
              </div>
              <div className="sm:col-span-2 sm:justify-self-end">
                <Button type="submit" disabled={isSubmitting}>
                  {isSubmitting ? 'Guardando…' : 'Enviar propuesta'}
                </Button>
              </div>
            </form>
          </section>
        )}

        {proyecto.estado === 'PresupuestoEnviado' && (
          <section className="mt-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
            <h2 className="text-base font-semibold text-slate-900">Aprobación del diseño</h2>
            <p className="mt-1 text-xs text-slate-500">
              Registra los comentarios del cliente y aprueba el diseño para habilitar el contrato.
            </p>
            <div className="mt-3 flex flex-col gap-2 sm:flex-row">
              <input
                value={comentariosCliente}
                onChange={(event) => setComentariosCliente(event.target.value)}
                maxLength={2000}
                placeholder="Comentarios del cliente (opcional)"
                className="min-w-0 flex-1 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-emerald-500 focus:outline-none"
              />
              <Button onClick={() => void handleApproveDesign()} disabled={isSubmitting}>
                Aprobar diseño
              </Button>
            </div>
          </section>
        )}

        <div className="mt-4">
          <CustomInstallmentsBuilder proyecto={proyecto} onSaved={loadProject} />
        </div>

        {proyecto.cuotas.length > 0 && (
          <section className="mt-4 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
            <h2 className="mb-3 text-base font-semibold text-slate-900">Cuotas del proyecto</h2>
            <div className="overflow-x-auto">
              <table className="min-w-full text-sm">
                <thead className="text-left text-xs uppercase tracking-wide text-slate-400">
                  <tr>
                    <th className="py-2 pr-3">N°</th>
                    <th className="py-2 pr-3">Concepto</th>
                    <th className="py-2 pr-3">Vencimiento</th>
                    <th className="py-2 pr-3 text-right">Monto</th>
                    <th className="py-2 pr-3">Estado</th>
                    <th className="py-2" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {proyecto.cuotas.map((cuota) => (
                    <tr key={cuota.id}>
                      <td className="py-2 pr-3 text-slate-500">{cuota.numeroCuota}</td>
                      <td className="py-2 pr-3 font-medium text-slate-800">{cuota.concepto}</td>
                      <td className="py-2 pr-3 text-slate-600">{formatDate(cuota.fechaVencimiento)}</td>
                      <td className="py-2 pr-3 text-right font-semibold text-slate-900">
                        {formatCurrency(cuota.monto)}
                      </td>
                      <td className="py-2 pr-3">
                        <span className={`rounded-full px-2 py-0.5 text-xs font-semibold ${ESTADO_PAGO_STYLE[cuota.estadoPago]}`}>
                          {ESTADO_PAGO_LABEL[cuota.estadoPago]}
                        </span>
                      </td>
                      <td className="py-2 text-right">
                        {cuota.estadoPago !== 'Pagado' && (
                          <Button
                            size="sm"
                            variant="secondary"
                            onClick={() => void handlePay(cuota.id)}
                            disabled={payingId === cuota.id}
                          >
                            {payingId === cuota.id ? 'Pagando…' : 'Marcar pagada'}
                          </Button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        )}

        <div className="mt-4">
          <TechnicalFilesViewer
            projectId={proyecto.id}
            files={proyecto.archivosTecnicos}
            onUploaded={loadProject}
          />
        </div>

        {proyecto.contrato && (
          <section className="mt-4 rounded-xl border border-emerald-200 bg-emerald-50/60 p-4 shadow-sm">
            <h2 className="text-base font-semibold text-emerald-900">Contrato firmado</h2>
            <dl className="mt-2 grid gap-2 text-sm sm:grid-cols-2">
              <div>
                <dt className="text-xs uppercase tracking-wide text-emerald-700">Fecha de firma</dt>
                <dd className="text-emerald-950">{formatDateTime(proyecto.contrato.fechaFirma)}</dd>
              </div>
              <div>
                <dt className="text-xs uppercase tracking-wide text-emerald-700">Firmado por</dt>
                <dd className="text-emerald-950">{proyecto.contrato.firmadoPor ?? 'Cliente'}</dd>
              </div>
              <div>
                <dt className="text-xs uppercase tracking-wide text-emerald-700">IP registrada</dt>
                <dd className="font-mono text-xs text-emerald-950">{proyecto.contrato.ipCliente}</dd>
              </div>
              <div>
                <dt className="text-xs uppercase tracking-wide text-emerald-700">GPS</dt>
                <dd className="text-emerald-950">{proyecto.contrato.coordenadasGps ?? 'No registrado'}</dd>
              </div>
              <div className="sm:col-span-2">
                <dt className="text-xs uppercase tracking-wide text-emerald-700">Hash SHA-256</dt>
                <dd className="break-all font-mono text-[11px] text-emerald-950">
                  {proyecto.contrato.hashSha256}
                </dd>
              </div>
            </dl>
            <div className="mt-3">
              <Button size="sm" variant="secondary" onClick={() => void handleDownloadPdf()}>
                Descargar contrato PDF
              </Button>
            </div>
          </section>
        )}
      </main>

      <DigitalSignatureModal
        isOpen={isSignatureOpen}
        proyectoNombre={proyecto.nombreProyecto}
        isSubmitting={isSigning}
        onClose={() => setIsSignatureOpen(false)}
        onConfirm={handleSign}
      />
    </div>
  );
}

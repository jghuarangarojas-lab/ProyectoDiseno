/** Tipos del módulo de servicios (ms-services) de Jardinería Lurín Smart. */

export type CategoriaServicio = 'Paisajismo' | 'Mantenimiento' | 'ControlPlagas';

export type EstadoProyecto =
  | 'Solicitud'
  | 'VisitaTecnica'
  | 'PresupuestoEnviado'
  | 'DisenoAprobado'
  | 'Contratado'
  | 'EnEjecucion'
  | 'Finalizado'
  | 'Cancelado';

export type TipoArchivo = 'Plano2D' | 'Render3D' | 'FichaTecnica';

export type EstadoPago = 'Pendiente' | 'Pagado' | 'Vencido';

export type EstadoPagoCita = 'Pendiente' | 'Pagado';

export type TipoServicioMantenimiento =
  | 'Poda'
  | 'Fertilizacion'
  | 'Deshierbe'
  | 'InspeccionTecnica';

export type EstadoCita = 'Programada' | 'EnProceso' | 'Completada' | 'Cancelada';

export interface ServicioCatalogo {
  id: string;
  nombre: string;
  descripcion: string;
  categoria: CategoriaServicio;
  precioReferencial: number;
  imagenUrl: string | null;
  activo: boolean;
}

export interface ArchivoTecnico {
  id: string;
  proyectoId: string;
  nombreArchivo: string;
  tipoArchivo: TipoArchivo;
  urlArchivo: string;
  version: string;
  fechaSubida: string;
}

export interface CuotaPago {
  id: string;
  proyectoId: string;
  numeroCuota: number;
  concepto: string;
  monto: number;
  fechaVencimiento: string;
  estadoPago: EstadoPago;
  fechaPago: string | null;
}

export interface Contrato {
  id: string;
  proyectoId: string;
  fechaFirma: string;
  ipCliente: string;
  coordenadasGps: string | null;
  hashSha256: string;
  pdfUrl: string;
  firmadoPor: string | null;
}

export interface ProyectoSummary {
  id: string;
  codigoProyecto: string;
  clienteId: string;
  servicioCatalogoId: string;
  nombreProyecto: string;
  direccionObra: string;
  estado: EstadoProyecto;
  presupuestoTotal: number;
  fechaCreacion: string;
  totalArchivos: number;
  totalCuotas: number;
  montoPagado: number;
  tieneContrato: boolean;
}

export interface ProyectoDetail {
  id: string;
  codigoProyecto: string;
  clienteId: string;
  servicioCatalogoId: string;
  servicioNombre: string | null;
  nombreProyecto: string;
  descripcionRequerimiento: string;
  descripcionTecnica: string | null;
  direccionObra: string;
  presupuestoTotal: number;
  estado: EstadoProyecto;
  fechaCreacion: string;
  fechaActualizacion: string;
  comentariosCliente: string | null;
  archivosTecnicos: ArchivoTecnico[];
  cuotas: CuotaPago[];
  contrato: Contrato | null;
}

export interface CreateProyectoRequest {
  clienteId: string;
  servicioCatalogoId: string;
  nombreProyecto: string;
  descripcionRequerimiento: string;
  direccionObra: string;
}

export interface UpdateProposalRequest {
  presupuestoTotal: number;
  descripcionTecnica: string;
  avanzarEstado?: EstadoProyecto | null;
}

export interface ApproveDesignRequest {
  comentariosCliente?: string | null;
}

export interface CuotaInput {
  numeroCuota: number;
  concepto: string;
  monto: number;
  fechaVencimiento: string;
}

export interface SetInstallmentsRequest {
  cuotas: CuotaInput[];
}

export interface SignContractRequest {
  firmaClienteBase64: string;
  coordenadasGps?: string | null;
}

export interface CitaCalendario {
  id: string;
  clienteId: string;
  proyectoId: string | null;
  jardineroId: string;
  tipoServicio: TipoServicioMantenimiento;
  fechaInicio: string;
  fechaFin: string;
  direccion: string;
  estadoPago: EstadoPagoCita;
  estadoCita: EstadoCita;
  notasCampo: string | null;
}

export interface CreateCitaRequest {
  clienteId: string;
  proyectoId?: string | null;
  jardineroId: string;
  tipoServicio: TipoServicioMantenimiento;
  fechaInicio: string;
  fechaFin: string;
  direccion: string;
  estadoPago: EstadoPagoCita;
}

export interface UpdateCitaStatusRequest {
  estadoCita: EstadoCita;
  estadoPago?: EstadoPagoCita | null;
  notasCampo?: string | null;
}

export interface AppointmentFilters {
  start?: string;
  end?: string;
  jardineroId?: string;
  tipoServicio?: TipoServicioMantenimiento;
  estadoPago?: EstadoPagoCita;
}

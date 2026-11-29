export type EstadoCaja = 'Abierta' | 'Cerrada';
export type TipoVenta = 'Minorista' | 'Mayorista';
export type TipoComprobante = 'Boleta' | 'Factura';
export type ClienteTipoDoc = 'DNI' | 'RUC' | 'SinDocumento';
export type MedioPago = 'Efectivo' | 'TarjetaPOS' | 'BilleteraDigital';
export type TipoItem = 'PlantaLote' | 'Insumo';
export type EstadoSunat =
  | 'Borrador'
  | 'EnviadoSunat'
  | 'Aceptado'
  | 'Rechazado'
  | 'EnContingencia';

/** Estado lógico de la venta (se reconstruye desde el outbox del backend). */
export type EstadoVenta =
  | 'Confirmada'
  | 'PendienteReintentoDelivery'
  | 'Compensada'
  | 'Fallida';

export interface CajaTurno {
  id: string;
  cajeroId: string;
  fechaApertura: string;
  fechaCierre: string | null;
  montoInicial: number;
  totalVentasEfectivo: number;
  totalVentasDigital: number;
  totalVentas: number;
  montoEsperadoEfectivo: number;
  montoFinalReal: number | null;
  diferencia: number | null;
  estado: EstadoCaja;
}

export interface CatalogProduct {
  productoId: string;
  sku: string;
  nombre: string;
  categoria: string;
  precioMinorista: number;
  precioMayorista: number;
  stockDisponible: number;
  imagenUrl: string | null;
  tipoItem: TipoItem;
}

export interface CatalogResponse {
  items: CatalogProduct[];
  wholesaleMinimumQuantity: number;
  wholesaleDiscountPercent: number;
}

export interface CartLine {
  product: CatalogProduct;
  quantity: number;
}

export interface CustomerForm {
  tipoDoc: ClienteTipoDoc;
  numeroDoc: string;
  nombre: string;
}

export interface DatosEnvioPayload {
  clienteTelefono: string;
  direccionEntrega: string;
  distrito: string;
  referenciaUbicacion?: string;
  notasEspeciales?: string;
  pesoTotalKg: number;
  volumenTotalM3: number;
}

export interface CheckoutResult {
  medioPago: MedioPago;
  montoRecibido: number;
  requiereEnvio: boolean;
  datosEnvio?: DatosEnvioPayload;
}

export interface CreateVentaPosPayload {
  tipoVenta: TipoVenta;
  tipoComprobante: TipoComprobante;
  cliente: {
    clienteId: null;
    tipoDoc: ClienteTipoDoc;
    numeroDoc: string | null;
    nombre: string;
  };
  medioPago: MedioPago;
  montoRecibido: number;
  requiereEnvio: boolean;
  datosEnvio?: DatosEnvioPayload;
  items: Array<{
    productoId: string;
    sku: string;
    productoNombre: string;
    tipoItem: TipoItem;
    cantidad: number;
    precioUnitario: number;
  }>;
}

export interface DetalleVenta {
  id: string;
  productoId: string;
  sku: string;
  productoNombre: string;
  tipoItem: TipoItem;
  cantidad: number;
  precioUnitario: number;
  descuentoItem: number;
  subtotalItem: number;
}

export interface Comprobante {
  id: string;
  ventaId: string;
  serie: string;
  numeroCorrelativo: number;
  numeroCompleto: string;
  tipo: TipoComprobante;
  estadoSunat: EstadoSunat;
  xmlDigestValue: string;
  cdrResponse: string | null;
  qrData: string;
  pdfUrl: string;
  fechaEmision: string;
}

export interface VentaSummary {
  id: string;
  codigoVenta: string;
  fechaVenta: string;
  clienteNombre: string;
  clienteTipoDoc: ClienteTipoDoc;
  clienteNumeroDoc: string | null;
  tipoVenta: TipoVenta;
  medioPago: MedioPago;
  subtotal: number;
  descuentoTotal: number;
  igv: number;
  total: number;
  requiereEnvio: boolean;
  tipoComprobante: TipoComprobante | null;
  serie: string | null;
  numeroCorrelativo: number | null;
  numeroComprobante: string | null;
  estadoSunat: EstadoSunat | null;
  estadoVenta?: EstadoVenta;
}

/** Venta con orden de entrega pendiente (outbox JSON del backend). */
export interface PendingDelivery {
  ventaId: string;
  codigoVenta: string;
  estadoVenta: EstadoVenta;
  deliveryError: string | null;
  attempts: number;
  nextAttemptAtUtc: string;
}

export interface VentaDetail {
  id: string;
  codigoVenta: string;
  cajaTurnoId: string;
  fechaVenta: string;
  clienteId: string | null;
  clienteNombre: string;
  clienteTipoDoc: ClienteTipoDoc;
  clienteNumeroDoc: string | null;
  cajeroId: string;
  tipoVenta: TipoVenta;
  subtotal: number;
  descuentoTotal: number;
  igv: number;
  total: number;
  medioPago: MedioPago;
  montoRecibido: number;
  vuelto: number;
  requiereEnvio: boolean;
  items: DetalleVenta[];
  comprobante: Comprobante | null;
  deliveryOrderId: string | null;
  deliveryError: string | null;
  estadoVenta: EstadoVenta;
  deliveryRetryAttempts: number;
}

export interface SalesQuery {
  fechaInicio?: string;
  fechaFin?: string;
  tipoComprobante?: string;
  estadoSunat?: string;
  page?: number;
  pageSize?: number;
}

export interface SaleTotals {
  opGravada: number;
  descuento: number;
  igv: number;
  total: number;
}

export const ESTADO_SUNAT_LABELS: Record<EstadoSunat, string> = {
  Borrador: 'Borrador',
  EnviadoSunat: 'Enviado',
  Aceptado: 'Aceptado',
  Rechazado: 'Rechazado',
  EnContingencia: 'En contingencia',
};

export const MEDIO_PAGO_LABELS: Record<MedioPago, string> = {
  Efectivo: 'Efectivo',
  TarjetaPOS: 'Tarjeta POS',
  BilleteraDigital: 'Billetera digital',
};

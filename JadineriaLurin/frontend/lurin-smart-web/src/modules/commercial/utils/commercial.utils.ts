import type {
  CartLine,
  CatalogProduct,
  EstadoSunat,
  MedioPago,
  TipoComprobante,
  TipoVenta,
} from '../types/commercial.types';

const PEN = new Intl.NumberFormat('es-PE', {
  style: 'currency',
  currency: 'PEN',
  minimumFractionDigits: 2,
});

const DATE_TIME = new Intl.DateTimeFormat('es-PE', {
  dateStyle: 'short',
  timeStyle: 'short',
});

const DATE_ONLY = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium' });

/** Normaliza texto para búsquedas: sin acentos, sin ñ y en minúsculas. */
export const normalizeSearchText = (value: string): string =>
  value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/ñ/g, 'n')
    .toLocaleLowerCase('es-PE')
    .trim();

/** Formatea un monto en soles (S/ 12.50). */
export const money = (value: number): string => PEN.format(Number.isFinite(value) ? value : 0);

/** Clave estable por intento de cobro: evita ventas duplicadas por doble clic. */
export const createIdempotencyKey = (): string => {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `${Date.now()}-${Math.random().toString(36).slice(2)}`;
};

/** Redondeo monetario a dos decimales, igual que el dominio (.NET AwayFromZero). */
export const round2 = (value: number): number => {
  const factor = 100;
  const scaled = value * factor;
  const rounded = scaled >= 0 ? Math.floor(scaled + 0.5) : Math.ceil(scaled - 0.5);
  return rounded / factor;
};

export const formatDateTime = (value: string): string => {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? '—' : DATE_TIME.format(date);
};

export const formatDate = (value: string): string => {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? '—' : DATE_ONLY.format(date);
};

export const unitPriceFor = (product: CatalogProduct, tipoVenta: TipoVenta): number =>
  tipoVenta === 'Mayorista' ? product.precioMayorista : product.precioMinorista;

export interface LineTotals {
  unitPrice: number;
  gross: number;
  discount: number;
  subtotal: number;
}

/**
 * Calcula una línea replicando la regla del dominio:
 * - La tarifa (minorista/mayorista) define el precio unitario.
 * - Solo la venta mayorista aplica descuento por volumen cuando la cantidad
 *   alcanza el mínimo configurado.
 */
export const calculateLine = (
  line: CartLine,
  tipoVenta: TipoVenta,
  wholesaleMinimumQuantity: number,
  wholesaleDiscountPercent: number,
): LineTotals => {
  const unitPrice = unitPriceFor(line.product, tipoVenta);
  const gross = round2(unitPrice * line.quantity);
  const appliesWholesale =
    tipoVenta === 'Mayorista' &&
    line.quantity >= wholesaleMinimumQuantity &&
    wholesaleDiscountPercent > 0;
  const discount = appliesWholesale ? round2((gross * wholesaleDiscountPercent) / 100) : 0;

  return {
    unitPrice,
    gross,
    discount,
    subtotal: round2(gross - discount),
  };
};

export interface CartTotals {
  opGravada: number;
  descuento: number;
  igv: number;
  total: number;
  unidades: number;
}

export const calculateCartTotals = (
  lines: CartLine[],
  tipoVenta: TipoVenta,
  wholesaleMinimumQuantity: number,
  wholesaleDiscountPercent: number,
): CartTotals => {
  let total = 0;
  let descuento = 0;
  let unidades = 0;

  for (const line of lines) {
    const totals = calculateLine(
      line,
      tipoVenta,
      wholesaleMinimumQuantity,
      wholesaleDiscountPercent,
    );
    total += totals.subtotal;
    descuento += totals.discount;
    unidades += line.quantity;
  }

  total = round2(total);
  descuento = round2(descuento);
  const opGravada = round2(total / 1.18);
  const igv = round2(total - opGravada);

  return { opGravada, descuento, igv, total, unidades };
};

export const DOCUMENT_LABEL: Record<TipoComprobante, string> = {
  Boleta: 'Boleta electrónica',
  Factura: 'Factura electrónica',
};

export const PAYMENT_LABEL: Record<MedioPago, string> = {
  Efectivo: 'Efectivo',
  TarjetaPOS: 'Tarjeta POS',
  BilleteraDigital: 'Billetera digital',
};

export const SUNAT_BADGE: Record<EstadoSunat, string> = {
  Borrador: 'bg-slate-100 text-slate-600 ring-slate-200',
  EnviadoSunat: 'bg-blue-50 text-blue-700 ring-blue-200',
  Aceptado: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
  Rechazado: 'bg-red-50 text-red-700 ring-red-200',
  EnContingencia: 'bg-amber-50 text-amber-700 ring-amber-200',
};

export const SUNAT_LABEL: Record<EstadoSunat, string> = {
  Borrador: 'Borrador',
  EnviadoSunat: 'Enviado',
  Aceptado: 'Aceptado',
  Rechazado: 'Rechazado',
  EnContingencia: 'Contingencia',
};

export const CATEGORY_STYLES: Record<string, string> = {
  Plantas: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
  Sustratos: 'bg-amber-50 text-amber-700 ring-amber-200',
  Macetas: 'bg-orange-50 text-orange-700 ring-orange-200',
  Fertilizantes: 'bg-lime-50 text-lime-700 ring-lime-200',
  Herramientas: 'bg-slate-100 text-slate-600 ring-slate-200',
  Riego: 'bg-sky-50 text-sky-700 ring-sky-200',
};

export const categoryStyle = (category: string): string =>
  CATEGORY_STYLES[category] ?? 'bg-violet-50 text-violet-700 ring-violet-200';

/** Códigos usados por el backend para poder filtrar el historial. */
export const TIPO_COMPROBANTE_OPTIONS: Array<{ value: TipoComprobante; label: string }> = [
  { value: 'Boleta', label: 'Boleta' },
  { value: 'Factura', label: 'Factura' },
];

export const ESTADO_SUNAT_OPTIONS: Array<{ value: EstadoSunat; label: string }> = [
  { value: 'Aceptado', label: 'Aceptado' },
  { value: 'EnviadoSunat', label: 'Enviado' },
  { value: 'EnContingencia', label: 'Contingencia' },
  { value: 'Rechazado', label: 'Rechazado' },
  { value: 'Borrador', label: 'Borrador' },
];

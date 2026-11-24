export type TipoCatalogo = 'Planta' | 'Insumo';
export type TipoPlanta = 'Ornamental' | 'Frutal' | 'Suculenta' | 'CubreSuelos' | 'Arbol';
export type EstadoLote =
  | 'EnGerminacion'
  | 'Crecimiento'
  | 'DisponibleVenta'
  | 'Cuarentena'
  | 'Agotado'
  | 'Vencido';
export type CausaMerma =
  | 'Plaga'
  | 'HongoEnfermedad'
  | 'EstresHidrico'
  | 'DanoMecanico'
  | 'Vencimiento';
export type TipoInsumo =
  | 'Sustrato'
  | 'Maceta'
  | 'Fertilizante'
  | 'Agroquimico'
  | 'Herramienta';
export type NivelAlerta = 'Normal' | 'PorVencer' | 'Vencido';

export interface CatalogItem {
  id: string;
  sku: string;
  nombre: string;
  nombreCientifico: string | null;
  categoria: string;
  tipo: TipoCatalogo;
  tipoDetalle: string | null;
  precioUnitario: number;
  stockDisponible: number;
  unidadMedida: string;
  imagenUrl: string | null;
  lotesDisponibles: number;
  especieId: string | null;
  insumoId: string | null;
}

export interface Categoria {
  id: string;
  nombre: string;
  descripcion: string | null;
  tipoCatalogo: TipoCatalogo;
  activo: boolean;
}

export interface EspecieVegetal {
  id: string;
  categoriaId: string;
  sku: string;
  nombreComun: string;
  nombreCientifico: string;
  tipoPlanta: TipoPlanta;
  tiempoMaduracionDias: number;
  precioUnitario: number;
  imagenUrl: string | null;
  activo: boolean;
  stockDisponible: number;
}

export interface LoteCultivo {
  id: string;
  codigoLote: string;
  especieId: string;
  especieNombre: string;
  especieSku: string;
  cantidadInicial: number;
  cantidadActual: number;
  fechaSiembra: string;
  fechaVencimiento: string;
  estado: EstadoLote;
  sector: string;
  naveInvernadero: string;
  mesaBancal: string;
  diasRestantes: number;
  nivelAlerta: NivelAlerta;
}

export interface RegistroMerma {
  id: string;
  loteId: string;
  codigoLote: string;
  cantidadAfectada: number;
  causa: CausaMerma;
  fechaRegistro: string;
  evidenciaFotograficaUrl: string;
  observaciones: string | null;
  registradoPorUserId: string;
}

export interface ProductoInsumo {
  id: string;
  categoriaId: string;
  sku: string;
  nombre: string;
  tipoInsumo: TipoInsumo;
  stockActual: number;
  stockMinimo: number;
  precioUnitario: number;
  unidadMedida: string;
  fechaVencimiento: string | null;
  imagenUrl: string | null;
  activo: boolean;
  bajoStock: boolean;
  diasParaVencimiento: number;
}

export interface InventoryDashboard {
  plantasDisponibles: number;
  lotesPorVencer: number;
  lotesVencidos: number;
  mermasDelMes: number;
  alertasStock: number;
}

export interface CreateLotePayload {
  codigoLote: string;
  especieId: string;
  cantidadInicial: number;
  fechaSiembra: string;
  fechaVencimiento: string;
  estado: EstadoLote;
  sector: string;
  naveInvernadero: string;
  mesaBancal: string;
}

export interface UpdateLotePayload {
  estado?: EstadoLote;
  sector?: string;
  naveInvernadero?: string;
  mesaBancal?: string;
}

export interface CreateMermaPayload {
  loteId: string;
  cantidadAfectada: number;
  causa: CausaMerma;
  observaciones?: string;
  evidenciaFoto: File;
}

export interface RestockPayload {
  cantidadIngreso: number;
  nuevaFechaVencimiento?: string | null;
}

export interface LowStockAlert {
  productId: string;
  sku: string;
  commonName: string;
  category: string;
  stockAvailable: number;
  stockMinimum: number;
  suggestedOrderQuantity: number;
  detectedAtUtc: string;
}

export interface ExpirationAlert {
  loteId: string;
  codigoLote: string;
  especieId: string;
  diasRestantes: number;
  fechaVencimiento: string;
  nivelAlerta: NivelAlerta;
  detectedAtUtc: string;
}

export const ESTADOS_LOTE: EstadoLote[] = [
  'DisponibleVenta',
  'Crecimiento',
  'Cuarentena',
  'Vencido',
];

export const CAUSAS_MERMA: { value: CausaMerma; label: string }[] = [
  { value: 'Plaga', label: 'Plaga' },
  { value: 'HongoEnfermedad', label: 'Hongo / enfermedad' },
  { value: 'EstresHidrico', label: 'Estrés hídrico' },
  { value: 'DanoMecanico', label: 'Daño mecánico' },
  { value: 'Vencimiento', label: 'Vencimiento' },
];

export const TIPOS_INSUMO: TipoInsumo[] = [
  'Sustrato',
  'Maceta',
  'Fertilizante',
  'Agroquimico',
  'Herramienta',
];

export const TIPO_INSUMO_LABEL: Record<TipoInsumo, string> = {
  Sustrato: 'Sustratos',
  Maceta: 'Macetas',
  Fertilizante: 'Fertilizantes',
  Agroquimico: 'Agroquímicos',
  Herramienta: 'Herramientas',
};

export const ESTADO_LOTE_LABEL: Record<EstadoLote, string> = {
  EnGerminacion: 'En germinación',
  Crecimiento: 'Crecimiento',
  DisponibleVenta: 'Disponible para venta',
  Cuarentena: 'Cuarentena',
  Agotado: 'Agotado',
  Vencido: 'Vencido',
};

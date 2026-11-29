/** Vista común para las mermas de lotes físicos y del catálogo POS. */
export interface LossHistoryItem {
  id: string;
  fechaRegistro: string;
  referencia: string;
  sku: string | null;
  causa: string;
  causaLabel: string;
  cantidadAfectada: number;
  registradoPor: string;
  evidenciaUrl: string | null;
  origen: 'lote' | 'producto';
  observaciones: string | null;
  estado: string | null;
}

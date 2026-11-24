export type EstadoVehiculo = 'DISPONIBLE' | 'EN_RUTA' | 'MANTENIMIENTO';
export type EstadoRuta = 'PLANIFICADA' | 'EN_CURSO' | 'COMPLETADA' | 'CANCELADA';
export type EstadoOrdenDespacho =
  | 'PENDIENTE_CONSOLIDACION'
  | 'PROGRAMADO'
  | 'EN_TRANSITO'
  | 'ENTREGADO'
  | 'FALLIDO';

export const VEHICLE_STATUS_LABEL: Record<EstadoVehiculo, string> = {
  DISPONIBLE: 'Disponible',
  EN_RUTA: 'En ruta',
  MANTENIMIENTO: 'Mantenimiento',
};

export const ROUTE_STATUS_LABEL: Record<EstadoRuta, string> = {
  PLANIFICADA: 'Planificada',
  EN_CURSO: 'En curso',
  COMPLETADA: 'Completada',
  CANCELADA: 'Cancelada',
};

export const ORDER_STATUS_LABEL: Record<EstadoOrdenDespacho, string> = {
  PENDIENTE_CONSOLIDACION: 'Pendiente de consolidación',
  PROGRAMADO: 'Programado',
  EN_TRANSITO: 'En tránsito',
  ENTREGADO: 'Entregado',
  FALLIDO: 'Fallido',
};

export interface Vehiculo {
  id: string;
  placa: string;
  marcaModelo: string;
  capacidadKg: number;
  capacidadVolumenM3: number;
  estado: EstadoVehiculo;
  activo: boolean;
}

export interface CreateVehiculoDto {
  placa: string;
  marcaModelo: string;
  capacidadKg: number;
  capacidadVolumenM3: number;
}

export interface PruebaEntrega {
  id: string;
  ordenDespachoId: string;
  firmaClienteBase64: string;
  fotoEvidenciaUrl: string;
  latitud: number;
  longitud: number;
  fechaEntrega: string;
  constanciaPdfUrl: string;
  observaciones: string | null;
}

export interface OrdenDespacho {
  id: string;
  rutaDespachoId: string | null;
  ventaId: string;
  proyectoId: string | null;
  clienteNombre: string;
  clienteTelefono: string;
  direccionEntrega: string;
  distrito: string;
  referenciaUbicacion: string | null;
  notasEspeciales: string | null;
  pesoKg: number;
  volumenM3: number;
  ordenSecuencia: number;
  estado: EstadoOrdenDespacho;
  motivoFallo: string | null;
  fotoIncidenciaUrl: string | null;
  pruebaEntrega: PruebaEntrega | null;
}

/** Contrato dual: acepta los campos nuevos y el payload legacy de ms-commercial. */
export interface CreateOrdenFromSaleDto {
  ventaId?: string;
  saleId?: string;
  proyectoId?: string;
  clienteNombre?: string;
  clienteTelefono?: string;
  phone?: string;
  direccionEntrega?: string;
  address?: string;
  distrito?: string;
  district?: string;
  referenciaUbicacion?: string;
  reference?: string;
  notasEspeciales?: string;
  notes?: string;
  pesoKg?: number;
  volumenM3?: number;
  weightKg?: number;
  volumeM3?: number;
}

export interface Repartidor {
  id: string;
  nombre: string;
  telefono: string;
  activo: boolean;
}

/** Repartidor legacy reutilizado como chofer de las rutas de última milla. */
export interface DriverLegacy {
  id: string;
  name: string;
  phone: string;
  vehicleType: string;
  maxCapacity: string;
  isActive: boolean;
  activeOrders: number;
}

export interface RutaSummary {
  id: string;
  codigoRuta: string;
  fechaDespacho: string;
  zonaDestino: string;
  estadoRuta: EstadoRuta;
  vehiculoId: string;
  placaVehiculo: string | null;
  repartidorId: string;
  nombreRepartidor: string | null;
  totalParadas: number;
  paradasCompletadas: number;
  pesoTotalAsignadoKg: number;
  volumenTotalAsignadoM3: number;
}

export interface RutaDetalle {
  id: string;
  codigoRuta: string;
  fechaDespacho: string;
  zonaDestino: string;
  estadoRuta: EstadoRuta;
  vehiculo: Vehiculo | null;
  repartidor: Repartidor | null;
  pesoTotalAsignadoKg: number;
  volumenTotalAsignadoM3: number;
  ordenes: OrdenDespacho[];
}

export interface CreateRutaDespachoDto {
  vehiculoId: string;
  repartidorId: string;
  fechaDespacho: string;
  zonaDestino: string;
  ordenesIds: string[];
}

export interface ReorderStopsDto {
  paradas: Array<{ ordenDespachoId: string; nuevoOrdenSecuencia: number }>;
}

export interface PodSubmission {
  firmaBase64: string;
  foto: File;
  latitud: number;
  longitud: number;
  observaciones?: string;
}

export interface FailedDeliverySubmission {
  motivoFallo: string;
  foto?: File | null;
  reagendar: boolean;
}

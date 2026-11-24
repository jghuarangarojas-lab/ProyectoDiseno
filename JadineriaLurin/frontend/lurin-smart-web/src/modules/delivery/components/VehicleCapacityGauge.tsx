interface VehicleCapacityGaugeProps {
  capacidadKg: number;
  capacidadVolumenM3: number;
  pesoActualKg?: number;
  volumenActualM3?: number;
  compact?: boolean;
}

const format = (value: number, digits = 2) =>
  new Intl.NumberFormat('es-PE', {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(value);

export const VehicleCapacityGauge: React.FC<VehicleCapacityGaugeProps> = ({
  capacidadKg,
  capacidadVolumenM3,
  pesoActualKg = 0,
  volumenActualM3 = 0,
  compact = false,
}) => {
  const pesoPorcentaje = capacidadKg > 0 ? (pesoActualKg / capacidadKg) * 100 : 0;
  const volumenPorcentaje = capacidadVolumenM3 > 0 ? (volumenActualM3 / capacidadVolumenM3) * 100 : 0;
  const excedido = pesoPorcentaje > 100 || volumenPorcentaje > 100;

  const barColor = (porcentaje: number) =>
    porcentaje > 100 ? 'bg-red-500' : porcentaje >= 80 ? 'bg-amber-500' : 'bg-emerald-500';

  return (
    <div className={`space-y-3 ${compact ? 'text-xs' : 'text-sm'}`}>
      <div className="flex items-center justify-between">
        <span className="font-medium text-slate-600">Ocupación estimada</span>
        {excedido && (
          <span className="rounded-full bg-red-50 px-2 py-0.5 text-xs font-semibold text-red-700">
            Excede capacidad
          </span>
        )}
      </div>

      <div>
        <div className="mb-1 flex justify-between text-slate-600">
          <span>Peso</span>
          <span className="font-semibold">
            {format(pesoActualKg)} / {format(capacidadKg)} kg
          </span>
        </div>
        <div className="h-2 w-full overflow-hidden rounded-full bg-slate-200">
          <div
            className={`h-full rounded-full transition-all ${barColor(pesoPorcentaje)}`}
            style={{ width: `${Math.min(100, Math.max(0, pesoPorcentaje))}%` }}
          />
        </div>
      </div>

      <div>
        <div className="mb-1 flex justify-between text-slate-600">
          <span>Volumen</span>
          <span className="font-semibold">
            {format(volumenActualM3, 3)} / {format(capacidadVolumenM3, 3)} m³
          </span>
        </div>
        <div className="h-2 w-full overflow-hidden rounded-full bg-slate-200">
          <div
            className={`h-full rounded-full transition-all ${barColor(volumenPorcentaje)}`}
            style={{ width: `${Math.min(100, Math.max(0, volumenPorcentaje))}%` }}
          />
        </div>
      </div>
    </div>
  );
};

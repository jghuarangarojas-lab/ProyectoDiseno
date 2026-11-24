import { useMemo } from 'react';
import {
  CartesianGrid,
  Line,
  LineChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import type { LecturaTelemetricaDto } from '../types/iot.types';

interface TelemetryLiveChartProps {
  sector: string;
  data: LecturaTelemetricaDto[];
  umbral: number;
}

interface ChartRow {
  time: string;
  humedadSuelo: number;
}

const timeFormatter = new Intl.DateTimeFormat('es-PE', {
  hour: '2-digit',
  minute: '2-digit',
});

/** La gráfica se deriva de `data`, por lo que se actualiza al llegar telemetría. */
export function TelemetryLiveChart({
  sector,
  data,
  umbral,
}: TelemetryLiveChartProps) {
  const rows = useMemo<ChartRow[]>(
    () =>
      [...data]
        .sort(
          (a, b) =>
            new Date(a.timestamp).getTime() - new Date(b.timestamp).getTime(),
        )
        .map((lectura) => ({
          time: timeFormatter.format(new Date(lectura.timestamp)),
          humedadSuelo: lectura.humedadSuelo,
        })),
    [data],
  );

  const ultima = rows.length > 0 ? rows[rows.length - 1] : null;

  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:p-5">
      <header className="mb-4 flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2 className="text-base font-bold text-slate-800">
            Humedad del suelo · Sector {sector}
          </h2>
          <p className="text-xs text-slate-500">
            Histórico y actualizaciones en tiempo real del hub IoT
          </p>
        </div>
        <div className="flex items-center gap-2">
          {ultima && (
            <span className="rounded-full bg-slate-100 px-3 py-1 text-[11px] font-bold tabular-nums text-slate-600 ring-1 ring-inset ring-slate-200">
              {ultima.humedadSuelo.toFixed(1)}% · {ultima.time}
            </span>
          )}
          <span className="inline-flex items-center gap-1.5 rounded-full bg-emerald-50 px-3 py-1 text-[11px] font-bold text-emerald-700 ring-1 ring-inset ring-emerald-200">
            <span className="h-1.5 w-1.5 animate-pulse rounded-full bg-emerald-500" />
            En vivo
          </span>
        </div>
      </header>

      <div className="h-72 w-full">
        {rows.length === 0 ? (
          <div className="flex h-full items-center justify-center rounded-xl bg-slate-50 text-sm text-slate-500">
            No hay lecturas registradas para este sector.
          </div>
        ) : (
          <ResponsiveContainer width="100%" height="100%">
            <LineChart data={rows} margin={{ left: 8, right: 16, top: 12, bottom: 8 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
              <XAxis dataKey="time" tick={{ fontSize: 11, fill: '#64748b' }} />
              <YAxis
                domain={[0, 100]}
                tick={{ fontSize: 11, fill: '#64748b' }}
                label={{
                  value: '% humedad',
                  angle: -90,
                  position: 'insideLeft',
                  style: { textAnchor: 'middle', fill: '#64748b', fontSize: 11 },
                }}
              />
              <Tooltip
                contentStyle={{
                  borderRadius: '12px',
                  border: '1px solid #e2e8f0',
                }}
              />
              <ReferenceLine
                y={umbral}
                stroke="#f59e0b"
                strokeDasharray="6 4"
                label="Umbral mínimo"
              />
              <Line
                type="monotone"
                dataKey="humedadSuelo"
                name="Humedad del suelo (%)"
                stroke="#4f46e5"
                strokeWidth={2.5}
                dot={false}
                activeDot={{ r: 4 }}
                isAnimationActive={false}
              />
            </LineChart>
          </ResponsiveContainer>
        )}
      </div>
    </section>
  );
}

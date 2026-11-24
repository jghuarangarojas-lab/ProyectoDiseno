/**
 * Colores de fondo para textbox que representan IDs/códigos.
 * El prefijo del valor escrito define el color de forma intuitiva.
 */
type CodeKind =
  | 'uuid'
  | 'sku-violet'
  | 'sku-rose'
  | 'sku-fertilizer'
  | 'sku-pot'
  | 'sku-substrate'
  | 'sku-tool'
  | 'sku-sprinkler'
  | 'sku-grass'
  | 'route'
  | 'receipt'
  | 'plate'
  | 'numeric'
  | 'generic';

const KIND_CLASS: Record<CodeKind, string> = {
  uuid: 'bg-violet-50 text-violet-900 placeholder:violet-300 border-violet-200 focus:border-violet-500 focus:ring-violet-200',
  'sku-violet': 'bg-fuchsia-50 text-fuchsia-900 placeholder:fuchsia-300 border-fuchsia-200 focus:border-fuchsia-500 focus:ring-fuchsia-200',
  'sku-rose': 'bg-rose-50 text-rose-900 placeholder:rose-300 border-rose-200 focus:border-rose-500 focus:ring-rose-200',
  'sku-fertilizer': 'bg-emerald-50 text-emerald-900 placeholder:emerald-300 border-emerald-200 focus:border-emerald-500 focus:ring-emerald-200',
  'sku-pot': 'bg-orange-50 text-orange-900 placeholder:orange-300 border-orange-200 focus:border-orange-500 focus:ring-orange-200',
  'sku-substrate': 'bg-amber-50 text-amber-900 placeholder:amber-300 border-amber-200 focus:border-amber-500 focus:ring-amber-200',
  'sku-tool': 'bg-slate-100 text-slate-800 placeholder:text-slate-400 border-slate-300 focus:border-slate-500 focus:ring-slate-200',
  'sku-sprinkler': 'bg-sky-50 text-sky-900 placeholder:sky-300 border-sky-200 focus:border-sky-500 focus:ring-sky-200',
  'sku-grass': 'bg-lime-50 text-lime-900 placeholder:lime-300 border-lime-200 focus:border-lime-500 focus:ring-lime-200',
  route: 'bg-cyan-50 text-cyan-900 placeholder:cyan-300 border-cyan-200 focus:border-cyan-500 focus:ring-cyan-200',
  receipt: 'bg-indigo-50 text-indigo-900 placeholder:indigo-300 border-indigo-200 focus:border-indigo-500 focus:ring-indigo-200',
  plate: 'bg-teal-50 text-teal-900 placeholder:teal-300 border-teal-200 focus:border-teal-500 focus:ring-teal-200',
  numeric: 'bg-blue-50 text-blue-900 placeholder:blue-300 border-blue-200 focus:border-blue-500 focus:ring-blue-200',
  generic: 'bg-slate-50 text-slate-900 placeholder:text-slate-400 border-slate-300 focus:border-slate-500 focus:ring-slate-200',
};

export const detectCodeKind = (value: string): CodeKind => {
  const raw = value.trim().toUpperCase();

  if (/^[0-9A-F]{8}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{12}$/.test(raw)) return 'uuid';
  if (raw.startsWith('RT-')) return 'route';
  if (/^[BF]\d{3}(-\d+)?$/.test(raw)) return 'receipt';
  if (/^[A-Z]{2,3}-?\d{3}$/.test(raw)) return 'plate';
  if (/^V\d+/.test(raw)) return 'sku-violet';
  if (/^R\d+/.test(raw)) return 'sku-rose';
  if (/^F\d+/.test(raw)) return 'sku-fertilizer';
  if (/^M\d+/.test(raw)) return 'sku-pot';
  if (/^S\d+/.test(raw)) return 'sku-substrate';
  if (/^T\d+/.test(raw)) return 'sku-tool';
  if (/^A\d+/.test(raw)) return 'sku-sprinkler';
  if (/^C\d+/.test(raw)) return 'sku-grass';
  if (/^\d+$/.test(raw)) return 'numeric';
  return 'generic';
};

/**
 * Devuelve las clases de Tailwind de fondo/color para el valor dado.
 * Ejemplo: getCodeInputClass('V002') => fondo fucsia, texto fucsia oscuro.
 */
export const getCodeInputClass = (value: string, baseClass = ''): string =>
  [baseClass, KIND_CLASS[detectCodeKind(value)]].filter(Boolean).join(' ');

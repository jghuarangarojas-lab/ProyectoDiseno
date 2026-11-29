import { useCallback, useEffect, useMemo, useRef, useState, type KeyboardEvent as ReactKeyboardEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import toast from 'react-hot-toast';
import { LeafIcon, RefreshIcon, SearchIcon, SpinnerIcon } from '../../../components/icons';
import { CommercialApiError, commercialApi, toCommercialUserMessage } from '../services/commercialApi';
import type {
  CajaTurno,
  CartLine,
  CatalogProduct,
  TipoVenta,
  VentaDetail,
} from '../types/commercial.types';
import {
  CATEGORY_STYLES,
  categoryStyle,
  calculateCartTotals,
  createIdempotencyKey,
  formatDateTime,
  money,
  normalizeSearchText,
  unitPriceFor,
} from '../utils/commercial.utils';
import { getCodeInputClass } from '../../../utils/codeInputClass';
import { PosCartPanel } from '../components/PosCartPanel';
import { CashRegisterModal } from '../components/CashRegisterModal';
import { CheckoutModal, type CheckoutPayload } from '../components/CheckoutModal';
import { ReceiptPreviewModal } from '../components/ReceiptPreviewModal';

type CashAction = 'open' | 'close';

const ALL_CATEGORIES = 'Todas';

export function PosTerminalPage() {
  const navigate = useNavigate();
  const searchRef = useRef<HTMLInputElement>(null);

  const [caja, setCaja] = useState<CajaTurno | null>(null);
  const [isCajaLoading, setIsCajaLoading] = useState(true);
  const [catalog, setCatalog] = useState<CatalogProduct[]>([]);
  const [isCatalogLoading, setIsCatalogLoading] = useState(true);
  const [wholesaleMinimumQuantity, setWholesaleMinimumQuantity] = useState(10);
  const [wholesaleDiscountPercent, setWholesaleDiscountPercent] = useState(10);

  const [search, setSearch] = useState('');
  const [category, setCategory] = useState(ALL_CATEGORIES);
  const [tipoVenta, setTipoVenta] = useState<TipoVenta>('Minorista');
  const [cart, setCart] = useState<CartLine[]>([]);

  const [cashAction, setCashAction] = useState<CashAction | null>(null);
  const [isSubmittingCash, setIsSubmittingCash] = useState(false);
  const [isCheckoutOpen, setIsCheckoutOpen] = useState(false);
  const [isProcessing, setIsProcessing] = useState(false);
  const [receipt, setReceipt] = useState<VentaDetail | null>(null);

  // La clave permanece estable mientras el carrito no cambie: un doble clic o
  // un reintento de red reutiliza la misma venta en el backend.
  const idempotencyKeyRef = useRef<string | null>(null);
  const cartSignatureRef = useRef<string | null>(null);

  const loadCaja = useCallback(async () => {
    setIsCajaLoading(true);
    try {
      const current = await commercialApi.getCurrentCashRegister();
      setCaja(current);
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsCajaLoading(false);
    }
  }, []);

  const loadCatalog = useCallback(async () => {
    setIsCatalogLoading(true);
    try {
      const response = await commercialApi.getCatalog();
      setCatalog(response.items);
      setWholesaleMinimumQuantity(Number(response.wholesaleMinimumQuantity) || 10);
      setWholesaleDiscountPercent(Number(response.wholesaleDiscountPercent) || 0);
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsCatalogLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadCaja();
    void loadCatalog();
  }, [loadCaja, loadCatalog]);

  const categories = useMemo(() => {
    const unique = Array.from(new Set(catalog.map((product) => product.categoria)));
    unique.sort((a, b) => a.localeCompare(b, 'es'));
    return [ALL_CATEGORIES, ...unique];
  }, [catalog]);

  const filteredProducts = useMemo(() => {
    const term = normalizeSearchText(search);

    return catalog.filter((product) => {
      const matchesCategory = category === ALL_CATEGORIES || product.categoria === category;
      const searchable = normalizeSearchText(`${product.nombre} ${product.sku}`);
      const matchesTerm = term.length === 0 || searchable.includes(term);
      return matchesCategory && matchesTerm;
    });
  }, [catalog, category, search]);

  const totals = useMemo(
    () =>
      calculateCartTotals(
        cart,
        tipoVenta,
        wholesaleMinimumQuantity,
        wholesaleDiscountPercent,
      ),
    [cart, tipoVenta, wholesaleMinimumQuantity, wholesaleDiscountPercent],
  );

  const cartSignature = useMemo(
    () =>
      JSON.stringify(
        cart.map((line) => [line.product.productoId, line.quantity]),
      ),
    [cart],
  );

  useEffect(() => {
    if (cart.length === 0) {
      idempotencyKeyRef.current = null;
      cartSignatureRef.current = null;
      return;
    }

    // Cambiar el carrito define un nuevo intento; hasta entonces la clave es fija.
    if (cartSignatureRef.current !== cartSignature) {
      cartSignatureRef.current = cartSignature;
      idempotencyKeyRef.current = createIdempotencyKey();
    }
  }, [cart.length, cartSignature]);

  const addProduct = useCallback(
    (product: CatalogProduct) => {
      if (product.stockDisponible <= 0) {
        toast.error(`${product.nombre} no tiene stock disponible.`);
        return;
      }

      const existing = cart.find((line) => line.product.productoId === product.productoId);

      if ((existing?.quantity ?? 0) >= product.stockDisponible) {
        toast.error(`Solo hay ${product.stockDisponible} unidades de ${product.nombre}.`);
        return;
      }

      setCart((current) => {
        const line = current.find((item) => item.product.productoId === product.productoId);
        if (!line) {
          return [...current, { product, quantity: 1 }];
        }

        return current.map((item) =>
          item.product.productoId === product.productoId
            ? { ...item, quantity: item.quantity + 1 }
            : item,
        );
      });
    },
    [cart],
  );

  const handleSearchKeyDown = (event: ReactKeyboardEvent<HTMLInputElement>) => {
    if (event.key !== 'Enter') return;
    event.preventDefault();

    const term = normalizeSearchText(search);
    if (!term) return;

    const exact = catalog.find((product) => normalizeSearchText(product.sku) === term);
    if (exact) {
      addProduct(exact);
      setSearch('');
      return;
    }

    if (filteredProducts.length === 1) {
      addProduct(filteredProducts[0]);
      setSearch('');
      return;
    }

    if (filteredProducts.length === 0) {
      toast.error(`No se encontró un producto para "${search.trim()}".`);
      return;
    }

    toast(`Hay ${filteredProducts.length} coincidencias. Selecciona un producto.`);
  };

  const changeQuantity = useCallback((productId: string, quantity: number) => {
    setCart((current) =>
      current.map((line) => {
        if (line.product.productoId !== productId) return line;
        const next = Math.min(Math.max(1, quantity), line.product.stockDisponible);
        return { ...line, quantity: next };
      }),
    );
  }, []);

  const removeLine = useCallback((productId: string) => {
    setCart((current) => current.filter((line) => line.product.productoId !== productId));
  }, []);

  const isCajaOpen = caja !== null && caja.estado === 'Abierta';

  const openCheckout = useCallback(() => {
    if (!isCajaOpen) {
      toast.error('Abre un turno de caja antes de cobrar.');
      return;
    }
    if (cart.length === 0) {
      toast.error('Agrega al menos un producto al carrito.');
      return;
    }
    setIsCheckoutOpen(true);
  }, [isCajaOpen, cart.length]);

  useEffect(() => {
    const handler = (event: KeyboardEvent) => {
      if (event.key === 'F9') {
        event.preventDefault();
        openCheckout();
      }

      if (event.key === 'F2') {
        event.preventDefault();
        searchRef.current?.focus();
      }
    };

    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, [openCheckout]);

  const handleOpenCash = async (montoInicial: number) => {
    setIsSubmittingCash(true);
    try {
      const opened = await commercialApi.openCashRegister(montoInicial);
      setCaja(opened);
      setCashAction(null);
      toast.success('Turno de caja abierto.');
    } catch (error) {
      if (error instanceof CommercialApiError && error.status === 409) {
        // Ya hay un turno abierto para este cajero: lo recuperamos en vez de
        // dejar al usuario atascado con un simple mensaje de error.
        const turnoActual = await commercialApi.getCurrentCashRegister().catch(() => null);
        if (turnoActual) setCaja(turnoActual);
        setCashAction(null);
        toast.error('Ya hay un turno abierto. Se cargó el turno actual; ciérralo para abrir uno nuevo.');
        return;
      }
      if (error instanceof CommercialApiError && error.status === 401) {
        toast.error('Sesión vencida o token de cajero inválido. Vuelve a iniciar sesión.');
        return;
      }
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsSubmittingCash(false);
    }
  };

  const handleCloseCash = async (cajaId: string, montoFinalReal: number) => {
    setIsSubmittingCash(true);
    try {
      const closed = await commercialApi.closeCashRegister(cajaId, montoFinalReal);
      setCaja(closed.estado === 'Abierta' ? closed : null);
      setCashAction(null);
      toast.success('Turno de caja cerrado.');
    } catch (error) {
      if (error instanceof CommercialApiError && error.status === 401) {
        toast.error('Sesión vencida o token de cajero inválido. Vuelve a iniciar sesión.');
        return;
      }
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsSubmittingCash(false);
    }
  };

  const handleConfirmSale = async (payload: CheckoutPayload) => {
    if (!caja) return;

    const idempotencyKey =
      idempotencyKeyRef.current ?? createIdempotencyKey();
    idempotencyKeyRef.current = idempotencyKey;

    setIsProcessing(true);
    try {
      const venta = await commercialApi.createSale({
        tipoVenta,
        tipoComprobante: payload.tipoComprobante,
        cliente: {
          clienteId: null,
          tipoDoc: payload.cliente.tipoDoc,
          numeroDoc:
            payload.cliente.tipoDoc === 'SinDocumento' ? null : payload.cliente.numeroDoc,
          nombre: payload.cliente.nombre,
        },
        medioPago: payload.medioPago,
        montoRecibido: payload.montoRecibido,
        requiereEnvio: payload.requiereEnvio,
        datosEnvio: payload.datosEnvio,
        items: cart.map((line) => ({
          productoId: line.product.productoId,
          sku: line.product.sku,
          productoNombre: line.product.nombre,
          tipoItem: line.product.tipoItem,
          cantidad: line.quantity,
          precioUnitario: unitPriceFor(line.product, tipoVenta),
        })),
      }, idempotencyKey);

      // La clave se limpia sólo tras éxito: si falla la red, el reintento usa
      // la misma clave y el backend devuelve la venta ya creada.
      idempotencyKeyRef.current = null;
      cartSignatureRef.current = null;

      setIsCheckoutOpen(false);
      setCart([]);
      setReceipt(venta);

      if (venta.estadoVenta === 'PendienteReintentoDelivery') {
        toast(
          `Venta ${venta.codigoVenta} registrada, pero la entrega quedó pendiente. Se reintentará automáticamente.`,
          { icon: '⚠️' },
        );
      } else {
        toast.success(`Venta ${venta.codigoVenta} registrada.`);
      }

      void loadCatalog();
      void loadCaja();
    } catch (error) {
      toast.error(toCommercialUserMessage(error));
    } finally {
      setIsProcessing(false);
    }
  };

  const handleRetrySunat = async (comprobanteId: string) => {
    await commercialApi.retrySunat(comprobanteId);

    if (receipt) {
      const updated = await commercialApi.getSale(receipt.id);
      setReceipt(updated);
    }
  };

  const handleNewSale = () => {
    setReceipt(null);
    setSearch('');
    setCategory(ALL_CATEGORIES);
    searchRef.current?.focus();
  };

  return (
    <div className="min-h-screen bg-slate-50 p-4 md:p-6">
      <div className="mx-auto max-w-[1600px] space-y-4">
        <header className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h1 className="text-2xl font-extrabold tracking-tight text-slate-900">
              Terminal POS
            </h1>
            <p className="text-sm text-slate-500">
              Venta presencial, caja y facturación electrónica SUNAT.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={() => navigate('/commercial/sales')}
              className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-600 shadow-sm transition hover:border-emerald-300 hover:text-emerald-700"
            >
              Historial de ventas
            </button>
            <button
              type="button"
              onClick={() => {
                void loadCatalog();
                void loadCaja();
              }}
              className="flex items-center gap-1.5 rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-600 shadow-sm transition hover:border-emerald-300 hover:text-emerald-700"
            >
              <RefreshIcon className="h-4 w-4" />
              Actualizar
            </button>
          </div>
        </header>

        <section
          className={`rounded-2xl border px-4 py-3 shadow-sm ${
            isCajaOpen ? 'border-emerald-200 bg-white' : 'border-amber-200 bg-amber-50'
          }`}
        >
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-3">
              <span
                className={`flex h-10 w-10 items-center justify-center rounded-full ${
                  isCajaOpen ? 'bg-emerald-100 text-emerald-700' : 'bg-amber-100 text-amber-700'
                }`}
              >
                {isCajaLoading ? (
                  <SpinnerIcon className="h-5 w-5 animate-spin" />
                ) : (
                  <span className="text-lg font-bold">{isCajaOpen ? '✓' : '!'}</span>
                )}
              </span>
              <div>
                <p className="text-sm font-bold text-slate-900">
                  {isCajaOpen ? 'Caja abierta' : 'Caja cerrada'}
                </p>
                <p className="text-xs text-slate-500">
                  {isCajaOpen && caja
                    ? `Turno desde ${formatDateTime(caja.fechaApertura)} · Inicial ${money(caja.montoInicial)}`
                    : 'Abre un turno para registrar ventas.'}
                </p>
              </div>
            </div>

            {isCajaOpen && caja ? (
              <div className="flex flex-wrap items-center gap-4 text-xs text-slate-500">
                <div>
                  <p className="font-semibold text-slate-800">{money(caja.totalVentas)}</p>
                  <p>Ventas del turno</p>
                </div>
                <div>
                  <p className="font-semibold text-slate-800">
                    {money(caja.totalVentasEfectivo)}
                  </p>
                  <p>Efectivo</p>
                </div>
                <div>
                  <p className="font-semibold text-slate-800">
                    {money(caja.totalVentasDigital)}
                  </p>
                  <p>Digital</p>
                </div>
                <div>
                  <p className="font-semibold text-emerald-700">
                    {money(caja.montoEsperadoEfectivo)}
                  </p>
                  <p>Esperado en caja</p>
                </div>
                <button
                  type="button"
                  onClick={() => setCashAction('close')}
                  className="rounded-lg border border-red-200 bg-white px-3 py-2 text-sm font-semibold text-red-600 transition hover:bg-red-50"
                >
                  Cerrar caja
                </button>
              </div>
            ) : (
              <button
                type="button"
                onClick={() => setCashAction('open')}
                disabled={isCajaLoading}
                className="rounded-lg bg-amber-600 px-4 py-2 text-sm font-semibold text-white shadow-sm transition hover:bg-amber-700 disabled:opacity-50"
              >
                Abrir caja
              </button>
            )}
          </div>
        </section>

        <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_380px]">
          <section className="min-w-0 space-y-3">
            <div className="rounded-2xl border border-slate-200 bg-white p-3 shadow-sm">
              <div className="relative">
                <SearchIcon className="pointer-events-none absolute left-3 top-1/2 h-5 w-5 -translate-y-1/2 text-slate-400" />
                <input
                  ref={searchRef}
                  type="text"
                  value={search}
                  onChange={(event) => setSearch(event.target.value)}
                  onKeyDown={handleSearchKeyDown}
                  placeholder="Buscar por nombre o SKU…"
                  className={getCodeInputClass(search, 'w-full rounded-xl border py-2.5 pl-10 pr-3 text-sm outline-none transition focus:bg-white focus:ring-2')}
                />
              </div>
              <p className="mt-1.5 px-1 text-[11px] text-slate-400">
                Enter agrega el SKU exacto · F2 enfoca el buscador · F9 cobra
              </p>

              <div className="mt-3 flex gap-2 overflow-x-auto pb-1">
                {categories.map((item) => (
                  <button
                    key={item}
                    type="button"
                    onClick={() => setCategory(item)}
                    className={`shrink-0 rounded-full px-3 py-1.5 text-xs font-semibold transition ${
                      category === item
                        ? 'bg-slate-900 text-white'
                        : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
                    }`}
                  >
                    {item}
                  </button>
                ))}
              </div>
            </div>

            {isCatalogLoading ? (
              <div className="flex items-center justify-center gap-2 rounded-2xl border border-slate-200 bg-white py-16 text-sm text-slate-500">
                <SpinnerIcon className="h-5 w-5 animate-spin" />
                Cargando catálogo de inventario…
              </div>
            ) : filteredProducts.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-slate-300 bg-white py-16 text-center">
                <LeafIcon className="mx-auto h-10 w-10 text-slate-300" />
                <p className="mt-2 text-sm font-medium text-slate-600">
                  No hay productos que coincidan con el filtro.
                </p>
              </div>
            ) : (
              <div className="grid grid-cols-2 gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
                {filteredProducts.map((product) => {
                  const outOfStock = product.stockDisponible <= 0;
                  const price = unitPriceFor(product, tipoVenta);
                  const badge = CATEGORY_STYLES[product.categoria] ?? categoryStyle(product.categoria);

                  return (
                    <button
                      key={product.productoId}
                      type="button"
                      onClick={() => addProduct(product)}
                      disabled={outOfStock}
                      className={`group flex flex-col overflow-hidden rounded-2xl border bg-white text-left shadow-sm transition hover:-translate-y-0.5 hover:shadow-md ${
                        outOfStock
                          ? 'cursor-not-allowed border-slate-200 opacity-60'
                          : 'border-slate-200 hover:border-emerald-300'
                      }`}
                    >
                      <div className="relative h-28 w-full overflow-hidden bg-gradient-to-br from-emerald-50 via-lime-50 to-teal-50">
                        {product.imagenUrl ? (
                          <>
                            <img
                              src={product.imagenUrl}
                              alt={product.nombre}
                              loading="lazy"
                              onError={(event) => {
                                event.currentTarget.style.display = 'none';
                                event.currentTarget.nextElementSibling?.classList.remove('hidden');
                              }}
                              className="h-full w-full object-cover transition duration-300 group-hover:scale-105"
                            />
                            <div className="hidden h-full items-center justify-center">
                              <LeafIcon className="h-10 w-10 text-emerald-300" />
                            </div>
                          </>
                        ) : (
                          <div className="flex h-full items-center justify-center">
                            <LeafIcon className="h-10 w-10 text-emerald-300" />
                          </div>
                        )}
                        <span
                          className={`absolute left-2 top-2 rounded px-1.5 py-0.5 text-[10px] font-semibold ring-1 ${badge}`}
                        >
                          {product.categoria}
                        </span>
                        {outOfStock && (
                          <span className="absolute right-2 top-2 rounded bg-red-600 px-1.5 py-0.5 text-[10px] font-bold text-white">
                            Sin stock
                          </span>
                        )}
                      </div>

                      <div className="flex flex-1 flex-col gap-1 p-3">
                        <p className="line-clamp-2 text-sm font-semibold leading-snug text-slate-900">
                          {product.nombre}
                        </p>
                        <p className="font-mono text-[10px] text-slate-400">{product.sku}</p>
                        <div className="mt-auto flex items-end justify-between pt-1">
                          <div>
                            <p className="text-lg font-extrabold text-emerald-700">
                              {money(price)}
                            </p>
                            <p className="text-[10px] text-slate-400">
                              {tipoVenta === 'Mayorista' ? 'Mayorista' : 'Minorista'}
                            </p>
                          </div>
                          <span
                            className={`rounded-full px-2 py-0.5 text-[10px] font-semibold ${
                              product.stockDisponible <= 5
                                ? 'bg-amber-50 text-amber-700'
                                : 'bg-slate-100 text-slate-500'
                            }`}
                          >
                            {product.stockDisponible} disp.
                          </span>
                        </div>
                      </div>
                    </button>
                  );
                })}
              </div>
            )}
          </section>

          <div className="xl:sticky xl:top-4 xl:h-[calc(100vh-2rem)]">
            <PosCartPanel
              lines={cart}
              tipoVenta={tipoVenta}
              wholesaleMinimumQuantity={wholesaleMinimumQuantity}
              wholesaleDiscountPercent={wholesaleDiscountPercent}
              isProcessing={isProcessing}
              onChangeQuantity={changeQuantity}
              onRemove={removeLine}
              onClear={() => setCart([])}
              onToggleTariff={setTipoVenta}
              onCheckout={openCheckout}
              canCheckout={isCajaOpen}
            />
          </div>
        </div>
      </div>

      <CashRegisterModal
        isOpen={cashAction !== null}
        action={cashAction ?? 'open'}
        caja={caja}
        isSubmitting={isSubmittingCash}
        onClose={() => setCashAction(null)}
        onOpen={handleOpenCash}
        onCloseShift={handleCloseCash}
      />

      <CheckoutModal
        isOpen={isCheckoutOpen}
        total={totals.total}
        isProcessing={isProcessing}
        onClose={() => setIsCheckoutOpen(false)}
        onConfirm={handleConfirmSale}
      />

      <ReceiptPreviewModal
        isOpen={receipt !== null}
        venta={receipt}
        onClose={() => setReceipt(null)}
        onNewSale={handleNewSale}
        onRetrySunat={handleRetrySunat}
      />
    </div>
  );
}

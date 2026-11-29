import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import toast from 'react-hot-toast';
import { inventoryService, toInventoryUserMessage } from '../services/inventory.service';
import type { Product } from '../types/inventory';

const DEBOUNCE_MS = 300;
const MAX_SUGGESTIONS = 6;

/** Normaliza texto para búsquedas: sin acentos, sin ñ y en minúsculas. */
const normalizeSearchText = (value: string): string =>
  value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/ñ/g, 'n')
    .toLocaleLowerCase('es-PE')
    .trim();

interface UseProductSearchOptions {
  pageSize?: number;
  initialCategory?: string | null;
}

export interface UseProductSearchResult {
  products: Product[];
  suggestions: Product[];
  searchTerm: string;
  category: string | null;
  isLoading: boolean;
  isRefreshing: boolean;
  setSearchTerm: (value: string) => void;
  setCategory: (category: string | null) => void;
  refresh: (silent?: boolean) => Promise<void>;
}

export function useProductSearch(
  options: UseProductSearchOptions = {},
): UseProductSearchResult {
  // El backend permite hasta 100 por página; cubre todo el catálogo sembrado.
  const { pageSize = 100, initialCategory = null } = options;

  const [searchTerm, setSearchTerm] = useState('');
  const [debouncedTerm, setDebouncedTerm] = useState('');
  const [category, setCategory] = useState<string | null>(initialCategory);
  const [products, setProducts] = useState<Product[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isRefreshing, setIsRefreshing] = useState(false);

  const mountedRef = useRef(true);

  useEffect(() => {
    mountedRef.current = true;

    return () => {
      mountedRef.current = false;
    };
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedTerm(searchTerm.trim());
    }, DEBOUNCE_MS);

    return () => window.clearTimeout(timer);
  }, [searchTerm]);

  const refresh = useCallback(
    async (silent = false) => {
      if (!silent) {
        setIsRefreshing(true);
      }

      try {
        const result = await inventoryService.searchProducts({
          name: debouncedTerm || undefined,
          category: category ?? undefined,
          pageSize,
        });

        if (!mountedRef.current) {
          return;
        }

        setProducts(result);
      } catch (error) {
        if (!silent) {
          toast.error(toInventoryUserMessage(error));
        }
      } finally {
        if (mountedRef.current) {
          setIsLoading(false);

          if (!silent) {
            setIsRefreshing(false);
          }
        }
      }
    },
    [category, debouncedTerm, pageSize],
  );

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const suggestions = useMemo(() => {
    const term = normalizeSearchText(searchTerm);

    if (!term) {
      return [];
    }

    return products
      .filter(
        (product) =>
          normalizeSearchText(product.sku).includes(term) ||
          normalizeSearchText(product.commonName).includes(term),
      )
      .slice(0, MAX_SUGGESTIONS);
  }, [products, searchTerm]);

  return {
    products,
    suggestions,
    searchTerm,
    category,
    isLoading,
    isRefreshing,
    setSearchTerm,
    setCategory,
    refresh,
  };
}

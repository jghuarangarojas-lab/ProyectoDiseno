import { useCallback, useEffect, useRef, useState } from 'react';
import type { HubConnection } from '@microsoft/signalr';
import { INVENTORY_HUB_URL } from '../../../config/api';
import { authStorage } from '../../../lib/authStorage';
import type { ExpirationAlert, LowStockAlert } from '../types/inventory.types';

export type InventoryConnectionStatus = 'connecting' | 'connected' | 'reconnecting' | 'disconnected';

const MAX_VISIBLE_ALERTS = 6;

/** Conexión SignalR al hub /hubs/inventory con interceptor JWT. */
export function useInventoryAlerts() {
  const [status, setStatus] = useState<InventoryConnectionStatus>('connecting');
  const [lowStockAlerts, setLowStockAlerts] = useState<LowStockAlert[]>([]);
  const [expirationAlerts, setExpirationAlerts] = useState<ExpirationAlert[]>([]);

  const lowStockHandlers = useRef(new Set<(alert: LowStockAlert) => void>());
  const expirationHandlers = useRef(new Set<(alert: ExpirationAlert) => void>());
  const lastLowStockKey = useRef<string>('');

  const onLowStockAlert = useCallback((handler: (alert: LowStockAlert) => void) => {
    lowStockHandlers.current.add(handler);
    return () => {
      lowStockHandlers.current.delete(handler);
    };
  }, []);

  const onExpirationAlert = useCallback((handler: (alert: ExpirationAlert) => void) => {
    expirationHandlers.current.add(handler);
    return () => {
      expirationHandlers.current.delete(handler);
    };
  }, []);

  useEffect(() => {
    let disposed = false;
    let connection: HubConnection | undefined;

    const connect = async () => {
      const signalr = await import('@microsoft/signalr');
      const token = authStorage.getToken();

      const hub = new signalr.HubConnectionBuilder()
        .withUrl(INVENTORY_HUB_URL, {
          ...(token ? { accessTokenFactory: () => token } : {}),
        })
        .withAutomaticReconnect()
        .configureLogging(signalr.LogLevel.Warning)
        .build();

      connection = hub;

      const handleLowStock = (payload: LowStockAlert) => {
        if (disposed || !payload) {
          return;
        }

        // El servidor publica el evento nuevo y el legacy; se deduplica.
        const key = `${payload.productId}-${payload.detectedAtUtc}`;
        if (key === lastLowStockKey.current) {
          return;
        }
        lastLowStockKey.current = key;

        setLowStockAlerts((previous) => [payload, ...previous].slice(0, MAX_VISIBLE_ALERTS));
        lowStockHandlers.current.forEach((handler) => handler(payload));
      };

      hub.on('ReceiveLowStockAlert', handleLowStock);
      hub.on('LowStockAlert', handleLowStock);
      hub.on('ReceiveExpirationAlert', (payload: ExpirationAlert) => {
        if (disposed || !payload) {
          return;
        }
        setExpirationAlerts((previous) => [payload, ...previous].slice(0, MAX_VISIBLE_ALERTS));
        expirationHandlers.current.forEach((handler) => handler(payload));
      });

      hub.onreconnecting(() => !disposed && setStatus('reconnecting'));
      hub.onreconnected(() => !disposed && setStatus('connected'));
      hub.onclose(() => !disposed && setStatus('disconnected'));

      await hub.start();
      if (disposed) {
        await hub.stop();
        return;
      }
      setStatus('connected');
    };

    connect().catch(() => !disposed && setStatus('disconnected'));

    return () => {
      disposed = true;
      void connection?.stop();
    };
  }, []);

  const dismissLowStock = useCallback((index: number) => {
    setLowStockAlerts((previous) => previous.filter((_, position) => position !== index));
  }, []);

  const dismissExpiration = useCallback((index: number) => {
    setExpirationAlerts((previous) => previous.filter((_, position) => position !== index));
  }, []);

  return {
    status,
    lowStockAlerts,
    expirationAlerts,
    onLowStockAlert,
    onExpirationAlert,
    dismissLowStock,
    dismissExpiration,
  };
}

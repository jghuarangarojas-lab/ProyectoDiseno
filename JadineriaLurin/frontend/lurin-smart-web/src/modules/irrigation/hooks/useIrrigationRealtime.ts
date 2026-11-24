import { useEffect, useRef, useState } from 'react';
import {
  HubConnectionBuilder,
  LogLevel,
  type HubConnection,
} from '@microsoft/signalr';
import { HUB_URL } from '../../../config/api';
import { authStorage } from '../../../lib/authStorage';
import type {
  HardwareAckEventDto,
  PumpAlertDto,
  SectorCountdownDto,
} from '../types/irrigation.types';

export type IrrigationRealtimeStatus =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected';

export interface UseIrrigationRealtimeOptions {
  url?: string;
  onCountdown?: (payload: SectorCountdownDto) => void;
  onHardwareAck?: (payload: HardwareAckEventDto) => void;
  onPumpAlert?: (payload: PumpAlertDto) => void;
  onReconnected?: () => void;
}

export interface UseIrrigationRealtimeResult {
  status: IrrigationRealtimeStatus;
  lastEventAt: string | null;
}

export function useIrrigationRealtime(
  options: UseIrrigationRealtimeOptions = {},
): UseIrrigationRealtimeResult {
  const { url = HUB_URL } = options;
  const [status, setStatus] = useState<IrrigationRealtimeStatus>('connecting');
  const [lastEventAt, setLastEventAt] = useState<string | null>(null);
  const optionsRef = useRef(options);
  optionsRef.current = options;

  useEffect(() => {
    let disposed = false;

    setStatus('connecting');

    const mark = () => {
      if (!disposed) {
        setLastEventAt(new Date().toISOString());
      }
    };

    const hub: HubConnection = new HubConnectionBuilder()
      .withUrl(url, {
        accessTokenFactory: () => Promise.resolve(authStorage.getToken() ?? ''),
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    hub.on('ReceiveIrrigationCountdown', (payload: SectorCountdownDto) => {
      mark();
      optionsRef.current.onCountdown?.(payload);
    });
    hub.on('ReceiveHardwareAck', (payload: HardwareAckEventDto) => {
      mark();
      optionsRef.current.onHardwareAck?.(payload);
    });
    hub.on('ReceivePumpProtectionAlert', (payload: PumpAlertDto) => {
      mark();
      optionsRef.current.onPumpAlert?.(payload);
    });

    hub.onreconnecting(() => {
      if (!disposed) {
        setStatus('reconnecting');
      }
    });

    hub.onreconnected(async () => {
      if (disposed) {
        return;
      }
      setStatus('connected');
      try {
        await hub.invoke('JoinDashboard');
        optionsRef.current.onReconnected?.();
      } catch {
        if (!disposed) {
          setStatus('disconnected');
        }
      }
    });

    hub.onclose(() => {
      if (!disposed) {
        setStatus('disconnected');
      }
    });

    void hub
      .start()
      .then(async () => {
        if (disposed) {
          await hub.stop();
          return;
        }
        await hub.invoke('JoinDashboard');
        setStatus('connected');
      })
      .catch(() => {
        if (!disposed) {
          setStatus('disconnected');
        }
      });

    return () => {
      disposed = true;
      void hub.stop();
    };
  }, [url]);

  return { status, lastEventAt };
}

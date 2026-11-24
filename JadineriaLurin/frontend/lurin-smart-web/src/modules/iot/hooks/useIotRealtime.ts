import { useEffect, useRef, useState } from 'react';
import {
  HubConnectionBuilder,
  LogLevel,
  type HubConnection,
} from '@microsoft/signalr';
import { IOT_HUB_URL } from '../../../config/api';
import { authStorage } from '../../../lib/authStorage';
import type {
  DeviceAlert,
  IotDevice,
  LecturaTelemetricaDto,
  SensorAlertDto,
  TelemetryRecord,
  TriggerEventDto,
} from '../types/iot.types';

export type IotRealtimeStatus =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected';

export type IotRealtimeHandler<T> = (payload: T) => void;

export interface UseIotRealtimeOptions {
  url?: string;
  joinDashboard?: boolean;
  /** Eventos nuevos del hub. */
  onTelemetryUpdate?: IotRealtimeHandler<LecturaTelemetricaDto>;
  onSensorOfflineAlert?: IotRealtimeHandler<SensorAlertDto>;
  onLowBatteryAlert?: IotRealtimeHandler<SensorAlertDto>;
  onThresholdTriggered?: IotRealtimeHandler<TriggerEventDto>;
  /** Eventos legacy que el hub sigue emitiendo. */
  onDeviceUpdated?: IotRealtimeHandler<IotDevice>;
  onTelemetryReceived?: IotRealtimeHandler<TelemetryRecord>;
  onAlertRaised?: IotRealtimeHandler<DeviceAlert>;
  onAlertResolved?: IotRealtimeHandler<DeviceAlert>;
}

export interface UseIotRealtimeResult {
  status: IotRealtimeStatus;
  lastEventAt: string | null;
}

/**
 * Conecta al hub `/hubs/iot` y despacha los eventos a los callbacks indicados.
 * Los callbacks se guardan en un ref para no reiniciar la conexión en cada render.
 */
export function useIotRealtime(
  options: UseIotRealtimeOptions = {},
): UseIotRealtimeResult {
  const { url = IOT_HUB_URL, joinDashboard = true } = options;
  const [status, setStatus] = useState<IotRealtimeStatus>('connecting');
  const [lastEventAt, setLastEventAt] = useState<string | null>(null);
  const optionsRef = useRef(options);
  optionsRef.current = options;

  useEffect(() => {
    let disposed = false;

    setStatus('connecting');

    const forward = <T,>(
      handler: IotRealtimeHandler<T> | undefined,
      payload: T,
    ) => {
      if (disposed || !handler) {
        return;
      }
      setLastEventAt(new Date().toISOString());
      handler(payload);
    };

    const hub: HubConnection = new HubConnectionBuilder()
      .withUrl(url, {
        accessTokenFactory: () => Promise.resolve(authStorage.getToken() ?? ''),
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    hub.on('ReceiveTelemetryUpdate', (payload: LecturaTelemetricaDto) =>
      forward(optionsRef.current.onTelemetryUpdate, payload),
    );
    hub.on('ReceiveSensorOfflineAlert', (payload: SensorAlertDto) =>
      forward(optionsRef.current.onSensorOfflineAlert, payload),
    );
    hub.on('ReceiveLowBatteryAlert', (payload: SensorAlertDto) =>
      forward(optionsRef.current.onLowBatteryAlert, payload),
    );
    hub.on('ReceiveThresholdTriggered', (payload: TriggerEventDto) =>
      forward(optionsRef.current.onThresholdTriggered, payload),
    );

    hub.on('deviceUpdated', (payload: IotDevice) =>
      forward(optionsRef.current.onDeviceUpdated, payload),
    );
    hub.on('telemetryReceived', (payload: TelemetryRecord) =>
      forward(optionsRef.current.onTelemetryReceived, payload),
    );
    hub.on('alertRaised', (payload: DeviceAlert) =>
      forward(optionsRef.current.onAlertRaised, payload),
    );
    hub.on('alertResolved', (payload: DeviceAlert) =>
      forward(optionsRef.current.onAlertResolved, payload),
    );

    const joinGroups = async () => {
      if (joinDashboard) {
        await hub.invoke('JoinDashboard');
      }
    };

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
        await joinGroups();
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
        await joinGroups();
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
  }, [url, joinDashboard]);

  return { status, lastEventAt };
}

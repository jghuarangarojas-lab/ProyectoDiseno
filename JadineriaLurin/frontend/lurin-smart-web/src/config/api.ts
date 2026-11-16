/**
 * Configuración de endpoints del frontend.
 *
 * En el despliegue Docker todo el tráfico REST/WebSocket entra por el API
 * Gateway (YARP) en http://localhost:5000. El gateway resuelve los nombres DNS
 * internos de `lurin_network` (ms-auth:8001, ms-inventory:8002, ...), por lo
 * que el navegador nunca necesita conocer los puertos 8001-8007.
 */
const trimTrailingSlash = (value: string): string => value.replace(/\/+$/, '');

/** URL pública del API Gateway (YARP). */
export const API_GATEWAY_URL = trimTrailingSlash(
  import.meta.env.VITE_API_GATEWAY_URL ?? 'http://localhost:5000',
);

/**
 * Base para clientes que concatenan su propio prefijo (`/api/...`).
 * Se mantiene la posibilidad de sobrescribir cada servicio por separado para
 * desarrollo local sin gateway.
 */
export const API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_API_BASE_URL ?? API_GATEWAY_URL,
);

export const AUTH_API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_AUTH_API_BASE_URL ?? API_GATEWAY_URL,
);

export const IOT_API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_IOT_API_BASE_URL ?? API_GATEWAY_URL,
);

export const INVENTORY_API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_INVENTORY_API_BASE_URL ?? API_GATEWAY_URL,
);

export const DELIVERY_API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_DELIVERY_API_BASE_URL ?? API_GATEWAY_URL,
);

/** Hubs de SignalR expuestos por el gateway. */
export const HUB_URL = `${API_GATEWAY_URL}/hubs/irrigation`;

export const IOT_HUB_URL = `${API_GATEWAY_URL}/hubs/iot`;

export const INVENTORY_HUB_URL = `${API_GATEWAY_URL}/hubs/inventory`;

/**
 * Prefijos REST. `/api/iot` es reescrito por YARP a `/api` porque los
 * controladores de ms-iot viven en `/api/{devices,telemetry,alerts}`.
 */
export const IRRIGATION_API_PREFIX = '/api/irrigation';

export const IOT_API_PREFIX = '/api/iot';

export const INVENTORY_API_PREFIX = '/api/inventory';

export const DELIVERY_API_PREFIX = '/api/delivery';

/** ms-commercial a través del API Gateway. */
export const COMMERCIAL_API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_COMMERCIAL_API_BASE_URL ?? `${API_GATEWAY_URL}/api/commercial`,
);

/** ms-services a través del API Gateway. */
export const SERVICES_API_BASE_URL = trimTrailingSlash(
  import.meta.env.VITE_SERVICES_API_BASE_URL ?? `${API_GATEWAY_URL}/api/services`,
);

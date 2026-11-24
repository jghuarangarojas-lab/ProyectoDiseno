import type { UserRole } from '../types/auth';

export interface MenuLeaf {
  label: string;
  path: string;
  roles: UserRole[];
}

/** Entrada de menú. Si tiene `children`, se muestra como módulo con subopciones. */
export interface MenuItem extends MenuLeaf {
  children?: MenuLeaf[];
}

/** Bloque visual del menú lateral (Logística, Comercio, Control, Servicios). */
export interface MenuGroup {
  label: string;
  items: MenuItem[];
}

/**
 * Fuente única de verdad: rutas visibles, permitidas por rol y agrupación visual.
 * El orden de los grupos y de las entradas define el orden del menú lateral.
 */
export const MENU_GROUPS: MenuGroup[] = [
  {
    label: 'Logística',
    items: [{ label: 'Dashboard', path: '/logistics/admin', roles: ['ADMIN', 'WAREHOUSE'] }],
  },
  {
    label: 'Delivery',
    items: [
      {
        label: 'Planificación',
        path: '/logistics/dispatch',
        roles: ['ADMIN', 'WAREHOUSE'],
      },
      {
        label: 'Rutas',
        path: '/logistics/driver/route',
        roles: ['ADMIN', 'DELIVERY', 'DRIVER'],
      },
      {
        label: 'Entregas',
        path: '/logistics/driver',
        roles: ['ADMIN', 'DELIVERY', 'DRIVER'],
      },
    ],
  },
  {
    label: 'Comercio',
    items: [
      {
        label: 'POS',
        path: '/pos',
        roles: ['ADMIN', 'CASHIER'],
        children: [
          {
            label: 'Historial de ventas',
            path: '/commercial/sales',
            roles: ['ADMIN', 'CASHIER'],
          },
        ],
      },
    ],
  },
  {
    label: 'Control',
    items: [
      {
        label: 'Inventario',
        path: '/inventory',
        roles: ['ADMIN', 'WAREHOUSE', 'GARDENER'],
        children: [
          { label: 'Lotes de cultivo', path: '/inventory', roles: ['ADMIN', 'WAREHOUSE', 'GARDENER'] },
          { label: 'Insumos', path: '/inventory/supplies', roles: ['ADMIN', 'WAREHOUSE', 'GARDENER'] },
          { label: 'Mermas', path: '/inventory/losses', roles: ['ADMIN', 'WAREHOUSE', 'GARDENER'] },
          { label: 'Catálogo POS', path: '/inventory/catalog', roles: ['ADMIN', 'WAREHOUSE', 'GARDENER'] },
        ],
      },
      {
        label: 'Monitoreo',
        path: '/iot',
        roles: ['ADMIN', 'BOTANIST'],
        children: [
          { label: 'Centro de control', path: '/irrigation', roles: ['ADMIN', 'GARDENER', 'BOTANIST'] },
          { label: 'Bitácora de riegos', path: '/irrigation/historial', roles: ['ADMIN', 'BOTANIST'] },
          { label: 'Mapa (legado)', path: '/irrigation/legacy', roles: ['ADMIN', 'GARDENER', 'BOTANIST'] },
          { label: 'Configuración', path: '/iot/devices', roles: ['ADMIN', 'BOTANIST'] },
        ],
      },
    ],
  },
  {
    label: 'Seguridad',
    items: [
      {
        label: 'Usuarios',
        path: '/security/users',
        roles: ['ADMIN'],
        children: [
          {
            label: 'Roles y permisos',
            path: '/security/roles',
            roles: ['ADMIN'],
          },
          {
            label: 'Auditoría',
            path: '/security/audit',
            roles: ['ADMIN'],
          },
        ],
      },
    ],
  },
  {
    label: 'Servicios',
    items: [
      {
        label: 'Mantenimiento',
        path: '/services/maintenance',
        roles: ['ADMIN', 'BOTANIST', 'GARDENER'],
        children: [
          {
            label: 'Agenda citas',
            path: '/services/maintenance/appointments',
            roles: ['ADMIN', 'BOTANIST', 'GARDENER'],
          },
        ],
      },
      {
        label: 'Proyectos',
        path: '/services/projects',
        roles: ['ADMIN', 'CASHIER', 'BOTANIST', 'GARDENER'],
        children: [
          {
            label: 'Catálogo',
            path: '/services/catalog',
            roles: ['ADMIN', 'CASHIER', 'BOTANIST', 'GARDENER'],
          },
        ],
      },
    ],
  },
];

/** Lista plana de todas las entradas (padres e hijos) para resolver roles por ruta. */
export const MENU_ITEMS: MenuLeaf[] = MENU_GROUPS.flatMap((group) =>
  group.items.flatMap((item) => [item, ...(item.children ?? [])]),
);

/** Ruta inicial a la que se redirige a cada rol tras el login. */
export const DEFAULT_PATH_BY_ROLE: Record<UserRole, string> = {
  ADMIN: '/pos',
  CASHIER: '/pos',
  WAREHOUSE: '/inventory',
  GARDENER: '/irrigation',
  BOTANIST: '/iot',
  DELIVERY: '/logistics/driver',
  DRIVER: '/logistics/driver',
};

/**
 * Grupos visibles para el rol, sin entradas ni grupos vacíos.
 * Un módulo padre permanece visible si el rol puede ver alguna de sus subopciones.
 */
export function menuGroupsForRole(role: UserRole | null | undefined): MenuGroup[] {
  if (!role) return [];

  return MENU_GROUPS.map((group) => ({
    ...group,
    items: group.items
      .map((item) => ({
        ...item,
        children: item.children?.filter((child) => child.roles.includes(role)),
      }))
      .filter((item) => item.roles.includes(role) || (item.children?.length ?? 0) > 0),
  })).filter((group) => group.items.length > 0);
}

export function rolesForPath(path: string): UserRole[] {
  return MENU_ITEMS.find((item) => item.path === path)?.roles ?? [];
}

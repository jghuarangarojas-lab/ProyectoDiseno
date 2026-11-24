import { NavLink } from 'react-router-dom';

const LINKS = [
  { label: 'Agenda citas', path: '/services/maintenance/appointments' },
  { label: 'Proyectos', path: '/services/projects' },
  { label: 'Catálogo', path: '/services/catalog' },
];

/** Navegación interna del módulo de servicios (móvil primero). */
export function ServicesNav() {
  return (
    <div className="border-b border-slate-200 bg-white">
      <nav className="mx-auto flex max-w-7xl gap-1 overflow-x-auto px-3 py-2" aria-label="Módulo de servicios">
        {LINKS.map((link) => (
          <NavLink
            key={link.path}
            to={link.path}
            className={({ isActive }) =>
              `whitespace-nowrap rounded-full px-4 py-1.5 text-sm font-semibold transition ${
                isActive
                  ? 'bg-emerald-600 text-white shadow-sm'
                  : 'text-slate-600 hover:bg-slate-100'
              }`
            }
          >
            {link.label}
          </NavLink>
        ))}
      </nav>
    </div>
  );
}

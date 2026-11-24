import { useState } from 'react';
import { BrowserRouter, Routes, Route, Navigate, Outlet, useLocation } from 'react-router-dom';
import { Toaster } from 'react-hot-toast';
import { CartProvider } from './contexts/CartContext';
import { AuthProvider, useAuth } from './contexts/AuthContext';
import { GuestRoute, ProtectedRoute } from './components/auth/ProtectedRoute';
import { InactivityGuard } from './components/auth/InactivityGuard';
import { Sidebar } from './components/layout/Sidebar';
import { ViveroLogo } from './components/layout/ViveroLogo';
import { rolesForPath } from './constants/menu';
import { PosTerminalPage } from './modules/commercial/pages/PosTerminalPage';
import { SalesHistoryPage } from './modules/commercial/pages/SalesHistoryPage';
import { DispatchPlannerPage } from './modules/delivery/pages/DispatchPlannerPage';
import { DriverRoutePage } from './modules/delivery/pages/DriverRoutePage';
import { LogisticsDashboard } from './pages/LogisticsDashboard';
import { DriverMobileApp } from './pages/DriverMobileApp';
import IoTMonitoringPage from './pages/IoTMonitoringPage';
import { IoTDashboardPage } from './modules/iot/pages/IoTDashboardPage';
import { DevicesConfigPage } from './modules/iot/pages/DevicesConfigPage';
import IrrigationDashboardPage from './pages/IrrigationDashboardPage';
import { IrrigationControlPage } from './modules/irrigation/pages/IrrigationControlPage';
import { IrrigationHistoryPage } from './modules/irrigation/pages/IrrigationHistoryPage';
import InventoryPage from './pages/InventoryPage';
import { PlantLotsPage } from './modules/inventory/pages/PlantLotsPage';
import { SuppliesCatalogPage } from './modules/inventory/pages/SuppliesCatalogPage';
import { LossesHistoryPage } from './modules/inventory/pages/LossesHistoryPage';
import { ServicesCatalogPage } from './pages/services/ServicesCatalogPage';
import { ProjectsListPage } from './pages/services/ProjectsListPage';
import { ProjectDetailPage } from './pages/services/ProjectDetailPage';
import { MaintenanceCalendarPage } from './pages/services/MaintenanceCalendarPage';
import { LoginPage } from './pages/auth/LoginPage';
import { ForgotPasswordPage } from './pages/auth/ForgotPasswordPage';
import { ResetPasswordPage } from './pages/auth/ResetPasswordPage';
import { ProfilePage } from './modules/auth/pages/ProfilePage';
import { UsersManagementPage } from './modules/auth/pages/UsersManagementPage';
import { RolesPermissionsPage } from './modules/auth/pages/RolesPermissionsPage';
import { AuditLogsPage } from './modules/auth/pages/AuditLogsPage';
import './index.css';

/** Rutas públicas (sin menú lateral ni sesión). */
const PUBLIC_PATHS = ['/login', '/forgot-password', '/reset-password'];

const ProtectedLayout: React.FC = () => {
  const location = useLocation();
  const { isAuthenticated } = useAuth();
  const [isMobileMenuOpen, setIsMobileMenuOpen] = useState(false);

  if (!isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  // La app del repartidor es full-screen para móvil.
  const isDriverMobile = location.pathname.startsWith('/logistics/driver');
  const isPublicPage = PUBLIC_PATHS.some((path) => location.pathname.startsWith(path));

  if (isDriverMobile || isPublicPage) {
    return <Outlet />;
  }

  return (
    <div className="min-h-screen bg-slate-50">
      <header className="lg:hidden sticky top-0 z-30 flex items-center gap-3 border-b border-slate-200 bg-white px-4 py-3">
        <button
          type="button"
          onClick={() => setIsMobileMenuOpen(true)}
          aria-label="Abrir menú"
          className="rounded-lg p-2 text-slate-600 hover:bg-slate-100"
        >
          <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 6h16M4 12h16M4 18h16" />
          </svg>
        </button>
        <div className="flex items-center gap-2">
          <ViveroLogo className="h-7 w-7" />
          <span className="text-sm font-bold text-slate-900">Jardinería Lurín Smart</span>
        </div>
      </header>

      <Sidebar
        isMobileOpen={isMobileMenuOpen}
        onCloseMobile={() => setIsMobileMenuOpen(false)}
      />

      <main className="lg:pl-64 min-h-screen">
        <Outlet />
      </main>
    </div>
  );
};

function App() {
  return (
    <BrowserRouter>
      <CartProvider>
        <AuthProvider>
          <Toaster position="top-center" toastOptions={{ duration: 4000 }} />
          <InactivityGuard />

          <Routes>
            <Route path="/login" element={<GuestRoute><LoginPage /></GuestRoute>} />
            <Route path="/forgot-password" element={<GuestRoute><ForgotPasswordPage /></GuestRoute>} />
            <Route path="/reset-password" element={<GuestRoute><ResetPasswordPage /></GuestRoute>} />

            <Route element={<ProtectedLayout />}>
              <Route path="/" element={<Navigate to="/pos" replace />} />
              <Route
                path="/profile"
                element={
                  <ProtectedRoute>
                    <ProfilePage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/security/users"
                element={
                  <ProtectedRoute roles={rolesForPath('/security/users')}>
                    <UsersManagementPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/security/roles"
                element={
                  <ProtectedRoute roles={rolesForPath('/security/roles')}>
                    <RolesPermissionsPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/security/audit"
                element={
                  <ProtectedRoute roles={rolesForPath('/security/audit')}>
                    <AuditLogsPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/pos"
                element={
                  <ProtectedRoute roles={rolesForPath('/pos')}>
                    <PosTerminalPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/commercial/sales"
                element={
                  <ProtectedRoute roles={rolesForPath('/commercial/sales')}>
                    <SalesHistoryPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/inventory"
                element={
                  <ProtectedRoute roles={rolesForPath('/inventory')}>
                    <PlantLotsPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/inventory/supplies"
                element={
                  <ProtectedRoute roles={rolesForPath('/inventory/supplies')}>
                    <SuppliesCatalogPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/inventory/losses"
                element={
                  <ProtectedRoute roles={rolesForPath('/inventory/losses')}>
                    <LossesHistoryPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/inventory/catalog"
                element={
                  <ProtectedRoute roles={rolesForPath('/inventory/catalog')}>
                    <InventoryPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/iot"
                element={
                  <ProtectedRoute roles={rolesForPath('/iot')}>
                    <IoTDashboardPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/iot/devices"
                element={
                  <ProtectedRoute roles={rolesForPath('/iot/devices')}>
                    <DevicesConfigPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/iot/mapa"
                element={
                  <ProtectedRoute roles={rolesForPath('/iot')}>
                    <IoTMonitoringPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/irrigation"
                element={
                  <ProtectedRoute roles={rolesForPath('/irrigation')}>
                    <IrrigationControlPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/irrigation/historial"
                element={
                  <ProtectedRoute roles={rolesForPath('/irrigation/historial')}>
                    <IrrigationHistoryPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/irrigation/legacy"
                element={
                  <ProtectedRoute roles={rolesForPath('/irrigation/legacy')}>
                    <IrrigationDashboardPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/logistics/admin"
                element={
                  <ProtectedRoute roles={rolesForPath('/logistics/admin')}>
                    <LogisticsDashboard />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/logistics/driver"
                element={
                  <ProtectedRoute roles={rolesForPath('/logistics/driver')}>
                    <DriverMobileApp />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/logistics/dispatch"
                element={
                  <ProtectedRoute roles={rolesForPath('/logistics/dispatch')}>
                    <DispatchPlannerPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/logistics/driver/route"
                element={
                  <ProtectedRoute roles={rolesForPath('/logistics/driver/route')}>
                    <DriverRoutePage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/logistics/driver/route/:routeId"
                element={
                  <ProtectedRoute roles={rolesForPath('/logistics/driver/route')}>
                    <DriverRoutePage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/services/catalog"
                element={
                  <ProtectedRoute roles={rolesForPath('/services/catalog')}>
                    <ServicesCatalogPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/services/projects"
                element={
                  <ProtectedRoute roles={rolesForPath('/services/projects')}>
                    <ProjectsListPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/services/projects/:id"
                element={
                  <ProtectedRoute roles={rolesForPath('/services/projects')}>
                    <ProjectDetailPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="/services/maintenance"
                element={<Navigate to="/services/maintenance/appointments" replace />}
              />
              <Route
                path="/services/maintenance/appointments"
                element={
                  <ProtectedRoute roles={rolesForPath('/services/maintenance/appointments')}>
                    <MaintenanceCalendarPage />
                  </ProtectedRoute>
                }
              />
            </Route>

            <Route path="*" element={<Navigate to="/login" replace />} />
          </Routes>
        </AuthProvider>
      </CartProvider>
    </BrowserRouter>
  );
}

export default App;

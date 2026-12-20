import React, { useState, useEffect } from 'react';
import { AuthProvider, useAuth } from './context/AuthContext';
import { FeatureConfigProvider } from './context/FeatureConfigContext';
import { KEEP_ALIVE_INTERVAL_MS, pingBackendHealth } from './api/client';
import { Sidebar, ViewType } from './components/Sidebar';
import { getDefaultViewForUser, isViewAllowedForUser } from './utils/roleAccess';
import { TopHeader } from './components/TopHeader';
import { LoginPage } from './pages/auth/LoginPage';
import { SuperAdminDashboard } from './pages/dashboard/SuperAdminDashboard';
import { UsersManagementPage } from './pages/admin/UsersManagementPage';
import { TenantDashboard } from './pages/dashboard/TenantDashboard';
import { OwnerDashboardPage } from './pages/dashboard/OwnerDashboardPage';
import { ProductsPage } from './pages/catalogue/ProductsPage';
import { ExcelImportPage } from './pages/import/ExcelImportPage';
import { InventoryPage } from './pages/inventory/InventoryPage';
import { PurchasesPage } from './pages/purchases/PurchasesPage';
import { PosBillingPage } from './pages/pos/PosBillingPage';
import { ReturnsAndExchangesPage } from './pages/sales/ReturnsAndExchangesPage';
import { EstimatesPage } from './pages/sales/EstimatesPage';
import { EstimateReportsPage } from './pages/sales/EstimateReportsPage';
import { CustomerCreditPage } from './pages/customers/CustomerCreditPage';
import { SupplierApPage } from './pages/suppliers/SupplierApPage';
import { GeneralLedgerPage } from './pages/accounting/GeneralLedgerPage';
import { CashBankReconciliationPage } from './pages/banking/CashBankReconciliationPage';
import { ExpensesAndClosingPage } from './pages/expenses/ExpensesAndClosingPage';
import { GstReportsPage } from './pages/gst/GstReportsPage';
import { ReconciliationDashboardPage } from './pages/reconciliation/ReconciliationDashboardPage';
import { ReportsPage } from './pages/reports/ReportsPage';

const VALID_VIEWS: ViewType[] = [
  'dashboard', 'pos', 'returns', 'estimates', 'estimate-reports', 'customers', 'suppliers', 'accounting', 'cash-bank',
  'expenses', 'gst-reports', 'products', 'inventory', 'purchases',
  'reconciliation', 'reports', 'import', 'organization', 'users', 'tenants'
];

function getInitialView(): ViewType {
  const hash = window.location.hash.replace('#', '') as ViewType;
  return VALID_VIEWS.includes(hash) ? hash : 'dashboard';
}

const MainLayout: React.FC = () => {
  const { user, isLoading } = useAuth();
  const [currentView, setCurrentViewState] = useState<ViewType>(getInitialView);

  const setCurrentView = (view: ViewType) => {
    setCurrentViewState(view);
    if (window.location.hash !== `#${view}`) {
      window.history.pushState(null, '', `#${view}`);
    }
  };

  useEffect(() => {
    const onHashChange = () => {
      const hash = window.location.hash.replace('#', '') as ViewType;
      if (VALID_VIEWS.includes(hash)) {
        setCurrentViewState(hash);
      }
    };
    window.addEventListener('hashchange', onHashChange);
    return () => window.removeEventListener('hashchange', onHashChange);
  }, []);

  useEffect(() => {
    if (user && !isViewAllowedForUser(currentView, user)) {
      setCurrentView(getDefaultViewForUser(user));
    }
  }, [user, currentView]);

  if (isLoading) {
    return (
      <div className="min-h-screen bg-slate-900 flex items-center justify-center text-white text-sm">
        <div className="flex flex-col items-center space-y-3">
          <div className="w-8 h-8 border-2 border-indigo-500 border-t-transparent rounded-full animate-spin" />
          <span className="font-medium text-slate-400">Loading Aditya POS Platform...</span>
        </div>
      </div>
    );
  }

  if (!user) {
    return <LoginPage />;
  }

  return (
    <div className="flex h-screen overflow-hidden bg-slate-100 text-slate-800">
      {/* Left Sidebar Menu */}
      <Sidebar currentView={currentView} onSelectView={setCurrentView} />

      {/* Main Right Area */}
      <div className="flex-1 flex flex-col min-w-0 overflow-hidden">
        {/* Top Header Bar */}
        <TopHeader currentView={currentView} onSelectView={setCurrentView} />

        {/* Viewport for Active Page */}
        <main className="flex-1 overflow-y-auto overflow-x-hidden min-w-0 bg-slate-50/50">
          {(() => {
            const activeView = isViewAllowedForUser(currentView, user)
              ? currentView
              : getDefaultViewForUser(user);

            if (activeView === 'users' && user.isSuperAdmin) return <UsersManagementPage />;
            if (activeView === 'tenants' && user.isSuperAdmin) return <SuperAdminDashboard />;
            if (activeView === 'dashboard') return <OwnerDashboardPage onNavigateToView={setCurrentView} />;
            if (activeView === 'pos') return <PosBillingPage />;
            if (activeView === 'returns') return <ReturnsAndExchangesPage />;
            if (activeView === 'estimates') return <EstimatesPage onNavigateToReports={() => setCurrentView('estimate-reports')} />;
            if (activeView === 'estimate-reports') return <EstimateReportsPage />;
            if (activeView === 'customers') return <CustomerCreditPage />;
            if (activeView === 'suppliers') return <SupplierApPage />;
            if (activeView === 'accounting') return <GeneralLedgerPage />;
            if (activeView === 'cash-bank') return <CashBankReconciliationPage />;
            if (activeView === 'expenses') return <ExpensesAndClosingPage />;
            if (activeView === 'gst-reports') return <GstReportsPage />;
            if (activeView === 'reconciliation') return <ReconciliationDashboardPage />;
            if (activeView === 'products') return <ProductsPage onNavigateToImport={() => setCurrentView('import')} />;
            if (activeView === 'inventory') return <InventoryPage />;
            if (activeView === 'purchases') return <PurchasesPage />;
            if (activeView === 'reports') return <ReportsPage />;
            if (activeView === 'import') return <ExcelImportPage />;
            return <TenantDashboard />;
          })()}
        </main>
      </div>
    </div>
  );
};

export const App: React.FC = () => {
  useEffect(() => {
    void pingBackendHealth();
    const timerId = window.setInterval(() => {
      void pingBackendHealth();
    }, KEEP_ALIVE_INTERVAL_MS);

    return () => {
      window.clearInterval(timerId);
    };
  }, []);

  return (
    <AuthProvider>
      <FeatureConfigProvider>
        <MainLayout />
      </FeatureConfigProvider>
    </AuthProvider>
  );
};

export default App;

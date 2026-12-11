import React from 'react';
import { useAuth } from '../context/AuthContext';
import {
  Building2,
  Store,
  LogOut,
  ShieldCheck,
  Package,
  Sliders,
  FileSpreadsheet,
  Boxes,
  Truck,
  Receipt,
  BarChart3,
  FileText
} from 'lucide-react';

interface NavbarProps {
  currentView: 'dashboard' | 'pos' | 'products' | 'inventory' | 'purchases' | 'reports' | 'import' | 'organization';
  onSelectView: (view: 'dashboard' | 'pos' | 'products' | 'inventory' | 'purchases' | 'reports' | 'import' | 'organization') => void;
}

export const Navbar: React.FC<NavbarProps> = ({ currentView, onSelectView }) => {
  const { user, logout, selectedBranchId, setSelectedBranchId } = useAuth();

  const branchesByCompany = React.useMemo(() => {
    const map: { [header: string]: NonNullable<typeof user>['branches'] } = {};
    if (!user?.branches) return map;

    user.branches.forEach((b) => {
      const header = b.companyName && b.companyGstin
        ? `${b.companyName} [${b.companyGstin}]`
        : (b.companyName || 'Branches');
      if (!map[header]) map[header] = [];
      map[header].push(b);
    });
    return map;
  }, [user?.branches]);

  if (!user) return null;

  return (
    <header className="bg-slate-900 text-white shadow-md border-b border-slate-800">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between">
        {/* Brand & Logo */}
        <div className="flex items-center space-x-6">
          <div className="flex items-center space-x-3">
            <div className="bg-indigo-600 p-2 rounded-lg text-white font-bold flex items-center justify-center">
              <Building2 className="w-5 h-5" />
            </div>
            <div>
              <span className="font-bold text-lg tracking-tight">ADITYA POS</span>
              <span className="text-xs bg-indigo-900/60 text-indigo-300 font-mono px-2 py-0.5 rounded ml-2 border border-indigo-700">
                v1.0 LTS
              </span>
            </div>
          </div>

          {/* Navigation Links for Regular Tenant Users */}
          {!user.isSuperAdmin && (
            <nav className="flex space-x-1 text-xs">
              <button
                onClick={() => onSelectView('dashboard')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'dashboard'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <BarChart3 className="w-4 h-4" />
                <span>Dashboard</span>
              </button>

              <button
                onClick={() => onSelectView('pos')}
                className={`px-3 py-2 rounded-lg font-bold flex items-center space-x-1.5 transition ${
                  currentView === 'pos'
                    ? 'bg-emerald-600 text-white shadow-sm'
                    : 'bg-emerald-950/40 text-emerald-300 border border-emerald-700/50 hover:bg-emerald-900/60'
                }`}
              >
                <Receipt className="w-4 h-4" />
                <span>POS Billing</span>
              </button>

              <button
                onClick={() => onSelectView('products')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'products'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <Package className="w-4 h-4" />
                <span>Products</span>
              </button>

              <button
                onClick={() => onSelectView('inventory')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'inventory'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <Boxes className="w-4 h-4" />
                <span>Inventory</span>
              </button>

              <button
                onClick={() => onSelectView('purchases')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'purchases'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <Truck className="w-4 h-4" />
                <span>Purchases</span>
              </button>

              <button
                onClick={() => onSelectView('reports')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'reports'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <FileText className="w-4 h-4" />
                <span>Reports</span>
              </button>

              <button
                onClick={() => onSelectView('import')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'import'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <FileSpreadsheet className="w-4 h-4" />
                <span>Excel Migration</span>
              </button>

              <button
                onClick={() => onSelectView('organization')}
                className={`px-3 py-2 rounded-lg font-medium flex items-center space-x-1.5 transition ${
                  currentView === 'organization'
                    ? 'bg-indigo-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white'
                }`}
              >
                <Sliders className="w-4 h-4" />
                <span>Store Settings</span>
              </button>
            </nav>
          )}
        </div>

        {/* Tenant & Branch Selector */}
        <div className="flex items-center space-x-4">
          {user.isSuperAdmin ? (
            <div className="flex items-center space-x-1.5 text-xs bg-amber-500/10 text-amber-400 border border-amber-500/20 px-3 py-1.5 rounded-full">
              <ShieldCheck className="w-4 h-4 text-amber-400" />
              <span className="font-semibold uppercase tracking-wider">Super Admin Console</span>
            </div>
          ) : (
            <div className="flex items-center space-x-3 text-sm">
              <div className="flex items-center text-slate-300 text-xs">
                <Store className="w-3.5 h-3.5 mr-1 text-slate-400" />
                <span className="font-medium text-white">{user.tenantName || 'TS Tharun Paints'}</span>
              </div>

              {user.branches && user.branches.length > 0 && (
                <select
                  value={selectedBranchId || ''}
                  onChange={(e) => setSelectedBranchId(e.target.value)}
                  className="bg-slate-800 text-slate-200 border border-slate-700 rounded-md px-2 py-1 text-xs focus:ring-1 focus:ring-indigo-500 cursor-pointer"
                >
                  {user.branches.length > 1 && (
                    <option value="">🌐 All Branches (Consolidated)</option>
                  )}
                  {Object.entries(branchesByCompany).map(([companyHeader, branches]) => (
                    <optgroup key={companyHeader} label={companyHeader}>
                      {branches.map((b) => (
                        <option key={b.branchId} value={b.branchId}>
                          📍 {b.branchName} ({b.branchCode})
                        </option>
                      ))}
                    </optgroup>
                  ))}
                </select>
              )}
            </div>
          )}

          {/* User Profile & Logout */}
          <div className="flex items-center space-x-3 pl-4 border-l border-slate-800">
            <div className="text-right">
              <div className="text-xs font-semibold text-slate-200">{user.fullName || user.username}</div>
              <div className="text-[10px] text-slate-400">
                {user.roles?.[0] || (user.isSuperAdmin ? 'Super Admin' : 'Staff')}
              </div>
            </div>
            <button
              onClick={logout}
              title="Logout"
              className="p-1.5 rounded-lg text-slate-400 hover:text-red-400 hover:bg-slate-800 transition"
            >
              <LogOut className="w-4 h-4" />
            </button>
          </div>
        </div>
      </div>
    </header>
  );
};

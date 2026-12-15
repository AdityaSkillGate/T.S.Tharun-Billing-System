import React from 'react';
import { useAuth } from '../context/AuthContext';
import { isViewAllowedForUser } from '../utils/roleAccess';
import BrandLogo from './BrandLogo';
import {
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
  FileText,
  ChevronRight,
  Users,
  Banknote,
  RotateCcw,
  KeyRound,
  Building2
} from 'lucide-react';

export type ViewType =
  | 'dashboard'
  | 'pos'
  | 'returns'
  | 'estimates'
  | 'estimate-reports'
  | 'customers'
  | 'suppliers'
  | 'accounting'
  | 'cash-bank'
  | 'expenses'
  | 'gst-reports'
  | 'products'
  | 'inventory'
  | 'purchases'
  | 'reconciliation'
  | 'reports'
  | 'import'
  | 'organization'
  | 'users'
  | 'tenants';

interface SidebarProps {
  currentView: ViewType;
  onSelectView: (view: ViewType) => void;
}

export const Sidebar: React.FC<SidebarProps> = ({ currentView, onSelectView }) => {
  const { user, logout, selectedBranch } = useAuth();

  if (!user) return null;

  const navItems = [
    {
      id: 'dashboard' as ViewType,
      label: 'Dashboard',
      icon: BarChart3,
      description: 'KPIs & Sales Velocity',
    },
    {
      id: 'pos' as ViewType,
      label: 'POS Billing',
      icon: Receipt,
      description: 'New Invoice / Fast Billing',
      isAccent: true,
    },
    {
      id: 'returns' as ViewType,
      label: 'Returns & Exchange',
      icon: RotateCcw,
      description: 'Bill Lookup, Restock & Swap',
    },
    {
      id: 'estimates' as ViewType,
      label: 'Estimates & Quotes',
      icon: FileText,
      description: 'Quotations, Follow-Up & Convert',
    },
    {
      id: 'estimate-reports' as ViewType,
      label: 'Estimate Reports',
      icon: BarChart3,
      description: 'Pipeline, Expiring & Conversion',
    },
    {
      id: 'customers' as ViewType,
      label: 'Customer Khata (AR)',
      icon: Users,
      description: 'Credit, Payments & Aging',
    },
    {
      id: 'suppliers' as ViewType,
      label: 'Supplier Khata (AP)',
      icon: Truck,
      description: 'Payables, Bills & Advances',
    },
    {
      id: 'expenses' as ViewType,
      label: 'Expenses & Daily Closing',
      icon: Banknote,
      description: 'Vouchers, Petty Cash & EOD',
    },
    {
      id: 'products' as ViewType,
      label: 'Products Catalogue',
      icon: Package,
      description: 'Variants, SKUs & Prices',
    },
    {
      id: 'import' as ViewType,
      label: 'Excel Data Import',
      icon: FileSpreadsheet,
      description: 'Upload Excel & CSV Data',
      isHighlight: true,
    },
    {
      id: 'inventory' as ViewType,
      label: 'Inventory & Stock',
      icon: Boxes,
      description: 'Ledger & Branch Stock',
    },
    {
      id: 'purchases' as ViewType,
      label: 'Purchases & Orders',
      icon: Truck,
      description: 'Inward Vendor Receipts',
    },
    {
      id: 'reports' as ViewType,
      label: 'Reports & GST',
      icon: FileText,
      description: 'GSTR-1, P&L, Valuation',
    },
    {
      id: 'organization' as ViewType,
      label: 'Store Settings',
      icon: Sliders,
      description: 'Branches, Tax, Rules',
    },
    {
      id: 'users' as ViewType,
      label: 'User Logins (CRUD)',
      icon: KeyRound,
      description: 'Accounts, Passwords & Branches',
    },
    {
      id: 'tenants' as ViewType,
      label: 'Platform Tenants',
      icon: Building2,
      description: 'Multi-Tenant Platform Admin',
    },
  ];

  const visibleNavItems = navItems.filter((item) => isViewAllowedForUser(item.id, user));



  return (
    <aside className="w-64 bg-slate-900 border-r border-slate-800 text-slate-300 flex flex-col shrink-0 h-screen select-none">
      {/* Brand & Store Header */}
      <div className="p-4 border-b border-slate-800">
        <div className="flex items-center space-x-2.5">
          {selectedBranch ? (
            <div className="bg-white rounded-lg p-1 shadow-sm inline-flex items-center justify-center shrink-0">
              <BrandLogo
                companyName={selectedBranch.companyName}
                branchCode={selectedBranch.branchCode}
                gstin={selectedBranch.companyGstin}
                size="sm"
              />
            </div>
          ) : (
            <div className="bg-white rounded-lg px-1.5 py-1 shadow-sm flex items-center space-x-1.5 shrink-0">
              <BrandLogo companyCode="TST" size="xs" />
              <BrandLogo companyCode="UT" size="xs" />
            </div>
          )}
          <div className="min-w-0">
            <div className="flex items-center space-x-1.5">
              <span className="font-extrabold text-sm tracking-tight text-white truncate">
                {selectedBranch?.companyName?.toUpperCase().includes('UNITECH')
                  ? 'UNITECH ERP'
                  : selectedBranch
                    ? 'T.S. THARUN PAINTS'
                    : 'TST & UNITECH'}
              </span>
            </div>
            <div className="text-[11px] text-slate-400 truncate flex items-center mt-0.5 font-medium">
              <Store className="w-3 h-3 mr-1 text-slate-500 shrink-0" />
              <span className="truncate">
                {selectedBranch?.companyName || user.tenantName || 'T.S. Tharun Paints & UniTech'}
              </span>
            </div>
          </div>
        </div>

        {/* Active Branch & Company Context Pill (Read-Only Summary) */}
        {user.branches && user.branches.length > 0 && (
          <div className="mt-3 pt-2.5 border-t border-slate-800/80">
            <div className="bg-slate-800/70 border border-slate-700/80 rounded-lg px-2.5 py-2 space-y-1">
              <div className="flex items-center justify-between">
                <span className="text-[10px] uppercase font-bold text-slate-400 tracking-wider">
                  Active Scope
                </span>
                <span className="text-[10px] font-semibold text-indigo-400 truncate max-w-[115px]" title={selectedBranch?.companyName || 'Multi-Company'}>
                  {selectedBranch?.companyName || 'Both Companies'}
                </span>
              </div>
              <div className="text-xs font-semibold text-slate-100 truncate" title={selectedBranch ? `${selectedBranch.branchName} (${selectedBranch.branchCode})` : 'All 5 Branches (Consolidated)'}>
                {selectedBranch ? `📍 ${selectedBranch.branchCode} · ${selectedBranch.branchName}` : '🌐 All Branches (Consolidated)'}
              </div>
              {selectedBranch?.companyGstin && (
                <div className="text-[10px] text-slate-400 flex items-center justify-between">
                  <span>GSTIN:</span>
                  <span className="font-mono text-slate-300 font-semibold">{selectedBranch.companyGstin}</span>
                </div>
              )}
            </div>
          </div>
        )}
      </div>

      {/* Navigation Menu Links */}
      <div className="flex-1 overflow-y-auto dark-scrollbar px-3 py-3 space-y-1">
        {user.isSuperAdmin && (
          <div className="px-3 py-2 text-xs bg-amber-500/10 text-amber-400 border border-amber-500/20 rounded-xl mb-2 flex items-center space-x-2">
            <ShieldCheck className="w-4 h-4 shrink-0 text-amber-400" />
            <span className="font-semibold uppercase tracking-wider text-[11px]">Super Admin · All Access</span>
          </div>
        )}
        {visibleNavItems.map((item) => {
            const Icon = item.icon;
            const isActive = currentView === item.id;

            if (item.isAccent) {
              return (
                <button
                  key={item.id}
                  onClick={() => onSelectView(item.id)}
                  className={`w-full group px-3 py-2.5 rounded-xl font-bold text-xs flex items-center justify-between transition-all my-1.5 shadow-sm ${
                    isActive
                      ? 'bg-emerald-600 text-white shadow-emerald-900/40 ring-1 ring-emerald-400/40'
                      : 'bg-emerald-950/40 text-emerald-300 border border-emerald-800/40 hover:bg-emerald-900/60 hover:text-white'
                  }`}
                >
                  <div className="flex items-center space-x-2.5">
                    <Icon className="w-4 h-4 shrink-0" />
                    <div className="text-left">
                      <div className="leading-tight">{item.label}</div>
                      <div className="text-[10px] font-normal opacity-80">{item.description}</div>
                    </div>
                  </div>
                  <ChevronRight className={`w-3.5 h-3.5 transition-transform ${isActive ? 'translate-x-0.5' : 'opacity-40 group-hover:opacity-100'}`} />
                </button>
              );
            }

            if (item.isHighlight) {
              return (
                <button
                  key={item.id}
                  onClick={() => onSelectView(item.id)}
                  className={`w-full group px-3 py-2.5 rounded-xl font-medium text-xs flex items-center justify-between transition-all ${
                    isActive
                      ? 'bg-indigo-600 text-white shadow-indigo-900/40'
                      : 'text-indigo-300 bg-indigo-950/30 border border-indigo-800/30 hover:bg-indigo-900/40 hover:text-white'
                  }`}
                >
                  <div className="flex items-center space-x-2.5">
                    <Icon className="w-4 h-4 shrink-0 text-indigo-400" />
                    <div className="text-left">
                      <div className="font-semibold leading-tight flex items-center">
                        <span>{item.label}</span>
                        <span className="ml-1.5 px-1.5 py-0.2 text-[9px] font-bold bg-indigo-500/30 text-indigo-300 rounded border border-indigo-400/30">
                          Excel
                        </span>
                      </div>
                      <div className="text-[10px] text-slate-400">{item.description}</div>
                    </div>
                  </div>
                  <ChevronRight className={`w-3.5 h-3.5 transition-transform ${isActive ? 'translate-x-0.5' : 'opacity-30 group-hover:opacity-80'}`} />
                </button>
              );
            }

            return (
              <button
                key={item.id}
                onClick={() => onSelectView(item.id)}
                className={`w-full group px-3 py-2 rounded-xl text-xs flex items-center justify-between transition-colors ${
                  isActive
                    ? 'bg-indigo-600 text-white font-semibold shadow-sm'
                    : 'text-slate-300 hover:bg-slate-800 hover:text-white font-medium'
                }`}
              >
                <div className="flex items-center space-x-2.5">
                  <Icon className={`w-4 h-4 shrink-0 ${isActive ? 'text-white' : 'text-slate-400 group-hover:text-slate-200'}`} />
                  <div className="text-left">
                    <div className="leading-tight">{item.label}</div>
                    <div className={`text-[10px] ${isActive ? 'text-indigo-200' : 'text-slate-500'}`}>{item.description}</div>
                  </div>
                </div>
                <ChevronRight className={`w-3.5 h-3.5 transition-transform ${isActive ? 'translate-x-0.5 opacity-90' : 'opacity-0 group-hover:opacity-60'}`} />
              </button>
            );
          })}
      </div>

      {/* User Profile & Logout Footer */}
      <div className="p-3 border-t border-slate-800 bg-slate-900/90">
        <div className="flex items-center justify-between">
          <div className="flex items-center space-x-2.5 min-w-0">
            <div className="w-8 h-8 rounded-xl bg-indigo-700/80 border border-indigo-500/40 text-white flex items-center justify-center font-bold text-xs uppercase shrink-0">
              {user.username.charAt(0)}
            </div>
            <div className="min-w-0">
              <div className="text-xs font-bold text-slate-200 truncate">
                {user.fullName || user.username}
              </div>
              <div className="text-[10px] text-slate-400 truncate flex items-center">
                <span className="w-1.5 h-1.5 rounded-full bg-emerald-500 mr-1.5 inline-block shrink-0" />
                {user.roles?.[0] || (user.isSuperAdmin ? 'Super Admin' : 'Staff')}
              </div>
            </div>
          </div>
          <button
            onClick={logout}
            title="Log Out of Aditya POS"
            className="p-2 rounded-lg text-slate-400 hover:text-rose-400 hover:bg-slate-800 transition shrink-0"
          >
            <LogOut className="w-4 h-4" />
          </button>
        </div>
      </div>
    </aside>
  );
};

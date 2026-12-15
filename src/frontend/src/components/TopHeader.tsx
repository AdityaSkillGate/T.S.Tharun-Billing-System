import React, { useState, useEffect } from 'react';
import { useAuth } from '../context/AuthContext';
import { isViewAllowedForUser } from '../utils/roleAccess';
import { ViewType } from './Sidebar';
import { StockAlertsModal } from './StockAlertsModal';
import api from '../api/client';
import {
  Receipt,
  FileSpreadsheet,
  AlertTriangle,
  MapPin,
  Globe,
  Lock
} from 'lucide-react';

interface TopHeaderProps {
  currentView: ViewType;
  onSelectView: (view: ViewType) => void;
}

export const TopHeader: React.FC<TopHeaderProps> = ({ currentView, onSelectView }) => {
  const { user, selectedBranchId, setSelectedBranchId, selectedBranch } = useAuth();
  const [stockAlertCount, setStockAlertCount] = useState<number>(0);
  const [showStockAlertsModal, setShowStockAlertsModal] = useState<boolean>(false);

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

  useEffect(() => {
    const fetchStockAlerts = async () => {
      try {
        const url = selectedBranchId
          ? `/dashboard/metrics?branchId=${selectedBranchId}`
          : '/dashboard/metrics';
        const res = await api.get(url);
        if (res.data) {
          const totalAlerts = (res.data.outOfStockItemsCount || 0) + (res.data.lowStockItemsCount || 0);
          setStockAlertCount(totalAlerts);
        }
      } catch (err) {
        // Silently ignore if not authorized yet
      }
    };
    if (user && user.branches && user.branches.length > 0) {
      fetchStockAlerts();
    }
  }, [user, selectedBranchId]);

  const getPageInfo = (view: ViewType) => {
    switch (view) {
      case 'dashboard':
        return {
          title: 'Executive Store Dashboard',
          subtitle: 'Live sales metrics, stock velocity, gross margin & financial overview',
        };
      case 'pos':
        return {
          title: 'Fast POS Billing Counter',
          subtitle: 'GST Tax Invoices, cash memos, instant barcode lookup & split tenders',
        };
      case 'returns':
        return {
          title: 'Sales Returns, Credit Notes & Exchanges',
          subtitle: 'Lookup paid bills, strike out returned items, auto-restock inventory & refund or exchange',
        };
      case 'estimates':
        return {
          title: 'Customer Estimates & Quotations',
          subtitle: 'Prepare branch quotations, print A4 estimates & convert accepted quotes to Tax Invoices',
        };
      case 'estimate-reports':
        return {
          title: 'Estimate & Quotation Reports',
          subtitle: 'Pipeline analytics, pending follow-ups, expiring quotes, conversion tracking & Excel export',
        };
      case 'customers':
        return {
          title: 'Customer Credit & Accounts Receivable (Khata)',
          subtitle: 'Multi-company balances, payment allocations, customer statements & aging analysis',
        };
      case 'suppliers':
        return {
          title: 'Supplier Accounts Payable (AP Khata)',
          subtitle: 'Vendor bills, payment vouchers, unallocated advances & payables aging',
        };
      case 'accounting':
        return {
          title: 'General Ledger & Double-Entry Accounting',
          subtitle: 'Company Chart of Accounts, journal registers, running balances & opening balances',
        };
      case 'cash-bank':
        return {
          title: 'Cash, Bank & Bank Reconciliation',
          subtitle: 'Company bank accounts, counter cash drawers, fund transfers & CSV reconciliation',
        };
      case 'expenses':
        return {
          title: 'Operating Expenses, Petty Cash & Daily Branch Closing',
          subtitle: 'Branch expense vouchers, petty cash funds, cash drawer logs & end-of-day reconciliation',
        };
      case 'gst-reports':
        return {
          title: 'GST Reports & Statutory Compliance Support',
          subtitle: 'Company-isolated GSTR-1, GSTR-2B, GSTR-3B summaries, HSN tables, audit exceptions & CSV exports',
        };
      case 'products':
        return {
          title: 'Master Products & Catalogue',
          subtitle: 'SKU management, variant pricing, barcode mappings & tax rates',
        };
      case 'import':
        return {
          title: 'Excel & CSV Data Migration',
          subtitle: 'Staged batch validation, preview errors & one-click opening stock upload',
        };
      case 'inventory':
        return {
          title: 'Multi-Branch Inventory & Stock Ledger',
          subtitle: 'Real-time stock balances, audit trail, adjustments & branch transfers',
        };
      case 'purchases':
        return {
          title: 'Purchases & Inward Receipts',
          subtitle: 'Supplier purchase orders, inward goods receipts & vendor payables',
        };
      case 'reconciliation':
        return {
          title: 'Financial Reconciliation & Accounting Audit',
          subtitle: 'Multi-company ledger balance integrity, subledger verification & stock invariant tracking',
        };
      case 'reports':
        return {
          title: 'Compliance Reports & Analytics',
          subtitle: 'GSTR-1 HSN summary, sales register, stock valuation & customer dues',
        };
      case 'organization':
        return {
          title: 'Store Settings & Configurations',
          subtitle: 'Branch locations, billing counters, GST profile & print options',
        };
      case 'users':
        return {
          title: 'User Accounts & Login Management',
          subtitle: 'Create logins, assign single or multi-branch access & reset passwords (Super Admin)',
        };
      case 'tenants':
        return {
          title: 'Platform Tenants Administration',
          subtitle: 'Multi-tenant organization onboarding & global platform oversight (Super Admin)',
        };
      default:
        return { title: 'Aditya POS', subtitle: 'Universal Retail POS & Inventory Platform' };
    }
  };

  const { title, subtitle } = getPageInfo(currentView);

  return (
    <header className="min-h-16 py-2 bg-white border-b border-slate-200 px-5 flex items-center justify-between gap-4 shrink-0 shadow-xs select-none">
      {/* Page Title & Breadcrumb */}
      <div className="min-w-0 flex-1">
        <h1 className="text-base font-extrabold text-slate-900 tracking-tight truncate">
          {title}
        </h1>
        <p className="text-xs text-slate-500 hidden sm:block truncate">{subtitle}</p>
      </div>

      {/* Right Controls: Branch & Quick Shortcuts */}
      <div className="flex items-center space-x-2 shrink-0">
        {/* Branch Quick Indicator / Switcher */}
        {user?.branches && user.branches.length > 0 && (
          <div className="flex items-center space-x-2">
            {user.branches.length > 1 ? (
              <div className="flex items-center bg-slate-100 hover:bg-slate-200/80 border border-slate-200 rounded-lg px-2.5 py-1.5 transition text-xs font-medium text-slate-700">
                {selectedBranchId ? (
                  <MapPin className="w-3.5 h-3.5 text-indigo-600 mr-1.5 shrink-0" />
                ) : (
                  <Globe className="w-3.5 h-3.5 text-blue-600 mr-1.5 shrink-0" />
                )}
                <select
                  value={selectedBranchId || ''}
                  onChange={(e) => setSelectedBranchId(e.target.value)}
                  className="bg-transparent border-none text-xs font-semibold text-slate-800 focus:outline-none cursor-pointer pr-1 max-w-[240px] truncate"
                >
                  <option value="">🌐 All Branches (Consolidated)</option>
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
              </div>
            ) : (
              <div
                title="Locked to assigned single branch counter"
                className="flex items-center space-x-1.5 bg-indigo-50 border border-indigo-200 rounded-lg px-2.5 py-1.5 text-xs font-semibold text-indigo-800"
              >
                <Lock className="w-3.5 h-3.5 text-indigo-600 shrink-0" />
                <span className="max-w-[220px] truncate">
                  {user.branches[0].branchCode} · {user.branches[0].branchName}
                </span>
              </div>
            )}

            {/* Active Company / GSTIN badge */}
            {selectedBranch?.companyName && (
              <span className="hidden 2xl:inline-flex items-center px-2 py-1 rounded text-[11px] font-semibold bg-indigo-50 text-indigo-700 border border-indigo-200 whitespace-nowrap shrink-0">
                GSTIN: {selectedBranch.companyGstin || 'Unregistered'}
              </span>
            )}
          </div>
        )}

        {/* Stock Out / Low Stock Warning Pill */}
        {stockAlertCount > 0 && (
          <button
            onClick={() => setShowStockAlertsModal(true)}
            title={`${stockAlertCount} products have Low Stock or are Out of Stock - Click to view detailed list`}
            className="flex items-center space-x-1 px-2.5 py-1.5 bg-amber-50 hover:bg-amber-100 text-amber-800 border border-amber-300 rounded-lg text-xs font-bold transition whitespace-nowrap shrink-0 cursor-pointer"
          >
            <AlertTriangle className="w-3.5 h-3.5 text-amber-600 shrink-0" />
            <span>{stockAlertCount} Alert{stockAlertCount > 1 ? 's' : ''}</span>
          </button>
        )}

        {/* Stock Alerts Modal */}
        <StockAlertsModal
          isOpen={showStockAlertsModal}
          onClose={() => setShowStockAlertsModal(false)}
          onNavigateToView={onSelectView}
        />

        {/* Quick Shortcut Buttons */}
        {currentView !== 'pos' && isViewAllowedForUser('pos', user) && (
          <button
            onClick={() => onSelectView('pos')}
            className="hidden md:flex items-center space-x-1.5 px-3 py-1.5 bg-emerald-600 hover:bg-emerald-500 text-white font-semibold text-xs rounded-lg shadow-sm transition whitespace-nowrap shrink-0"
          >
            <Receipt className="w-3.5 h-3.5 shrink-0" />
            <span>Open POS (F1)</span>
          </button>
        )}

        {currentView !== 'import' && isViewAllowedForUser('import', user) && (
          <button
            onClick={() => onSelectView('import')}
            className="hidden 2xl:flex items-center space-x-1.5 px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 font-medium text-xs rounded-lg border border-slate-200 transition whitespace-nowrap shrink-0"
          >
            <FileSpreadsheet className="w-3.5 h-3.5 text-indigo-600 shrink-0" />
            <span>Excel Import</span>
          </button>
        )}

        {/* System Online Badge */}
        <div className="flex items-center space-x-1.5 bg-emerald-50 border border-emerald-200 text-emerald-700 px-2.5 py-1.5 rounded-full text-[11px] font-medium whitespace-nowrap shrink-0">
          <span className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse shrink-0" />
          <span className="hidden sm:inline">Online</span>
        </div>
      </div>
    </header>
  );
};

import React, { useState, useEffect } from 'react';
import api from '../api/client';
import { useAuth } from '../context/AuthContext';
import {
  X,
  AlertTriangle,
  AlertOctagon,
  Search,
  RefreshCw,
  Boxes,
  Building2,
  ArrowRight,
  PackageX,
  CheckCircle2
} from 'lucide-react';
import { ViewType } from './Sidebar';

export interface StockAlertItem {
  id: string;
  branchId: string;
  branchName: string;
  productVariantId: string;
  productName: string;
  variantName?: string;
  sku: string;
  barcode?: string;
  alertType: number; // 1 = LowStock, 2 = OutOfStock
  alertTypeName: string;
  currentStock: number;
  thresholdStock: number;
  isResolved: boolean;
}

interface StockAlertsModalProps {
  isOpen: boolean;
  onClose: () => void;
  onNavigateToView?: (view: ViewType) => void;
  initialFilter?: 'all' | 'outOfStock' | 'lowStock';
}

export const StockAlertsModal: React.FC<StockAlertsModalProps> = ({
  isOpen,
  onClose,
  onNavigateToView,
  initialFilter = 'all'
}) => {
  const { user, selectedBranchId } = useAuth();
  const [alerts, setAlerts] = useState<StockAlertItem[]>([]);
  const [loading, setLoading] = useState<boolean>(false);
  const [search, setSearch] = useState<string>('');
  const [branchFilter, setBranchFilter] = useState<string>(selectedBranchId || 'all');
  const [activeTab, setActiveTab] = useState<'all' | 'outOfStock' | 'lowStock'>(initialFilter);

  useEffect(() => {
    if (isOpen) {
      fetchAlerts();
      if (initialFilter) {
        setActiveTab(initialFilter);
      }
    }
  }, [isOpen, initialFilter]);

  const fetchAlerts = async () => {
    setLoading(true);
    try {
      const params: Record<string, string> = {};
      if (branchFilter && branchFilter !== 'all') {
        params.branchId = branchFilter;
      }
      const res = await api.get('/inventory/alerts', { params });
      setAlerts(res.data || []);
    } catch (err) {
      console.error('Failed to fetch stock alerts', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (isOpen) {
      fetchAlerts();
    }
  }, [branchFilter]);

  if (!isOpen) return null;

  const outOfStockCount = alerts.filter(a => a.currentStock <= 0 || a.alertType === 2).length;
  const lowStockCount = alerts.filter(a => a.currentStock > 0 && (a.alertType === 1 || a.currentStock <= a.thresholdStock)).length;

  const filteredAlerts = alerts.filter(a => {
    const isOut = a.currentStock <= 0 || a.alertType === 2;
    if (activeTab === 'outOfStock' && !isOut) return false;
    if (activeTab === 'lowStock' && isOut) return false;

    if (search.trim()) {
      const q = search.toLowerCase();
      const matchName = a.productName.toLowerCase().includes(q);
      const matchSku = a.sku.toLowerCase().includes(q);
      const matchBranch = a.branchName.toLowerCase().includes(q);
      if (!matchName && !matchSku && !matchBranch) return false;
    }
    return true;
  });

  return (
    <div className="fixed inset-0 z-50 overflow-y-auto bg-slate-900/60 backdrop-blur-xs flex items-center justify-center p-3 sm:p-5">
      <div className="relative bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-4xl max-h-[90vh] flex flex-col overflow-hidden animate-in fade-in zoom-in-95 duration-150">
        
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 bg-slate-900 text-white border-b border-slate-800">
          <div className="flex items-center space-x-3">
            <div className="p-2 bg-rose-500/20 text-rose-400 rounded-xl border border-rose-500/30">
              <AlertTriangle className="w-5 h-5 text-rose-400" />
            </div>
            <div>
              <div className="flex items-center space-x-2">
                <h2 className="text-lg font-bold">Inventory Stock Alerts</h2>
                <span className="px-2 py-0.5 text-xs font-semibold rounded-full bg-rose-500 text-white">
                  {alerts.length} Total Shortfalls
                </span>
              </div>
              <p className="text-xs text-slate-400">
                Real-time out-of-stock and low-stock depletion alerts across store branches
              </p>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800 transition"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Filters Bar */}
        <div className="p-4 bg-slate-50 border-b border-slate-200 flex flex-col md:flex-row items-stretch md:items-center justify-between gap-3">
          {/* Tabs */}
          <div className="flex items-center space-x-1.5 bg-slate-200/80 p-1 rounded-xl text-xs font-medium">
            <button
              onClick={() => setActiveTab('all')}
              className={`px-3 py-1.5 rounded-lg transition ${
                activeTab === 'all'
                  ? 'bg-white text-slate-900 shadow-xs font-bold'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              All Alerts ({alerts.length})
            </button>
            <button
              onClick={() => setActiveTab('outOfStock')}
              className={`flex items-center space-x-1 px-3 py-1.5 rounded-lg transition ${
                activeTab === 'outOfStock'
                  ? 'bg-rose-600 text-white shadow-xs font-bold'
                  : 'text-rose-700 hover:bg-rose-100/50'
              }`}
            >
              <PackageX className="w-3.5 h-3.5" />
              <span>Out of Stock ({outOfStockCount})</span>
            </button>
            <button
              onClick={() => setActiveTab('lowStock')}
              className={`flex items-center space-x-1 px-3 py-1.5 rounded-lg transition ${
                activeTab === 'lowStock'
                  ? 'bg-amber-600 text-white shadow-xs font-bold'
                  : 'text-amber-700 hover:bg-amber-100/50'
              }`}
            >
              <AlertTriangle className="w-3.5 h-3.5" />
              <span>Low Stock ({lowStockCount})</span>
            </button>
          </div>

          {/* Search & Branch Select */}
          <div className="flex items-center space-x-2">
            <div className="relative">
              <Search className="w-4 h-4 text-slate-400 absolute left-2.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Search product / SKU..."
                className="pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500 w-44 sm:w-52"
              />
            </div>

            {user?.branches && user.branches.length > 1 && (
              <select
                value={branchFilter}
                onChange={(e) => setBranchFilter(e.target.value)}
                className="text-xs bg-white border border-slate-300 rounded-lg px-2.5 py-1.5 text-slate-700 font-medium focus:outline-none focus:ring-2 focus:ring-indigo-500"
              >
                <option value="all">📍 All Branches</option>
                {user.branches.map((b) => (
                  <option key={b.branchId} value={b.branchId}>
                    {b.branchName}
                  </option>
                ))}
              </select>
            )}

            <button
              onClick={fetchAlerts}
              title="Refresh alerts"
              className="p-1.5 bg-white border border-slate-300 hover:bg-slate-100 rounded-lg text-slate-600 transition"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-indigo-600' : ''}`} />
            </button>
          </div>
        </div>

        {/* Alerts Content */}
        <div className="flex-1 overflow-y-auto p-4 sm:p-6 min-h-[280px]">
          {loading ? (
            <div className="flex flex-col items-center justify-center py-16 text-slate-400 space-y-3">
              <div className="w-8 h-8 border-3 border-indigo-600 border-t-transparent rounded-full animate-spin" />
              <p className="text-xs">Scanning real-time branch inventory levels...</p>
            </div>
          ) : filteredAlerts.length === 0 ? (
            <div className="flex flex-col items-center justify-center py-16 text-center">
              <div className="w-14 h-14 bg-emerald-50 text-emerald-600 rounded-2xl flex items-center justify-center border border-emerald-200 mb-3">
                <CheckCircle2 className="w-7 h-7" />
              </div>
              <h3 className="text-sm font-bold text-slate-800">No Stock Alerts Found</h3>
              <p className="text-xs text-slate-500 mt-1 max-w-sm">
                {search || branchFilter !== 'all' || activeTab !== 'all'
                  ? 'No inventory matches your active filter criteria.'
                  : 'All branch stock levels are healthy! No products are currently depleted or below reorder threshold.'}
              </p>
            </div>
          ) : (
            <div className="overflow-hidden border border-slate-200 rounded-xl shadow-xs">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-100/80 text-slate-700 font-semibold border-b border-slate-200">
                    <th className="py-2.5 px-3">Status</th>
                    <th className="py-2.5 px-3">Branch</th>
                    <th className="py-2.5 px-3">Product & SKU</th>
                    <th className="py-2.5 px-3 text-right">Available Qty</th>
                    <th className="py-2.5 px-3 text-right">Reorder Level</th>
                    <th className="py-2.5 px-3 text-right">Deficit / Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {filteredAlerts.map((item) => {
                    const isOut = item.currentStock <= 0 || item.alertType === 2;
                    const deficit = Math.max(0, item.thresholdStock - item.currentStock);

                    return (
                      <tr
                        key={item.id}
                        className={`hover:bg-slate-50/80 transition ${
                          isOut ? 'bg-rose-50/30' : 'bg-amber-50/20'
                        }`}
                      >
                        {/* Status Badge */}
                        <td className="py-3 px-3 whitespace-nowrap">
                          {isOut ? (
                            <span className="inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[11px] font-bold bg-rose-100 text-rose-800 border border-rose-300">
                              <AlertOctagon className="w-3 h-3 text-rose-600" />
                              <span>OUT OF STOCK</span>
                            </span>
                          ) : (
                            <span className="inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[11px] font-bold bg-amber-100 text-amber-800 border border-amber-300">
                              <AlertTriangle className="w-3 h-3 text-amber-600" />
                              <span>LOW STOCK</span>
                            </span>
                          )}
                        </td>

                        {/* Branch */}
                        <td className="py-3 px-3 whitespace-nowrap">
                          <div className="flex items-center space-x-1 text-slate-800 font-medium">
                            <Building2 className="w-3.5 h-3.5 text-slate-400" />
                            <span>{item.branchName}</span>
                          </div>
                        </td>

                        {/* Product & SKU */}
                        <td className="py-3 px-3">
                          <div className="font-semibold text-slate-900">{item.productName}</div>
                          <div className="flex items-center space-x-2 text-[11px] text-slate-500 font-mono mt-0.5">
                            <span>SKU: {item.sku}</span>
                            {item.variantName && item.variantName !== 'Standard' && (
                              <span className="text-slate-400">• {item.variantName}</span>
                            )}
                          </div>
                        </td>

                        {/* Available Qty */}
                        <td className="py-3 px-3 text-right">
                          <span
                            className={`font-mono font-bold text-sm ${
                              isOut ? 'text-rose-600' : 'text-amber-600'
                            }`}
                          >
                            {item.currentStock.toLocaleString('en-IN')}
                          </span>
                        </td>

                        {/* Reorder Level */}
                        <td className="py-3 px-3 text-right font-mono text-slate-600 font-medium">
                          {item.thresholdStock.toLocaleString('en-IN')}
                        </td>

                        {/* Deficit / Replenish Action */}
                        <td className="py-3 px-3 text-right">
                          <div className="flex items-center justify-end space-x-2">
                            {deficit > 0 && (
                              <span className="text-[11px] font-semibold text-rose-700 bg-rose-100/80 px-1.5 py-0.5 rounded">
                                Short by {deficit}
                              </span>
                            )}
                            <button
                              onClick={() => {
                                onClose();
                                if (onNavigateToView) onNavigateToView('inventory');
                              }}
                              className="px-2 py-1 text-[11px] font-semibold bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 rounded transition flex items-center space-x-1"
                            >
                              <span>Replenish</span>
                              <ArrowRight className="w-3 h-3" />
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="px-6 py-3.5 bg-slate-50 border-t border-slate-200 flex flex-col sm:flex-row items-center justify-between gap-3 text-xs">
          <div className="text-slate-500 flex items-center space-x-3">
            <span>
              🔴 <strong className="text-slate-800">{outOfStockCount}</strong> Out of Stock
            </span>
            <span>
              🟡 <strong className="text-slate-800">{lowStockCount}</strong> Running Low
            </span>
          </div>

          <div className="flex items-center space-x-2">
            <button
              onClick={onClose}
              className="px-3.5 py-1.5 rounded-lg border border-slate-300 text-slate-700 font-semibold hover:bg-slate-100 transition"
            >
              Dismiss
            </button>
            <button
              onClick={() => {
                onClose();
                if (onNavigateToView) onNavigateToView('inventory');
              }}
              className="px-4 py-1.5 rounded-lg bg-indigo-600 text-white font-semibold hover:bg-indigo-500 transition shadow-xs flex items-center space-x-1.5"
            >
              <Boxes className="w-3.5 h-3.5" />
              <span>Open Full Inventory Manager</span>
            </button>
          </div>
        </div>

      </div>
    </div>
  );
};

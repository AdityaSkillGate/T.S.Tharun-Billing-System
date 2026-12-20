import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import {
  TrendingUp,
  DollarSign,
  Receipt,
  AlertTriangle,
  Package,
  Layers,
  ArrowUpRight,
  ArrowDownRight,
  BarChart3,
  RefreshCw,
  Wallet,
  Truck,
  CreditCard,
  Building,
  PackageX
} from 'lucide-react';
import { StockAlertsModal } from '../../components/StockAlertsModal';
import DatabaseStorageCard from '../../components/DatabaseStorageCard';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import { ViewType } from '../../components/Sidebar';

interface OwnerDashboardPageProps {
  onNavigateToView?: (view: ViewType) => void;
}

interface StockMovementBar {
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  unitName: string;
  stockInQuantity: number;
  stockOutQuantity: number;
  currentStockQuantity: number;
  reorderLevel: number;
  status: string;
}

interface DailySalesPoint {
  date: string;
  dayName: string;
  revenue: number;
  invoicesCount: number;
}

interface TopSellingProduct {
  productVariantId: string;
  productName: string;
  sku: string;
  unitsSold: number;
  totalRevenue: number;
  grossProfit: number;
}

interface PaymentMethodShare {
  paymentMethod: string;
  totalAmount: number;
  transactionCount: number;
  percentageShare: number;
}

interface DashboardMetrics {
  todaySales: number;
  yesterdaySales: number;
  monthSales: number;
  todayInvoicesCount: number;
  monthInvoicesCount: number;
  todayDiscounts: number;
  monthDiscounts: number;
  todaySalesReturns: number;
  monthPurchases: number;
  monthGrossProfit: number;
  monthGrossMarginPercentage: number;
  totalStockValueAtCost: number;
  totalStockValueAtRetail: number;
  customerOutstandingReceivable: number;
  supplierOutstandingPayable: number;
  lowStockItemsCount: number;
  outOfStockItemsCount: number;
  totalActiveProductsCount: number;
  topStockMovements: StockMovementBar[];
  dailySalesTrend: DailySalesPoint[];
  topSellingProducts: TopSellingProduct[];
  paymentMethodShares: PaymentMethodShare[];
}

export const OwnerDashboardPage: React.FC<OwnerDashboardPageProps> = ({ onNavigateToView }) => {
  const { selectedBranchId, user } = useAuth();
  const [metrics, setMetrics] = useState<DashboardMetrics | null>(null);
  const [loading, setLoading] = useState<boolean>(true);
  const [lastRefreshed, setLastRefreshed] = useState<Date>(new Date());
  const [alertModalOpen, setAlertModalOpen] = useState<boolean>(false);
  const [alertFilter, setAlertFilter] = useState<'all' | 'outOfStock' | 'lowStock'>('all');
  const topProductsTable = useTableSort(metrics?.topSellingProducts || []);

  const fetchMetrics = async () => {
    setLoading(true);
    try {
      const url = selectedBranchId
        ? `/api/v1/dashboard/metrics?branchId=${selectedBranchId}`
        : '/api/v1/dashboard/metrics';
      const response = await api.get(url);
      setMetrics(response.data);
      setLastRefreshed(new Date());
    } catch (err) {
      console.error('Failed to load dashboard metrics', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchMetrics();
  }, [selectedBranchId]);

  const avgBillValue =
    metrics && metrics.todayInvoicesCount > 0
      ? (metrics.todaySales / metrics.todayInvoicesCount).toFixed(2)
      : '0.00';

  const salesTrendDiff =
    metrics && metrics.yesterdaySales > 0
      ? (((metrics.todaySales - metrics.yesterdaySales) / metrics.yesterdaySales) * 100).toFixed(1)
      : null;

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">
      {/* Top Banner & Refresh */}
      <div className="bg-slate-900 text-white rounded-2xl p-6 shadow-xl border border-slate-800 flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-3">
            <span className="p-2.5 bg-indigo-600 rounded-xl text-white shadow-lg shadow-indigo-500/30">
              <BarChart3 className="w-6 h-6" />
            </span>
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h1 className="text-2xl font-black tracking-tight">Multi-Branch Performance Overview</h1>
                <span className="px-2.5 py-0.5 rounded-full text-xs font-bold bg-indigo-500/20 text-indigo-300 border border-indigo-500/30">
                  {selectedBranchId
                    ? `📍 ${user?.branches?.find((b) => b.branchId === selectedBranchId)?.branchName || 'Selected Branch'}`
                    : '🌐 All Branches (Consolidated)'}
                </span>
              </div>
              <p className="text-slate-400 text-sm mt-0.5">
                Real-time operational KPIs, revenue, gross profit, inventory valuation & stock velocity.
              </p>
            </div>
          </div>
        </div>

        <div className="flex items-center space-x-4">
          <div className="text-right hidden sm:block">
            <div className="text-xs text-slate-400">Last Synced</div>
            <div className="text-xs font-mono text-indigo-300">
              {lastRefreshed.toLocaleTimeString()}
            </div>
          </div>
          <button
            onClick={fetchMetrics}
            disabled={loading}
            className="flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-500 disabled:bg-slate-700 text-white px-4 py-2.5 rounded-xl font-medium text-sm transition shadow-lg shadow-indigo-600/30"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
            <span>Refresh</span>
          </button>
        </div>
      </div>

      {loading && !metrics ? (
        <div className="p-16 flex flex-col items-center justify-center space-y-4">
          <div className="w-10 h-10 border-4 border-indigo-600 border-t-transparent rounded-full animate-spin" />
          <p className="text-sm text-slate-500 font-medium">Crunching store analytics and stock ledger...</p>
        </div>
      ) : metrics ? (
        <>
          {/* CRITICAL STOCK OUT & LOW STOCK ALERT BANNER (Requirement 8) */}
          {(metrics.outOfStockItemsCount > 0 || metrics.lowStockItemsCount > 0) && (
            <div className="bg-gradient-to-r from-rose-500 via-rose-600 to-amber-600 text-white rounded-2xl p-5 shadow-lg border border-rose-400/40 flex flex-col md:flex-row md:items-center justify-between gap-4">
              <div className="flex items-start space-x-3.5">
                <div className="p-3 bg-white/20 backdrop-blur-md rounded-xl text-white shrink-0 mt-0.5">
                  <AlertTriangle className="w-6 h-6 animate-pulse" />
                </div>
                <div>
                  <div className="flex items-center space-x-2">
                    <span className="font-black text-base uppercase tracking-wider">
                      ⚠️ Stock Depletion Warning Detected
                    </span>
                    <span className="px-2 py-0.5 bg-white text-rose-700 font-bold text-xs rounded-full">
                      Restock Required
                    </span>
                  </div>
                  <p className="text-xs text-rose-100 mt-1">
                    {metrics.outOfStockItemsCount > 0 && (
                      <span className="font-bold mr-3">
                        ⛔ {metrics.outOfStockItemsCount} Item{metrics.outOfStockItemsCount > 1 ? 's' : ''} Completely OUT OF STOCK
                      </span>
                    )}
                    {metrics.lowStockItemsCount > 0 && (
                      <span className="font-semibold">
                        ⚠️ {metrics.lowStockItemsCount} Item{metrics.lowStockItemsCount > 1 ? 's' : ''} Below Reorder Level
                      </span>
                    )}
                  </p>
                  {/* Depleted items pill list */}
                  <div className="flex flex-wrap gap-1.5 mt-2.5">
                    {metrics.topStockMovements
                      .filter((item) => item.status === 'OutOfStock' || item.status === 'LowStock')
                      .slice(0, 5)
                      .map((item) => (
                        <span
                          key={item.productVariantId}
                          className={`text-[11px] font-bold px-2 py-0.5 rounded-md flex items-center space-x-1 ${
                            item.status === 'OutOfStock'
                              ? 'bg-rose-950/80 text-rose-200 border border-rose-400/50'
                              : 'bg-amber-950/80 text-amber-200 border border-amber-400/50'
                          }`}
                        >
                          <span>{item.status === 'OutOfStock' ? '⛔' : '⚠️'}</span>
                          <span>{item.productName} ({item.variantName}): {item.currentStockQuantity} {item.unitName} left</span>
                        </span>
                      ))}
                  </div>
                </div>
              </div>
            </div>
          )}

          {/* 12 Key Metrics Grid */}
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
            {/* 1. Today's Sales */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Today's Sales</span>
                <span className="p-2 bg-emerald-50 text-emerald-600 rounded-xl">
                  <DollarSign className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">
                  ₹{metrics.todaySales.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 flex items-center text-xs">
                  {salesTrendDiff !== null ? (
                    Number(salesTrendDiff) >= 0 ? (
                      <span className="text-emerald-600 font-semibold flex items-center">
                        <ArrowUpRight className="w-3.5 h-3.5 mr-0.5" />
                        +{salesTrendDiff}% vs yesterday
                      </span>
                    ) : (
                      <span className="text-rose-600 font-semibold flex items-center">
                        <ArrowDownRight className="w-3.5 h-3.5 mr-0.5" />
                        {salesTrendDiff}% vs yesterday
                      </span>
                    )
                  ) : (
                    <span className="text-slate-400">Yesterday: ₹{metrics.yesterdaySales.toFixed(2)}</span>
                  )}
                </div>
              </div>
            </div>

            {/* 2. Today's Invoices & Avg Ticket */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Today's Invoices</span>
                <span className="p-2 bg-indigo-50 text-indigo-600 rounded-xl">
                  <Receipt className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">{metrics.todayInvoicesCount}</div>
                <div className="mt-1 text-xs text-slate-500">
                  Avg Bill: <span className="font-semibold text-slate-800">₹{avgBillValue}</span>
                </div>
              </div>
            </div>

            {/* 3. Month Sales */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Month Sales (MTD)</span>
                <span className="p-2 bg-blue-50 text-blue-600 rounded-xl">
                  <TrendingUp className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">
                  ₹{metrics.monthSales.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs text-slate-500">
                  Total {metrics.monthInvoicesCount} sales completed
                </div>
              </div>
            </div>

            {/* 4. Month Gross Profit & Margin */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Gross Profit (MTD)</span>
                <span className="p-2 bg-emerald-50 text-emerald-600 rounded-xl">
                  <BarChart3 className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-emerald-600">
                  ₹{metrics.monthGrossProfit.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs font-semibold text-emerald-700">
                  {metrics.monthGrossMarginPercentage}% Gross Margin
                </div>
              </div>
            </div>

            {/* 5. Inventory Valuation (Cost) */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Stock Value (Cost)</span>
                <span className="p-2 bg-violet-50 text-violet-600 rounded-xl">
                  <Layers className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">
                  ₹{metrics.totalStockValueAtCost.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs text-slate-500">
                  Capital locked in warehouse inventory
                </div>
              </div>
            </div>

            {/* 6. Inventory Valuation (Retail) */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Stock Value (Retail)</span>
                <span className="p-2 bg-amber-50 text-amber-600 rounded-xl">
                  <DollarSign className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">
                  ₹{metrics.totalStockValueAtRetail.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs text-amber-600 font-semibold">
                  Potential Revenue: ₹{(metrics.totalStockValueAtRetail - metrics.totalStockValueAtCost).toLocaleString('en-IN', { minimumFractionDigits: 0 })} profit
                </div>
              </div>
            </div>

            {/* 7. Month Purchases */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Month Purchases</span>
                <span className="p-2 bg-slate-100 text-slate-700 rounded-xl">
                  <Truck className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">
                  ₹{metrics.monthPurchases.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs text-slate-500">
                  Inward vendor receipts this month
                </div>
              </div>
            </div>

            {/* 8. Active Products Catalog */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Active Catalog</span>
                <span className="p-2 bg-cyan-50 text-cyan-600 rounded-xl">
                  <Package className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-slate-900">{metrics.totalActiveProductsCount}</div>
                <div className="mt-1 text-xs text-slate-500">Active SKUs available for billing</div>
              </div>
            </div>

            {/* 9. Customer Outstanding (Receivables) */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Customer Dues</span>
                <span className="p-2 bg-indigo-50 text-indigo-600 rounded-xl">
                  <Wallet className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-indigo-700">
                  ₹{metrics.customerOutstandingReceivable.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs text-slate-500">Uncollected credit balances</div>
              </div>
            </div>

            {/* 10. Supplier Outstanding (Payables) */}
            <div className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Supplier Payables</span>
                <span className="p-2 bg-rose-50 text-rose-600 rounded-xl">
                  <Building className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-rose-600">
                  ₹{metrics.supplierOutstandingPayable.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="mt-1 text-xs text-slate-500">Pending vendor payments</div>
              </div>
            </div>

            {/* 11. Low Stock Alerts */}
            <div
              onClick={() => {
                setAlertFilter('lowStock');
                setAlertModalOpen(true);
              }}
              className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200 hover:border-amber-400 hover:shadow-md transition cursor-pointer group"
              title="Click to view all items running low on stock"
            >
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider group-hover:text-amber-700 transition">Low Stock Items</span>
                <span className="p-2 bg-amber-50 text-amber-600 rounded-xl group-hover:bg-amber-100 transition">
                  <AlertTriangle className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-amber-600">{metrics.lowStockItemsCount}</div>
                <div className="mt-1 text-xs text-amber-700 flex items-center justify-between">
                  <span>Items below reorder point</span>
                  <span className="font-semibold text-amber-600 group-hover:underline">View List →</span>
                </div>
              </div>
            </div>

            {/* 12. Out of Stock */}
            <div
              onClick={() => {
                setAlertFilter('outOfStock');
                setAlertModalOpen(true);
              }}
              className="bg-white rounded-2xl p-5 shadow-sm border border-slate-200 hover:border-rose-400 hover:shadow-md transition cursor-pointer group"
              title="Click to view all products completely out of stock"
            >
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-slate-500 uppercase tracking-wider group-hover:text-rose-700 transition">Out of Stock</span>
                <span className="p-2 bg-rose-50 text-rose-600 rounded-xl group-hover:bg-rose-100 transition">
                  <PackageX className="w-5 h-5" />
                </span>
              </div>
              <div className="mt-3">
                <div className="text-2xl font-extrabold text-rose-600">{metrics.outOfStockItemsCount}</div>
                <div className="mt-1 text-xs text-rose-700 flex items-center justify-between">
                  <span>Items completely depleted</span>
                  <span className="font-semibold text-rose-600 group-hover:underline">View List →</span>
                </div>
              </div>
            </div>
          </div>

          {/* 7-Day Daily Sales Revenue & Invoices Trend Chart */}
          <div className="bg-white rounded-2xl p-6 shadow-sm border border-slate-200">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between pb-6 border-b border-slate-100 gap-3">
              <div>
                <h2 className="text-lg font-bold text-slate-900 flex items-center space-x-2">
                  <BarChart3 className="w-5 h-5 text-indigo-600" />
                  <span>7-Day Sales Revenue & Order Velocity Trend</span>
                </h2>
                <p className="text-xs text-slate-500">
                  Daily retail billing volume, turnover, and counter ticket velocity over the past week.
                </p>
              </div>
              <div className="flex items-center space-x-3 text-xs font-semibold">
                <div className="bg-indigo-50 text-indigo-700 px-3 py-1.5 rounded-lg border border-indigo-100">
                  7-Day Total: ₹{metrics.dailySalesTrend.reduce((sum, d) => sum + d.revenue, 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <div className="bg-slate-100 text-slate-700 px-3 py-1.5 rounded-lg border border-slate-200">
                  Avg Daily: ₹{(metrics.dailySalesTrend.reduce((sum, d) => sum + d.revenue, 0) / Math.max(1, metrics.dailySalesTrend.length)).toLocaleString('en-IN', { maximumFractionDigits: 0 })}
                </div>
              </div>
            </div>

            {/* Vertical Bar Chart Visualizer */}
            <div className="pt-6">
              <div className="grid grid-cols-7 gap-2 sm:gap-4 h-64 items-end pb-3 border-b border-slate-200">
                {(() => {
                  const maxRevenue = Math.max(...metrics.dailySalesTrend.map((d) => d.revenue), 1000);
                  return metrics.dailySalesTrend.map((day, idx) => {
                    const heightPct = Math.max(6, Math.round((day.revenue / maxRevenue) * 100));
                    const isToday = idx === metrics.dailySalesTrend.length - 1;

                    return (
                      <div key={day.date} className="flex flex-col items-center h-full justify-end group">
                        {/* Tooltip on hover */}
                        <div className="mb-2 opacity-90 group-hover:opacity-100 transition text-center">
                          <span className="text-[11px] font-bold text-slate-900 block font-mono">
                            ₹{day.revenue > 0 ? (day.revenue >= 1000 ? `${(day.revenue / 1000).toFixed(1)}k` : day.revenue.toFixed(0)) : '0'}
                          </span>
                          <span className="text-[10px] text-slate-500 block">
                            {day.invoicesCount} {day.invoicesCount === 1 ? 'bill' : 'bills'}
                          </span>
                        </div>

                        {/* Bar */}
                        <div className="w-full max-w-[48px] bg-slate-100 rounded-t-xl overflow-hidden flex flex-col justify-end" style={{ height: '70%' }}>
                          <div
                            className={`w-full rounded-t-xl transition-all duration-700 ${
                              isToday
                                ? 'bg-gradient-to-t from-emerald-600 to-teal-400 group-hover:from-emerald-500 group-hover:to-teal-300'
                                : 'bg-gradient-to-t from-indigo-600 to-indigo-400 group-hover:from-indigo-500 group-hover:to-indigo-300'
                            }`}
                            style={{ height: `${heightPct}%` }}
                          />
                        </div>

                        {/* X-Axis Labels */}
                        <div className="mt-3 text-center">
                          <span className={`text-xs font-bold block ${isToday ? 'text-emerald-700' : 'text-slate-700'}`}>
                            {day.dayName} {isToday ? '(Today)' : ''}
                          </span>
                          <span className="text-[10px] text-slate-400 block font-mono">
                            {day.date.split('-').slice(1).join('/')}
                          </span>
                        </div>
                      </div>
                    );
                  });
                })()}
              </div>
            </div>
          </div>

          {/* Stock Movement Horizontal Visual Bars Section */}
          <div className="bg-white rounded-2xl p-6 shadow-sm border border-slate-200">
            <div className="flex flex-col md:flex-row md:items-center justify-between pb-5 border-b border-slate-100 gap-2">
              <div>
                <h2 className="text-lg font-bold text-slate-900 flex items-center space-x-2">
                  <span>Inventory Movement Velocity & Proportional Stock</span>
                </h2>
                <p className="text-xs text-slate-500">
                  Visual scale comparing cumulative Stock In (Green), Stock Out (Red), and Current Stock (Blue).
                </p>
              </div>
              <div className="flex items-center space-x-4 text-xs font-medium">
                <span className="flex items-center space-x-1.5">
                  <span className="w-3 h-3 rounded-full bg-emerald-500 inline-block" />
                  <span className="text-slate-600">Stock In (Purchases & Receipts)</span>
                </span>
                <span className="flex items-center space-x-1.5">
                  <span className="w-3 h-3 rounded-full bg-rose-500 inline-block" />
                  <span className="text-slate-600">Stock Out (POS Sales)</span>
                </span>
                <span className="flex items-center space-x-1.5">
                  <span className="w-3 h-3 rounded-full bg-blue-600 inline-block" />
                  <span className="text-slate-600">Current Stock</span>
                </span>
              </div>
            </div>

            {metrics.topStockMovements.length === 0 ? (
              <div className="py-12 text-center text-slate-400 text-sm">
                No stock transactions logged yet. Add inventory inward or checkout sales to visualize movement.
              </div>
            ) : (
              <div className="divide-y divide-slate-100 mt-4">
                {metrics.topStockMovements.map((item) => {
                  const maxQty = Math.max(
                    item.stockInQuantity,
                    item.stockOutQuantity + item.currentStockQuantity,
                    1
                  );
                  const inPct = Math.min(100, Math.round((item.stockInQuantity / maxQty) * 100));
                  const outPct = Math.min(100, Math.round((item.stockOutQuantity / maxQty) * 100));
                  const currPct = Math.min(100, Math.round((item.currentStockQuantity / maxQty) * 100));

                  return (
                    <div key={item.productVariantId} className="py-4 space-y-2">
                      <div className="flex flex-col sm:flex-row sm:items-center justify-between text-sm">
                        <div className="flex items-center space-x-2">
                          <span className="font-bold text-slate-900">{item.productName}</span>
                          <span className="text-xs px-2 py-0.5 bg-slate-100 text-slate-600 rounded font-mono">
                            {item.variantName}
                          </span>
                          <span className="text-xs text-slate-400 font-mono">({item.sku})</span>
                        </div>
                        <div className="flex items-center space-x-3 text-xs">
                          <span className="text-slate-500">
                            Reorder: <span className="font-semibold">{item.reorderLevel} {item.unitName}</span>
                          </span>
                          <span
                            className={`px-2 py-0.5 rounded-full font-semibold ${
                              item.status === 'OutOfStock'
                                ? 'bg-rose-100 text-rose-700'
                                : item.status === 'LowStock'
                                ? 'bg-amber-100 text-amber-700'
                                : 'bg-emerald-100 text-emerald-700'
                            }`}
                          >
                            {item.status}
                          </span>
                        </div>
                      </div>

                      {/* Visual Bars */}
                      <div className="grid grid-cols-1 md:grid-cols-3 gap-3 pt-1">
                        {/* Stock In Bar */}
                        <div className="space-y-1">
                          <div className="flex justify-between text-xs text-slate-500">
                            <span>In: {item.stockInQuantity} {item.unitName}</span>
                            <span className="font-medium text-emerald-600">{inPct}%</span>
                          </div>
                          <div className="w-full bg-slate-100 h-2.5 rounded-full overflow-hidden">
                            <div
                              className="bg-emerald-500 h-full rounded-full transition-all duration-500"
                              style={{ width: `${inPct}%` }}
                            />
                          </div>
                        </div>

                        {/* Stock Out Bar */}
                        <div className="space-y-1">
                          <div className="flex justify-between text-xs text-slate-500">
                            <span>Out: {item.stockOutQuantity} {item.unitName}</span>
                            <span className="font-medium text-rose-600">{outPct}%</span>
                          </div>
                          <div className="w-full bg-slate-100 h-2.5 rounded-full overflow-hidden">
                            <div
                              className="bg-rose-500 h-full rounded-full transition-all duration-500"
                              style={{ width: `${outPct}%` }}
                            />
                          </div>
                        </div>

                        {/* Current Stock Bar */}
                        <div className="space-y-1">
                          <div className="flex justify-between text-xs text-slate-500">
                            <span>Current: {item.currentStockQuantity} {item.unitName}</span>
                            <span className="font-medium text-blue-600">{currPct}%</span>
                          </div>
                          <div className="w-full bg-slate-100 h-2.5 rounded-full overflow-hidden">
                            <div
                              className="bg-blue-600 h-full rounded-full transition-all duration-500"
                              style={{ width: `${currPct}%` }}
                            />
                          </div>
                        </div>
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </div>

          {/* Lower Grid: Payment Share & Top Selling Leaderboard */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            {/* Payment Method Distribution */}
            <div className="bg-white rounded-2xl p-6 shadow-sm border border-slate-200">
              <h2 className="text-lg font-bold text-slate-900 flex items-center space-x-2 mb-4">
                <CreditCard className="w-5 h-5 text-indigo-600" />
                <span>Payment Method Tender Distribution</span>
              </h2>

              {metrics.paymentMethodShares.length === 0 ? (
                <div className="py-8 text-center text-slate-400 text-sm">
                  No transaction payments captured yet.
                </div>
              ) : (
                <div className="space-y-4">
                  {metrics.paymentMethodShares.map((p) => (
                    <div key={p.paymentMethod} className="space-y-1.5">
                      <div className="flex justify-between text-sm">
                        <span className="font-medium text-slate-800">{p.paymentMethod}</span>
                        <div className="text-right">
                          <span className="font-bold text-slate-900">
                            ₹{p.totalAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                          </span>
                          <span className="text-xs text-slate-500 ml-2">
                            ({p.transactionCount} bills · {p.percentageShare}%)
                          </span>
                        </div>
                      </div>
                      <div className="w-full bg-slate-100 h-3 rounded-full overflow-hidden">
                        <div
                          className="bg-indigo-600 h-full rounded-full transition-all duration-500"
                          style={{ width: `${p.percentageShare}%` }}
                        />
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Top Selling Products */}
            <div className="bg-white rounded-2xl p-6 shadow-sm border border-slate-200">
              <h2 className="text-lg font-bold text-slate-900 flex items-center space-x-2 mb-4">
                <TrendingUp className="w-5 h-5 text-emerald-600" />
                <span>Top Selling Products & Profitability</span>
              </h2>

              {metrics.topSellingProducts.length === 0 ? (
                <div className="py-8 text-center text-slate-400 text-sm">
                  No sales recorded yet this month.
                </div>
              ) : (
                <div className="overflow-x-auto">
                  <TableToolbar
                    sort={topProductsTable.sort}
                    filterText={topProductsTable.filterText}
                    onFilterTextChange={topProductsTable.setFilterText}
                    placeholder="Quick filter products..."
                    totalCount={metrics.topSellingProducts.length}
                    filteredCount={topProductsTable.processedRows.length}
                    onClear={topProductsTable.clearSortAndFilter}
                  />
                  <table className="w-full text-left text-xs">
                    <thead>
                      <tr className="border-b border-slate-200 text-slate-500 uppercase font-semibold">
                        <SortableTh label="Product" sortKey="productName" sort={topProductsTable.sort} onSort={topProductsTable.toggleSort} className="pb-2 pr-3" />
                        <SortableTh label="Units Sold" sortKey="unitsSold" sort={topProductsTable.sort} onSort={topProductsTable.toggleSort} align="right" className="pb-2 px-3 whitespace-nowrap" />
                        <SortableTh label="Revenue" sortKey="totalRevenue" sort={topProductsTable.sort} onSort={topProductsTable.toggleSort} align="right" className="pb-2 px-3 whitespace-nowrap" />
                        <SortableTh label="Gross Profit" sortKey="grossProfit" sort={topProductsTable.sort} onSort={topProductsTable.toggleSort} align="right" className="pb-2 pl-3 whitespace-nowrap" />
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {topProductsTable.processedRows.map((p) => (
                        <tr key={p.productVariantId} className="hover:bg-slate-50">
                          <td className="py-2.5 pr-3">
                            <div className="font-bold text-slate-900">{p.productName}</div>
                            <div className="text-[11px] text-slate-400 font-mono">{p.sku}</div>
                          </td>
                          <td className="py-2.5 px-3 text-right font-medium text-slate-700 whitespace-nowrap">{p.unitsSold}</td>
                          <td className="py-2.5 px-3 text-right font-bold text-slate-900 whitespace-nowrap">
                            ₹{p.totalRevenue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                          </td>
                          <td className="py-2.5 pl-3 text-right font-bold text-emerald-600 whitespace-nowrap">
                            ₹{p.grossProfit.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>

          {/* 500 MB Free-Plan Database Storage Level Monitor (Developer Super Admin only) */}
          {user?.isSuperAdmin && (
            <DatabaseStorageCard
              compact
              onOpenDetails={() => onNavigateToView && onNavigateToView('organization')}
            />
          )}

          {/* Stock Alerts Modal */}
          <StockAlertsModal
            isOpen={alertModalOpen}
            onClose={() => setAlertModalOpen(false)}
            onNavigateToView={onNavigateToView}
            initialFilter={alertFilter}
          />
        </>
      ) : null}
    </div>
  );
};

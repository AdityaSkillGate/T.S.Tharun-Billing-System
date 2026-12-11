import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import {
  Scale,
  RefreshCw,
  Play,
  CheckCircle2,
  AlertTriangle,
  XCircle,
  Download,
  Building2,
  History,
  GitCompare,
  ShieldAlert,
  Search,
  Info
} from 'lucide-react';

interface ReconciliationRun {
  id: string;
  runNumber: string;
  companyId?: string;
  companyName?: string;
  branchId?: string;
  branchName?: string;
  startedAt: string;
  completedAt?: string;
  startedByUserId?: string;
  startedByUserName?: string;
  status: number;
  statusName: string;
  scope: number;
  scopeName: string;
  fromDate?: string;
  toDate?: string;
  totalChecks: number;
  passedChecks: number;
  warningChecks: number;
  failedChecks: number;
  totalFinancialDiscrepancy: number;
  totalInventoryDiscrepancy: number;
  notes?: string;
  results: ReconciliationResult[];
}

interface ReconciliationResult {
  id: string;
  reconciliationRunId: string;
  category: number;
  categoryName: string;
  companyId?: string;
  companyName?: string;
  branchId?: string;
  branchName?: string;
  entityType: string;
  entityId?: string;
  documentNumber: string;
  expectedValue: number;
  actualValue: number;
  discrepancy: number;
  unitOfMeasure: string;
  severity: number;
  severityName: string;
  status: number;
  statusName: string;
  explanation: string;
  detailsJson?: string;
  createdAt: string;
}

interface ReconciliationSummary {
  totalChecks: number;
  passedChecks: number;
  warningChecks: number;
  failedChecks: number;
  totalFinancialDiscrepancy: number;
  totalInventoryDiscrepancy: number;
  latestRun?: ReconciliationRun;
  companySummaries: {
    companyId: string;
    companyName: string;
    gstin: string;
    totalChecks: number;
    passedChecks: number;
    discrepancyCount: number;
    financialDiscrepancy: number;
    inventoryDiscrepancy: number;
  }[];
  categoryBreakdowns: {
    category: number;
    categoryName: string;
    totalChecks: number;
    passedChecks: number;
    discrepancyCount: number;
    discrepancyAmount: number;
    unitOfMeasure: string;
  }[];
}

interface ComparisonResult {
  baseRun: ReconciliationRun;
  compareRun: ReconciliationRun;
  newDiscrepancies: ReconciliationResult[];
  resolvedDiscrepancies: ReconciliationResult[];
  unchangedDiscrepancies: ReconciliationResult[];
  changedDiscrepancies: {
    category: number;
    categoryName: string;
    documentNumber: string;
    entityType: string;
    baseDiscrepancy: number;
    compareDiscrepancy: number;
    difference: number;
    severity: number;
    unitOfMeasure: string;
  }[];
}

export const ReconciliationDashboardPage: React.FC = () => {
  const { user } = useAuth();
  const [activeTab, setActiveTab] = useState<'overview' | 'results' | 'history' | 'compare'>('overview');
  const [selectedCompanyId, setSelectedCompanyId] = useState<string>('all');
  const [summary, setSummary] = useState<ReconciliationSummary | null>(null);
  const [runs, setRuns] = useState<ReconciliationRun[]>([]);
  const [activeRun, setActiveRun] = useState<ReconciliationRun | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isExecuting, setIsExecuting] = useState<boolean>(false);

  const companies = useMemo(() => {
    if (!user?.branches) return [];
    const unique = new Map<string, { id: string; name: string; gstin: string }>();
    user.branches.forEach((b) => {
      if (b.companyId && !unique.has(b.companyId)) {
        unique.set(b.companyId, {
          id: b.companyId,
          name: b.companyName || 'Main Company',
          gstin: b.companyGstin || ''
        });
      }
    });
    return Array.from(unique.values());
  }, [user]);

  // Filters for results table
  const [categoryFilter, setCategoryFilter] = useState<string>('all');
  const [severityFilter, setSeverityFilter] = useState<string>('all');
  const [searchQuery, setSearchQuery] = useState<string>('');

  // Modals
  const [showRunModal, setShowRunModal] = useState<boolean>(false);
  const [runScope, setRunScope] = useState<number>(1); // 1 = All
  const [runNotes, setRunNotes] = useState<string>('');

  const [selectedResult, setSelectedResult] = useState<ReconciliationResult | null>(null);

  // Comparison State
  const [baseRunId, setBaseRunId] = useState<string>('');
  const [compareRunId, setCompareRunId] = useState<string>('');
  const [comparison, setComparison] = useState<ComparisonResult | null>(null);
  const [isComparing, setIsComparing] = useState<boolean>(false);

  const fetchSummary = async () => {
    try {
      setIsLoading(true);
      const url = selectedCompanyId !== 'all' 
        ? `/reconciliation/summary?companyId=${selectedCompanyId}` 
        : '/reconciliation/summary';
      const res = await api.get(url);
      setSummary(res.data);
      if (res.data.latestRun) {
        // Fetch full latest run with results
        const runRes = await api.get(`/reconciliation/runs/${res.data.latestRun.id}`);
        setActiveRun(runRes.data);
      }
    } catch (err) {
      console.error('Failed to load reconciliation summary', err);
    } finally {
      setIsLoading(false);
    }
  };

  const fetchRuns = async () => {
    try {
      const url = selectedCompanyId !== 'all' 
        ? `/reconciliation/runs?companyId=${selectedCompanyId}&limit=50` 
        : '/reconciliation/runs?limit=50';
      const res = await api.get(url);
      setRuns(res.data);
      if (res.data.length >= 2 && !baseRunId && !compareRunId) {
        setCompareRunId(res.data[0].id);
        setBaseRunId(res.data[1].id);
      }
    } catch (err) {
      console.error('Failed to load runs', err);
    }
  };

  useEffect(() => {
    fetchSummary();
    fetchRuns();
  }, [selectedCompanyId]);

  const handleStartRun = async () => {
    try {
      setIsExecuting(true);
      const payload = {
        companyId: selectedCompanyId !== 'all' ? selectedCompanyId : null,
        scope: runScope,
        notes: runNotes || 'Manual audit from reconciliation dashboard'
      };
      const res = await api.post('/reconciliation/run', payload);
      setShowRunModal(false);
      setRunNotes('');
      // Reload runs and set active run
      await fetchSummary();
      await fetchRuns();
      if (res.data?.id) {
        const fullRun = await api.get(`/reconciliation/runs/${res.data.id}`);
        setActiveRun(fullRun.data);
      }
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to start reconciliation run.');
    } finally {
      setIsExecuting(false);
    }
  };

  const handleSelectRun = async (runId: string) => {
    try {
      setIsLoading(true);
      const res = await api.get(`/reconciliation/runs/${runId}`);
      setActiveRun(res.data);
      setActiveTab('results');
    } catch (err) {
      console.error('Failed to load run details', err);
    } finally {
      setIsLoading(false);
    }
  };

  const handleExportCsv = async (runId: string) => {
    try {
      const res = await api.get(`/reconciliation/runs/${runId}/export`, {
        responseType: 'blob'
      });
      const blob = new Blob([res.data], { type: 'text/csv' });
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `Reconciliation-${runId.substring(0, 8)}.csv`;
      document.body.appendChild(a);
      a.click();
      window.URL.revokeObjectURL(url);
      document.body.removeChild(a);
    } catch (err) {
      alert('Failed to export CSV report.');
    }
  };

  const handleCompare = async () => {
    if (!baseRunId || !compareRunId) return;
    try {
      setIsComparing(true);
      const res = await api.get(`/reconciliation/compare?baseRunId=${baseRunId}&compareRunId=${compareRunId}`);
      setComparison(res.data);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to compare runs.');
    } finally {
      setIsComparing(false);
    }
  };

  // Filtered results
  const filteredResults = useMemo(() => {
    if (!activeRun?.results) return [];
    return activeRun.results.filter((r) => {
      if (categoryFilter !== 'all' && r.category.toString() !== categoryFilter) return false;
      if (severityFilter !== 'all' && r.severity.toString() !== severityFilter) return false;
      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase();
        const docMatch = r.documentNumber.toLowerCase().includes(q);
        const entityMatch = r.entityType.toLowerCase().includes(q);
        const expMatch = r.explanation.toLowerCase().includes(q);
        if (!docMatch && !entityMatch && !expMatch) return false;
      }
      return true;
    });
  }, [activeRun, categoryFilter, severityFilter, searchQuery]);

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Header Bar */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 bg-white p-6 rounded-xl border border-slate-200 shadow-xs">
        <div>
          <div className="flex items-center space-x-3">
            <div className="p-2.5 bg-indigo-50 border border-indigo-200 rounded-lg text-indigo-700">
              <Scale className="w-6 h-6" />
            </div>
            <div>
              <h1 className="text-xl font-bold text-slate-900">Financial Reconciliation & Audit Engine</h1>
              <p className="text-xs text-slate-500 mt-0.5">
                Multi-Company Balance Integrity, Subledger Reconciliation, Stock Invariant & Accounting Foundation
              </p>
            </div>
          </div>
        </div>

        <div className="flex items-center space-x-3">
          <button
            onClick={() => { fetchSummary(); fetchRuns(); }}
            disabled={isLoading}
            className="flex items-center space-x-1.5 px-3 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-medium transition-colors"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${isLoading ? 'animate-spin' : ''}`} />
            <span>Refresh</span>
          </button>

          <button
            onClick={() => setShowRunModal(true)}
            className="flex items-center space-x-1.5 px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg text-xs font-semibold shadow-xs transition-colors"
          >
            <Play className="w-3.5 h-3.5" />
            <span>Run Reconciliation Audit</span>
          </button>
        </div>
      </div>

      {/* Company Isolation Filter */}
      <div className="flex items-center space-x-2 bg-white p-1.5 rounded-xl border border-slate-200 w-fit">
        <span className="text-xs font-semibold text-slate-500 px-3 flex items-center gap-1.5">
          <Building2 className="w-3.5 h-3.5" /> Company Scope:
        </span>
        <button
          onClick={() => setSelectedCompanyId('all')}
          className={`px-3 py-1.5 rounded-lg text-xs font-medium transition-colors ${
            selectedCompanyId === 'all'
              ? 'bg-slate-900 text-white shadow-xs'
              : 'text-slate-600 hover:bg-slate-100'
          }`}
        >
          All Companies (Consolidated View)
        </button>

        {companies.map((comp) => (
          <button
            key={comp.id}
            onClick={() => setSelectedCompanyId(comp.id)}
            className={`px-3 py-1.5 rounded-lg text-xs font-medium transition-colors ${
              selectedCompanyId === comp.id
                ? 'bg-indigo-600 text-white shadow-xs'
                : 'text-slate-600 hover:bg-slate-100'
            }`}
          >
            {comp.name} {comp.gstin ? `[${comp.gstin}]` : ''}
          </button>
        ))}
      </div>

      {/* Top Metric Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-6 gap-4">
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-xs">
          <span className="text-xs font-medium text-slate-500">Total Checks</span>
          <div className="text-2xl font-bold text-slate-900 mt-1">
            {summary?.totalChecks ?? 0}
          </div>
          <span className="text-[11px] text-slate-400 mt-1 block">Subledger & ledger pairs</span>
        </div>

        <div className="bg-white p-4 rounded-xl border border-emerald-100 bg-emerald-50/20 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-emerald-800">Passed Checks</span>
            <CheckCircle2 className="w-4 h-4 text-emerald-600" />
          </div>
          <div className="text-2xl font-bold text-emerald-700 mt-1">
            {summary?.passedChecks ?? 0}
          </div>
          <span className="text-[11px] text-emerald-600 font-medium mt-1 block">
            {summary?.totalChecks ? `${Math.round(((summary.passedChecks) / summary.totalChecks) * 100)}% Pass Rate` : 'No checks'}
          </span>
        </div>

        <div className="bg-white p-4 rounded-xl border border-amber-100 bg-amber-50/20 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-amber-800">Warnings</span>
            <AlertTriangle className="w-4 h-4 text-amber-600" />
          </div>
          <div className="text-2xl font-bold text-amber-700 mt-1">
            {summary?.warningChecks ?? 0}
          </div>
          <span className="text-[11px] text-amber-600 mt-1 block">Tolerable variances</span>
        </div>

        <div className="bg-white p-4 rounded-xl border border-rose-100 bg-rose-50/20 shadow-xs">
          <div className="flex items-center justify-between">
            <span className="text-xs font-medium text-rose-800">Failed Checks</span>
            <XCircle className="w-4 h-4 text-rose-600" />
          </div>
          <div className="text-2xl font-bold text-rose-700 mt-1">
            {summary?.failedChecks ?? 0}
          </div>
          <span className="text-[11px] text-rose-600 font-medium mt-1 block">Discrepancies found</span>
        </div>

        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-xs">
          <span className="text-xs font-medium text-slate-500">Financial Variance</span>
          <div className={`text-2xl font-bold mt-1 ${(summary?.totalFinancialDiscrepancy ?? 0) > 0 ? 'text-rose-600' : 'text-slate-900'}`}>
            ₹{(summary?.totalFinancialDiscrepancy ?? 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <span className="text-[11px] text-slate-400 mt-1 block">Net AR/AP imbalance</span>
        </div>

        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-xs">
          <span className="text-xs font-medium text-slate-500">Inventory Variance</span>
          <div className={`text-2xl font-bold mt-1 ${(summary?.totalInventoryDiscrepancy ?? 0) > 0 ? 'text-amber-600' : 'text-slate-900'}`}>
            {(summary?.totalInventoryDiscrepancy ?? 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })} Qty
          </div>
          <span className="text-[11px] text-slate-400 mt-1 block">Stock ledger discrepancy</span>
        </div>
      </div>

      {/* Multi-Company Breakdown Cards */}
      {summary?.companySummaries && summary.companySummaries.length > 0 && (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {summary.companySummaries.map((comp) => (
            <div
              key={comp.companyId}
              className="bg-white p-5 rounded-xl border border-slate-200 shadow-xs flex flex-col justify-between"
            >
              <div>
                <div className="flex items-center justify-between">
                  <div className="flex items-center space-x-2">
                    <Building2 className="w-4 h-4 text-slate-500" />
                    <h3 className="font-semibold text-slate-900 text-sm">{comp.companyName}</h3>
                  </div>
                  <span className="text-[11px] font-mono bg-slate-100 text-slate-600 px-2 py-0.5 rounded">
                    {comp.gstin}
                  </span>
                </div>

                <div className="grid grid-cols-3 gap-3 mt-4 text-center">
                  <div className="bg-slate-50 p-2.5 rounded-lg border border-slate-100">
                    <span className="text-[11px] text-slate-500">Checks</span>
                    <p className="text-base font-bold text-slate-800 mt-0.5">{comp.totalChecks}</p>
                  </div>
                  <div className="bg-emerald-50/50 p-2.5 rounded-lg border border-emerald-100">
                    <span className="text-[11px] text-emerald-700">Passed</span>
                    <p className="text-base font-bold text-emerald-700 mt-0.5">{comp.passedChecks}</p>
                  </div>
                  <div className={`p-2.5 rounded-lg border ${comp.discrepancyCount > 0 ? 'bg-rose-50/50 border-rose-100 text-rose-700' : 'bg-slate-50 border-slate-100 text-slate-800'}`}>
                    <span className="text-[11px]">Discrepancies</span>
                    <p className="text-base font-bold mt-0.5">{comp.discrepancyCount}</p>
                  </div>
                </div>
              </div>

              <div className="mt-4 pt-3 border-t border-slate-100 flex items-center justify-between text-xs">
                <span className="text-slate-500">
                  Financial Variance: <strong className={comp.financialDiscrepancy > 0 ? 'text-rose-600' : 'text-slate-700'}>₹{comp.financialDiscrepancy.toFixed(2)}</strong>
                </span>
                <span className="text-slate-500">
                  Stock Variance: <strong className={comp.inventoryDiscrepancy > 0 ? 'text-amber-600' : 'text-slate-700'}>{comp.inventoryDiscrepancy.toFixed(2)} Units</strong>
                </span>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Tab Navigation */}
      <div className="flex border-b border-slate-200 space-x-6 text-sm font-medium">
        <button
          onClick={() => setActiveTab('overview')}
          className={`pb-3 transition-colors ${
            activeTab === 'overview'
              ? 'border-b-2 border-indigo-600 text-indigo-600 font-semibold'
              : 'text-slate-500 hover:text-slate-800'
          }`}
        >
          Overview & Category Audits
        </button>

        <button
          onClick={() => setActiveTab('results')}
          className={`pb-3 transition-colors flex items-center space-x-2 ${
            activeTab === 'results'
              ? 'border-b-2 border-indigo-600 text-indigo-600 font-semibold'
              : 'text-slate-500 hover:text-slate-800'
          }`}
        >
          <span>Detailed Audit Results</span>
          {activeRun && (
            <span className="text-[10px] bg-indigo-100 text-indigo-700 font-bold px-2 py-0.5 rounded-full">
              {activeRun.totalChecks}
            </span>
          )}
        </button>

        <button
          onClick={() => setActiveTab('history')}
          className={`pb-3 transition-colors flex items-center space-x-1.5 ${
            activeTab === 'history'
              ? 'border-b-2 border-indigo-600 text-indigo-600 font-semibold'
              : 'text-slate-500 hover:text-slate-800'
          }`}
        >
          <History className="w-4 h-4" />
          <span>Audit Run History</span>
        </button>

        <button
          onClick={() => setActiveTab('compare')}
          className={`pb-3 transition-colors flex items-center space-x-1.5 ${
            activeTab === 'compare'
              ? 'border-b-2 border-indigo-600 text-indigo-600 font-semibold'
              : 'text-slate-500 hover:text-slate-800'
          }`}
        >
          <GitCompare className="w-4 h-4" />
          <span>Compare Audit Runs</span>
        </button>
      </div>

      {/* TAB 1: OVERVIEW & CATEGORY AUDITS */}
      {activeTab === 'overview' && (
        <div className="space-y-6">
          <div className="bg-white p-6 rounded-xl border border-slate-200 shadow-xs">
            <h2 className="text-base font-bold text-slate-900 mb-1">Reconciliation by Accounting Category</h2>
            <p className="text-xs text-slate-500 mb-4">
              Breakdown of verified subledgers, inventory invariants, and double-entry reconciliation checks
            </p>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
              {summary?.categoryBreakdowns?.map((cat) => (
                <div
                  key={cat.category}
                  className="p-4 rounded-xl border border-slate-200 hover:border-slate-300 transition-colors bg-slate-50/50"
                >
                  <div className="flex items-center justify-between">
                    <span className="font-semibold text-slate-900 text-sm">{cat.categoryName}</span>
                    {cat.discrepancyCount === 0 ? (
                      <span className="flex items-center space-x-1 text-[11px] font-semibold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded border border-emerald-200">
                        <CheckCircle2 className="w-3 h-3 text-emerald-600" />
                        <span>Reconciled</span>
                      </span>
                    ) : (
                      <span className="flex items-center space-x-1 text-[11px] font-semibold text-rose-700 bg-rose-50 px-2 py-0.5 rounded border border-rose-200">
                        <AlertTriangle className="w-3 h-3 text-rose-600" />
                        <span>{cat.discrepancyCount} Discrepancy</span>
                      </span>
                    )}
                  </div>

                  <div className="mt-3 grid grid-cols-2 gap-2 text-xs">
                    <div>
                      <span className="text-slate-400 block text-[11px]">Total Checks</span>
                      <strong className="text-slate-800">{cat.totalChecks}</strong>
                    </div>
                    <div>
                      <span className="text-slate-400 block text-[11px]">Variance</span>
                      <strong className={cat.discrepancyAmount > 0 ? 'text-rose-600 font-bold' : 'text-slate-800'}>
                        {cat.unitOfMeasure === 'INR' ? `₹${cat.discrepancyAmount.toFixed(2)}` : `${cat.discrepancyAmount.toFixed(2)} Qty`}
                      </strong>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </div>

          {/* Authoritative Rules Reference */}
          <div className="bg-slate-900 text-slate-200 p-6 rounded-xl border border-slate-800">
            <h3 className="text-sm font-bold text-white mb-2 flex items-center space-x-2">
              <ShieldAlert className="w-4 h-4 text-indigo-400" />
              <span>Authoritative Financial & Inventory Reconciliation Invariants</span>
            </h3>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs mt-4">
              <div className="bg-slate-800/80 p-3.5 rounded-lg border border-slate-700">
                <span className="font-semibold text-indigo-300 block mb-1">Customer Accounts Receivable (AR)</span>
                <p className="font-mono text-[11px] text-slate-300">
                  Closing AR = Opening AR + Credit Sales − Cash/Bank Allocations − Credit Notes + Payment Reversals
                </p>
                <p className="text-slate-400 text-[11px] mt-1.5">
                  Sale.BalanceDue strictly equals GrandTotal − PaidAmount. Advances held separately from invoice receivables.
                </p>
              </div>

              <div className="bg-slate-800/80 p-3.5 rounded-lg border border-slate-700">
                <span className="font-semibold text-indigo-300 block mb-1">Supplier Accounts Payable (AP)</span>
                <p className="font-mono text-[11px] text-slate-300">
                  Closing AP = Opening AP + Supplier Invoices − Payment Allocations − Purchase Returns + Reversals
                </p>
                <p className="text-slate-400 text-[11px] mt-1.5">
                  Supplier bill balance equals GrandTotal − PaidAmount. Physical goods inward strictly decoupled from AP liability.
                </p>
              </div>

              <div className="bg-slate-800/80 p-3.5 rounded-lg border border-slate-700">
                <span className="font-semibold text-indigo-300 block mb-1">Inventory Ledger Invariant</span>
                <p className="font-mono text-[11px] text-slate-300">
                  CurrentStock = Opening Stock + Inward Receipts + Transfer In + Adjustments(+) − Sales − Returns − Transfer Out
                </p>
                <p className="text-slate-400 text-[11px] mt-1.5">
                  Every stock modification verified against append-only StockTransaction records with mandatory audit reasons.
                </p>
              </div>

              <div className="bg-slate-800/80 p-3.5 rounded-lg border border-slate-700">
                <span className="font-semibold text-indigo-300 block mb-1">Inter-Branch Transfer Invariant</span>
                <p className="font-mono text-[11px] text-slate-300">
                  Dispatched Qty = Received Qty + In-Transit Qty + Damaged Qty + Missing Qty
                </p>
                <p className="text-slate-400 text-[11px] mt-1.5">
                  Inter-company transfers between TSTP and UniTech flagged with statutory delivery challans and isolated accounts.
                </p>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* TAB 2: DETAILED RESULTS */}
      {activeTab === 'results' && (
        <div className="space-y-4">
          {activeRun && (
            <div className="bg-white p-4 rounded-xl border border-slate-200 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div className="flex items-center space-x-3">
                <span className="font-mono font-bold text-slate-900 bg-slate-100 px-2 py-1 rounded">
                  {activeRun.runNumber}
                </span>
                <span className="text-slate-500">
                  Executed: {new Date(activeRun.startedAt).toLocaleString()}
                </span>
                <span className="text-slate-400">|</span>
                <span className="text-slate-600 font-medium">Scope: {activeRun.scopeName}</span>
              </div>

              <div className="flex items-center space-x-2">
                <button
                  onClick={() => handleExportCsv(activeRun.id)}
                  className="flex items-center space-x-1.5 px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-medium transition-colors"
                >
                  <Download className="w-3.5 h-3.5" />
                  <span>Export CSV</span>
                </button>
              </div>
            </div>
          )}

          {/* Filter Bar */}
          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-xs flex flex-col sm:flex-row items-center gap-3">
            <div className="relative flex-1 w-full">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
              <input
                type="text"
                placeholder="Search document number, entity type or explanation..."
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                className="w-full pl-9 pr-3 py-1.5 bg-slate-50 border border-slate-200 rounded-lg text-xs focus:outline-hidden focus:ring-1 focus:ring-indigo-500"
              />
            </div>

            <div className="flex items-center space-x-2 w-full sm:w-auto">
              <select
                value={categoryFilter}
                onChange={(e) => setCategoryFilter(e.target.value)}
                className="px-2.5 py-1.5 bg-slate-50 border border-slate-200 rounded-lg text-xs font-medium text-slate-700 focus:outline-hidden"
              >
                <option value="all">All Categories</option>
                <option value="1">Customer AR</option>
                <option value="2">Supplier AP</option>
                <option value="3">Customer Payments</option>
                <option value="4">Supplier Payments</option>
                <option value="7">Branch Stock</option>
                <option value="8">Purchase Receipts</option>
                <option value="9">Sales Stock</option>
                <option value="10">Stock Transfers</option>
              </select>

              <select
                value={severityFilter}
                onChange={(e) => setSeverityFilter(e.target.value)}
                className="px-2.5 py-1.5 bg-slate-50 border border-slate-200 rounded-lg text-xs font-medium text-slate-700 focus:outline-hidden"
              >
                <option value="all">All Severities</option>
                <option value="1">Info / Passed</option>
                <option value="2">Warning</option>
                <option value="3">Error / Discrepancy</option>
              </select>
            </div>
          </div>

          {/* Results Table */}
          <div className="bg-white rounded-xl border border-slate-200 shadow-xs overflow-hidden">
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-slate-600 font-semibold">
                    <th className="py-3 px-4">Status</th>
                    <th className="py-3 px-4">Category</th>
                    <th className="py-3 px-4">Company & Branch</th>
                    <th className="py-3 px-4">Document / SKU</th>
                    <th className="py-3 px-4 text-right">Expected</th>
                    <th className="py-3 px-4 text-right">Actual</th>
                    <th className="py-3 px-4 text-right">Discrepancy</th>
                    <th className="py-3 px-4">Explanation</th>
                    <th className="py-3 px-4 text-center">Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {filteredResults.length === 0 ? (
                    <tr>
                      <td colSpan={9} className="py-8 text-center text-slate-400">
                        No reconciliation results match the active filter criteria.
                      </td>
                    </tr>
                  ) : (
                    filteredResults.map((res) => (
                      <tr key={res.id} className="hover:bg-slate-50/50 transition-colors">
                        <td className="py-3 px-4">
                          {res.status === 1 ? (
                            <span className="inline-flex items-center space-x-1 px-2 py-0.5 rounded text-[10px] font-semibold bg-emerald-50 text-emerald-700 border border-emerald-200">
                              <CheckCircle2 className="w-3 h-3 text-emerald-600" />
                              <span>Passed</span>
                            </span>
                          ) : (
                            <span className="inline-flex items-center space-x-1 px-2 py-0.5 rounded text-[10px] font-semibold bg-rose-50 text-rose-700 border border-rose-200">
                              <AlertTriangle className="w-3 h-3 text-rose-600" />
                              <span>Mismatch</span>
                            </span>
                          )}
                        </td>

                        <td className="py-3 px-4 font-medium text-slate-800">
                          {res.categoryName}
                        </td>

                        <td className="py-3 px-4 text-slate-600">
                          <div>{res.companyName || '—'}</div>
                          {res.branchName && (
                            <div className="text-[11px] text-slate-400">{res.branchName}</div>
                          )}
                        </td>

                        <td className="py-3 px-4 font-mono font-medium text-slate-800">
                          {res.documentNumber}
                        </td>

                        <td className="py-3 px-4 text-right font-medium text-slate-700">
                          {res.unitOfMeasure === 'INR' ? `₹${res.expectedValue.toFixed(2)}` : `${res.expectedValue.toFixed(2)}`}
                        </td>

                        <td className="py-3 px-4 text-right font-medium text-slate-700">
                          {res.unitOfMeasure === 'INR' ? `₹${res.actualValue.toFixed(2)}` : `${res.actualValue.toFixed(2)}`}
                        </td>

                        <td className="py-3 px-4 text-right">
                          <span
                            className={`font-semibold ${
                              Math.abs(res.discrepancy) > 0.001
                                ? 'text-rose-600 font-bold'
                                : 'text-emerald-600'
                            }`}
                          >
                            {res.unitOfMeasure === 'INR'
                              ? `₹${res.discrepancy.toFixed(2)}`
                              : `${res.discrepancy.toFixed(2)} ${res.unitOfMeasure}`}
                          </span>
                        </td>

                        <td className="py-3 px-4 text-slate-600 max-w-xs truncate" title={res.explanation}>
                          {res.explanation}
                        </td>

                        <td className="py-3 px-4 text-center">
                          <button
                            onClick={() => setSelectedResult(res)}
                            className="px-2 py-1 text-[11px] font-medium text-indigo-600 hover:text-indigo-800 hover:bg-indigo-50 rounded transition-colors"
                          >
                            Inspect
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* TAB 3: RUN HISTORY */}
      {activeTab === 'history' && (
        <div className="bg-white rounded-xl border border-slate-200 shadow-xs overflow-hidden">
          <div className="p-4 border-b border-slate-200">
            <h3 className="font-bold text-slate-900 text-sm">Historical Reconciliation Runs</h3>
            <p className="text-xs text-slate-500">
              Audit log of past reconciliation executions, check counts, and discrepancy metrics
            </p>
          </div>

          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="bg-slate-50 border-b border-slate-200 text-slate-600 font-semibold">
                <th className="py-3 px-4">Run Number</th>
                <th className="py-3 px-4">Date & Time</th>
                <th className="py-3 px-4">Company Scope</th>
                <th className="py-3 px-4">Audit Scope</th>
                <th className="py-3 px-4 text-center">Checks</th>
                <th className="py-3 px-4 text-center">Passed</th>
                <th className="py-3 px-4 text-center">Failed</th>
                <th className="py-3 px-4 text-right">Fin. Discrepancy</th>
                <th className="py-3 px-4 text-right">Stock Discrepancy</th>
                <th className="py-3 px-4 text-center">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {runs.map((r) => (
                <tr key={r.id} className="hover:bg-slate-50/50 transition-colors">
                  <td className="py-3 px-4 font-mono font-bold text-slate-800">
                    {r.runNumber}
                  </td>
                  <td className="py-3 px-4 text-slate-600">
                    {new Date(r.startedAt).toLocaleString()}
                  </td>
                  <td className="py-3 px-4 text-slate-700 font-medium">
                    {r.companyName || 'All Companies'}
                  </td>
                  <td className="py-3 px-4 text-slate-600">{r.scopeName}</td>
                  <td className="py-3 px-4 text-center font-bold text-slate-700">{r.totalChecks}</td>
                  <td className="py-3 px-4 text-center font-bold text-emerald-600">{r.passedChecks}</td>
                  <td className="py-3 px-4 text-center font-bold text-rose-600">{r.failedChecks}</td>
                  <td className="py-3 px-4 text-right font-semibold text-slate-700">
                    ₹{r.totalFinancialDiscrepancy.toFixed(2)}
                  </td>
                  <td className="py-3 px-4 text-right font-semibold text-slate-700">
                    {r.totalInventoryDiscrepancy.toFixed(2)} Qty
                  </td>
                  <td className="py-3 px-4 text-center space-x-2">
                    <button
                      onClick={() => handleSelectRun(r.id)}
                      className="px-2 py-1 bg-indigo-50 text-indigo-700 hover:bg-indigo-100 rounded text-[11px] font-semibold transition-colors"
                    >
                      View Results
                    </button>
                    <button
                      onClick={() => handleExportCsv(r.id)}
                      className="px-2 py-1 bg-slate-100 text-slate-700 hover:bg-slate-200 rounded text-[11px] font-medium transition-colors"
                    >
                      CSV
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* TAB 4: COMPARE AUDIT RUNS */}
      {activeTab === 'compare' && (
        <div className="space-y-6">
          <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-xs">
            <h3 className="font-bold text-slate-900 text-sm mb-3">Compare Two Reconciliation Runs</h3>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 items-end">
              <div>
                <label className="text-xs font-semibold text-slate-700 block mb-1">Base Run (Earlier)</label>
                <select
                  value={baseRunId}
                  onChange={(e) => setBaseRunId(e.target.value)}
                  className="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-lg text-xs font-mono font-medium focus:outline-hidden"
                >
                  <option value="">Select Base Run...</option>
                  {runs.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.runNumber} ({new Date(r.startedAt).toLocaleDateString()}) - {r.companyName || 'All'}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-700 block mb-1">Comparison Run (Latest)</label>
                <select
                  value={compareRunId}
                  onChange={(e) => setCompareRunId(e.target.value)}
                  className="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-lg text-xs font-mono font-medium focus:outline-hidden"
                >
                  <option value="">Select Comparison Run...</option>
                  {runs.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.runNumber} ({new Date(r.startedAt).toLocaleDateString()}) - {r.companyName || 'All'}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <button
                  onClick={handleCompare}
                  disabled={!baseRunId || !compareRunId || isComparing}
                  className="w-full py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg text-xs font-semibold shadow-xs disabled:opacity-50 transition-colors"
                >
                  {isComparing ? 'Comparing...' : 'Run Differential Audit'}
                </button>
              </div>
            </div>
          </div>

          {comparison && (
            <div className="space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-4 gap-4">
                <div className="bg-white p-4 rounded-xl border border-rose-100 bg-rose-50/20 shadow-xs">
                  <span className="text-xs font-medium text-rose-800">New Discrepancies</span>
                  <div className="text-2xl font-bold text-rose-700 mt-1">
                    {comparison.newDiscrepancies.length}
                  </div>
                  <span className="text-[11px] text-rose-600 mt-1 block">Found only in latest run</span>
                </div>

                <div className="bg-white p-4 rounded-xl border border-emerald-100 bg-emerald-50/20 shadow-xs">
                  <span className="text-xs font-medium text-emerald-800">Resolved Discrepancies</span>
                  <div className="text-2xl font-bold text-emerald-700 mt-1">
                    {comparison.resolvedDiscrepancies.length}
                  </div>
                  <span className="text-[11px] text-emerald-600 mt-1 block">Successfully reconciled</span>
                </div>

                <div className="bg-white p-4 rounded-xl border border-amber-100 bg-amber-50/20 shadow-xs">
                  <span className="text-xs font-medium text-amber-800">Changed Variances</span>
                  <div className="text-2xl font-bold text-amber-700 mt-1">
                    {comparison.changedDiscrepancies.length}
                  </div>
                  <span className="text-[11px] text-amber-600 mt-1 block">Discrepancy amount shifted</span>
                </div>

                <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-xs">
                  <span className="text-xs font-medium text-slate-500">Unchanged Discrepancies</span>
                  <div className="text-2xl font-bold text-slate-800 mt-1">
                    {comparison.unchangedDiscrepancies.length}
                  </div>
                  <span className="text-[11px] text-slate-400 mt-1 block">Persistent variances</span>
                </div>
              </div>

              {/* Differential Table */}
              <div className="bg-white rounded-xl border border-slate-200 shadow-xs overflow-hidden">
                <div className="p-4 border-b border-slate-200">
                  <h4 className="font-semibold text-slate-900 text-xs">Run Differential Details</h4>
                </div>
                <table className="w-full text-left border-collapse text-xs">
                  <thead>
                    <tr className="bg-slate-50 border-b border-slate-200 text-slate-600 font-semibold">
                      <th className="py-2.5 px-4">Category</th>
                      <th className="py-2.5 px-4">Document / SKU</th>
                      <th className="py-2.5 px-4">Type</th>
                      <th className="py-2.5 px-4 text-right">Base Discrepancy</th>
                      <th className="py-2.5 px-4 text-right">Compare Discrepancy</th>
                      <th className="py-2.5 px-4 text-right">Delta</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {comparison.newDiscrepancies.map((res) => (
                      <tr key={`new-${res.id}`} className="bg-rose-50/20">
                        <td className="py-2.5 px-4 font-medium text-rose-800">{res.categoryName}</td>
                        <td className="py-2.5 px-4 font-mono font-bold text-slate-800">{res.documentNumber}</td>
                        <td className="py-2.5 px-4"><span className="px-2 py-0.5 rounded text-[10px] font-bold bg-rose-100 text-rose-800">NEW</span></td>
                        <td className="py-2.5 px-4 text-right text-slate-400">0.00</td>
                        <td className="py-2.5 px-4 text-right font-bold text-rose-700">{res.discrepancy.toFixed(2)}</td>
                        <td className="py-2.5 px-4 text-right font-bold text-rose-700">+{res.discrepancy.toFixed(2)}</td>
                      </tr>
                    ))}
                    {comparison.resolvedDiscrepancies.map((res) => (
                      <tr key={`res-${res.id}`} className="bg-emerald-50/20">
                        <td className="py-2.5 px-4 font-medium text-emerald-800">{res.categoryName}</td>
                        <td className="py-2.5 px-4 font-mono font-bold text-slate-800">{res.documentNumber}</td>
                        <td className="py-2.5 px-4"><span className="px-2 py-0.5 rounded text-[10px] font-bold bg-emerald-100 text-emerald-800">RESOLVED</span></td>
                        <td className="py-2.5 px-4 text-right font-bold text-slate-700">{res.discrepancy.toFixed(2)}</td>
                        <td className="py-2.5 px-4 text-right text-emerald-600 font-bold">0.00</td>
                        <td className="py-2.5 px-4 text-right text-emerald-600 font-bold">Resolved</td>
                      </tr>
                    ))}
                    {comparison.changedDiscrepancies.map((c, idx) => (
                      <tr key={`chg-${idx}`}>
                        <td className="py-2.5 px-4 font-medium text-slate-800">{c.categoryName}</td>
                        <td className="py-2.5 px-4 font-mono font-bold text-slate-800">{c.documentNumber}</td>
                        <td className="py-2.5 px-4"><span className="px-2 py-0.5 rounded text-[10px] font-bold bg-amber-100 text-amber-800">SHIFTED</span></td>
                        <td className="py-2.5 px-4 text-right text-slate-600">{c.baseDiscrepancy.toFixed(2)}</td>
                        <td className="py-2.5 px-4 text-right text-slate-800 font-bold">{c.compareDiscrepancy.toFixed(2)}</td>
                        <td className="py-2.5 px-4 text-right font-bold text-amber-700">{c.difference > 0 ? `+${c.difference.toFixed(2)}` : c.difference.toFixed(2)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}

      {/* START RECONCILIATION RUN MODAL */}
      {showRunModal && (
        <div className="fixed inset-0 z-50 bg-slate-900/50 backdrop-blur-xs flex items-center justify-center p-4">
          <div className="bg-white rounded-xl max-w-md w-full p-6 shadow-xl border border-slate-200 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Run Financial Reconciliation Audit</h3>
            <p className="text-xs text-slate-500">
              Executes read-only accounting validation across AR, AP, payments, stock movements and transfer invariants.
            </p>

            <div className="space-y-3">
              <div>
                <label className="text-xs font-semibold text-slate-700 block mb-1">Company Scope</label>
                <div className="p-2.5 bg-slate-50 border border-slate-200 rounded-lg text-xs font-medium text-slate-800">
                  {selectedCompanyId === 'all'
                    ? 'All Companies (T.S. Tharun Paints & UniTech)'
                    : companies.find((c) => c.id === selectedCompanyId)?.name || 'Selected Company'}
                </div>
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-700 block mb-1">Audit Scope</label>
                <select
                  value={runScope}
                  onChange={(e) => setRunScope(Number(e.target.value))}
                  className="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-lg text-xs font-medium focus:outline-hidden"
                >
                  <option value={1}>Comprehensive (All Invariants & Subledgers)</option>
                  <option value={2}>Customer Accounts Receivable (AR Only)</option>
                  <option value={3}>Supplier Accounts Payable (AP Only)</option>
                  <option value={4}>Branch Inventory & Stock Movements</option>
                  <option value={5}>Inter-Branch Stock Transfers</option>
                  <option value={6}>Payment Vouchers & Advances</option>
                </select>
              </div>

              <div>
                <label className="text-xs font-semibold text-slate-700 block mb-1">Audit Notes (Optional)</label>
                <textarea
                  rows={2}
                  value={runNotes}
                  onChange={(e) => setRunNotes(e.target.value)}
                  placeholder="e.g. Month-end financial reconciliation run..."
                  className="w-full px-3 py-2 bg-slate-50 border border-slate-200 rounded-lg text-xs focus:outline-hidden"
                />
              </div>
            </div>

            <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-100">
              <button
                type="button"
                onClick={() => setShowRunModal(false)}
                className="px-4 py-2 border border-slate-200 rounded-lg text-xs font-medium text-slate-600 hover:bg-slate-50"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleStartRun}
                disabled={isExecuting}
                className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg text-xs font-semibold shadow-xs disabled:opacity-50"
              >
                {isExecuting ? 'Auditing...' : 'Start Audit'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* DISCREPANCY INSPECTION MODAL */}
      {selectedResult && (
        <div className="fixed inset-0 z-50 bg-slate-900/50 backdrop-blur-xs flex items-center justify-center p-4">
          <div className="bg-white rounded-xl max-w-lg w-full p-6 shadow-xl border border-slate-200 space-y-4">
            <div className="flex items-center justify-between border-b border-slate-100 pb-3">
              <h3 className="text-base font-bold text-slate-900 flex items-center gap-2">
                <Info className="w-4 h-4 text-indigo-600" />
                <span>Audit Inspection: {selectedResult.documentNumber}</span>
              </h3>
              <button onClick={() => setSelectedResult(null)} className="text-slate-400 hover:text-slate-600">
                ✕
              </button>
            </div>

            <div className="space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-2 bg-slate-50 p-3 rounded-lg border border-slate-100">
                <div>
                  <span className="text-slate-400 block text-[11px]">Category</span>
                  <span className="font-semibold text-slate-800">{selectedResult.categoryName}</span>
                </div>
                <div>
                  <span className="text-slate-400 block text-[11px]">Entity Type</span>
                  <span className="font-semibold text-slate-800">{selectedResult.entityType}</span>
                </div>
                <div>
                  <span className="text-slate-400 block text-[11px]">Company</span>
                  <span className="text-slate-800">{selectedResult.companyName || '—'}</span>
                </div>
                <div>
                  <span className="text-slate-400 block text-[11px]">Branch</span>
                  <span className="text-slate-800">{selectedResult.branchName || '—'}</span>
                </div>
              </div>

              <div className="grid grid-cols-3 gap-2 text-center">
                <div className="p-2.5 rounded-lg border border-slate-200">
                  <span className="text-[11px] text-slate-500">Expected Value</span>
                  <p className="text-base font-bold text-slate-800 mt-0.5">
                    {selectedResult.unitOfMeasure === 'INR' ? `₹${selectedResult.expectedValue.toFixed(2)}` : `${selectedResult.expectedValue.toFixed(2)}`}
                  </p>
                </div>
                <div className="p-2.5 rounded-lg border border-slate-200">
                  <span className="text-[11px] text-slate-500">Actual Value</span>
                  <p className="text-base font-bold text-slate-800 mt-0.5">
                    {selectedResult.unitOfMeasure === 'INR' ? `₹${selectedResult.actualValue.toFixed(2)}` : `${selectedResult.actualValue.toFixed(2)}`}
                  </p>
                </div>
                <div className={`p-2.5 rounded-lg border ${Math.abs(selectedResult.discrepancy) > 0.001 ? 'bg-rose-50/50 border-rose-200 text-rose-700' : 'bg-emerald-50/50 border-emerald-200 text-emerald-700'}`}>
                  <span className="text-[11px]">Discrepancy</span>
                  <p className="text-base font-bold mt-0.5">
                    {selectedResult.unitOfMeasure === 'INR' ? `₹${selectedResult.discrepancy.toFixed(2)}` : `${selectedResult.discrepancy.toFixed(2)}`}
                  </p>
                </div>
              </div>

              <div>
                <span className="text-slate-500 font-semibold block mb-1">Audit Findings & Reason</span>
                <p className="p-3 bg-slate-50 rounded-lg border border-slate-200 text-slate-700">
                  {selectedResult.explanation}
                </p>
              </div>

              <div className="bg-amber-50/60 p-3 rounded-lg border border-amber-200 text-amber-800 text-[11px]">
                <strong>Policy Notice:</strong> This audit engine strictly adheres to non-destructive reconciliation rules. Automated overwriting of historical records is prohibited. Corrections must be performed through authorized accounting adjustment vouchers or controlled reversal entries.
              </div>
            </div>

            <div className="flex items-center justify-end pt-3 border-t border-slate-100">
              <button
                type="button"
                onClick={() => setSelectedResult(null)}
                className="px-4 py-1.5 bg-slate-900 text-white rounded-lg text-xs font-semibold hover:bg-slate-800"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

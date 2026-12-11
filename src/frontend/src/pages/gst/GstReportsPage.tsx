import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import {
  Building2,
  MapPin,
  RefreshCw,
  Download,
  AlertTriangle,
  CheckCircle2,
  XCircle,
  TrendingUp,
  TrendingDown,
  Scale,
  Calendar,
  FileSpreadsheet,
  AlertOctagon,
  Search
} from 'lucide-react';

interface GstSalesRow {
  saleId: string;
  invoiceNumber: string;
  invoiceDate: string;
  customerName: string;
  customerGstin?: string;
  customerStateCode: string;
  placeOfSupply: string;
  documentType: string;
  supplyType: number;
  supplyTypeName: string;
  hsnCode?: string;
  taxRatePercentage: number;
  taxableValue: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  cessAmount: number;
  totalTaxAmount: number;
  invoiceTotalValue: number;
  creditNoteReference?: string;
  branchCode: string;
  branchName: string;
}

interface GstSalesRegisterResponse {
  companyId: string;
  companyName: string;
  gstin: string;
  stateCode: string;
  fromDate?: string;
  toDate?: string;
  totalTaxableValue: number;
  totalCgst: number;
  totalSgst: number;
  totalIgst: number;
  totalCess: number;
  totalTax: number;
  totalInvoiceValue: number;
  totalInvoicesCount: number;
  b2bCount?: number;
  b2BCount?: number;
  b2clCount?: number;
  b2CLCount?: number;
  b2csCount?: number;
  b2CSCount?: number;
  creditNotesCount: number;
  rows: GstSalesRow[];
}

interface GstPurchaseRow {
  sourceDocumentId: string;
  supplierInvoiceNumber: string;
  internalInvoiceNumber: string;
  invoiceDate: string;
  supplierName: string;
  supplierGstin?: string;
  supplierStateCode: string;
  placeOfSupply: string;
  documentType: string;
  hsnCode?: string;
  taxRatePercentage: number;
  taxableValue: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  invoiceTotalValue: number;
  returnOrCreditNoteReference?: string;
  itcEligibility: number;
  itcEligibilityName: string;
  branchCode: string;
  branchName: string;
}

interface GstPurchaseRegisterResponse {
  companyId: string;
  companyName: string;
  gstin: string;
  stateCode: string;
  fromDate?: string;
  toDate?: string;
  totalTaxableValue: number;
  totalCgst: number;
  totalSgst: number;
  totalIgst: number;
  totalTax: number;
  totalInvoiceValue: number;
  totalInvoicesCount: number;
  eligibleItcTotal: number;
  ineligibleItcTotal: number;
  rows: GstPurchaseRow[];
}

interface HsnSummaryItem {
  hsnCode: string;
  description: string;
  quantity: number;
  taxableAmount: number;
  ratePercentage: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTax: number;
}

interface GstComprehensiveSummary {
  companyId: string;
  companyName: string;
  gstin: string;
  stateCode: string;
  periodDescription: string;
  fromDate?: string;
  toDate?: string;
  grossSalesTaxable: number;
  grossOutputCgst: number;
  grossOutputSgst: number;
  grossOutputIgst: number;
  grossOutputCess: number;
  grossOutputTotalTax: number;
  salesReturnsTaxable: number;
  salesReturnsCgst: number;
  salesReturnsSgst: number;
  salesReturnsIgst: number;
  netOutwardTaxable: number;
  netOutputCgst: number;
  netOutputSgst: number;
  netOutputIgst: number;
  netTotalOutputTax: number;
  grossPurchasesTaxable: number;
  purchasesInputCgst: number;
  purchasesInputSgst: number;
  purchasesInputIgst: number;
  operatingExpensesTaxable: number;
  expensesInputCgst: number;
  expensesInputSgst: number;
  expensesInputIgst: number;
  purchaseReturnsTaxable: number;
  purchaseReturnsCgst: number;
  purchaseReturnsSgst: number;
  purchaseReturnsIgst: number;
  totalInputCgstAvailable: number;
  totalInputSgstAvailable: number;
  totalInputIgstAvailable: number;
  totalItcAvailable: number;
  ineligibleOrBlockedItc: number;
  indicativePayableCgst: number;
  indicativePayableSgst: number;
  indicativePayableIgst: number;
  indicativeNetPayableTax: number;
  totalSalesCount: number;
  totalPurchasesCount: number;
  totalExpensesCount: number;
  totalReturnsCount: number;
  hsnSummaries: HsnSummaryItem[];
  statutoryDisclaimer: string;
}

interface GstValidationFinding {
  id: string;
  documentType: string;
  documentId: string;
  documentNumber: string;
  documentDate: string;
  branchName: string;
  severity: number;
  severityName: string;
  errorCode: number;
  errorCodeName: string;
  errorTitle: string;
  description: string;
  affectedField: string;
  expectedValue?: string;
  actualValue?: string;
}

interface GstValidationExceptionReport {
  companyId: string;
  companyName: string;
  gstin: string;
  generatedAt: string;
  totalFindingsCount: number;
  errorCount: number;
  warningCount: number;
  findings: GstValidationFinding[];
}

export const GstReportsPage: React.FC = () => {
  const { user, selectedBranch } = useAuth();

  // Active Tab: 'sales' | 'purchases' | 'summary' | 'validation' | 'exports'
  const [activeTab, setActiveTab] = useState<'sales' | 'purchases' | 'summary' | 'validation' | 'exports'>('sales');

  // Filter States
  const [selectedCompanyId, setSelectedCompanyId] = useState<string>('');
  const [selectedBranchId, setSelectedBranchId] = useState<string>('');
  const [fromDate, setFromDate] = useState<string>(() => {
    const d = new Date();
    d.setDate(1);
    return d.toISOString().split('T')[0];
  });
  const [toDate, setToDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [salesSupplyType, setSalesSupplyType] = useState<string>('');
  const [salesHsnFilter, setSalesHsnFilter] = useState<string>('');
  const [purchaseItcFilter, setPurchaseItcFilter] = useState<string>('');
  const [searchQuery, setSearchQuery] = useState<string>('');

  // Data States
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const [salesRegister, setSalesRegister] = useState<GstSalesRegisterResponse | null>(null);
  const [purchaseRegister, setPurchaseRegister] = useState<GstPurchaseRegisterResponse | null>(null);
  const [gstSummary, setGstSummary] = useState<GstComprehensiveSummary | null>(null);
  const [validationReport, setValidationReport] = useState<GstValidationExceptionReport | null>(null);

  // Grouped Branches for Company Isolation
  const companyList = useMemo(() => {
    if (!user?.branches) return [];
    const companies: { id: string; name: string; gstin: string }[] = [];
    const seen = new Set<string>();

    user.branches.forEach((b) => {
      if (b.companyId && !seen.has(b.companyId)) {
        seen.add(b.companyId);
        companies.push({
          id: b.companyId,
          name: b.companyName || 'Company',
          gstin: b.companyGstin || ''
        });
      }
    });
    return companies;
  }, [user?.branches]);

  // Set default company
  useEffect(() => {
    if (selectedBranch?.companyId) {
      setSelectedCompanyId(selectedBranch.companyId);
    } else if (companyList.length > 0 && !selectedCompanyId) {
      setSelectedCompanyId(companyList[0].id);
    }
  }, [selectedBranch, companyList]);

  const companyBranches = useMemo(() => {
    if (!user?.branches || !selectedCompanyId) return [];
    return user.branches.filter(b => b.companyId === selectedCompanyId);
  }, [user?.branches, selectedCompanyId]);

  // Load Active Tab Data
  const fetchActiveTabData = async () => {
    if (!selectedCompanyId) return;
    setIsLoading(true);
    setErrorMessage(null);

    try {
      if (activeTab === 'sales') {
        const params = new URLSearchParams({
          companyId: selectedCompanyId,
          ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
          ...(fromDate ? { fromDate } : {}),
          ...(toDate ? { toDate } : {}),
          ...(salesSupplyType ? { supplyType: salesSupplyType } : {}),
          ...(salesHsnFilter ? { hsnCode: salesHsnFilter.trim() } : {})
        });
        const res = await api.get(`/gst-reporting/sales-register?${params.toString()}`);
        setSalesRegister(res.data);
      } else if (activeTab === 'purchases') {
        const params = new URLSearchParams({
          companyId: selectedCompanyId,
          ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
          ...(fromDate ? { fromDate } : {}),
          ...(toDate ? { toDate } : {}),
          ...(purchaseItcFilter ? { itcEligibility: purchaseItcFilter } : {})
        });
        const res = await api.get(`/gst-reporting/purchase-register?${params.toString()}`);
        setPurchaseRegister(res.data);
      } else if (activeTab === 'summary') {
        const params = new URLSearchParams({
          companyId: selectedCompanyId,
          ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
          ...(fromDate ? { fromDate } : {}),
          ...(toDate ? { toDate } : {})
        });
        const res = await api.get(`/gst-reporting/summary?${params.toString()}`);
        setGstSummary(res.data);
      } else if (activeTab === 'validation') {
        const params = new URLSearchParams({
          companyId: selectedCompanyId,
          ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
          ...(fromDate ? { fromDate } : {}),
          ...(toDate ? { toDate } : {})
        });
        const res = await api.get(`/gst-reporting/validation-report?${params.toString()}`);
        setValidationReport(res.data);
      }
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load GST report data.');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchActiveTabData();
  }, [selectedCompanyId, selectedBranchId, activeTab, fromDate, toDate, salesSupplyType, purchaseItcFilter]);

  // CSV Export Trigger
  const triggerCsvDownload = (url: string, filename: string) => {
    const fullUrl = `${api.defaults.baseURL || '/api'}${url}`;
    const token = localStorage.getItem('token');
    
    // Download via fetch with Auth header
    fetch(fullUrl, {
      headers: {
        ...(token ? { Authorization: `Bearer ${token}` } : {})
      }
    })
      .then(res => {
        if (!res.ok) throw new Error('Download failed');
        return res.blob();
      })
      .then(blob => {
        const blobUrl = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = blobUrl;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        a.remove();
        window.URL.revokeObjectURL(blobUrl);
        setSuccessMessage(`Downloaded ${filename} successfully.`);
      })
      .catch(() => {
        setErrorMessage('Failed to download CSV export.');
      });
  };

  const handleExportSalesCsv = () => {
    if (!selectedCompanyId) return;
    const params = new URLSearchParams({
      companyId: selectedCompanyId,
      ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
      ...(fromDate ? { fromDate } : {}),
      ...(toDate ? { toDate } : {}),
      ...(salesSupplyType ? { supplyType: salesSupplyType } : {})
    });
    triggerCsvDownload(`/gst-reporting/export/sales-csv?${params.toString()}`, `GSTR1_Sales_${fromDate}_to_${toDate}.csv`);
  };

  const handleExportPurchaseCsv = () => {
    if (!selectedCompanyId) return;
    const params = new URLSearchParams({
      companyId: selectedCompanyId,
      ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
      ...(fromDate ? { fromDate } : {}),
      ...(toDate ? { toDate } : {})
    });
    triggerCsvDownload(`/gst-reporting/export/purchase-csv?${params.toString()}`, `GSTR2B_Purchases_${fromDate}_to_${toDate}.csv`);
  };

  const handleExportSummaryCsv = () => {
    if (!selectedCompanyId) return;
    const params = new URLSearchParams({
      companyId: selectedCompanyId,
      ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
      ...(fromDate ? { fromDate } : {}),
      ...(toDate ? { toDate } : {})
    });
    triggerCsvDownload(`/gst-reporting/export/summary-csv?${params.toString()}`, `GSTR3B_Workup_${fromDate}_to_${toDate}.csv`);
  };

  const handleExportValidationCsv = () => {
    if (!selectedCompanyId) return;
    const params = new URLSearchParams({
      companyId: selectedCompanyId,
      ...(selectedBranchId ? { branchId: selectedBranchId } : {}),
      ...(fromDate ? { fromDate } : {}),
      ...(toDate ? { toDate } : {})
    });
    triggerCsvDownload(`/gst-reporting/export/validation-csv?${params.toString()}`, `GST_Validation_Exceptions_${fromDate}_to_${toDate}.csv`);
  };

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Top Banner & Company Scope Header */}
      <div className="bg-white rounded-2xl shadow-sm border border-slate-200 p-5 flex flex-col md:flex-row items-start md:items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-2">
            <Scale className="w-6 h-6 text-indigo-600" />
            <h1 className="text-xl font-bold text-slate-900 tracking-tight">GST Reports & Tax Compliance Hub</h1>
          </div>
          <p className="text-xs text-slate-500 mt-1">
            Statutory preparation registers for GSTR-1, GSTR-2B, GSTR-3B workup, HSN breakdown & anomaly audits
          </p>
        </div>

        {/* Company & Branch Controls */}
        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center space-x-2">
            <label className="text-xs font-semibold text-slate-600 uppercase flex items-center gap-1">
              <Building2 className="w-3.5 h-3.5 text-slate-500" /> Company:
            </label>
            <select
              value={selectedCompanyId}
              onChange={(e) => {
                setSelectedCompanyId(e.target.value);
                setSelectedBranchId('');
              }}
              className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-lg text-sm font-semibold text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
            >
              {companyList.map(c => (
                <option key={c.id} value={c.id}>
                  {c.name} [{c.gstin}]
                </option>
              ))}
            </select>
          </div>

          <div className="flex items-center space-x-2">
            <label className="text-xs font-semibold text-slate-600 uppercase flex items-center gap-1">
              <MapPin className="w-3.5 h-3.5 text-slate-500" /> Branch:
            </label>
            <select
              value={selectedBranchId}
              onChange={(e) => setSelectedBranchId(e.target.value)}
              className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-lg text-sm font-medium text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
            >
              <option value="">All Branches</option>
              {companyBranches.map(b => (
                <option key={b.branchId} value={b.branchId}>
                  {b.branchName} ({b.branchCode})
                </option>
              ))}
            </select>
          </div>

          <button
            onClick={fetchActiveTabData}
            disabled={isLoading}
            className="p-2 text-slate-500 hover:text-slate-800 hover:bg-slate-100 rounded-lg border border-slate-300"
            title="Refresh Data"
          >
            <RefreshCw className={`w-4 h-4 ${isLoading ? 'animate-spin' : ''}`} />
          </button>
        </div>
      </div>

      {/* Notifications */}
      {errorMessage && (
        <div className="p-4 bg-rose-50 border border-rose-200 rounded-xl flex items-center justify-between text-rose-800 text-sm">
          <div className="flex items-center space-x-2">
            <AlertTriangle className="w-5 h-5 text-rose-500 shrink-0" />
            <span>{errorMessage}</span>
          </div>
          <button onClick={() => setErrorMessage(null)} className="text-rose-500 hover:text-rose-700">
            <XCircle className="w-4 h-4" />
          </button>
        </div>
      )}

      {successMessage && (
        <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-xl flex items-center justify-between text-emerald-800 text-sm">
          <div className="flex items-center space-x-2">
            <CheckCircle2 className="w-5 h-5 text-emerald-500 shrink-0" />
            <span>{successMessage}</span>
          </div>
          <button onClick={() => setSuccessMessage(null)} className="text-emerald-500 hover:text-emerald-700">
            <XCircle className="w-4 h-4" />
          </button>
        </div>
      )}

      {/* Date Filter Bar */}
      <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-4 flex flex-wrap items-center justify-between gap-4">
        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center space-x-2">
            <span className="text-xs font-semibold text-slate-500 uppercase flex items-center gap-1">
              <Calendar className="w-3.5 h-3.5" /> From:
            </span>
            <input
              type="date"
              value={fromDate}
              onChange={(e) => setFromDate(e.target.value)}
              className="px-3 py-1.5 text-xs border border-slate-300 rounded-lg font-mono focus:ring-2 focus:ring-indigo-500"
            />
          </div>

          <div className="flex items-center space-x-2">
            <span className="text-xs font-semibold text-slate-500 uppercase">To:</span>
            <input
              type="date"
              value={toDate}
              onChange={(e) => setToDate(e.target.value)}
              className="px-3 py-1.5 text-xs border border-slate-300 rounded-lg font-mono focus:ring-2 focus:ring-indigo-500"
            />
          </div>

          {activeTab === 'sales' && (
            <>
              <div className="flex items-center space-x-2">
                <span className="text-xs font-semibold text-slate-500 uppercase">Supply Type:</span>
                <select
                  value={salesSupplyType}
                  onChange={(e) => setSalesSupplyType(e.target.value)}
                  className="px-3 py-1.5 text-xs border border-slate-300 rounded-lg font-medium"
                >
                  <option value="">All Types (B2B, B2C, Notes)</option>
                  <option value="1">B2B (Registered with GSTIN)</option>
                  <option value="2">B2CL (Interstate &gt; ₹2.5L)</option>
                  <option value="3">B2CS (Intrastate / Small B2C)</option>
                  <option value="4">Credit Notes (CDNR)</option>
                  <option value="5">Credit Notes (CDNUR)</option>
                </select>
              </div>

              <div className="flex items-center space-x-2">
                <span className="text-xs font-semibold text-slate-500 uppercase">HSN:</span>
                <input
                  type="text"
                  placeholder="Filter HSN..."
                  value={salesHsnFilter}
                  onChange={(e) => setSalesHsnFilter(e.target.value)}
                  className="w-28 px-3 py-1.5 text-xs border border-slate-300 rounded-lg font-mono focus:ring-2 focus:ring-indigo-500"
                />
              </div>
            </>
          )}

          {activeTab === 'purchases' && (
            <div className="flex items-center space-x-2">
              <span className="text-xs font-semibold text-slate-500 uppercase">ITC Eligibility:</span>
              <select
                value={purchaseItcFilter}
                onChange={(e) => setPurchaseItcFilter(e.target.value)}
                className="px-3 py-1.5 text-xs border border-slate-300 rounded-lg font-medium"
              >
                <option value="">All Inward Supplies</option>
                <option value="1">Inputs (Goods)</option>
                <option value="2">Input Services (Expenses)</option>
                <option value="3">Capital Goods</option>
                <option value="4">Ineligible / Blocked</option>
              </select>
            </div>
          )}
        </div>

        {/* Global Action: Quick Export CSV */}
        <div className="flex items-center space-x-2">
          {activeTab === 'sales' && (
            <button
              onClick={handleExportSalesCsv}
              className="px-3 py-1.5 bg-indigo-50 text-indigo-700 hover:bg-indigo-100 border border-indigo-200 rounded-lg text-xs font-semibold flex items-center space-x-1.5"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Export GSTR-1 CSV</span>
            </button>
          )}
          {activeTab === 'purchases' && (
            <button
              onClick={handleExportPurchaseCsv}
              className="px-3 py-1.5 bg-indigo-50 text-indigo-700 hover:bg-indigo-100 border border-indigo-200 rounded-lg text-xs font-semibold flex items-center space-x-1.5"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Export GSTR-2B CSV</span>
            </button>
          )}
          {activeTab === 'summary' && (
            <button
              onClick={handleExportSummaryCsv}
              className="px-3 py-1.5 bg-indigo-50 text-indigo-700 hover:bg-indigo-100 border border-indigo-200 rounded-lg text-xs font-semibold flex items-center space-x-1.5"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Export GSTR-3B CSV</span>
            </button>
          )}
          {activeTab === 'validation' && (
            <button
              onClick={handleExportValidationCsv}
              className="px-3 py-1.5 bg-rose-50 text-rose-700 hover:bg-rose-100 border border-rose-200 rounded-lg text-xs font-semibold flex items-center space-x-1.5"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Export Anomaly Report</span>
            </button>
          )}
        </div>
      </div>

      {/* Navigation Tabs */}
      <div className="flex border-b border-slate-200 space-x-8">
        <button
          onClick={() => setActiveTab('sales')}
          className={`pb-3 text-sm font-semibold border-b-2 flex items-center space-x-2 transition-colors ${
            activeTab === 'sales'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <TrendingUp className="w-4 h-4" />
          <span>Sales GST Register (GSTR-1)</span>
        </button>

        <button
          onClick={() => setActiveTab('purchases')}
          className={`pb-3 text-sm font-semibold border-b-2 flex items-center space-x-2 transition-colors ${
            activeTab === 'purchases'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <TrendingDown className="w-4 h-4" />
          <span>Purchase GST Register (GSTR-2B)</span>
        </button>

        <button
          onClick={() => setActiveTab('summary')}
          className={`pb-3 text-sm font-semibold border-b-2 flex items-center space-x-2 transition-colors ${
            activeTab === 'summary'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Scale className="w-4 h-4" />
          <span>Comprehensive Summary (GSTR-3B)</span>
        </button>

        <button
          onClick={() => setActiveTab('validation')}
          className={`pb-3 text-sm font-semibold border-b-2 flex items-center space-x-2 transition-colors ${
            activeTab === 'validation'
              ? 'border-rose-600 text-rose-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <AlertOctagon className="w-4 h-4" />
          <span>Validation & Exception Audit</span>
          {validationReport && validationReport.totalFindingsCount > 0 && (
            <span className="ml-1.5 px-2 py-0.5 text-[10px] bg-rose-100 text-rose-700 rounded-full font-bold">
              {validationReport.totalFindingsCount}
            </span>
          )}
        </button>

        <button
          onClick={() => setActiveTab('exports')}
          className={`pb-3 text-sm font-semibold border-b-2 flex items-center space-x-2 transition-colors ${
            activeTab === 'exports'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <FileSpreadsheet className="w-4 h-4" />
          <span>Export Hub</span>
        </button>
      </div>

      {/* ======================================================== */}
      {/* TAB 1: SALES GST REGISTER (GSTR-1) */}
      {/* ======================================================== */}
      {activeTab === 'sales' && salesRegister && (
        <div className="space-y-6">
          {/* Summary Metric Cards */}
          <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Taxable Outward Turnover</span>
              <div className="text-xl font-bold font-mono text-slate-900 mt-1">
                ₹{salesRegister.totalTaxableValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Total Invoices: <span className="font-semibold text-slate-700">{salesRegister.totalInvoicesCount}</span>
              </div>
            </div>

            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Central Tax (CGST)</span>
              <div className="text-xl font-bold font-mono text-indigo-700 mt-1">
                ₹{salesRegister.totalCgst.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                State Tax (SGST): <span className="font-semibold text-indigo-700">₹{salesRegister.totalSgst.toFixed(2)}</span>
              </div>
            </div>

            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Integrated Tax (IGST)</span>
              <div className="text-xl font-bold font-mono text-amber-700 mt-1">
                ₹{salesRegister.totalIgst.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Total Output Tax: <span className="font-semibold text-slate-800">₹{salesRegister.totalTax.toFixed(2)}</span>
              </div>
            </div>

            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Total Invoice Value</span>
              <div className="text-xl font-bold font-mono text-emerald-700 mt-1">
                ₹{salesRegister.totalInvoiceValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1 flex items-center space-x-2">
                <span>B2B: <strong>{salesRegister.b2BCount ?? salesRegister.b2bCount ?? 0}</strong></span>
                <span>• B2C: <strong>{(salesRegister.b2CLCount ?? salesRegister.b2clCount ?? 0) + (salesRegister.b2CSCount ?? salesRegister.b2csCount ?? 0)}</strong></span>
                <span>• CN: <strong>{salesRegister.creditNotesCount ?? 0}</strong></span>
              </div>
            </div>
          </div>

          {/* Detailed Sales Register Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200 flex items-center justify-between">
              <div>
                <h3 className="font-bold text-slate-900 text-sm">GSTR-1 Outward Supply Records</h3>
                <p className="text-xs text-slate-500">Every tax invoice, retail cash memo, and credit note with place of supply</p>
              </div>
              <div className="w-64">
                <div className="relative">
                  <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                  <input
                    type="text"
                    placeholder="Search invoice or customer..."
                    value={searchQuery}
                    onChange={(e) => setSearchQuery(e.target.value)}
                    className="w-full pl-9 pr-3 py-1.5 text-xs border border-slate-300 rounded-lg"
                  />
                </div>
              </div>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 text-slate-600 font-semibold border-b border-slate-200 uppercase text-[10px]">
                  <tr>
                    <th className="px-3 py-2.5">Invoice #</th>
                    <th className="px-3 py-2.5">Date</th>
                    <th className="px-3 py-2.5">Customer & GSTIN</th>
                    <th className="px-3 py-2.5">Place of Supply</th>
                    <th className="px-3 py-2.5">Type</th>
                    <th className="px-3 py-2.5">HSN</th>
                    <th className="px-3 py-2.5 text-right">Taxable (₹)</th>
                    <th className="px-3 py-2.5 text-right">CGST (₹)</th>
                    <th className="px-3 py-2.5 text-right">SGST (₹)</th>
                    <th className="px-3 py-2.5 text-right">IGST (₹)</th>
                    <th className="px-3 py-2.5 text-right">Total Invoice (₹)</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {salesRegister.rows.length === 0 ? (
                    <tr>
                      <td colSpan={11} className="text-center py-8 text-slate-400">
                        No sales transactions found for the selected company and period.
                      </td>
                    </tr>
                  ) : (
                    salesRegister.rows
                      .filter(r => !searchQuery || r.invoiceNumber.toLowerCase().includes(searchQuery.toLowerCase()) || r.customerName.toLowerCase().includes(searchQuery.toLowerCase()))
                      .map((r, idx) => (
                        <tr key={idx} className="hover:bg-slate-50/70">
                          <td className="px-3 py-2.5 font-mono font-medium text-slate-900">
                            {r.invoiceNumber}
                            {r.creditNoteReference && (
                              <div className="text-[9px] text-slate-400">Ref: {r.creditNoteReference}</div>
                            )}
                          </td>
                          <td className="px-3 py-2.5 text-slate-600 whitespace-nowrap">
                            {new Date(r.invoiceDate).toLocaleDateString('en-IN')}
                          </td>
                          <td className="px-3 py-2.5">
                            <div className="font-medium text-slate-800">{r.customerName}</div>
                            <div className="font-mono text-[10px] text-slate-500">{r.customerGstin || 'Unregistered'}</div>
                          </td>
                          <td className="px-3 py-2.5 text-slate-600">{r.placeOfSupply}</td>
                          <td className="px-3 py-2.5">
                            <span className={`px-2 py-0.5 rounded text-[10px] font-semibold ${
                              r.supplyType === 1 ? 'bg-indigo-50 text-indigo-700 border border-indigo-200' :
                              r.supplyType === 2 ? 'bg-amber-50 text-amber-700 border border-amber-200' :
                              r.documentType === 'Credit Note' ? 'bg-rose-50 text-rose-700 border border-rose-200' :
                              'bg-slate-100 text-slate-600'
                            }`}>
                              {r.supplyTypeName}
                            </span>
                          </td>
                          <td className="px-3 py-2.5 font-mono text-slate-600">{r.hsnCode || '3209'}</td>
                          <td className="px-3 py-2.5 text-right font-mono font-medium text-slate-800">
                            {r.taxableValue.toFixed(2)}
                          </td>
                          <td className="px-3 py-2.5 text-right font-mono text-indigo-700">
                            {r.cgstAmount > 0 ? r.cgstAmount.toFixed(2) : '-'}
                          </td>
                          <td className="px-3 py-2.5 text-right font-mono text-indigo-700">
                            {r.sgstAmount > 0 ? r.sgstAmount.toFixed(2) : '-'}
                          </td>
                          <td className="px-3 py-2.5 text-right font-mono text-amber-700">
                            {r.igstAmount > 0 ? r.igstAmount.toFixed(2) : '-'}
                          </td>
                          <td className="px-3 py-2.5 text-right font-mono font-bold text-slate-900">
                            {r.invoiceTotalValue.toFixed(2)}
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

      {/* ======================================================== */}
      {/* TAB 2: PURCHASE GST REGISTER (GSTR-2B) */}
      {/* ======================================================== */}
      {activeTab === 'purchases' && purchaseRegister && (
        <div className="space-y-6">
          <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Taxable Inward Purchases</span>
              <div className="text-xl font-bold font-mono text-slate-900 mt-1">
                ₹{purchaseRegister.totalTaxableValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Bills & Vouchers: <span className="font-semibold text-slate-700">{purchaseRegister.totalInvoicesCount}</span>
              </div>
            </div>

            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Input CGST / SGST</span>
              <div className="text-xl font-bold font-mono text-indigo-700 mt-1">
                ₹{purchaseRegister.totalCgst.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                SGST: <span className="font-semibold text-indigo-700">₹{purchaseRegister.totalSgst.toFixed(2)}</span>
              </div>
            </div>

            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Input IGST (Interstate)</span>
              <div className="text-xl font-bold font-mono text-amber-700 mt-1">
                ₹{purchaseRegister.totalIgst.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Total Inward Tax: <span className="font-semibold text-slate-800">₹{purchaseRegister.totalTax.toFixed(2)}</span>
              </div>
            </div>

            <div className="p-4 bg-white rounded-xl shadow-sm border border-slate-200">
              <span className="text-[11px] font-bold text-slate-500 uppercase">Input Tax Credit (ITC)</span>
              <div className="text-xl font-bold font-mono text-emerald-700 mt-1">
                ₹{purchaseRegister.eligibleItcTotal.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
              <div className="text-[11px] text-slate-500 mt-1">
                Blocked / Ineligible: <span className="font-semibold text-rose-600">₹{purchaseRegister.ineligibleItcTotal.toFixed(2)}</span>
              </div>
            </div>
          </div>

          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200 flex items-center justify-between">
              <div>
                <h3 className="font-bold text-slate-900 text-sm">GSTR-2B Inward Supply Records</h3>
                <p className="text-xs text-slate-500">Distinguishes vendor tax invoice number from internal AP voucher number</p>
              </div>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 text-slate-600 font-semibold border-b border-slate-200 uppercase text-[10px]">
                  <tr>
                    <th className="px-3 py-2.5">Supplier Invoice #</th>
                    <th className="px-3 py-2.5">Internal AP #</th>
                    <th className="px-3 py-2.5">Date</th>
                    <th className="px-3 py-2.5">Supplier & GSTIN</th>
                    <th className="px-3 py-2.5">Document Type</th>
                    <th className="px-3 py-2.5 text-right">Taxable (₹)</th>
                    <th className="px-3 py-2.5 text-right">Input CGST (₹)</th>
                    <th className="px-3 py-2.5 text-right">Input SGST (₹)</th>
                    <th className="px-3 py-2.5 text-right">Input IGST (₹)</th>
                    <th className="px-3 py-2.5 text-right">Total Invoice (₹)</th>
                    <th className="px-3 py-2.5">ITC Eligibility</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {purchaseRegister.rows.length === 0 ? (
                    <tr>
                      <td colSpan={11} className="text-center py-8 text-slate-400">
                        No purchase or expense records found for the selected company and period.
                      </td>
                    </tr>
                  ) : (
                    purchaseRegister.rows.map((r, idx) => (
                      <tr key={idx} className="hover:bg-slate-50/70">
                        <td className="px-3 py-2.5 font-mono font-medium text-slate-900">
                          {r.supplierInvoiceNumber || 'N/A'}
                        </td>
                        <td className="px-3 py-2.5 font-mono text-slate-600">{r.internalInvoiceNumber}</td>
                        <td className="px-3 py-2.5 text-slate-600 whitespace-nowrap">
                          {new Date(r.invoiceDate).toLocaleDateString('en-IN')}
                        </td>
                        <td className="px-3 py-2.5">
                          <div className="font-medium text-slate-800">{r.supplierName}</div>
                          <div className="font-mono text-[10px] text-slate-500">{r.supplierGstin || 'Unregistered / Direct'}</div>
                        </td>
                        <td className="px-3 py-2.5">
                          <span className={`px-2 py-0.5 rounded text-[10px] font-semibold ${
                            r.documentType === 'Purchase Invoice' ? 'bg-blue-50 text-blue-700 border border-blue-200' :
                            r.documentType === 'Expense Voucher' ? 'bg-amber-50 text-amber-700 border border-amber-200' :
                            'bg-rose-50 text-rose-700 border border-rose-200'
                          }`}>
                            {r.documentType}
                          </span>
                        </td>
                        <td className="px-3 py-2.5 text-right font-mono font-medium text-slate-800">
                          {r.taxableValue.toFixed(2)}
                        </td>
                        <td className="px-3 py-2.5 text-right font-mono text-indigo-700">
                          {r.cgstAmount > 0 ? r.cgstAmount.toFixed(2) : '-'}
                        </td>
                        <td className="px-3 py-2.5 text-right font-mono text-indigo-700">
                          {r.sgstAmount > 0 ? r.sgstAmount.toFixed(2) : '-'}
                        </td>
                        <td className="px-3 py-2.5 text-right font-mono text-amber-700">
                          {r.igstAmount > 0 ? r.igstAmount.toFixed(2) : '-'}
                        </td>
                        <td className="px-3 py-2.5 text-right font-mono font-bold text-slate-900">
                          {r.invoiceTotalValue.toFixed(2)}
                        </td>
                        <td className="px-3 py-2.5">
                          <span className="px-2 py-0.5 rounded text-[10px] font-medium bg-emerald-50 text-emerald-700 border border-emerald-200">
                            {r.itcEligibilityName}
                          </span>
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

      {/* ======================================================== */}
      {/* TAB 3: COMPREHENSIVE GST SUMMARY (GSTR-3B) */}
      {/* ======================================================== */}
      {activeTab === 'summary' && gstSummary && (
        <div className="space-y-6">
          {/* Statutory Review Disclaimer Banner */}
          <div className="p-4 bg-amber-50 border border-amber-300 rounded-xl text-amber-900 text-xs flex items-start space-x-3">
            <AlertTriangle className="w-5 h-5 text-amber-600 shrink-0 mt-0.5" />
            <div>
              <span className="font-bold uppercase tracking-wider text-[11px] block">Statutory Compliance Notice</span>
              <p className="mt-0.5 leading-relaxed">{gstSummary.statutoryDisclaimer}</p>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            {/* Section 1: Outward Supplies & Output Tax */}
            <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 space-y-4">
              <div className="flex items-center justify-between border-b pb-3">
                <h3 className="font-bold text-slate-900 text-sm flex items-center gap-2">
                  <TrendingUp className="w-4 h-4 text-indigo-600" /> Outward Taxable Supplies (Output Tax)
                </h3>
                <span className="text-xs font-mono text-slate-500">{gstSummary.periodDescription}</span>
              </div>

              <div className="space-y-2 text-xs">
                <div className="flex justify-between py-1 border-b border-slate-100">
                  <span className="text-slate-600">Gross Taxable Sales:</span>
                  <span className="font-mono font-semibold text-slate-900">₹{gstSummary.grossSalesTaxable.toFixed(2)}</span>
                </div>
                <div className="flex justify-between py-1 border-b border-slate-100 text-rose-600">
                  <span>Less: Sales Returns & Credit Notes:</span>
                  <span className="font-mono font-semibold">-₹{gstSummary.salesReturnsTaxable.toFixed(2)}</span>
                </div>
                <div className="flex justify-between py-1.5 font-bold text-slate-900 bg-slate-50 px-2 rounded">
                  <span>Net Outward Taxable Value:</span>
                  <span className="font-mono">₹{gstSummary.netOutwardTaxable.toFixed(2)}</span>
                </div>

                <div className="grid grid-cols-3 gap-2 pt-2">
                  <div className="p-2.5 bg-indigo-50/60 rounded-lg text-center">
                    <span className="text-[10px] font-bold text-indigo-700 uppercase block">Central Tax (CGST)</span>
                    <span className="font-mono font-bold text-indigo-900 text-sm">₹{gstSummary.netOutputCgst.toFixed(2)}</span>
                  </div>
                  <div className="p-2.5 bg-indigo-50/60 rounded-lg text-center">
                    <span className="text-[10px] font-bold text-indigo-700 uppercase block">State Tax (SGST)</span>
                    <span className="font-mono font-bold text-indigo-900 text-sm">₹{gstSummary.netOutputSgst.toFixed(2)}</span>
                  </div>
                  <div className="p-2.5 bg-amber-50/60 rounded-lg text-center">
                    <span className="text-[10px] font-bold text-amber-700 uppercase block">Integrated Tax (IGST)</span>
                    <span className="font-mono font-bold text-amber-900 text-sm">₹{gstSummary.netOutputIgst.toFixed(2)}</span>
                  </div>
                </div>

                <div className="flex justify-between pt-2 text-sm font-bold text-indigo-900">
                  <span>Total Net Output Tax Liability:</span>
                  <span className="font-mono">₹{gstSummary.netTotalOutputTax.toFixed(2)}</span>
                </div>
              </div>
            </div>

            {/* Section 2: Inward Supplies & Input Tax Credit (ITC) */}
            <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 space-y-4">
              <div className="flex items-center justify-between border-b pb-3">
                <h3 className="font-bold text-slate-900 text-sm flex items-center gap-2">
                  <TrendingDown className="w-4 h-4 text-emerald-600" /> Inward Supplies & Input Tax Credit (ITC)
                </h3>
                <span className="text-xs font-mono text-slate-500">{gstSummary.periodDescription}</span>
              </div>

              <div className="space-y-2 text-xs">
                <div className="flex justify-between py-1 border-b border-slate-100">
                  <span className="text-slate-600">Goods Inward (Vendor Purchases):</span>
                  <span className="font-mono font-semibold text-slate-900">₹{gstSummary.grossPurchasesTaxable.toFixed(2)}</span>
                </div>
                <div className="flex justify-between py-1 border-b border-slate-100">
                  <span className="text-slate-600">Services Inward (Claimable Expenses):</span>
                  <span className="font-mono font-semibold text-slate-900">₹{gstSummary.operatingExpensesTaxable.toFixed(2)}</span>
                </div>
                <div className="flex justify-between py-1 border-b border-slate-100 text-rose-600">
                  <span>Less: Purchase Returns & Debit Notes:</span>
                  <span className="font-mono font-semibold">-₹{gstSummary.purchaseReturnsTaxable.toFixed(2)}</span>
                </div>

                <div className="grid grid-cols-3 gap-2 pt-2">
                  <div className="p-2.5 bg-emerald-50/60 rounded-lg text-center">
                    <span className="text-[10px] font-bold text-emerald-700 uppercase block">Available CGST</span>
                    <span className="font-mono font-bold text-emerald-900 text-sm">₹{gstSummary.totalInputCgstAvailable.toFixed(2)}</span>
                  </div>
                  <div className="p-2.5 bg-emerald-50/60 rounded-lg text-center">
                    <span className="text-[10px] font-bold text-emerald-700 uppercase block">Available SGST</span>
                    <span className="font-mono font-bold text-emerald-900 text-sm">₹{gstSummary.totalInputSgstAvailable.toFixed(2)}</span>
                  </div>
                  <div className="p-2.5 bg-emerald-50/60 rounded-lg text-center">
                    <span className="text-[10px] font-bold text-emerald-700 uppercase block">Available IGST</span>
                    <span className="font-mono font-bold text-emerald-900 text-sm">₹{gstSummary.totalInputIgstAvailable.toFixed(2)}</span>
                  </div>
                </div>

                <div className="flex justify-between pt-2 text-sm font-bold text-emerald-900">
                  <span>Total Available Input Tax Credit:</span>
                  <span className="font-mono">₹{gstSummary.totalItcAvailable.toFixed(2)}</span>
                </div>
              </div>
            </div>
          </div>

          {/* Section 3: Indicative Tax Liability Workup Card */}
          <div className="p-5 bg-gradient-to-r from-slate-900 to-indigo-950 text-white rounded-xl shadow-sm flex flex-col md:flex-row items-start md:items-center justify-between gap-4">
            <div>
              <span className="text-[10px] font-bold uppercase tracking-wider text-indigo-300">Statutory Working Paper</span>
              <h4 className="text-base font-bold mt-0.5">Indicative Net Tax Payable (Output Tax - Available ITC)</h4>
              <p className="text-xs text-slate-300 mt-1 max-w-2xl">
                Subject to electronic credit ledger balance rules and professional review by the statutory GST auditor.
              </p>
            </div>
            <div className="text-right">
              <span className="text-xs text-indigo-200">Indicative Net Cash Dues:</span>
              <div className="text-2xl font-bold font-mono text-emerald-300">
                ₹{gstSummary.indicativeNetPayableTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
            </div>
          </div>

          {/* HSN Summary Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200">
              <h3 className="font-bold text-slate-900 text-sm">HSN / SAC Outward Tax Summary</h3>
              <p className="text-xs text-slate-500">Summary table required for GSTR-1 Table 12</p>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 text-slate-600 font-semibold border-b border-slate-200 uppercase text-[10px]">
                  <tr>
                    <th className="px-4 py-2.5">HSN / SAC</th>
                    <th className="px-4 py-2.5">Description</th>
                    <th className="px-4 py-2.5 text-right">Invoices / Qty</th>
                    <th className="px-4 py-2.5 text-right">Tax Rate %</th>
                    <th className="px-4 py-2.5 text-right">Taxable Value (₹)</th>
                    <th className="px-4 py-2.5 text-right">CGST (₹)</th>
                    <th className="px-4 py-2.5 text-right">SGST (₹)</th>
                    <th className="px-4 py-2.5 text-right">IGST (₹)</th>
                    <th className="px-4 py-2.5 text-right">Total Tax (₹)</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 font-mono">
                  {gstSummary.hsnSummaries.map((h, idx) => (
                    <tr key={idx} className="hover:bg-slate-50">
                      <td className="px-4 py-2.5 font-bold text-slate-900">{h.hsnCode}</td>
                      <td className="px-4 py-2.5 font-sans text-slate-700">{h.description}</td>
                      <td className="px-4 py-2.5 text-right text-slate-600">{h.quantity}</td>
                      <td className="px-4 py-2.5 text-right text-slate-600">{h.ratePercentage.toFixed(2)}%</td>
                      <td className="px-4 py-2.5 text-right font-medium text-slate-900">{h.taxableAmount.toFixed(2)}</td>
                      <td className="px-4 py-2.5 text-right text-indigo-700">{h.cgstAmount.toFixed(2)}</td>
                      <td className="px-4 py-2.5 text-right text-indigo-700">{h.sgstAmount.toFixed(2)}</td>
                      <td className="px-4 py-2.5 text-right text-amber-700">{h.igstAmount.toFixed(2)}</td>
                      <td className="px-4 py-2.5 text-right font-bold text-slate-900">{h.totalTax.toFixed(2)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* ======================================================== */}
      {/* TAB 4: VALIDATION & EXCEPTION AUDIT */}
      {/* ======================================================== */}
      {activeTab === 'validation' && (
        <div className="space-y-6">
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 flex flex-col md:flex-row items-start md:items-center justify-between gap-4">
            <div>
              <div className="flex items-center space-x-2">
                <AlertOctagon className="w-5 h-5 text-rose-600" />
                <h3 className="font-bold text-slate-900 text-sm">GST Statutory Validation & Compliance Engine</h3>
              </div>
              <p className="text-xs text-slate-500 mt-1">
                Scans for missing/invalid GSTINs, missing HSN codes, header vs item discrepancies, duplicate numbers, and cross-company misallocations
              </p>
            </div>
            <button
              onClick={fetchActiveTabData}
              disabled={isLoading}
              className="px-4 py-2 bg-rose-600 text-white rounded-lg text-xs font-semibold hover:bg-rose-700 shadow-sm flex items-center space-x-2"
            >
              <RefreshCw className={`w-3.5 h-3.5 ${isLoading ? 'animate-spin' : ''}`} />
              <span>Re-run Compliance Audit</span>
            </button>
          </div>

          {validationReport && (
            <div className="space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div className="p-4 bg-white rounded-xl border border-slate-200">
                  <span className="text-[11px] font-bold text-slate-500 uppercase">Total Anomalies</span>
                  <div className="text-2xl font-bold font-mono text-slate-900 mt-1">
                    {validationReport.totalFindingsCount}
                  </div>
                </div>

                <div className="p-4 bg-rose-50 border border-rose-200 rounded-xl">
                  <span className="text-[11px] font-bold text-rose-700 uppercase">Compliance Errors (Blocking)</span>
                  <div className="text-2xl font-bold font-mono text-rose-800 mt-1">
                    {validationReport.errorCount}
                  </div>
                </div>

                <div className="p-4 bg-amber-50 border border-amber-200 rounded-xl">
                  <span className="text-[11px] font-bold text-amber-700 uppercase">Warnings (Missing Details)</span>
                  <div className="text-2xl font-bold font-mono text-amber-800 mt-1">
                    {validationReport.warningCount}
                  </div>
                </div>
              </div>

              {/* Findings Table */}
              <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
                <div className="overflow-x-auto">
                  <table className="w-full text-left text-xs">
                    <thead className="bg-slate-50 text-slate-600 font-semibold border-b border-slate-200 uppercase text-[10px]">
                      <tr>
                        <th className="px-4 py-2.5">Severity</th>
                        <th className="px-4 py-2.5">Anomaly</th>
                        <th className="px-4 py-2.5">Document</th>
                        <th className="px-4 py-2.5">Date</th>
                        <th className="px-4 py-2.5">Branch</th>
                        <th className="px-4 py-2.5">Expected vs Actual</th>
                        <th className="px-4 py-2.5">Explanation</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {validationReport.findings.length === 0 ? (
                        <tr>
                          <td colSpan={7} className="text-center py-10 text-emerald-600">
                            <CheckCircle2 className="w-8 h-8 mx-auto mb-2 text-emerald-500" />
                            <span className="font-semibold text-sm">Zero Compliance Anomalies Detected!</span>
                            <p className="text-xs text-slate-500 mt-0.5">All sales, purchases, GSTINs, and tax calculations passed statutory checks.</p>
                          </td>
                        </tr>
                      ) : (
                        validationReport.findings.map(f => (
                          <tr key={f.id} className="hover:bg-slate-50">
                            <td className="px-4 py-3">
                              <span className={`px-2 py-0.5 rounded text-[10px] font-bold uppercase ${
                                f.severity === 1 ? 'bg-rose-100 text-rose-800' : 'bg-amber-100 text-amber-800'
                              }`}>
                                {f.severityName}
                              </span>
                            </td>
                            <td className="px-4 py-3 font-medium text-slate-900">{f.errorTitle}</td>
                            <td className="px-4 py-3 font-mono text-slate-700">{f.documentNumber} ({f.documentType})</td>
                            <td className="px-4 py-3 text-slate-600 whitespace-nowrap">
                              {new Date(f.documentDate).toLocaleDateString('en-IN')}
                            </td>
                            <td className="px-4 py-3 text-slate-700">{f.branchName}</td>
                            <td className="px-4 py-3 font-mono text-[11px]">
                              {f.expectedValue && <div>Expected: <span className="text-emerald-700">{f.expectedValue}</span></div>}
                              {f.actualValue && <div>Actual: <span className="text-rose-700">{f.actualValue}</span></div>}
                            </td>
                            <td className="px-4 py-3 text-slate-600 max-w-xs">{f.description}</td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>
          )}
        </div>
      )}

      {/* ======================================================== */}
      {/* TAB 5: EXPORT HUB */}
      {/* ======================================================== */}
      {activeTab === 'exports' && (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
          <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm space-y-3">
            <div className="flex items-center space-x-3">
              <div className="p-2.5 bg-indigo-50 text-indigo-700 rounded-lg">
                <FileSpreadsheet className="w-5 h-5" />
              </div>
              <div>
                <h4 className="font-bold text-slate-900 text-sm">GSTR-1 Outward Sales Register (CSV)</h4>
                <p className="text-xs text-slate-500">Tax invoices, B2B/B2C categorization, place of supply & HSNs</p>
              </div>
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              Provides detailed invoice-level and item-level rows with customer GSTIN, supply type, CGST/SGST/IGST breakdown, and credit note references for accountant review.
            </p>
            <button
              onClick={handleExportSalesCsv}
              className="w-full py-2 bg-indigo-600 text-white rounded-lg text-xs font-semibold hover:bg-indigo-700 shadow-sm flex items-center justify-center space-x-2"
            >
              <Download className="w-4 h-4" />
              <span>Download Sales Register CSV</span>
            </button>
          </div>

          <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm space-y-3">
            <div className="flex items-center space-x-3">
              <div className="p-2.5 bg-emerald-50 text-emerald-700 rounded-lg">
                <FileSpreadsheet className="w-5 h-5" />
              </div>
              <div>
                <h4 className="font-bold text-slate-900 text-sm">GSTR-2B Inward Purchase & ITC Register (CSV)</h4>
                <p className="text-xs text-slate-500">Supplier bills, AP vouchers, claimable operating expenses & ITC tags</p>
              </div>
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              Reconciles vendor invoice numbers against internal ERP numbers, categorizes ITC eligibility across inputs, input services, and blocked credits.
            </p>
            <button
              onClick={handleExportPurchaseCsv}
              className="w-full py-2 bg-emerald-600 text-white rounded-lg text-xs font-semibold hover:bg-emerald-700 shadow-sm flex items-center justify-center space-x-2"
            >
              <Download className="w-4 h-4" />
              <span>Download Purchase Register CSV</span>
            </button>
          </div>

          <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm space-y-3">
            <div className="flex items-center space-x-3">
              <div className="p-2.5 bg-indigo-50 text-indigo-700 rounded-lg">
                <Scale className="w-5 h-5" />
              </div>
              <div>
                <h4 className="font-bold text-slate-900 text-sm">GSTR-3B Comprehensive Summary & Workup (CSV)</h4>
                <p className="text-xs text-slate-500">Period outward vs inward totals, Net tax liability & HSN table</p>
              </div>
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              Complete working sheet with Table 3.1 outward tax, Table 4 eligible ITC, Table 12 HSN summary, and mandatory professional review compliance disclaimers.
            </p>
            <button
              onClick={handleExportSummaryCsv}
              className="w-full py-2 bg-slate-800 text-white rounded-lg text-xs font-semibold hover:bg-slate-900 shadow-sm flex items-center justify-center space-x-2"
            >
              <Download className="w-4 h-4" />
              <span>Download GSTR-3B Workup CSV</span>
            </button>
          </div>

          <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm space-y-3">
            <div className="flex items-center space-x-3">
              <div className="p-2.5 bg-rose-50 text-rose-700 rounded-lg">
                <AlertOctagon className="w-5 h-5" />
              </div>
              <div>
                <h4 className="font-bold text-slate-900 text-sm">GST Validation & Anomaly Findings (CSV)</h4>
                <p className="text-xs text-slate-500">Export of statutory errors, invalid GSTINs & tax mismatches</p>
              </div>
            </div>
            <p className="text-xs text-slate-600 leading-relaxed">
              Enables accountants to rapidly identify transactions requiring amendment or invoice corrections before monthly return filing on the GST portal.
            </p>
            <button
              onClick={handleExportValidationCsv}
              className="w-full py-2 bg-rose-600 text-white rounded-lg text-xs font-semibold hover:bg-rose-700 shadow-sm flex items-center justify-center space-x-2"
            >
              <Download className="w-4 h-4" />
              <span>Download Exceptions CSV</span>
            </button>
          </div>
        </div>
      )}
    </div>
  );
};
export default GstReportsPage;

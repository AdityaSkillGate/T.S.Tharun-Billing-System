import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import { A4InvoiceModal } from '../../components/A4InvoiceModal';
import { WhatsAppShareModal } from '../../components/WhatsAppShareModal';
import { formatReportWhatsAppMessage, OWNER_WHATSAPP_PHONE } from '../../utils/whatsapp';
import {
  FileText,
  Download,
  Calendar,
  Search,
  Building,
  Users,
  RefreshCw,
  Printer,
  MessageCircle
} from 'lucide-react';

interface SalesReportRow {
  saleId: string;
  invoiceNumber: string;
  invoiceDate: string;
  companyName?: string;
  companyGstin?: string;
  branchName: string;
  customerName: string;
  documentType: string;
  subTotal: number;
  discountAmount: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  grandTotal: number;
  paymentMethod: string;
}

interface InventoryValuationRow {
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  categoryName: string;
  brandName: string;
  currentStock: number;
  unitName: string;
  purchaseCost: number;
  sellingPrice: number;
  totalCostValue: number;
  totalRetailValue: number;
  potentialGrossProfit: number;
}

interface HsnSummary {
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

interface GstSummaryReport {
  companyId?: string;
  companyName?: string;
  gstin?: string;
  period: string;
  totalTaxableAmount: number;
  totalCgstAmount: number;
  totalSgstAmount: number;
  totalIgstAmount: number;
  totalTaxCollected: number;
  totalInvoiceAmount: number;
  totalInvoices: number;
  hsnSummaries: HsnSummary[];
}

interface CustomerOutstanding {
  customerId: string;
  code: string;
  name: string;
  phone: string;
  balanceDue: number;
  creditLimit: number;
}

interface SupplierOutstanding {
  supplierId: string;
  code: string;
  name: string;
  phone: string;
  balanceDue: number;
  creditPeriodDays: number;
}

interface OutstandingReport {
  totalReceivableFromCustomers: number;
  totalPayableToSuppliers: number;
  customersDue: CustomerOutstanding[];
  suppliersDue: SupplierOutstanding[];
}

export const ReportsPage: React.FC = () => {
  const { selectedBranchId, user } = useAuth();
  const [reportCompanyId, setReportCompanyId] = useState<string>('');
  const [reportBranchId, setReportBranchId] = useState<string>(selectedBranchId || '');
  const [activeTab, setActiveTab] = useState<'sales' | 'inventory' | 'gst' | 'outstanding'>('sales');

  const availableCompanies = React.useMemo(() => {
    if (!user?.branches) return [];
    const map = new Map<string, { id: string; name: string; gstin: string }>();
    user.branches.forEach((b) => {
      if (b.companyId && !map.has(b.companyId)) {
        map.set(b.companyId, {
          id: b.companyId,
          name: b.companyName || 'Company',
          gstin: b.companyGstin || '',
        });
      }
    });
    return Array.from(map.values());
  }, [user?.branches]);

  const filteredBranches = React.useMemo(() => {
    if (!user?.branches) return [];
    if (!reportCompanyId) return user.branches;
    return user.branches.filter((b) => b.companyId === reportCompanyId);
  }, [user?.branches, reportCompanyId]);

  // Filter state
  const [fromDate, setFromDate] = useState<string>(
    new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString().split('T')[0]
  );
  const [toDate, setToDate] = useState<string>(
    new Date().toISOString().split('T')[0]
  );
  const [search, setSearch] = useState<string>('');
  const [loading, setLoading] = useState<boolean>(false);

  // Data state
  const [salesData, setSalesData] = useState<SalesReportRow[]>([]);
  const [inventoryData, setInventoryData] = useState<InventoryValuationRow[]>([]);
  const [gstData, setGstData] = useState<GstSummaryReport | null>(null);
  const [outstandingData, setOutstandingData] = useState<OutstandingReport | null>(null);

  const salesTable = useTableSort(salesData);
  const inventoryTable = useTableSort(inventoryData);
  const hsnTable = useTableSort(gstData?.hsnSummaries || []);

  // A4 Invoice View Modal State
  const [selectedInvoiceForA4, setSelectedInvoiceForA4] = useState<any | null>(null);
  const [loadingInvoiceId, setLoadingInvoiceId] = useState<string | null>(null);
  const [showReportWhatsAppModal, setShowReportWhatsAppModal] = useState<boolean>(false);

  const buildReportWhatsAppText = () => {
    const scopeCompany =
      availableCompanies.find((c) => c.id === reportCompanyId)?.name || 'All Companies';
    const scopeBranch =
      user?.branches?.find((b) => b.branchId === reportBranchId)?.branchName || 'All Branches';
    const scopeLabel = `${scopeCompany} • ${scopeBranch}`;
    const periodLabel = `${fromDate} to ${toDate}`;

    if (activeTab === 'sales') {
      const totalGross = salesData.reduce((s, r) => s + Number(r.grandTotal || 0), 0);
      const totalTaxable = salesData.reduce((s, r) => s + Number(r.taxableAmount || 0), 0);
      const totalTax = salesData.reduce((s, r) => s + Number(r.totalTaxAmount || 0), 0);
      const topBills = salesData
        .slice(0, 8)
        .map((r) => `• ${r.invoiceNumber}: ${r.customerName} — ₹${Number(r.grandTotal).toFixed(2)}`);
      return formatReportWhatsAppMessage({
        title: 'Sales Register Summary',
        scopeLabel,
        periodLabel,
        highlights: [
          `Total Invoices: *${salesData.length}*`,
          `Taxable Value: ₹${totalTaxable.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
          `Total GST: ₹${totalTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
          `*Total Sales Revenue: ₹${totalGross.toLocaleString('en-IN', { minimumFractionDigits: 2 })}*`,
          ...(topBills.length > 0 ? ['', '*Recent Bills:*', ...topBills] : []),
        ],
      });
    }

    if (activeTab === 'inventory') {
      const totalCost = inventoryData.reduce((s, r) => s + Number(r.totalCostValue || 0), 0);
      const totalRetail = inventoryData.reduce((s, r) => s + Number(r.totalRetailValue || 0), 0);
      const totalUnits = inventoryData.reduce((s, r) => s + Number(r.currentStock || 0), 0);
      return formatReportWhatsAppMessage({
        title: 'Inventory Valuation Summary',
        scopeLabel,
        highlights: [
          `Active SKUs: *${inventoryData.length}*`,
          `Total Stock Units: ${totalUnits.toLocaleString('en-IN')}`,
          `Total Cost Valuation: ₹${totalCost.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
          `*Total Retail Valuation: ₹${totalRetail.toLocaleString('en-IN', { minimumFractionDigits: 2 })}*`,
        ],
      });
    }

    if (activeTab === 'gst' && gstData) {
      return formatReportWhatsAppMessage({
        title: 'GST Summary (GSTR-1)',
        scopeLabel: gstData.companyName ? `${gstData.companyName} (${gstData.gstin || 'Consolidated'})` : scopeLabel,
        periodLabel: gstData.period || periodLabel,
        highlights: [
          `Tax Invoices Filed: *${gstData.totalInvoices}*`,
          `Taxable Value: ₹${gstData.totalTaxableAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
          `CGST Collected: ₹${gstData.totalCgstAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
          `SGST Collected: ₹${gstData.totalSgstAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
          `*Total GST Liability: ₹${gstData.totalTaxCollected.toLocaleString('en-IN', { minimumFractionDigits: 2 })}*`,
        ],
      });
    }

    return formatReportWhatsAppMessage({
      title: 'Receivables & Payables Summary',
      scopeLabel,
      highlights: [
        `*Total Customer Receivables: ₹${(outstandingData?.totalReceivableFromCustomers || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}* (${outstandingData?.customersDue.length || 0} accounts)`,
        `*Total Supplier Payables: ₹${(outstandingData?.totalPayableToSuppliers || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}* (${outstandingData?.suppliersDue.length || 0} accounts)`,
      ],
    });
  };

  const handleViewA4Invoice = async (saleId: string) => {
    setLoadingInvoiceId(saleId);
    try {
      const res = await api.get(`/sales/${saleId}`);
      setSelectedInvoiceForA4(res.data);
    } catch (err) {
      console.error('Failed to load sale details for A4 invoice print', err);
      alert('Failed to load invoice details for A4 print.');
    } finally {
      setLoadingInvoiceId(null);
    }
  };

  const fetchCurrentTabReport = async () => {
    setLoading(true);
    try {
      if (activeTab === 'sales') {
        const params = new URLSearchParams();
        if (reportCompanyId) params.append('companyId', reportCompanyId);
        if (reportBranchId) params.append('branchId', reportBranchId);
        if (fromDate) params.append('fromDate', fromDate);
        if (toDate) params.append('toDate', toDate);
        if (search) params.append('search', search);

        const res = await api.get(`/reports/sales?${params.toString()}`);
        setSalesData(res.data);
      } else if (activeTab === 'inventory') {
        const params = new URLSearchParams();
        if (reportCompanyId) params.append('companyId', reportCompanyId);
        if (reportBranchId) params.append('branchId', reportBranchId);
        const res = await api.get(`/reports/inventory-valuation?${params.toString()}`);
        setInventoryData(res.data);
      } else if (activeTab === 'gst') {
        const params = new URLSearchParams();
        if (reportCompanyId) params.append('companyId', reportCompanyId);
        if (reportBranchId) params.append('branchId', reportBranchId);
        if (fromDate) params.append('fromDate', fromDate);
        if (toDate) params.append('toDate', toDate);

        const res = await api.get(`/reports/gst-summary?${params.toString()}`);
        setGstData(res.data);
      } else if (activeTab === 'outstanding') {
        const res = await api.get('/reports/outstanding');
        setOutstandingData(res.data);
      }
    } catch (err) {
      console.error('Error fetching report data', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchCurrentTabReport();
  }, [activeTab, reportCompanyId, reportBranchId]);

  useEffect(() => {
    setReportBranchId(selectedBranchId || '');
  }, [selectedBranchId]);

  const handleExportSalesCsv = async () => {
    try {
      const params = new URLSearchParams();
      if (reportCompanyId) params.append('companyId', reportCompanyId);
      if (reportBranchId) params.append('branchId', reportBranchId);
      if (fromDate) params.append('fromDate', fromDate);
      if (toDate) params.append('toDate', toDate);
      if (search) params.append('search', search);

      const res = await api.get(`/reports/export/sales-csv?${params.toString()}`, {
        responseType: 'blob'
      });
      const url = window.URL.createObjectURL(new Blob([res.data]));
      const link = document.createElement('a');
      link.href = url;
      link.setAttribute('download', `sales-report-${reportCompanyId || 'all'}-${reportBranchId || 'all'}-${Date.now()}.csv`);
      document.body.appendChild(link);
      link.click();
      link.remove();
    } catch (err) {
      console.error('Failed to export sales CSV', err);
    }
  };

  const handleExportInventoryCsv = async () => {
    try {
      const params = new URLSearchParams();
      if (reportCompanyId) params.append('companyId', reportCompanyId);
      if (reportBranchId) params.append('branchId', reportBranchId);
      const res = await api.get(`/reports/export/inventory-csv?${params.toString()}`, { responseType: 'blob' });
      const blobUrl = window.URL.createObjectURL(new Blob([res.data]));
      const link = document.createElement('a');
      link.href = blobUrl;
      link.setAttribute('download', `inventory-valuation-${reportCompanyId || 'all'}-${reportBranchId || 'all'}-${Date.now()}.csv`);
      document.body.appendChild(link);
      link.click();
      link.remove();
    } catch (err) {
      console.error('Failed to export inventory CSV', err);
    }
  };

  const setPresetDate = (preset: 'today' | 'week' | 'month' | 'all') => {
    const now = new Date();
    const todayStr = now.toISOString().split('T')[0];
    if (preset === 'today') {
      setFromDate(todayStr);
      setToDate(todayStr);
    } else if (preset === 'week') {
      const lastWeek = new Date(now.getTime() - 7 * 24 * 60 * 60 * 1000);
      setFromDate(lastWeek.toISOString().split('T')[0]);
      setToDate(todayStr);
    } else if (preset === 'month') {
      const monthStart = new Date(now.getFullYear(), now.getMonth(), 1);
      setFromDate(monthStart.toISOString().split('T')[0]);
      setToDate(todayStr);
    } else if (preset === 'all') {
      setFromDate('2026-01-01');
      setToDate('2026-12-31');
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
      {/* Header */}
      <div className="bg-white rounded-2xl p-6 shadow-sm border border-slate-200 flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div>
          <div className="flex items-center space-x-3">
            <span className="p-2.5 bg-indigo-50 text-indigo-600 rounded-xl">
              <FileText className="w-6 h-6" />
            </span>
            <div>
              <h1 className="text-2xl font-black text-slate-900 tracking-tight">Reports & Statutory Intelligence</h1>
              <p className="text-slate-500 text-sm">
                Real-time audit logs, GST reconciliation, inventory valuation, and outstandings.
              </p>
            </div>
          </div>
        </div>

        {/* Tab Switcher */}
        <div className="flex items-center bg-slate-100 p-1.5 rounded-xl text-xs font-semibold space-x-1">
          <button
            onClick={() => setActiveTab('sales')}
            className={`px-3 py-2 rounded-lg transition ${
              activeTab === 'sales'
                ? 'bg-white text-indigo-600 shadow-sm'
                : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            Sales Register
          </button>
          <button
            onClick={() => setActiveTab('inventory')}
            className={`px-3 py-2 rounded-lg transition ${
              activeTab === 'inventory'
                ? 'bg-white text-indigo-600 shadow-sm'
                : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            Inventory Valuation
          </button>
          <button
            onClick={() => setActiveTab('gst')}
            className={`px-3 py-2 rounded-lg transition ${
              activeTab === 'gst'
                ? 'bg-white text-indigo-600 shadow-sm'
                : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            GST Summary (GSTR-1)
          </button>
          <button
            onClick={() => setActiveTab('outstanding')}
            className={`px-3 py-2 rounded-lg transition ${
              activeTab === 'outstanding'
                ? 'bg-white text-indigo-600 shadow-sm'
                : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            Outstandings
          </button>
          <button
            type="button"
            onClick={() => setShowReportWhatsAppModal(true)}
            className="ml-2 px-3 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white font-semibold flex items-center space-x-1.5 transition shadow-xs cursor-pointer"
            title="Share current report summary via WhatsApp"
          >
            <MessageCircle className="w-3.5 h-3.5" />
            <span>WhatsApp</span>
          </button>
        </div>
      </div>

      {/* Filter Bar (for Sales, GST & Inventory tabs) */}
      {(activeTab === 'sales' || activeTab === 'gst' || activeTab === 'inventory') && (
        <div className="bg-white rounded-2xl p-4 shadow-sm border border-slate-200 flex flex-wrap items-center justify-between gap-4">
          <div className="flex flex-wrap items-center gap-3">
            {/* Company Selector */}
            {availableCompanies.length > 1 && (
              <div className="flex items-center space-x-1.5 text-xs bg-slate-50 border border-slate-200 rounded-lg px-2.5 py-1">
                <span className="font-bold text-slate-500 uppercase text-[10px]">Entity:</span>
                <select
                  value={reportCompanyId}
                  onChange={(e) => {
                    setReportCompanyId(e.target.value);
                    setReportBranchId('');
                  }}
                  className="bg-transparent font-bold text-slate-900 focus:outline-none cursor-pointer max-w-[210px] truncate"
                >
                  <option value="">🏢 All Companies (Consolidated)</option>
                  {availableCompanies.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name} ({c.gstin || 'No GSTIN'})
                    </option>
                  ))}
                </select>
              </div>
            )}

            {/* Branch Selector */}
            {filteredBranches.length > 0 && (
              <div className="flex items-center space-x-1.5 text-xs bg-slate-50 border border-slate-200 rounded-lg px-2.5 py-1">
                <span className="font-bold text-slate-500 uppercase text-[10px]">Branch:</span>
                <select
                  value={reportBranchId}
                  onChange={(e) => setReportBranchId(e.target.value)}
                  className="bg-transparent font-bold text-slate-900 focus:outline-none cursor-pointer max-w-[190px] truncate"
                >
                  {filteredBranches.length > 1 && (
                    <option value="">🌐 All Branches</option>
                  )}
                  {filteredBranches.map((b) => (
                    <option key={b.branchId} value={b.branchId}>
                      📍 {b.branchName} ({b.branchCode})
                    </option>
                  ))}
                </select>
              </div>
            )}

            <div className="flex items-center space-x-2 text-xs">
              <Calendar className="w-4 h-4 text-slate-400" />
              <span className="font-medium text-slate-600">From:</span>
              <input
                type="date"
                value={fromDate}
                onChange={(e) => setFromDate(e.target.value)}
                className="border border-slate-200 rounded-lg px-2.5 py-1.5 text-xs font-medium focus:ring-2 focus:ring-indigo-500 focus:outline-none"
              />
            </div>
            <div className="flex items-center space-x-2 text-xs">
              <span className="font-medium text-slate-600">To:</span>
              <input
                type="date"
                value={toDate}
                onChange={(e) => setToDate(e.target.value)}
                className="border border-slate-200 rounded-lg px-2.5 py-1.5 text-xs font-medium focus:ring-2 focus:ring-indigo-500 focus:outline-none"
              />
            </div>

            {/* Quick Date Range Chips */}
            <div className="flex items-center space-x-1 text-[11px] font-semibold text-slate-600">
              <button
                type="button"
                onClick={() => setPresetDate('today')}
                className="px-2 py-1 bg-slate-100 hover:bg-slate-200 rounded-md transition"
              >
                Today
              </button>
              <button
                type="button"
                onClick={() => setPresetDate('week')}
                className="px-2 py-1 bg-slate-100 hover:bg-slate-200 rounded-md transition"
              >
                7 Days
              </button>
              <button
                type="button"
                onClick={() => setPresetDate('month')}
                className="px-2 py-1 bg-slate-100 hover:bg-slate-200 rounded-md transition"
              >
                Month
              </button>
              <button
                type="button"
                onClick={() => setPresetDate('all')}
                className="px-2 py-1 bg-slate-100 hover:bg-slate-200 rounded-md transition"
              >
                All Time
              </button>
            </div>

            {activeTab === 'sales' && (
              <div className="relative">
                <Search className="w-3.5 h-3.5 absolute left-3 top-2.5 text-slate-400" />
                <input
                  type="text"
                  placeholder="Invoice # or customer..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="pl-8 pr-3 py-1.5 border border-slate-200 rounded-lg text-xs w-48 focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                />
              </div>
            )}

            <button
              onClick={fetchCurrentTabReport}
              className="bg-indigo-600 hover:bg-indigo-700 text-white px-3 py-1.5 rounded-lg text-xs font-medium flex items-center space-x-1 transition shadow-xs"
            >
              <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
              <span>Apply Filters</span>
            </button>
          </div>

          <div>
            {activeTab === 'sales' && (
              <button
                onClick={handleExportSalesCsv}
                className="bg-emerald-600 hover:bg-emerald-500 text-white px-3.5 py-1.5 rounded-lg text-xs font-semibold flex items-center space-x-1.5 transition shadow-sm"
              >
                <Download className="w-3.5 h-3.5" />
                <span>Export Sales CSV</span>
              </button>
            )}
          </div>
        </div>
      )}

      {/* Inventory Valuation Bar & Branch Switcher */}
      {activeTab === 'inventory' && (
        <div className="bg-white rounded-2xl p-4 shadow-sm border border-slate-200 flex flex-wrap items-center justify-between gap-4">
          <div className="flex items-center space-x-3">
            {user?.branches && user.branches.length > 0 && (
              <div className="flex items-center space-x-1.5 text-xs bg-slate-50 border border-slate-200 rounded-lg px-2.5 py-1">
                <span className="font-bold text-slate-500 uppercase text-[10px]">Branch:</span>
                <select
                  value={reportBranchId}
                  onChange={(e) => setReportBranchId(e.target.value)}
                  className="bg-transparent font-bold text-slate-900 focus:outline-none cursor-pointer"
                >
                  {user.branches.length > 1 && (
                    <option value="">🌐 All Branches (Consolidated)</option>
                  )}
                  {user.branches.map((b) => (
                    <option key={b.branchId} value={b.branchId}>
                      📍 {b.branchName}
                    </option>
                  ))}
                </select>
              </div>
            )}
            <div className="text-xs text-slate-600">
              Valuation computed using weighted variant Purchase Price (Cost) and Selling Price (Retail).
            </div>
          </div>
          <button
            onClick={handleExportInventoryCsv}
            className="bg-emerald-600 hover:bg-emerald-500 text-white px-3.5 py-1.5 rounded-lg text-xs font-semibold flex items-center space-x-1.5 transition shadow-sm"
          >
            <Download className="w-3.5 h-3.5" />
            <span>Export Inventory CSV</span>
          </button>
        </div>
      )}

      {/* Content Area */}
      <div className="bg-white rounded-2xl shadow-sm border border-slate-200 overflow-hidden">
        {loading ? (
          <div className="p-16 flex flex-col items-center justify-center space-y-3">
            <div className="w-8 h-8 border-4 border-indigo-600 border-t-transparent rounded-full animate-spin" />
            <span className="text-xs text-slate-500 font-medium">Loading report records...</span>
          </div>
        ) : activeTab === 'sales' ? (
          /* SALES REGISTER TAB */
          <div>
            {salesData.length === 0 ? (
              <div className="p-12 text-center text-slate-400 text-xs">No sales match current criteria.</div>
            ) : (
              <div className="overflow-x-auto">
                <TableToolbar
                  sort={salesTable.sort}
                  filterText={salesTable.filterText}
                  onFilterTextChange={salesTable.setFilterText}
                  placeholder="Quick filter sales rows..."
                  totalCount={salesData.length}
                  filteredCount={salesTable.processedRows.length}
                  onClear={salesTable.clearSortAndFilter}
                />
                <table className="w-full text-left text-[11px]">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase font-semibold text-[10px]">
                    <tr>
                      <SortableTh label="Invoice #" sortKey="invoiceNumber" sort={salesTable.sort} onSort={salesTable.toggleSort} className="py-2.5 px-2" />
                      <SortableTh label="Date" sortKey="invoiceDate" sort={salesTable.sort} onSort={salesTable.toggleSort} className="py-2.5 px-2" />
                      <SortableTh label="Branch & Entity" sortKey="branchName" sort={salesTable.sort} onSort={salesTable.toggleSort} className="py-2.5 px-2" />
                      <SortableTh label="Customer" sortKey="customerName" sort={salesTable.sort} onSort={salesTable.toggleSort} className="py-2.5 px-2" />
                      <SortableTh label="Type" sortKey="documentType" sort={salesTable.sort} onSort={salesTable.toggleSort} className="py-2.5 px-2" />
                      <SortableTh label="Taxable" sortKey="taxableAmount" sort={salesTable.sort} onSort={salesTable.toggleSort} align="right" className="py-2.5 px-2" />
                      <SortableTh label="Tax" sortKey="totalTaxAmount" sort={salesTable.sort} onSort={salesTable.toggleSort} align="right" className="py-2.5 px-2" />
                      <SortableTh label="Total" sortKey="grandTotal" sort={salesTable.sort} onSort={salesTable.toggleSort} align="right" className="py-2.5 px-2" />
                      <SortableTh label="Mode" sortKey="paymentMethod" sort={salesTable.sort} onSort={salesTable.toggleSort} className="py-2.5 px-2" />
                      <th className="py-2.5 px-2 text-center">Action</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {salesTable.processedRows.map((row) => (
                      <tr key={row.saleId} className="hover:bg-slate-50/80">
                        <td className="py-2.5 px-2 font-mono font-bold text-slate-900 whitespace-nowrap">{row.invoiceNumber}</td>
                        <td className="py-2.5 px-2 text-slate-500 whitespace-nowrap">
                          <div>{new Date(row.invoiceDate).toLocaleDateString('en-IN')}</div>
                          <div className="text-[10px] text-slate-400">{new Date(row.invoiceDate).toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' })}</div>
                        </td>
                        <td className="py-2.5 px-2 max-w-[140px]">
                          <div className="font-semibold text-slate-800 truncate" title={row.branchName}>{row.branchName}</div>
                          <div className="text-[10px] text-slate-400 truncate" title={row.companyName || ''}>{row.companyName || '—'}</div>
                        </td>
                        <td className="py-2.5 px-2 text-slate-800 font-semibold max-w-[120px] truncate" title={row.customerName}>{row.customerName}</td>
                        <td className="py-2.5 px-2 whitespace-nowrap">
                          <span
                            className={`px-1.5 py-0.5 rounded text-[10px] font-semibold ${
                              row.documentType.includes('Tax')
                                ? 'bg-indigo-50 text-indigo-700'
                                : 'bg-slate-100 text-slate-700'
                            }`}
                          >
                            {row.documentType.includes('Tax') ? 'GST Tax' : 'Cash Memo'}
                          </span>
                        </td>
                        <td className="py-2.5 px-2 text-right font-medium text-slate-700 whitespace-nowrap">
                          ₹{row.taxableAmount.toFixed(2)}
                        </td>
                        <td className="py-2.5 px-2 text-right text-slate-500 whitespace-nowrap">
                          ₹{row.totalTaxAmount.toFixed(2)}
                        </td>
                        <td className="py-2.5 px-2 text-right font-extrabold text-slate-900 whitespace-nowrap">
                          ₹{row.grandTotal.toFixed(2)}
                        </td>
                        <td className="py-2.5 px-2 whitespace-nowrap">
                          <span className="px-1.5 py-0.5 rounded text-[10px] bg-slate-100 font-medium text-slate-800">
                            {row.paymentMethod}
                          </span>
                        </td>
                        <td className="py-2.5 px-2 text-center whitespace-nowrap">
                          <button
                            onClick={() => handleViewA4Invoice(row.saleId)}
                            disabled={loadingInvoiceId === row.saleId}
                            className="inline-flex items-center space-x-1 px-2 py-1 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 rounded-lg text-[11px] font-semibold transition shadow-xs cursor-pointer disabled:opacity-50"
                            title="Print A4 Tax Invoice"
                          >
                            <Printer className="w-3 h-3" />
                            <span>{loadingInvoiceId === row.saleId ? '...' : 'A4'}</span>
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ) : activeTab === 'inventory' ? (
          /* INVENTORY VALUATION TAB */
          <div>
            {inventoryData.length === 0 ? (
              <div className="p-12 text-center text-slate-400 text-xs">No inventory items found.</div>
            ) : (
              <div className="overflow-x-auto">
                <TableToolbar
                  sort={inventoryTable.sort}
                  filterText={inventoryTable.filterText}
                  onFilterTextChange={inventoryTable.setFilterText}
                  placeholder="Quick filter inventory valuation..."
                  totalCount={inventoryData.length}
                  filteredCount={inventoryTable.processedRows.length}
                  onClear={inventoryTable.clearSortAndFilter}
                />
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase font-semibold">
                    <tr>
                      <SortableTh label="SKU / Item" sortKey="productName" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} className="py-3 px-4" />
                      <SortableTh label="Category" sortKey="categoryName" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} className="py-3 px-4" />
                      <SortableTh label="Current Stock" sortKey="currentStock" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} align="right" className="py-3 px-4" />
                      <SortableTh label="Cost Price" sortKey="purchaseCost" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} align="right" className="py-3 px-4" />
                      <SortableTh label="Selling Price" sortKey="sellingPrice" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} align="right" className="py-3 px-4" />
                      <SortableTh label="Valuation (Cost)" sortKey="totalCostValue" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} align="right" className="py-3 px-4" />
                      <SortableTh label="Valuation (Retail)" sortKey="totalRetailValue" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} align="right" className="py-3 px-4" />
                      <SortableTh label="Unrealized Margin" sortKey="potentialGrossProfit" sort={inventoryTable.sort} onSort={inventoryTable.toggleSort} align="right" className="py-3 px-4" />
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {inventoryTable.processedRows.map((row) => (
                      <tr key={row.productVariantId} className="hover:bg-slate-50/80">
                        <td className="py-3 px-4">
                          <div className="font-bold text-slate-900">{row.productName}</div>
                          <div className="text-[11px] text-slate-400 font-mono">
                            {row.sku} · {row.variantName}
                          </div>
                        </td>
                        <td className="py-3 px-4 text-slate-600">{row.categoryName}</td>
                        <td className="py-3 px-4 text-right font-bold text-slate-900">
                          {row.currentStock} {row.unitName}
                        </td>
                        <td className="py-3 px-4 text-right text-slate-600">₹{row.purchaseCost.toFixed(2)}</td>
                        <td className="py-3 px-4 text-right font-medium text-slate-900">
                          ₹{row.sellingPrice.toFixed(2)}
                        </td>
                        <td className="py-3 px-4 text-right font-semibold text-slate-900">
                          ₹{row.totalCostValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="py-3 px-4 text-right font-bold text-indigo-600">
                          ₹{row.totalRetailValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="py-3 px-4 text-right font-bold text-emerald-600">
                          ₹{row.potentialGrossProfit.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        ) : activeTab === 'gst' ? (
          /* GST SUMMARY TAB */
          <div className="p-6 space-y-6">
            {gstData && (
              <>
                {/* Statutory Entity Header Banner */}
                <div className="bg-gradient-to-r from-indigo-50 to-blue-50 border border-indigo-200 rounded-2xl p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 shadow-xs">
                  <div>
                    <div className="text-[10px] font-bold uppercase tracking-wider text-indigo-600">Statutory Tax Entity</div>
                    <div className="text-base font-extrabold text-slate-900 mt-0.5">{gstData.companyName || 'Consolidated Summary'}</div>
                    <div className="text-xs text-slate-500 mt-0.5">Returns Period: <span className="font-semibold text-slate-700">{gstData.period}</span></div>
                  </div>
                  <div className="sm:text-right">
                    <div className="text-[10px] uppercase font-bold text-slate-500">GSTIN Registration</div>
                    <div className="text-sm font-extrabold font-mono text-indigo-700">{gstData.gstin || 'Multiple GSTINs'}</div>
                    <div className="text-[11px] text-slate-500 mt-0.5">Invoices Filed: <span className="font-bold text-slate-800">{gstData.totalInvoices}</span></div>
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                  <div className="p-4 bg-slate-50 rounded-xl border border-slate-200">
                    <span className="text-xs text-slate-500 font-medium">Total Taxable Value</span>
                    <div className="text-xl font-bold text-slate-900 mt-1">
                      ₹{gstData.totalTaxableAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div className="p-4 bg-slate-50 rounded-xl border border-slate-200">
                    <span className="text-xs text-slate-500 font-medium">Total CGST Collected</span>
                    <div className="text-xl font-bold text-indigo-600 mt-1">
                      ₹{gstData.totalCgstAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div className="p-4 bg-slate-50 rounded-xl border border-slate-200">
                    <span className="text-xs text-slate-500 font-medium">Total SGST Collected</span>
                    <div className="text-xl font-bold text-indigo-600 mt-1">
                      ₹{gstData.totalSgstAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div className="p-4 bg-emerald-50 rounded-xl border border-emerald-200">
                    <span className="text-xs text-emerald-700 font-medium">Total GST Liability</span>
                    <div className="text-xl font-extrabold text-emerald-700 mt-1">
                      ₹{gstData.totalTaxCollected.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                </div>

                <div>
                  <h3 className="text-sm font-bold text-slate-900 mb-3">HSN / SAC Wise Statutory Summary</h3>
                  {gstData.hsnSummaries.length === 0 ? (
                    <div className="text-xs text-slate-400 py-6 text-center">No GST invoices in selected period.</div>
                  ) : (
                    <>
                    <TableToolbar
                      sort={hsnTable.sort}
                      filterText={hsnTable.filterText}
                      onFilterTextChange={hsnTable.setFilterText}
                      placeholder="Quick filter HSN code..."
                      totalCount={gstData.hsnSummaries.length}
                      filteredCount={hsnTable.processedRows.length}
                      onClear={hsnTable.clearSortAndFilter}
                    />
                    <table className="w-full text-left text-xs border border-slate-200 rounded-xl overflow-hidden">
                      <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase font-semibold">
                        <tr>
                          <SortableTh label="HSN Code" sortKey="hsnCode" sort={hsnTable.sort} onSort={hsnTable.toggleSort} className="py-2.5 px-4" />
                          <SortableTh label="Description" sortKey="description" sort={hsnTable.sort} onSort={hsnTable.toggleSort} className="py-2.5 px-4" />
                          <SortableTh label="Qty" sortKey="quantity" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                          <SortableTh label="Taxable Value" sortKey="taxableAmount" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                          <SortableTh label="Rate %" sortKey="ratePercentage" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                          <SortableTh label="CGST" sortKey="cgstAmount" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                          <SortableTh label="SGST" sortKey="sgstAmount" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                          <SortableTh label="IGST" sortKey="igstAmount" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                          <SortableTh label="Total Tax" sortKey="totalTax" sort={hsnTable.sort} onSort={hsnTable.toggleSort} align="right" className="py-2.5 px-4" />
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {hsnTable.processedRows.map((hsn) => (
                          <tr key={hsn.hsnCode} className="hover:bg-slate-50/80">
                            <td className="py-2.5 px-4 font-mono font-bold text-slate-900">{hsn.hsnCode}</td>
                            <td className="py-2.5 px-4 text-slate-600">{hsn.description}</td>
                            <td className="py-2.5 px-4 text-right font-medium text-slate-700">{hsn.quantity}</td>
                            <td className="py-2.5 px-4 text-right font-semibold text-slate-900">
                              ₹{hsn.taxableAmount.toFixed(2)}
                            </td>
                            <td className="py-2.5 px-4 text-right text-slate-500">{hsn.ratePercentage}%</td>
                            <td className="py-2.5 px-4 text-right text-slate-700">₹{hsn.cgstAmount.toFixed(2)}</td>
                            <td className="py-2.5 px-4 text-right text-slate-700">₹{hsn.sgstAmount.toFixed(2)}</td>
                            <td className="py-2.5 px-4 text-right text-slate-700">₹{hsn.igstAmount.toFixed(2)}</td>
                            <td className="py-2.5 px-4 text-right font-bold text-indigo-700">
                              ₹{hsn.totalTax.toFixed(2)}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                    </>
                  )}
                </div>
              </>
            )}
          </div>
        ) : (
          /* OUTSTANDING BALANCES TAB */
          <div className="p-6 space-y-6">
            {outstandingData && (
              <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
                {/* Customers Due */}
                <div className="border border-slate-200 rounded-xl p-5 space-y-4">
                  <div className="flex items-center justify-between pb-3 border-b border-slate-100">
                    <div className="flex items-center space-x-2">
                      <Users className="w-5 h-5 text-indigo-600" />
                      <h3 className="font-bold text-slate-900">Customer Receivables</h3>
                    </div>
                    <span className="font-extrabold text-indigo-700 text-sm">
                      Total: ₹{outstandingData.totalReceivableFromCustomers.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </span>
                  </div>

                  {outstandingData.customersDue.length === 0 ? (
                    <div className="text-xs text-slate-400 py-6 text-center">Zero customer credit outstandings.</div>
                  ) : (
                    <div className="divide-y divide-slate-100">
                      {outstandingData.customersDue.map((c) => (
                        <div key={c.customerId} className="py-2.5 flex items-center justify-between text-xs">
                          <div>
                            <div className="font-bold text-slate-900">{c.name}</div>
                            <div className="text-slate-400 font-mono">{c.phone || 'No phone'}</div>
                          </div>
                          <div className="text-right">
                            <div className="font-extrabold text-indigo-700">
                              ₹{c.balanceDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                            </div>
                            <div className="text-[11px] text-slate-400">Limit: ₹{c.creditLimit}</div>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>

                {/* Suppliers Due */}
                <div className="border border-slate-200 rounded-xl p-5 space-y-4">
                  <div className="flex items-center justify-between pb-3 border-b border-slate-100">
                    <div className="flex items-center space-x-2">
                      <Building className="w-5 h-5 text-rose-600" />
                      <h3 className="font-bold text-slate-900">Supplier Payables</h3>
                    </div>
                    <span className="font-extrabold text-rose-600 text-sm">
                      Total: ₹{outstandingData.totalPayableToSuppliers.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </span>
                  </div>

                  {outstandingData.suppliersDue.length === 0 ? (
                    <div className="text-xs text-slate-400 py-6 text-center">Zero supplier pending payables.</div>
                  ) : (
                    <div className="divide-y divide-slate-100">
                      {outstandingData.suppliersDue.map((s) => (
                        <div key={s.supplierId} className="py-2.5 flex items-center justify-between text-xs">
                          <div>
                            <div className="font-bold text-slate-900">{s.name}</div>
                            <div className="text-slate-400 font-mono">{s.code} · {s.phone}</div>
                          </div>
                          <div className="text-right">
                            <div className="font-extrabold text-rose-600">
                              ₹{s.balanceDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                            </div>
                            <div className="text-[11px] text-slate-400">Period: {s.creditPeriodDays} days</div>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              </div>
            )}
          </div>
        )}
      </div>

      {/* A4 Tax Invoice Preview & Print Modal */}
      {selectedInvoiceForA4 && (
        <A4InvoiceModal
          invoice={selectedInvoiceForA4}
          onClose={() => setSelectedInvoiceForA4(null)}
        />
      )}

      {showReportWhatsAppModal && (
        <WhatsAppShareModal
          isOpen={showReportWhatsAppModal}
          onClose={() => setShowReportWhatsAppModal(false)}
          title={`Share ${activeTab.toUpperCase()} Report on WhatsApp`}
          customerLabel="Proprietor / Branch Manager"
          defaultPhone={OWNER_WHATSAPP_PHONE}
          initialMessage={buildReportWhatsAppText()}
        />
      )}
    </div>
  );
};

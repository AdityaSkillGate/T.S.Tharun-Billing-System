import React, { useCallback, useEffect, useState } from 'react';
import api from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { WhatsAppShareModal } from '../../components/WhatsAppShareModal';
import { formatReportWhatsAppMessage, OWNER_WHATSAPP_PHONE } from '../../utils/whatsapp';
import {
  BarChart3,
  Download,
  FileSpreadsheet,
  Clock,
  CheckCircle2,
  Users,
  Building2,
  ListChecks,
  FileText,
  MessageCircle,
} from 'lucide-react';
import {
  EstimateReportsDto,
  formatDateShort,
  formatInr,
  getEstimateStatusBadge,
} from '../../utils/estimates';

type ReportTab =
  | 'register'
  | 'customer'
  | 'branch'
  | 'status'
  | 'conversion'
  | 'pending'
  | 'expiring';

export const EstimateReportsPage: React.FC = () => {
  const { user, selectedBranchId } = useAuth();
  const [branchFilter, setBranchFilter] = useState<string>(selectedBranchId || '');
  const [fromDate, setFromDate] = useState<string>('');
  const [toDate, setToDate] = useState<string>('');
  const [expiringDays, setExpiringDays] = useState<number>(7);
  const [activeTab, setActiveTab] = useState<ReportTab>('register');
  const [reports, setReports] = useState<EstimateReportsDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showWhatsAppModal, setShowWhatsAppModal] = useState(false);

  const loadReports = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await api.get<EstimateReportsDto>('/estimates/reports', {
        params: {
          branchId: branchFilter || undefined,
          fromDate: fromDate ? new Date(fromDate).toISOString() : undefined,
          toDate: toDate ? new Date(`${toDate}T23:59:59`).toISOString() : undefined,
          expiringWithinDays: expiringDays,
        },
      });
      setReports(res.data);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to load estimate reports.');
    } finally {
      setLoading(false);
    }
  }, [branchFilter, fromDate, toDate, expiringDays]);

  useEffect(() => {
    loadReports();
  }, [loadReports]);

  const handleExport = async (format: 'csv' | 'xlsx') => {
    setExporting(true);
    try {
      const res = await api.get('/estimates/reports/export', {
        params: {
          branchId: branchFilter || undefined,
          fromDate: fromDate ? new Date(fromDate).toISOString() : undefined,
          toDate: toDate ? new Date(`${toDate}T23:59:59`).toISOString() : undefined,
          format,
        },
        responseType: 'blob',
      });
      const blob = new Blob([res.data], {
        type:
          format === 'csv'
            ? 'text/csv;charset=utf-8'
            : 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
      });
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `estimate-report-${new Date().toISOString().slice(0, 10)}.${format}`;
      document.body.appendChild(link);
      link.click();
      link.remove();
      URL.revokeObjectURL(url);
    } catch (err: any) {
      setError(err?.response?.data?.message || `Failed to export ${format.toUpperCase()} report.`);
    } finally {
      setExporting(false);
    }
  };

  const tabs: Array<{ id: ReportTab; label: string; icon: React.ComponentType<any>; count?: number }> = [
    { id: 'register', label: 'Estimate Register', icon: FileText, count: reports?.register.length },
    { id: 'customer', label: 'Customer-wise', icon: Users, count: reports?.byCustomer.length },
    { id: 'branch', label: 'Branch-wise', icon: Building2, count: reports?.byBranch.length },
    { id: 'status', label: 'Status Summary', icon: ListChecks, count: reports?.byStatus.length },
    { id: 'conversion', label: 'Estimate vs Invoice', icon: CheckCircle2, count: reports?.conversionReport.length },
    { id: 'pending', label: 'Pending Follow-Up', icon: BarChart3, count: reports?.pendingFollowUp.length },
    { id: 'expiring', label: `Expiring (${expiringDays}d)`, icon: Clock, count: reports?.expiringEstimates.length },
  ];

  return (
    <div className="p-6 max-w-[1600px] mx-auto space-y-5">
      {/* Header */}
      <div className="bg-white p-5 rounded-2xl border border-slate-200 shadow-sm flex flex-col md:flex-row md:items-center md:justify-between gap-4">
        <div>
          <h1 className="text-xl font-black text-slate-900">Estimate & Quotation Analytics</h1>
          <p className="text-xs text-slate-600 mt-0.5">
            Track quotation conversion rates, branch pipelines, customer follow-ups, and expiring quotes without affecting GST or financial books.
          </p>
        </div>
        <div className="flex items-center space-x-2">
          <button
            type="button"
            onClick={() => setShowWhatsAppModal(true)}
            className="px-3.5 py-2 rounded-xl bg-emerald-50 border border-emerald-200 hover:bg-emerald-100 text-emerald-800 text-xs font-bold flex items-center space-x-1.5 cursor-pointer"
          >
            <MessageCircle className="w-4 h-4 text-emerald-600" />
            <span>Share WhatsApp</span>
          </button>
          <button
            onClick={() => handleExport('csv')}
            disabled={exporting}
            className="px-3.5 py-2 rounded-xl border border-slate-300 bg-white hover:bg-slate-50 text-slate-800 text-xs font-bold flex items-center space-x-1.5"
          >
            <Download className="w-4 h-4 text-slate-600" />
            <span>Export CSV</span>
          </button>
          <button
            onClick={() => handleExport('xlsx')}
            disabled={exporting}
            className="px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold flex items-center space-x-1.5 shadow-sm"
          >
            <FileSpreadsheet className="w-4 h-4" />
            <span>Export Excel (.xlsx)</span>
          </button>
        </div>
      </div>

      {/* Filters */}
      <div className="bg-white p-4 rounded-2xl border border-slate-200 shadow-sm grid grid-cols-1 md:grid-cols-4 gap-3">
        <div>
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Branch</label>
          <select
            value={branchFilter}
            onChange={(e) => setBranchFilter(e.target.value)}
            className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg bg-white"
          >
            <option value="">All Authorized Branches</option>
            {user?.branches?.map((b) => (
              <option key={b.branchId} value={b.branchId}>
                {b.branchCode} — {b.companyName}
              </option>
            ))}
          </select>
        </div>
        <div>
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">From Date</label>
          <input
            type="date"
            value={fromDate}
            onChange={(e) => setFromDate(e.target.value)}
            className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg"
          />
        </div>
        <div>
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">To Date</label>
          <input
            type="date"
            value={toDate}
            onChange={(e) => setToDate(e.target.value)}
            className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg"
          />
        </div>
        <div>
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Expiring Window</label>
          <select
            value={expiringDays}
            onChange={(e) => setExpiringDays(Number(e.target.value))}
            className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg bg-white"
          >
            <option value={7}>Next 7 Days</option>
            <option value={15}>Next 15 Days</option>
            <option value={30}>Next 30 Days</option>
          </select>
        </div>
      </div>

      {error && (
        <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-semibold">
          {error}
        </div>
      )}

      {/* Report Tabs */}
      <div className="flex flex-wrap gap-2">
        {tabs.map((tab) => {
          const Icon = tab.icon;
          const isActive = activeTab === tab.id;
          return (
            <button
              key={tab.id}
              onClick={() => setActiveTab(tab.id)}
              className={`px-3.5 py-2 rounded-xl text-xs font-bold flex items-center space-x-2 border transition ${
                isActive
                  ? 'bg-indigo-600 text-white border-indigo-600 shadow-sm'
                  : 'bg-white text-slate-700 border-slate-200 hover:bg-slate-50'
              }`}
            >
              <Icon className="w-3.5 h-3.5" />
              <span>{tab.label}</span>
              {typeof tab.count === 'number' && (
                <span
                  className={`px-1.5 py-0.5 rounded-full text-[10px] ${
                    isActive ? 'bg-indigo-500 text-white' : 'bg-slate-100 text-slate-600'
                  }`}
                >
                  {tab.count}
                </span>
              )}
            </button>
          );
        })}
      </div>

      {/* Report Content Table */}
      <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
        {loading ? (
          <div className="py-12 text-center text-xs text-slate-500">Generating report data...</div>
        ) : !reports ? null : activeTab === 'register' || activeTab === 'pending' || activeTab === 'expiring' ? (
          <div className="overflow-x-auto">
            <table className="w-full text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase text-[10px]">
                <tr>
                  <th className="py-3 px-4 text-left">Estimate #</th>
                  <th className="py-3 px-4 text-left">Date</th>
                  <th className="py-3 px-4 text-left">Valid Until</th>
                  <th className="py-3 px-4 text-left">Branch</th>
                  <th className="py-3 px-4 text-left">Customer</th>
                  <th className="py-3 px-4 text-right">Taxable</th>
                  <th className="py-3 px-4 text-right">GST</th>
                  <th className="py-3 px-4 text-right">Quoted Total</th>
                  <th className="py-3 px-4 text-center">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {(activeTab === 'register'
                  ? reports.register
                  : activeTab === 'pending'
                    ? reports.pendingFollowUp
                    : reports.expiringEstimates
                ).map((row) => {
                  const badge = getEstimateStatusBadge(row.status, row.isExpired);
                  return (
                    <tr key={row.id}>
                      <td className="py-2.5 px-4 font-mono font-bold text-slate-900">{row.estimateNumber}</td>
                      <td className="py-2.5 px-4">{formatDateShort(row.estimateDate)}</td>
                      <td className="py-2.5 px-4">{formatDateShort(row.validUntil)}</td>
                      <td className="py-2.5 px-4">{row.branchCode || row.branchName}</td>
                      <td className="py-2.5 px-4 font-semibold">{row.customerName}</td>
                      <td className="py-2.5 px-4 text-right">{formatInr(row.taxableAmount)}</td>
                      <td className="py-2.5 px-4 text-right">{formatInr(row.totalTaxAmount)}</td>
                      <td className="py-2.5 px-4 text-right font-bold">{formatInr(row.grandTotal)}</td>
                      <td className="py-2.5 px-4 text-center">
                        <span className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${badge.className}`}>
                          {badge.label}
                        </span>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        ) : activeTab === 'customer' ? (
          <table className="w-full text-xs">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase text-[10px]">
              <tr>
                <th className="py-3 px-4 text-left">Customer</th>
                <th className="py-3 px-4 text-left">GSTIN</th>
                <th className="py-3 px-4 text-right">Estimates</th>
                <th className="py-3 px-4 text-right">Accepted</th>
                <th className="py-3 px-4 text-right">Converted</th>
                <th className="py-3 px-4 text-right">Total Quoted</th>
                <th className="py-3 px-4 text-right">Converted Value</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {reports.byCustomer.map((c, idx) => (
                <tr key={idx}>
                  <td className="py-2.5 px-4 font-bold text-slate-900">{c.customerName}</td>
                  <td className="py-2.5 px-4 font-mono text-slate-600">{c.customerGstin || 'Unregistered'}</td>
                  <td className="py-2.5 px-4 text-right">{c.estimateCount}</td>
                  <td className="py-2.5 px-4 text-right">{c.acceptedCount}</td>
                  <td className="py-2.5 px-4 text-right font-bold text-indigo-700">{c.convertedCount}</td>
                  <td className="py-2.5 px-4 text-right font-semibold">{formatInr(c.totalValue)}</td>
                  <td className="py-2.5 px-4 text-right font-bold text-emerald-700">{formatInr(c.convertedValue)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : activeTab === 'branch' ? (
          <table className="w-full text-xs">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase text-[10px]">
              <tr>
                <th className="py-3 px-4 text-left">Company</th>
                <th className="py-3 px-4 text-left">Branch</th>
                <th className="py-3 px-4 text-right">Estimates</th>
                <th className="py-3 px-4 text-right">Converted</th>
                <th className="py-3 px-4 text-right">Total Quoted</th>
                <th className="py-3 px-4 text-right">Converted Value</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {reports.byBranch.map((b) => (
                <tr key={b.branchId}>
                  <td className="py-2.5 px-4 font-semibold text-slate-800">{b.companyName}</td>
                  <td className="py-2.5 px-4 font-bold text-slate-900">
                    {b.branchCode} — {b.branchName}
                  </td>
                  <td className="py-2.5 px-4 text-right">{b.estimateCount}</td>
                  <td className="py-2.5 px-4 text-right font-bold text-indigo-700">{b.convertedCount}</td>
                  <td className="py-2.5 px-4 text-right font-semibold">{formatInr(b.totalValue)}</td>
                  <td className="py-2.5 px-4 text-right font-bold text-emerald-700">{formatInr(b.convertedValue)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : activeTab === 'status' ? (
          <table className="w-full text-xs">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase text-[10px]">
              <tr>
                <th className="py-3 px-4 text-left">Status</th>
                <th className="py-3 px-4 text-right">Count</th>
                <th className="py-3 px-4 text-right">Total Quoted Value</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {reports.byStatus.map((s) => (
                <tr key={s.status}>
                  <td className="py-2.5 px-4 font-bold text-slate-900">{s.statusName}</td>
                  <td className="py-2.5 px-4 text-right font-semibold">{s.count}</td>
                  <td className="py-2.5 px-4 text-right font-bold">{formatInr(s.totalValue)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <table className="w-full text-xs">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase text-[10px]">
              <tr>
                <th className="py-3 px-4 text-left">Estimate #</th>
                <th className="py-3 px-4 text-left">Date</th>
                <th className="py-3 px-4 text-left">Branch</th>
                <th className="py-3 px-4 text-left">Customer</th>
                <th className="py-3 px-4 text-right">Estimate Total</th>
                <th className="py-3 px-4 text-left">Converted Invoice #</th>
                <th className="py-3 px-4 text-left">Converted At</th>
                <th className="py-3 px-4 text-right">Invoice Total</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {reports.conversionReport.map((c) => (
                <tr key={c.estimateId}>
                  <td className="py-2.5 px-4 font-mono font-bold text-slate-900">{c.estimateNumber}</td>
                  <td className="py-2.5 px-4">{formatDateShort(c.estimateDate)}</td>
                  <td className="py-2.5 px-4">{c.branchName}</td>
                  <td className="py-2.5 px-4 font-semibold">{c.customerName}</td>
                  <td className="py-2.5 px-4 text-right">{formatInr(c.estimateTotal)}</td>
                  <td className="py-2.5 px-4 font-mono font-bold text-indigo-700">{c.convertedInvoiceNumber}</td>
                  <td className="py-2.5 px-4">{formatDateShort(c.convertedAt)}</td>
                  <td className="py-2.5 px-4 text-right font-black text-emerald-700">
                    {formatInr(c.invoiceGrandTotal)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
      {showWhatsAppModal && (
        <WhatsAppShareModal
          isOpen={showWhatsAppModal}
          onClose={() => setShowWhatsAppModal(false)}
          title="Share Estimate Report on WhatsApp"
          customerLabel="Proprietor / Sales Manager"
          defaultPhone={OWNER_WHATSAPP_PHONE}
          initialMessage={formatReportWhatsAppMessage({
            title: 'Estimate / Quotation Summary Report',
            scopeLabel: user?.branches?.find((b) => b.branchId === branchFilter)?.branchName || 'All Authorized Branches',
            periodLabel: fromDate || toDate ? `${fromDate || '...'} to ${toDate || '...'}` : 'All Dates',
            highlights: reports
              ? [
                  `Total Estimates: *${reports.summary.totalEstimates}*`,
                  `Pending (Draft/Sent): ${reports.summary.draftCount + reports.summary.sentCount}`,
                  `Accepted: ${reports.summary.acceptedCount} | Converted: *${reports.summary.convertedCount}*`,
                  `*Total Quoted Value: ${formatInr(reports.summary.totalEstimateValue)}*`,
                ]
              : ['Estimate report summary'],
          })}
        />
      )}
    </div>
  );
};

export default EstimateReportsPage;

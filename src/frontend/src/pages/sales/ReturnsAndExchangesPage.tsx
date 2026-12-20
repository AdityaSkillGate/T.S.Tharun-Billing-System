import React, { useState, useEffect, useMemo } from 'react';
import {
  RotateCcw,
  ArrowLeftRight,
  Search,
  Printer,
  RefreshCw,
  FileText,
  Banknote,
  Plus,
} from 'lucide-react';
import api from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import { ReturnExchangeModal } from '../../components/ReturnExchangeModal';
import { ReturnExchangeBillModal } from '../../components/ReturnExchangeBillModal';
import { A4InvoiceModal } from '../../components/A4InvoiceModal';
import { SalesReturnDto, formatPaymentMethodLabel } from '../../utils/returns';

export const ReturnsAndExchangesPage: React.FC = () => {
  const { user, selectedBranchId, selectedBranch } = useAuth();
  const [returnsList, setReturnsList] = useState<SalesReturnDto[]>([]);
  const [loading, setLoading] = useState<boolean>(false);
  const returnsTable = useTableSort(returnsList);

  // Filters
  const [searchQuery, setSearchQuery] = useState<string>('');
  const [settlementFilter, setSettlementFilter] = useState<string>('ALL');
  const [branchFilter, setBranchFilter] = useState<string>(selectedBranchId || '');

  // Modals
  const [showProcessModal, setShowProcessModal] = useState<boolean>(false);
  const [activeReturnBill, setActiveReturnBill] = useState<SalesReturnDto | null>(null);
  const [activeInvoiceModal, setActiveInvoiceModal] = useState<any | null>(null);

  useEffect(() => {
    setBranchFilter(selectedBranchId || '');
  }, [selectedBranchId]);

  const loadReturns = async () => {
    setLoading(true);
    try {
      const params: Record<string, any> = {};
      if (selectedBranch?.companyId) params.companyId = selectedBranch.companyId;
      if (branchFilter) params.branchId = branchFilter;
      if (settlementFilter !== 'ALL') params.settlementType = Number(settlementFilter);
      if (searchQuery.trim()) params.search = searchQuery.trim();

      const res = await api.get('/sales/returns', { params });
      setReturnsList(res.data || []);
    } catch (err) {
      console.error('Failed to load sales returns', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    const timer = setTimeout(() => {
      loadReturns();
    }, 200);
    return () => clearTimeout(timer);
  }, [selectedBranch?.companyId, branchFilter, settlementFilter, searchQuery]);

  const handleViewReturnBill = async (ret: SalesReturnDto) => {
    try {
      const res = await api.get(`/sales/returns/${ret.id}`);
      setActiveReturnBill(res.data);
    } catch (err) {
      setActiveReturnBill(ret);
    }
  };

  const handleViewSaleById = async (saleId: string) => {
    try {
      const res = await api.get(`/sales/${saleId}`);
      setActiveInvoiceModal(res.data);
    } catch (err) {
      console.error('Failed to load invoice', err);
    }
  };

  const summary = useMemo(() => {
    const totalBills = returnsList.length;
    const exchangesCount = returnsList.filter((r) => r.settlementType === 2).length;
    const totalReturnedValue = returnsList.reduce((sum, r) => sum + Number(r.refundAmount || 0), 0);
    const totalExchangeSales = returnsList.reduce((sum, r) => sum + Number(r.exchangeAmount || 0), 0);
    return { totalBills, exchangesCount, totalReturnedValue, totalExchangeSales };
  }, [returnsList]);

  return (
    <div className="p-5 sm:p-6 space-y-5 max-w-[1600px] mx-auto">
      {/* Header Banner */}
      <div className="bg-slate-900 text-white rounded-2xl p-5 flex flex-wrap items-center justify-between gap-4 shadow-md">
        <div className="flex items-center space-x-3.5">
          <div className="p-3 bg-rose-500/20 rounded-xl border border-rose-400/30">
            <RotateCcw className="w-6 h-6 text-rose-300" />
          </div>
          <div>
            <h1 className="text-lg font-extrabold tracking-tight">
              Sales Returns, Credit Notes &amp; Product Exchanges
            </h1>
            <p className="text-xs text-slate-300">
              Lookup customer bill by Invoice No, Phone, or Name · Strike out returned items · Auto-restock inventory · Refund or Exchange
            </p>
          </div>
        </div>

        <button
          onClick={() => setShowProcessModal(true)}
          className="px-4 py-2.5 bg-indigo-600 hover:bg-indigo-500 text-white font-bold rounded-xl text-xs flex items-center space-x-2 shadow-lg cursor-pointer"
        >
          <Plus className="w-4 h-4" />
          <span>New Return / Exchange</span>
        </button>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-slate-500 font-bold uppercase">
            <span>Return &amp; Exchange Bills</span>
            <RotateCcw className="w-4 h-4 text-rose-500" />
          </div>
          <div className="mt-2 text-2xl font-black text-slate-900">{summary.totalBills}</div>
          <div className="text-[11px] text-slate-500 mt-0.5">Stored return records in scope</div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-slate-500 font-bold uppercase">
            <span>Total Returned Value</span>
            <Banknote className="w-4 h-4 text-rose-600" />
          </div>
          <div className="mt-2 text-2xl font-black font-mono text-rose-700">
            ₹{summary.totalReturnedValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">Total goods credited back to inventory</div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-slate-500 font-bold uppercase">
            <span>Product Exchanges</span>
            <ArrowLeftRight className="w-4 h-4 text-indigo-600" />
          </div>
          <div className="mt-2 text-2xl font-black text-indigo-700">{summary.exchangesCount}</div>
          <div className="text-[11px] text-slate-500 mt-0.5">Returns settled with replacement items</div>
        </div>

        <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-slate-500 font-bold uppercase">
            <span>Replacement Sales Value</span>
            <FileText className="w-4 h-4 text-emerald-600" />
          </div>
          <div className="mt-2 text-2xl font-black font-mono text-emerald-700">
            ₹{summary.totalExchangeSales.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">Total exchange replacement invoices issued</div>
        </div>
      </div>

      {/* Filters & Search */}
      <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-2xs flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[260px]">
          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search by Return #, Original Bill #, Exchange Inv #, Customer Name, or Phone..."
            className="w-full pl-9 pr-3 py-2 bg-slate-50 border border-slate-300 rounded-xl text-xs focus:ring-2 focus:ring-indigo-500 focus:bg-white focus:outline-none"
          />
        </div>

        <select
          value={branchFilter}
          onChange={(e) => setBranchFilter(e.target.value)}
          className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-xl text-xs font-semibold text-slate-700"
        >
          <option value="">All Authorized Branches</option>
          {(user?.branches || []).map((b) => (
            <option key={b.branchId} value={b.branchId}>
              {b.branchName} ({b.branchCode})
            </option>
          ))}
        </select>

        <select
          value={settlementFilter}
          onChange={(e) => setSettlementFilter(e.target.value)}
          className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-xl text-xs font-semibold text-slate-700"
        >
          <option value="ALL">All Types (Refund &amp; Exchange)</option>
          <option value="1">Direct Refund Only</option>
          <option value="2">Product Exchange Only</option>
        </select>

        <button
          onClick={loadReturns}
          className="px-3 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-xl text-xs font-bold flex items-center space-x-1.5 cursor-pointer"
        >
          <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
          <span>Refresh</span>
        </button>
      </div>

      {/* Stored Return & Exchange Bills Table */}
      <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-x-auto">
        <TableToolbar
          sort={returnsTable.sort}
          filterText={returnsTable.filterText}
          onFilterTextChange={returnsTable.setFilterText}
          placeholder="Quick filter returns..."
          totalCount={returnsList.length}
          filteredCount={returnsTable.processedRows.length}
          hasExtraFilters={Boolean(searchQuery || settlementFilter !== 'ALL')}
          extraClear={() => {
            setSearchQuery('');
            setSettlementFilter('ALL');
          }}
          onClear={returnsTable.clearSortAndFilter}
        />
        <table className="w-full text-left text-xs text-slate-700">
          <thead className="bg-slate-100 text-slate-700 uppercase text-[10px] font-extrabold tracking-wider border-b border-slate-200">
            <tr>
              <SortableTh label="Return Bill #" sortKey="returnNumber" sort={returnsTable.sort} onSort={returnsTable.toggleSort} className="py-3 px-4" />
              <SortableTh label="Original Bill #" sortKey="originalInvoiceNumber" sort={returnsTable.sort} onSort={returnsTable.toggleSort} className="py-3 px-4" />
              <SortableTh label="Customer" sortKey="customerName" sort={returnsTable.sort} onSort={returnsTable.toggleSort} className="py-3 px-4" />
              <SortableTh label="Mode" sortKey="settlementTypeName" sort={returnsTable.sort} onSort={returnsTable.toggleSort} className="py-3 px-4" />
              <th className="py-3 px-4">Struck-Out Returned Items</th>
              <SortableTh label="Return Val" sortKey="totalReturnAmount" sort={returnsTable.sort} onSort={returnsTable.toggleSort} align="right" className="py-3 px-4" />
              <SortableTh label="Exchange Val" sortKey="totalExchangeAmount" sort={returnsTable.sort} onSort={returnsTable.toggleSort} align="right" className="py-3 px-4" />
              <th className="py-3 px-4">Payment Type &amp; Details</th>
              <th className="py-3 px-4 text-right">Actions</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {loading && returnsList.length === 0 ? (
              <tr>
                <td colSpan={9} className="py-12 text-center text-slate-400">
                  Loading return &amp; exchange records...
                </td>
              </tr>
            ) : returnsTable.processedRows.length === 0 ? (
              <tr>
                <td colSpan={9} className="py-12 text-center text-slate-400">
                  No sales return or exchange records match your filters. Click <strong>New Return / Exchange</strong> above to process one.
                </td>
              </tr>
            ) : (
              returnsTable.processedRows.map((r) => (
                <tr key={r.id} className="hover:bg-slate-50/80 align-top">
                  <td className="py-3 px-4">
                    <div className="font-mono font-bold text-rose-700">{r.returnNumber}</div>
                    <div className="text-[10.5px] text-slate-500">
                      {new Date(r.returnDate).toLocaleString('en-IN', { dateStyle: 'medium', timeStyle: 'short' })}
                    </div>
                    <div className="text-[10px] text-slate-400">{r.branchName}</div>
                  </td>

                  <td className="py-3 px-4">
                    <button
                      onClick={() => handleViewSaleById(r.originalSaleId)}
                      className="font-mono font-bold text-indigo-600 hover:underline cursor-pointer"
                      title="View Original Bill (with struck-out returned items)"
                    >
                      {r.originalInvoiceNumber}
                    </button>
                    {r.exchangeInvoiceNumber && r.exchangeSaleId && (
                      <div className="mt-1">
                        <span className="text-[10px] text-slate-400 block">Exchange Inv:</span>
                        <button
                          onClick={() => handleViewSaleById(r.exchangeSaleId!)}
                          className="font-mono font-bold text-emerald-700 hover:underline cursor-pointer"
                        >
                          {r.exchangeInvoiceNumber}
                        </button>
                      </div>
                    )}
                  </td>

                  <td className="py-3 px-4">
                    <div className="font-bold text-slate-900">{r.customerName}</div>
                    {r.customerPhone && (
                      <div className="text-[11px] text-slate-500 font-mono">{r.customerPhone}</div>
                    )}
                  </td>

                  <td className="py-3 px-4">
                    <span
                      className={`inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[10px] font-bold ${
                        r.settlementType === 2
                          ? 'bg-indigo-100 text-indigo-800'
                          : 'bg-rose-100 text-rose-800'
                      }`}
                    >
                      {r.settlementType === 2 ? (
                        <ArrowLeftRight className="w-3 h-3" />
                      ) : (
                        <RotateCcw className="w-3 h-3" />
                      )}
                      <span>{r.settlementType === 2 ? 'Exchange' : 'Refund'}</span>
                    </span>
                  </td>

                  <td className="py-3 px-4 max-w-[260px]">
                    <div className="space-y-0.5">
                      {(r.items || []).map((it, idx) => (
                        <div key={it.id || idx} className="text-[11px]">
                          <span className="line-through text-rose-700 font-medium">{it.productName}</span>{' '}
                          <span className="text-slate-500 font-mono">×{it.quantity}</span>
                        </div>
                      ))}
                    </div>
                  </td>

                  <td className="py-3 px-4 text-right font-mono font-bold text-rose-700">
                    -₹{Number(r.refundAmount).toFixed(2)}
                  </td>

                  <td className="py-3 px-4 text-right font-mono font-bold text-emerald-700">
                    {r.settlementType === 2 ? `₹${Number(r.exchangeAmount).toFixed(2)}` : '—'}
                  </td>

                  <td className="py-3 px-4">
                    <div className="font-bold text-slate-900">
                      {formatPaymentMethodLabel(r.refundPaymentMethod, r.refundPaymentMethodName)} ·{' '}
                      <span className="font-mono">₹{Number(r.netSettlementAmount).toFixed(2)}</span>
                    </div>
                    <div className="text-[10.5px] text-slate-600">{r.settlementDirectionName}</div>
                    {r.paymentReference && (
                      <div className="text-[10px] font-mono text-indigo-700">Ref: {r.paymentReference}</div>
                    )}
                    {r.paymentDetails && (
                      <div className="text-[10px] text-slate-500 truncate max-w-[210px]" title={r.paymentDetails}>
                        {r.paymentDetails}
                      </div>
                    )}
                  </td>

                  <td className="py-3 px-4 text-right">
                    <button
                      onClick={() => handleViewReturnBill(r)}
                      className="px-2.5 py-1.5 bg-slate-900 hover:bg-slate-800 text-white rounded-lg text-[11px] font-bold inline-flex items-center space-x-1 cursor-pointer"
                    >
                      <Printer className="w-3.5 h-3.5" />
                      <span>Return Bill</span>
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {/* Interactive Return & Exchange Wizard Modal */}
      <ReturnExchangeModal
        isOpen={showProcessModal}
        onClose={() => setShowProcessModal(false)}
        onCompleted={(createdReturn) => {
          setShowProcessModal(false);
          setActiveReturnBill(createdReturn);
          loadReturns();
        }}
      />

      {/* A4 Return / Exchange Bill Modal */}
      {activeReturnBill && (
        <ReturnExchangeBillModal
          salesReturn={activeReturnBill}
          onClose={() => setActiveReturnBill(null)}
          onViewOriginalBill={(orig) => {
            setActiveReturnBill(null);
            setActiveInvoiceModal(orig);
          }}
          onViewExchangeBill={(ex) => {
            setActiveReturnBill(null);
            setActiveInvoiceModal(ex);
          }}
        />
      )}

      {/* A4 Original / Exchange Tax Invoice Modal (with Struck-Out Returned Items) */}
      {activeInvoiceModal && (
        <A4InvoiceModal
          invoice={activeInvoiceModal}
          onClose={() => setActiveInvoiceModal(null)}
        />
      )}
    </div>
  );
};

export default ReturnsAndExchangesPage;

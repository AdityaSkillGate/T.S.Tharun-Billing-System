import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  Truck,
  CreditCard,
  Search,
  RefreshCw,
  FileText,
  Printer,
  X,
  Building2,
  ShieldAlert,
  Receipt
} from 'lucide-react';

interface SupplierSummary {
  supplierId: string;
  supplierCode: string;
  supplierName: string;
  gstin?: string;
  phone: string;
  creditPeriodDays: number;
  creditLimit: number;
  totalPayable: number;
  totalOverdue: number;
  totalAdvance: number;
  status: number;
  statusName: string;
  companyBalances: {
    companyId: string;
    companyName: string;
    gstin?: string;
    totalPayable: number;
    totalOverdue: number;
    totalAdvance: number;
    openInvoiceCount: number;
    overdueInvoiceCount: number;
  }[];
}

interface SupplierInvoice {
  id: string;
  companyId: string;
  companyName: string;
  branchId: string;
  branchName: string;
  supplierId: string;
  supplierName: string;
  purchaseReceiptId?: string;
  purchaseReceiptNumber?: string;
  supplierInvoiceNumber: string;
  internalInvoiceNumber: string;
  invoiceDate: string;
  dueDate: string;
  subTotal: number;
  discountAmount: number;
  taxableAmount: number;
  taxAmount: number;
  otherCharges: number;
  grandTotal: number;
  paidAmount: number;
  balanceDue: number;
  status: number;
  statusName: string;
  notes?: string;
  overdueDays: number;
  createdAt: string;
  allocations: {
    id: string;
    supplierPaymentId: string;
    paymentNumber: string;
    allocatedAmount: number;
    allocationDate: string;
    isReversed: boolean;
  }[];
}

interface SupplierPayment {
  id: string;
  supplierId: string;
  supplierName: string;
  companyId: string;
  companyName: string;
  branchId?: string;
  branchName?: string;
  paymentNumber: string;
  paymentDate: string;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  paymentMethod: number;
  paymentMethodName: string;
  referenceNumber?: string;
  notes?: string;
  status: number;
  statusName: string;
  reversedAt?: string;
  reversalReason?: string;
  allocations: {
    id: string;
    supplierInvoiceId: string;
    supplierInvoiceNumber: string;
    internalInvoiceNumber: string;
    allocatedAmount: number;
    allocationDate: string;
    isReversed: boolean;
  }[];
}

interface SupplierPayableLedger {
  id: string;
  supplierId: string;
  companyId: string;
  companyName: string;
  branchId: string;
  branchName: string;
  supplierInvoiceId?: string;
  supplierPaymentId?: string;
  supplierReturnId?: string;
  entryType: number;
  entryTypeName: string;
  entryDate: string;
  referenceNumber: string;
  debitAmount: number;
  creditAmount: number;
  runningBalance: number;
  description: string;
  createdAt: string;
}

interface AgingReport {
  asOfDate: string;
  totalPayable: number;
  currentNotDue: number;
  days1To30: number;
  days31To60: number;
  days61To90: number;
  days90Plus: number;
  supplierBreakdown: {
    supplierId: string;
    supplierName: string;
    companyId: string;
    companyName: string;
    totalPayable: number;
    currentNotDue: number;
    days1To30: number;
    days31To60: number;
    days61To90: number;
    days90Plus: number;
    totalAdvance: number;
  }[];
}

interface ApDashboard {
  totalPayable: number;
  totalOverdue: number;
  totalAdvances: number;
  paymentsThisMonth: number;
  totalSuppliersWithDues: number;
  overdueSupplierCount: number;
  tharunPaintsSummary?: {
    companyId: string;
    companyName: string;
    gstin: string;
    totalPayable: number;
    totalOverdue: number;
    totalAdvance: number;
    openInvoiceCount: number;
    overdueInvoiceCount: number;
  };
  uniTechSummary?: {
    companyId: string;
    companyName: string;
    gstin: string;
    totalPayable: number;
    totalOverdue: number;
    totalAdvance: number;
    openInvoiceCount: number;
    overdueInvoiceCount: number;
  };
}

export const SupplierApPage: React.FC = () => {
  const { user } = useAuth();
  const [activeTab, setActiveTab] = useState<'accounts' | 'invoices' | 'payments' | 'aging'>('accounts');
  const [loading, setLoading] = useState<boolean>(false);
  const [search, setSearch] = useState<string>('');
  const [selectedCompanyFilter, setSelectedCompanyFilter] = useState<string>('all');

  // Dashboard & List data
  const [dashboard, setDashboard] = useState<ApDashboard | null>(null);
  const [rawSuppliers, setRawSuppliers] = useState<any[]>([]);
  const [supplierSummaries, setSupplierSummaries] = useState<SupplierSummary[]>([]);
  const supplierTable = useTableSort(supplierSummaries);
  const [invoices, setInvoices] = useState<SupplierInvoice[]>([]);
  const [payments, setPayments] = useState<SupplierPayment[]>([]);
  const [agingReport, setAgingReport] = useState<AgingReport | null>(null);

  // Modals
  const [showPaymentModal, setShowPaymentModal] = useState<boolean>(false);
  const [showInvoiceModal, setShowInvoiceModal] = useState<boolean>(false);
  const [showSupplierDetailsModal, setShowSupplierDetailsModal] = useState<boolean>(false);
  const [showStatementModal, setShowStatementModal] = useState<boolean>(false);
  const [showReverseModal, setShowReverseModal] = useState<boolean>(false);

  // Selected item states
  const [selectedSupplier, setSelectedSupplier] = useState<SupplierSummary | null>(null);
  const [supplierLedger, setSupplierLedger] = useState<SupplierPayableLedger[]>([]);
  const [supplierInvoices, setSupplierInvoices] = useState<SupplierInvoice[]>([]);
  const [selectedPayment, setSelectedPayment] = useState<SupplierPayment | null>(null);
  const [reversalReason, setReversalReason] = useState<string>('');

  // Statement states
  const [statementData, setStatementData] = useState<any>(null);
  const [statementCompanyId, setStatementCompanyId] = useState<string>('');
  const [statementFromDate, setStatementFromDate] = useState<string>(() => {
    const d = new Date();
    d.setMonth(d.getMonth() - 1);
    return d.toISOString().split('T')[0];
  });
  const [statementToDate, setStatementToDate] = useState<string>(() => new Date().toISOString().split('T')[0]);

  // Payment form states
  const [payCompanyId, setPayCompanyId] = useState<string>('');
  const [payBranchId, setPayBranchId] = useState<string>('');
  const [paySupplierId, setPaySupplierId] = useState<string>('');
  const [payAmount, setPayAmount] = useState<number>(0);
  const [payMethod, setPayMethod] = useState<number>(2); // BankTransfer
  const [payRef, setPayRef] = useState<string>('');
  const [payNotes, setPayNotes] = useState<string>('');
  const [payAutoFifo, setPayAutoFifo] = useState<boolean>(true);
  const [outstandingInvoicesForPay, setOutstandingInvoicesForPay] = useState<SupplierInvoice[]>([]);
  const [manualAllocations, setManualAllocations] = useState<{ [invId: string]: number }>({});

  // Invoice form states
  const [invCompanyId, setInvCompanyId] = useState<string>('');
  const [invBranchId, setInvBranchId] = useState<string>('');
  const [invSupplierId, setInvSupplierId] = useState<string>('');
  const [invNumber, setInvNumber] = useState<string>('');
  const [invDate, setInvDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [invDueDate, setInvDueDate] = useState<string>('');
  const [invSubTotal, setInvSubTotal] = useState<number>(0);
  const [invTaxAmount, setInvTaxAmount] = useState<number>(0);
  const [invGrandTotal, setInvGrandTotal] = useState<number>(0);
  const [invNotes, setInvNotes] = useState<string>('');

  // Companies & Branches from user context
  const companies = useMemo(() => {
    if (!user?.branches) return [];
    const map = new Map<string, { id: string; name: string; gstin: string }>();
    user.branches.forEach(b => {
      if (b.companyId && !map.has(b.companyId)) {
        map.set(b.companyId, {
          id: b.companyId,
          name: b.companyName || 'Main Company',
          gstin: b.companyGstin || ''
        });
      }
    });
    return Array.from(map.values());
  }, [user]);

  const branchesForSelectedCompany = (companyId: string) => {
    if (!user?.branches) return [];
    return user.branches.filter(b => b.companyId === companyId);
  };

  useEffect(() => {
    loadDashboard();
    loadTabData();
  }, [activeTab, selectedCompanyFilter]);

  const loadDashboard = async () => {
    try {
      const [dashRes, supRes] = await Promise.all([
        api.get('/suppliers/ap/dashboard'),
        api.get('/suppliers').catch(() => ({ data: [] }))
      ]);
      setDashboard(dashRes.data);
      setRawSuppliers(supRes.data || []);
    } catch (err) {
      console.error('Failed to load AP dashboard', err);
    }
  };

  const loadTabData = async () => {
    setLoading(true);
    try {
      const companyParam = selectedCompanyFilter !== 'all' ? selectedCompanyFilter : undefined;

      if (activeTab === 'accounts') {
        const res = await api.get('/suppliers/ap/summaries', {
          params: { search: search || undefined, companyId: companyParam }
        });
        setSupplierSummaries(res.data);
      } else if (activeTab === 'invoices') {
        const res = await api.get('/suppliers/invoices', {
          params: { companyId: companyParam }
        });
        setInvoices(res.data);
      } else if (activeTab === 'payments') {
        const res = await api.get('/suppliers/payments', {
          params: { companyId: companyParam }
        });
        setPayments(res.data);
      } else if (activeTab === 'aging') {
        const res = await api.get('/suppliers/ap/aging-report', {
          params: { companyId: companyParam }
        });
        setAgingReport(res.data);
      }
    } catch (err) {
      console.error('Failed to load AP tab data', err);
    } finally {
      setLoading(false);
    }
  };

  // Open Record Payment Modal
  const openRecordPaymentModal = async (supplierId?: string, companyId?: string) => {
    const defaultComp = companyId || (companies.length > 0 ? companies[0].id : '');
    setPayCompanyId(defaultComp);
    const availBranches = branchesForSelectedCompany(defaultComp);
    setPayBranchId(availBranches.length > 0 ? availBranches[0].branchId : '');
    setPaySupplierId(supplierId || (supplierSummaries.length > 0 ? supplierSummaries[0].supplierId : ''));
    setPayAmount(0);
    setPayMethod(2);
    setPayRef('');
    setPayNotes('');
    setPayAutoFifo(true);
    setManualAllocations({});

    if (supplierId && defaultComp) {
      try {
        const res = await api.get(`/suppliers/${supplierId}/invoices/outstanding`, {
          params: { companyId: defaultComp }
        });
        setOutstandingInvoicesForPay(res.data);
      } catch (err) {
        setOutstandingInvoicesForPay([]);
      }
    } else {
      setOutstandingInvoicesForPay([]);
    }

    setShowPaymentModal(true);
  };

  // When company or supplier changes in payment modal
  const handlePaymentCompanyOrSupplierChange = async (compId: string, supId: string) => {
    setPayCompanyId(compId);
    setPaySupplierId(supId);
    const availBranches = branchesForSelectedCompany(compId);
    if (availBranches.length > 0 && !availBranches.some(b => b.branchId === payBranchId)) {
      setPayBranchId(availBranches[0].branchId);
    }

    if (compId && supId) {
      try {
        const res = await api.get(`/suppliers/${supId}/invoices/outstanding`, {
          params: { companyId: compId }
        });
        setOutstandingInvoicesForPay(res.data);
      } catch (err) {
        setOutstandingInvoicesForPay([]);
      }
    } else {
      setOutstandingInvoicesForPay([]);
    }
  };

  // Calculate allocated and advance in payment modal
  const paymentAllocatedAmount = useMemo(() => {
    if (payAutoFifo) {
      let rem = payAmount;
      let sum = 0;
      for (const inv of outstandingInvoicesForPay) {
        if (rem <= 0) break;
        const a = Math.min(inv.balanceDue, rem);
        sum += a;
        rem -= a;
      }
      return sum;
    } else {
      return Object.values(manualAllocations).reduce((acc, v) => acc + (v || 0), 0);
    }
  }, [payAmount, payAutoFifo, outstandingInvoicesForPay, manualAllocations]);

  const paymentAdvanceAmount = Math.max(0, payAmount - paymentAllocatedAmount);

  // Submit Payment Voucher
  const handleRecordPaymentSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (payAmount <= 0) {
      alert('Payment amount must be greater than zero.');
      return;
    }
    if (!paySupplierId || !payCompanyId) {
      alert('Supplier and Company are mandatory.');
      return;
    }

    const payload: any = {
      supplierId: paySupplierId,
      companyId: payCompanyId,
      branchId: payBranchId || undefined,
      amount: payAmount,
      paymentMethod: payMethod,
      referenceNumber: payRef || undefined,
      notes: payNotes || undefined,
      autoAllocateFIFO: payAutoFifo
    };

    if (!payAutoFifo) {
      payload.allocations = Object.entries(manualAllocations)
        .filter(([_, amt]) => amt > 0)
        .map(([invId, amt]) => ({ supplierInvoiceId: invId, amount: amt }));
    }

    try {
      await api.post('/suppliers/payments', payload);
      setShowPaymentModal(false);
      loadDashboard();
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to record supplier payment.');
    }
  };

  // Open New Invoice Modal
  const openNewInvoiceModal = () => {
    const defaultComp = companies.length > 0 ? companies[0].id : '';
    setInvCompanyId(defaultComp);
    const availBranches = branchesForSelectedCompany(defaultComp);
    setInvBranchId(availBranches.length > 0 ? availBranches[0].branchId : '');
    setInvSupplierId(supplierSummaries.length > 0 ? supplierSummaries[0].supplierId : '');
    setInvNumber('');
    setInvDate(new Date().toISOString().split('T')[0]);
    setInvDueDate('');
    setInvSubTotal(0);
    setInvTaxAmount(0);
    setInvGrandTotal(0);
    setInvNotes('');
    setShowInvoiceModal(true);
  };

  const handleInvoiceTotalsChange = (subTotal: number, tax: number) => {
    setInvSubTotal(subTotal);
    setInvTaxAmount(tax);
    setInvGrandTotal(subTotal + tax);
  };

  const handlePostInvoiceSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!invNumber.trim()) {
      alert('Supplier invoice number is mandatory.');
      return;
    }
    if (invGrandTotal <= 0) {
      alert('Invoice total must be greater than zero.');
      return;
    }

    try {
      await api.post('/suppliers/invoices', {
        companyId: invCompanyId,
        branchId: invBranchId,
        supplierId: invSupplierId,
        supplierInvoiceNumber: invNumber.trim(),
        invoiceDate: new Date(invDate).toISOString(),
        dueDate: invDueDate ? new Date(invDueDate).toISOString() : undefined,
        subTotal: invSubTotal,
        discountAmount: 0,
        taxableAmount: invSubTotal,
        taxAmount: invTaxAmount,
        otherCharges: 0,
        grandTotal: invGrandTotal,
        notes: invNotes || undefined
      });

      setShowInvoiceModal(false);
      loadDashboard();
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to post supplier invoice.');
    }
  };

  // Open Supplier Account Details Modal (Ledger & History)
  const openSupplierDetailsModal = async (supplier: SupplierSummary, companyId?: string) => {
    setSelectedSupplier(supplier);
    const compId = companyId || (supplier.companyBalances.length > 0 ? supplier.companyBalances[0].companyId : (companies[0]?.id || ''));
    try {
      const [ledgerRes, invoicesRes] = await Promise.all([
        api.get(`/suppliers/${supplier.supplierId}/ledger`, { params: { companyId: compId } }),
        api.get(`/suppliers/invoices`, { params: { supplierId: supplier.supplierId, companyId: compId } })
      ]);
      setSupplierLedger(ledgerRes.data);
      setSupplierInvoices(invoicesRes.data);
    } catch (err) {
      console.error('Failed to load supplier details', err);
      setSupplierLedger([]);
      setSupplierInvoices([]);
    }
    setShowSupplierDetailsModal(true);
  };

  // Open Statement Modal
  const openStatementModal = async (supplier: SupplierSummary, companyId: string) => {
    setSelectedSupplier(supplier);
    setStatementCompanyId(companyId);
    try {
      const res = await api.get(`/suppliers/${supplier.supplierId}/statement`, {
        params: { companyId, fromDate: statementFromDate, toDate: statementToDate }
      });
      setStatementData(res.data);
      setShowStatementModal(true);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to generate statement.');
    }
  };

  const reloadStatement = async () => {
    if (!selectedSupplier || !statementCompanyId) return;
    try {
      const res = await api.get(`/suppliers/${selectedSupplier.supplierId}/statement`, {
        params: { companyId: statementCompanyId, fromDate: statementFromDate, toDate: statementToDate }
      });
      setStatementData(res.data);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to reload statement.');
    }
  };

  // Open Reversal Modal
  const openReversalModal = (payment: SupplierPayment) => {
    setSelectedPayment(payment);
    setReversalReason('');
    setShowReverseModal(true);
  };

  const handleReverseSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedPayment) return;
    if (!reversalReason.trim()) {
      alert('A reversal reason is mandatory.');
      return;
    }

    try {
      await api.post(`/suppliers/payments/${selectedPayment.id}/reverse`, {
        reason: reversalReason.trim()
      });
      setShowReverseModal(false);
      loadDashboard();
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to reverse payment.');
    }
  };

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Top Header Bar */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <h1 className="text-2xl font-black text-slate-900 tracking-tight flex items-center space-x-2">
            <Truck className="w-7 h-7 text-indigo-600" />
            <span>Supplier Khata & Accounts Payable (AP)</span>
          </h1>
          <p className="text-sm text-slate-500">
            Multi-company vendor bills, payment vouchers, advances, statement reconciliations & aging reports
          </p>
        </div>

        <div className="flex items-center space-x-3">
          <button
            onClick={() => { loadDashboard(); loadTabData(); }}
            className="p-2 text-slate-600 hover:text-indigo-600 hover:bg-slate-100 rounded-lg border border-slate-300 transition"
            title="Refresh"
          >
            <RefreshCw className="w-4 h-4" />
          </button>

          <button
            onClick={openNewInvoiceModal}
            className="flex items-center space-x-2 px-3 py-2 bg-slate-800 hover:bg-slate-900 text-white rounded-lg text-sm font-semibold shadow-xs transition"
          >
            <Receipt className="w-4 h-4" />
            <span>New Vendor Bill</span>
          </button>

          <button
            onClick={() => openRecordPaymentModal()}
            className="flex items-center space-x-2 px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg text-sm font-semibold shadow-xs transition"
          >
            <CreditCard className="w-4 h-4" />
            <span>Record Payment</span>
          </button>
        </div>
      </div>

      {/* KPI Cards Header */}
      {dashboard && (
        <div className="grid grid-cols-1 md:grid-cols-5 gap-4">
          <div className="bg-white rounded-xl border border-slate-200 p-4 shadow-xs">
            <span className="text-xs font-bold text-slate-500 uppercase tracking-wider">Total Payables</span>
            <div className="text-2xl font-extrabold text-slate-900 mt-1">
              ₹{(
                dashboard.totalPayable > 0
                  ? dashboard.totalPayable
                  : rawSuppliers.reduce((sum, s) => sum + Math.max(0, s.outstandingBalance || 0), 0)
              ).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
            </div>
            <div className="text-xs text-slate-500 mt-1">
              {dashboard.totalSuppliersWithDues > 0
                ? dashboard.totalSuppliersWithDues
                : rawSuppliers.filter((s) => (s.outstandingBalance || 0) > 0).length} suppliers with balance
            </div>
          </div>

          <div className="bg-white rounded-xl border border-rose-200 p-4 shadow-xs bg-rose-50/30">
            <span className="text-xs font-bold text-rose-600 uppercase tracking-wider">Overdue Payables</span>
            <div className="text-2xl font-extrabold text-rose-700 mt-1">
              ₹{dashboard.totalOverdue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
            </div>
            <div className="text-xs text-rose-600 mt-1">{dashboard.overdueSupplierCount} suppliers overdue</div>
          </div>

          <div className="bg-white rounded-xl border border-emerald-200 p-4 shadow-xs bg-emerald-50/30">
            <span className="text-xs font-bold text-emerald-600 uppercase tracking-wider">Supplier Advances</span>
            <div className="text-2xl font-extrabold text-emerald-700 mt-1">
              ₹{dashboard.totalAdvances.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
            </div>
            <div className="text-xs text-emerald-600 mt-1">Unallocated balance</div>
          </div>

          <div className="bg-white rounded-xl border border-indigo-200 p-4 shadow-xs bg-indigo-50/30">
            <span className="text-xs font-bold text-indigo-600 uppercase tracking-wider">Payments (This Month)</span>
            <div className="text-2xl font-extrabold text-indigo-700 mt-1">
              ₹{dashboard.paymentsThisMonth.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
            </div>
            <div className="text-xs text-indigo-600 mt-1">Vouchers settled</div>
          </div>

          <div className="bg-white rounded-xl border border-amber-200 p-4 shadow-xs bg-amber-50/30">
            <span className="text-xs font-bold text-amber-700 uppercase tracking-wider">Multi-Company Status</span>
            <div className="text-xs text-slate-700 mt-2 space-y-1">
              <div className="flex justify-between font-semibold">
                <span>TSTP:</span>
                <span>₹{(dashboard.tharunPaintsSummary?.totalPayable || 0).toLocaleString('en-IN')}</span>
              </div>
              <div className="flex justify-between font-semibold">
                <span>UniTech:</span>
                <span>₹{(dashboard.uniTechSummary?.totalPayable || 0).toLocaleString('en-IN')}</span>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Multi-Company Side-by-Side Summary Cards */}
      {dashboard && (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {/* T.S. Tharun Paints */}
          <div className="bg-white rounded-xl border-2 border-indigo-100 p-4 shadow-xs flex flex-col justify-between">
            <div className="flex items-center justify-between gap-2 pb-3 border-b border-slate-100">
              <div className="flex items-center space-x-2 min-w-0">
                <Building2 className="w-5 h-5 text-indigo-600 shrink-0" />
                <span className="font-extrabold text-slate-900 truncate">T.S. Tharun Paints</span>
              </div>
              <span className="px-2 py-0.5 text-xs font-mono bg-indigo-50 text-indigo-700 rounded-md border border-indigo-200 whitespace-nowrap shrink-0">
                GSTIN: 33EXLPS0720R2ZV
              </span>
            </div>
            <div className="grid grid-cols-3 gap-2 pt-3 text-center">
              <div>
                <span className="text-xs text-slate-500">Payables</span>
                <p className="text-base font-bold text-slate-900">
                  ₹{(dashboard.tharunPaintsSummary?.totalPayable || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div>
                <span className="text-xs text-rose-500">Overdue</span>
                <p className="text-base font-bold text-rose-600">
                  ₹{(dashboard.tharunPaintsSummary?.totalOverdue || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div>
                <span className="text-xs text-emerald-500">Advances</span>
                <p className="text-base font-bold text-emerald-600">
                  ₹{(dashboard.tharunPaintsSummary?.totalAdvance || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
            </div>
          </div>

          {/* UniTech Construction Chemicals */}
          <div className="bg-white rounded-xl border-2 border-emerald-100 p-4 shadow-xs flex flex-col justify-between">
            <div className="flex items-center justify-between gap-2 pb-3 border-b border-slate-100">
              <div className="flex items-center space-x-2 min-w-0">
                <Building2 className="w-5 h-5 text-emerald-600 shrink-0" />
                <span className="font-extrabold text-slate-900 truncate">UniTech Construction Chemicals</span>
              </div>
              <span className="px-2 py-0.5 text-xs font-mono bg-emerald-50 text-emerald-700 rounded-md border border-emerald-200 whitespace-nowrap shrink-0">
                GSTIN: 33EXLPS0720R1ZW
              </span>
            </div>
            <div className="grid grid-cols-3 gap-2 pt-3 text-center">
              <div>
                <span className="text-xs text-slate-500">Payables</span>
                <p className="text-base font-bold text-slate-900">
                  ₹{(dashboard.uniTechSummary?.totalPayable || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div>
                <span className="text-xs text-rose-500">Overdue</span>
                <p className="text-base font-bold text-rose-600">
                  ₹{(dashboard.uniTechSummary?.totalOverdue || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div>
                <span className="text-xs text-emerald-500">Advances</span>
                <p className="text-base font-bold text-emerald-600">
                  ₹{(dashboard.uniTechSummary?.totalAdvance || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Tabs and Controls */}
      <div className="bg-white rounded-xl border border-slate-200 shadow-xs overflow-hidden">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between p-4 border-b border-slate-200 gap-4">
          {/* Tab Selector */}
          <div className="flex space-x-1 bg-slate-100 p-1 rounded-lg">
            <button
              onClick={() => setActiveTab('accounts')}
              className={`px-3 py-1.5 text-xs font-bold rounded-md transition ${
                activeTab === 'accounts' ? 'bg-white text-indigo-600 shadow-xs' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Supplier Accounts
            </button>
            <button
              onClick={() => setActiveTab('invoices')}
              className={`px-3 py-1.5 text-xs font-bold rounded-md transition ${
                activeTab === 'invoices' ? 'bg-white text-indigo-600 shadow-xs' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Vendor Invoices
            </button>
            <button
              onClick={() => setActiveTab('payments')}
              className={`px-3 py-1.5 text-xs font-bold rounded-md transition ${
                activeTab === 'payments' ? 'bg-white text-indigo-600 shadow-xs' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Payment Receipts
            </button>
            <button
              onClick={() => setActiveTab('aging')}
              className={`px-3 py-1.5 text-xs font-bold rounded-md transition ${
                activeTab === 'aging' ? 'bg-white text-indigo-600 shadow-xs' : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Payables Aging
            </button>
          </div>

          {/* Filters */}
          <div className="flex items-center space-x-3">
            <div className="relative">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
              <input
                type="text"
                placeholder="Search vendor, code, GSTIN..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                onKeyDown={(e) => e.key === 'Enter' && loadTabData()}
                className="pl-9 pr-3 py-1.5 text-xs border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500 w-64"
              />
            </div>

            <select
              value={selectedCompanyFilter}
              onChange={(e) => setSelectedCompanyFilter(e.target.value)}
              className="px-3 py-1.5 text-xs border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500"
            >
              <option value="all">All Companies</option>
              {companies.map(c => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </select>
          </div>
        </div>

        {/* Tab 1: Supplier Accounts */}
        {activeTab === 'accounts' && (
          <div className="overflow-x-auto">
            <TableToolbar
              sort={supplierTable.sort}
              filterText={supplierTable.filterText}
              onFilterTextChange={supplierTable.setFilterText}
              placeholder="Quick filter suppliers..."
              totalCount={supplierSummaries.length}
              filteredCount={supplierTable.processedRows.length}
              onClear={supplierTable.clearSortAndFilter}
            />
            <table className="w-full text-left text-[11px]">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase tracking-wider text-[10px]">
                <tr>
                  <SortableTh label="Supplier" sortKey="supplierName" sort={supplierTable.sort} onSort={supplierTable.toggleSort} className="py-2.5 px-2" />
                  <SortableTh label="GSTIN & Phone" sortKey="phone" sort={supplierTable.sort} onSort={supplierTable.toggleSort} className="py-2.5 px-2" />
                  <SortableTh label="Credit Terms" sortKey="creditPeriodDays" sort={supplierTable.sort} onSort={supplierTable.toggleSort} className="py-2.5 px-2" />
                  <th className="py-2.5 px-2 text-right">T.S. Tharun Paints</th>
                  <th className="py-2.5 px-2 text-right">UniTech Chemicals</th>
                  <SortableTh label="Total Payable" sortKey="totalPayable" sort={supplierTable.sort} onSort={supplierTable.toggleSort} align="right" className="py-2.5 px-2" />
                  <SortableTh label="Overdue" sortKey="overdueAmount" sort={supplierTable.sort} onSort={supplierTable.toggleSort} align="right" className="py-2.5 px-2" />
                  <th className="py-2.5 px-2 text-center">Status</th>
                  <th className="py-2.5 px-2 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {supplierTable.processedRows.map((s) => {
                  const tstpBal = s.companyBalances.find(c => c.gstin === '33EXLPS0720R2ZV')?.totalPayable || 0;
                  const utBal = s.companyBalances.find(c => c.gstin === '33EXLPS0720R1ZW')?.totalPayable || 0;
                  const rawBal = rawSuppliers.find(r => r.id === s.supplierId)?.outstandingBalance || 0;
                  const effectivePayable = s.totalPayable > 0 ? s.totalPayable : rawBal;

                  return (
                    <tr key={s.supplierId} className="hover:bg-slate-50/80 transition">
                      <td className="py-2.5 px-2 max-w-[140px]">
                        <div className="font-extrabold text-slate-900 leading-tight">{s.supplierName}</div>
                        <div className="text-[10px] text-slate-500 font-mono truncate">{s.supplierCode}</div>
                      </td>
                      <td className="py-2.5 px-2">
                        <div className="font-mono text-slate-700 text-[10px]">{s.gstin || 'Unregistered'}</div>
                        <div className="text-slate-500 text-[10px]">{s.phone}</div>
                      </td>
                      <td className="py-2.5 px-2">
                        <div className="text-slate-700 font-semibold">{s.creditPeriodDays}d credit</div>
                        <div className="text-slate-500 text-[10px]">
                          Limit: ₹{s.creditLimit > 0 ? s.creditLimit.toLocaleString('en-IN') : 'None'}
                        </div>
                      </td>
                      <td className="py-2.5 px-2 text-right font-mono font-bold text-slate-800 whitespace-nowrap">
                        ₹{tstpBal.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-2.5 px-2 text-right font-mono font-bold text-slate-800 whitespace-nowrap">
                        ₹{utBal.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-2.5 px-2 text-right font-mono font-black text-slate-900 whitespace-nowrap">
                        ₹{effectivePayable.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        {s.totalAdvance > 0 && (
                          <div className="text-[10px] text-emerald-600 font-semibold">
                            Adv: ₹{s.totalAdvance.toLocaleString('en-IN')}
                          </div>
                        )}
                      </td>
                      <td className="py-2.5 px-2 text-right font-mono font-bold whitespace-nowrap">
                        {s.totalOverdue > 0 ? (
                          <span className="text-rose-600">₹{s.totalOverdue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</span>
                        ) : (
                          <span className="text-slate-400">₹0.00</span>
                        )}
                      </td>
                      <td className="py-2.5 px-2 text-center whitespace-nowrap">
                        <span
                          className={`px-2 py-0.5 rounded-full text-[9px] font-extrabold uppercase tracking-wider ${
                            s.status === 4
                              ? 'bg-rose-100 text-rose-700'
                              : s.status === 3
                              ? 'bg-amber-100 text-amber-700'
                              : 'bg-emerald-100 text-emerald-700'
                          }`}
                        >
                          {s.statusName}
                        </span>
                      </td>
                      <td className="py-2.5 px-2 text-right whitespace-nowrap">
                        <div className="flex items-center justify-end space-x-1">
                          <button
                            onClick={() => openRecordPaymentModal(s.supplierId)}
                            className="px-2 py-1 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 rounded text-[11px] font-semibold transition"
                            title="Record Payment"
                          >
                            Pay
                          </button>
                          <button
                            onClick={() => openSupplierDetailsModal(s)}
                            className="px-2 py-1 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded text-[11px] font-semibold transition"
                            title="View AP Ledger & Bills"
                          >
                            Ledger
                          </button>
                          {s.companyBalances.length > 0 && (
                            <button
                              onClick={() => openStatementModal(s, s.companyBalances[0].companyId)}
                              className="px-2 py-1 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded text-[11px] font-semibold transition"
                              title="Print Statement"
                            >
                              Stmt
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })}
                {supplierSummaries.length === 0 && !loading && (
                  <tr>
                    <td colSpan={9} className="py-8 text-center text-slate-400">
                      No suppliers found.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}

        {/* Tab 2: Vendor Invoices */}
        {activeTab === 'invoices' && (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase tracking-wider">
                <tr>
                  <th className="py-3 px-4">Invoice #</th>
                  <th className="py-3 px-4">Internal AP Doc</th>
                  <th className="py-3 px-4">Supplier</th>
                  <th className="py-3 px-4">Company & Branch</th>
                  <th className="py-3 px-4">Dates</th>
                  <th className="py-3 px-4 text-right">Total</th>
                  <th className="py-3 px-4 text-right">Paid</th>
                  <th className="py-3 px-4 text-right">Balance Due</th>
                  <th className="py-3 px-4 text-center">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {invoices.map((inv) => (
                  <tr key={inv.id} className="hover:bg-slate-50/80 transition">
                    <td className="py-3 px-4 font-mono font-extrabold text-indigo-700">
                      {inv.supplierInvoiceNumber}
                      {inv.purchaseReceiptNumber && (
                        <div className="text-[10px] text-slate-400 font-sans">
                          Receipt: {inv.purchaseReceiptNumber}
                        </div>
                      )}
                    </td>
                    <td className="py-3 px-4 font-mono text-slate-600">
                      {inv.internalInvoiceNumber}
                    </td>
                    <td className="py-3 px-4 font-bold text-slate-900">
                      {inv.supplierName}
                    </td>
                    <td className="py-3 px-4">
                      <div className="font-semibold text-slate-800">{inv.companyName}</div>
                      <div className="text-[11px] text-slate-500">{inv.branchName}</div>
                    </td>
                    <td className="py-3 px-4">
                      <div>Inv: {new Date(inv.invoiceDate).toLocaleDateString()}</div>
                      <div className={`text-[11px] ${inv.overdueDays > 0 ? 'text-rose-600 font-bold' : 'text-slate-500'}`}>
                        Due: {new Date(inv.dueDate).toLocaleDateString()}
                        {inv.overdueDays > 0 && ` (${inv.overdueDays}d overdue)`}
                      </div>
                    </td>
                    <td className="py-3 px-4 text-right font-mono font-bold text-slate-900">
                      ₹{inv.grandTotal.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                    <td className="py-3 px-4 text-right font-mono font-semibold text-emerald-600">
                      ₹{inv.paidAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                    <td className="py-3 px-4 text-right font-mono font-black text-rose-600">
                      ₹{inv.balanceDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                    <td className="py-3 px-4 text-center">
                      <span
                        className={`px-2 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider ${
                          inv.status === 4
                            ? 'bg-emerald-100 text-emerald-700'
                            : inv.status === 3
                            ? 'bg-amber-100 text-amber-700'
                            : 'bg-indigo-100 text-indigo-700'
                        }`}
                      >
                        {inv.statusName}
                      </span>
                    </td>
                  </tr>
                ))}
                {invoices.length === 0 && !loading && (
                  <tr>
                    <td colSpan={9} className="py-8 text-center text-slate-400">
                      No invoices found.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}

        {/* Tab 3: Payment Receipts */}
        {activeTab === 'payments' && (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase tracking-wider">
                <tr>
                  <th className="py-3 px-4">Voucher #</th>
                  <th className="py-3 px-4">Supplier</th>
                  <th className="py-3 px-4">Company & Branch</th>
                  <th className="py-3 px-4">Payment Date</th>
                  <th className="py-3 px-4 text-right">Voucher Amount</th>
                  <th className="py-3 px-4 text-right">Allocated</th>
                  <th className="py-3 px-4 text-right">Advance Balance</th>
                  <th className="py-3 px-4">Method & Ref</th>
                  <th className="py-3 px-4 text-center">Status</th>
                  <th className="py-3 px-4 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {payments.map((p) => (
                  <tr key={p.id} className="hover:bg-slate-50/80 transition">
                    <td className="py-3 px-4 font-mono font-extrabold text-indigo-700">
                      {p.paymentNumber}
                    </td>
                    <td className="py-3 px-4 font-bold text-slate-900">
                      {p.supplierName}
                    </td>
                    <td className="py-3 px-4">
                      <div className="font-semibold text-slate-800">{p.companyName}</div>
                      <div className="text-[11px] text-slate-500">{p.branchName || 'Head Office'}</div>
                    </td>
                    <td className="py-3 px-4 text-slate-700">
                      {new Date(p.paymentDate).toLocaleDateString()}
                    </td>
                    <td className="py-3 px-4 text-right font-mono font-black text-slate-900">
                      ₹{p.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                    <td className="py-3 px-4 text-right font-mono font-bold text-slate-700">
                      ₹{p.allocatedAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                    <td className="py-3 px-4 text-right font-mono font-bold text-emerald-600">
                      ₹{p.unallocatedAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                    <td className="py-3 px-4">
                      <div className="font-semibold text-slate-800">{p.paymentMethodName}</div>
                      <div className="font-mono text-slate-500 text-[11px]">{p.referenceNumber || 'No Ref'}</div>
                    </td>
                    <td className="py-3 px-4 text-center">
                      <span
                        className={`px-2 py-0.5 rounded-full text-[10px] font-bold uppercase tracking-wider ${
                          p.status === 2
                            ? 'bg-rose-100 text-rose-700'
                            : 'bg-emerald-100 text-emerald-700'
                        }`}
                      >
                        {p.statusName}
                      </span>
                    </td>
                    <td className="py-3 px-4 text-right">
                      {p.status === 1 && (
                        <button
                          onClick={() => openReversalModal(p)}
                          className="px-2 py-1 bg-rose-50 hover:bg-rose-100 text-rose-700 rounded text-xs font-semibold transition"
                          title="Reverse Payment"
                        >
                          Reverse
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
                {payments.length === 0 && !loading && (
                  <tr>
                    <td colSpan={10} className="py-8 text-center text-slate-400">
                      No payments found.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}

        {/* Tab 4: Payables Aging Report */}
        {activeTab === 'aging' && agingReport && (
          <div className="p-4 space-y-4">
            <div className="grid grid-cols-1 md:grid-cols-5 gap-3">
              <div className="bg-slate-50 p-3 rounded-lg border border-slate-200 text-center">
                <span className="text-[11px] font-bold text-slate-500 uppercase">Not Yet Due</span>
                <p className="text-lg font-black text-emerald-600 mt-1">
                  ₹{agingReport.currentNotDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div className="bg-slate-50 p-3 rounded-lg border border-slate-200 text-center">
                <span className="text-[11px] font-bold text-slate-500 uppercase">1–30 Days Overdue</span>
                <p className="text-lg font-black text-amber-600 mt-1">
                  ₹{agingReport.days1To30.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div className="bg-slate-50 p-3 rounded-lg border border-slate-200 text-center">
                <span className="text-[11px] font-bold text-slate-500 uppercase">31–60 Days Overdue</span>
                <p className="text-lg font-black text-orange-600 mt-1">
                  ₹{agingReport.days31To60.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div className="bg-slate-50 p-3 rounded-lg border border-slate-200 text-center">
                <span className="text-[11px] font-bold text-slate-500 uppercase">61–90 Days Overdue</span>
                <p className="text-lg font-black text-rose-500 mt-1">
                  ₹{agingReport.days61To90.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
              <div className="bg-slate-50 p-3 rounded-lg border border-slate-200 text-center">
                <span className="text-[11px] font-bold text-slate-500 uppercase">90+ Days Overdue</span>
                <p className="text-lg font-black text-rose-700 mt-1">
                  ₹{agingReport.days90Plus.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              </div>
            </div>

            <div className="overflow-x-auto border border-slate-200 rounded-lg">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase tracking-wider">
                  <tr>
                    <th className="py-3 px-4">Supplier</th>
                    <th className="py-3 px-4">Company</th>
                    <th className="py-3 px-4 text-right">Not Yet Due</th>
                    <th className="py-3 px-4 text-right">1–30 Days</th>
                    <th className="py-3 px-4 text-right">31–60 Days</th>
                    <th className="py-3 px-4 text-right">61–90 Days</th>
                    <th className="py-3 px-4 text-right">90+ Days</th>
                    <th className="py-3 px-4 text-right">Total Payable</th>
                    <th className="py-3 px-4 text-right">Advance Balance</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {agingReport.supplierBreakdown.map((row, idx) => (
                    <tr key={idx} className="hover:bg-slate-50/80 transition">
                      <td className="py-3 px-4 font-bold text-slate-900">{row.supplierName}</td>
                      <td className="py-3 px-4 font-semibold text-slate-700">{row.companyName}</td>
                      <td className="py-3 px-4 text-right font-mono text-emerald-600">
                        ₹{row.currentNotDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-right font-mono text-amber-600">
                        ₹{row.days1To30.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-right font-mono text-orange-600">
                        ₹{row.days31To60.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-right font-mono text-rose-500">
                        ₹{row.days61To90.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-right font-mono text-rose-700 font-bold">
                        ₹{row.days90Plus.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-right font-mono font-black text-slate-900">
                        ₹{row.totalPayable.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-right font-mono text-emerald-600">
                        ₹{row.totalAdvance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      {/* Record Payment Voucher Modal */}
      {showPaymentModal && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4 overflow-y-auto">
          <div className="bg-white rounded-2xl max-w-2xl w-full p-6 shadow-2xl space-y-4 my-8">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div className="flex items-center space-x-2">
                <CreditCard className="w-5 h-5 text-indigo-600" />
                <h3 className="text-base font-extrabold text-slate-900">Record Supplier Payment Voucher</h3>
              </div>
              <button onClick={() => setShowPaymentModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleRecordPaymentSubmit} className="space-y-4">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Paying Company *</label>
                  <select
                    value={payCompanyId}
                    onChange={(e) => handlePaymentCompanyOrSupplierChange(e.target.value, paySupplierId)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                    required
                  >
                    {companies.map(c => (
                      <option key={c.id} value={c.id}>{c.name}</option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Branch (Optional)</label>
                  <select
                    value={payBranchId}
                    onChange={(e) => setPayBranchId(e.target.value)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  >
                    <option value="">Head Office / General</option>
                    {branchesForSelectedCompany(payCompanyId).map(b => (
                      <option key={b.branchId} value={b.branchId}>{b.branchName}</option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">Supplier *</label>
                <select
                  value={paySupplierId}
                  onChange={(e) => handlePaymentCompanyOrSupplierChange(payCompanyId, e.target.value)}
                  className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  required
                >
                  <option value="">Select Supplier</option>
                  {supplierSummaries.map(s => (
                    <option key={s.supplierId} value={s.supplierId}>
                      {s.supplierName} ({s.supplierCode}) — Due: ₹{s.totalPayable.toLocaleString('en-IN')}
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-3 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Payment Amount (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    value={payAmount || ''}
                    onChange={(e) => setPayAmount(parseFloat(e.target.value) || 0)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 font-mono font-bold focus:ring-2 focus:ring-indigo-500"
                    placeholder="0.00"
                    required
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Payment Method</label>
                  <select
                    value={payMethod}
                    onChange={(e) => setPayMethod(parseInt(e.target.value))}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  >
                    <option value={1}>Cash</option>
                    <option value={2}>Bank Transfer (NEFT/RTGS/IMPS)</option>
                    <option value={3}>Cheque</option>
                    <option value={4}>UPI</option>
                    <option value={5}>Other</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Reference / UTR / Cheque #</label>
                  <input
                    type="text"
                    value={payRef}
                    onChange={(e) => setPayRef(e.target.value)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                    placeholder="e.g. UTR12345678"
                  />
                </div>
              </div>

              {/* Outstanding Invoices Allocation Table */}
              <div className="border border-slate-200 rounded-xl p-3 bg-slate-50 space-y-2">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-extrabold text-slate-800">
                    Outstanding Invoices ({outstandingInvoicesForPay.length})
                  </span>
                  <label className="flex items-center space-x-2 text-xs font-bold text-indigo-700 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={payAutoFifo}
                      onChange={(e) => setPayAutoFifo(e.target.checked)}
                      className="rounded text-indigo-600"
                    />
                    <span>Auto-Allocate Oldest Invoices First (FIFO)</span>
                  </label>
                </div>

                {outstandingInvoicesForPay.length > 0 ? (
                  <div className="max-h-48 overflow-y-auto space-y-1">
                    {outstandingInvoicesForPay.map(inv => (
                      <div
                        key={inv.id}
                        className="flex items-center justify-between p-2 bg-white rounded border border-slate-200 text-xs"
                      >
                        <div>
                          <span className="font-mono font-bold text-slate-900">{inv.supplierInvoiceNumber}</span>
                          <span className="text-slate-400 ml-2">({new Date(inv.invoiceDate).toLocaleDateString()})</span>
                          <div className="text-[11px] text-slate-500">
                            Due: ₹{inv.balanceDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                          </div>
                        </div>

                        {!payAutoFifo && (
                          <div className="w-32">
                            <input
                              type="number"
                              step="0.01"
                              max={inv.balanceDue}
                              placeholder="Allocate"
                              value={manualAllocations[inv.id] || ''}
                              onChange={(e) => {
                                const val = Math.min(inv.balanceDue, parseFloat(e.target.value) || 0);
                                setManualAllocations(prev => ({ ...prev, [inv.id]: val }));
                              }}
                              className="w-full text-xs border border-slate-300 rounded p-1 text-right font-mono"
                            />
                          </div>
                        )}
                      </div>
                    ))}
                  </div>
                ) : (
                  <p className="text-xs text-slate-400 text-center py-2">
                    No unpaid invoices found for this supplier under selected company. Payment will be recorded as supplier advance.
                  </p>
                )}

                {/* Summary calculation pill */}
                <div className="flex justify-between items-center pt-2 border-t border-slate-200 text-xs font-bold">
                  <span>Allocated to Invoices: ₹{paymentAllocatedAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</span>
                  <span className="text-emerald-700">
                    Supplier Advance: ₹{paymentAdvanceAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </span>
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">Notes / Remarks</label>
                <input
                  type="text"
                  value={payNotes}
                  onChange={(e) => setPayNotes(e.target.value)}
                  className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  placeholder="Optional internal notes"
                />
              </div>

              <div className="flex justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowPaymentModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 rounded-lg text-xs font-bold hover:bg-slate-50 transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg text-xs font-bold transition shadow-xs"
                >
                  Confirm & Post Voucher
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* New Vendor Bill Modal */}
      {showInvoiceModal && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4 overflow-y-auto">
          <div className="bg-white rounded-2xl max-w-xl w-full p-6 shadow-2xl space-y-4 my-8">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div className="flex items-center space-x-2">
                <Receipt className="w-5 h-5 text-indigo-600" />
                <h3 className="text-base font-extrabold text-slate-900">Post Supplier Invoice (Vendor Bill)</h3>
              </div>
              <button onClick={() => setShowInvoiceModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handlePostInvoiceSubmit} className="space-y-4">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Receiving Company *</label>
                  <select
                    value={invCompanyId}
                    onChange={(e) => {
                      setInvCompanyId(e.target.value);
                      const avail = branchesForSelectedCompany(e.target.value);
                      if (avail.length > 0) setInvBranchId(avail[0].branchId);
                    }}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                    required
                  >
                    {companies.map(c => (
                      <option key={c.id} value={c.id}>{c.name}</option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Branch *</label>
                  <select
                    value={invBranchId}
                    onChange={(e) => setInvBranchId(e.target.value)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                    required
                  >
                    {branchesForSelectedCompany(invCompanyId).map(b => (
                      <option key={b.branchId} value={b.branchId}>{b.branchName}</option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">Supplier *</label>
                <select
                  value={invSupplierId}
                  onChange={(e) => setInvSupplierId(e.target.value)}
                  className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  required
                >
                  {supplierSummaries.map(s => (
                    <option key={s.supplierId} value={s.supplierId}>{s.supplierName} ({s.supplierCode})</option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-3 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Supplier Bill # *</label>
                  <input
                    type="text"
                    value={invNumber}
                    onChange={(e) => setInvNumber(e.target.value)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 font-mono font-bold focus:ring-2 focus:ring-indigo-500"
                    placeholder="e.g. AP-98765"
                    required
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Invoice Date *</label>
                  <input
                    type="date"
                    value={invDate}
                    onChange={(e) => setInvDate(e.target.value)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                    required
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Due Date (Optional)</label>
                  <input
                    type="date"
                    value={invDueDate}
                    onChange={(e) => setInvDueDate(e.target.value)}
                    className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  />
                </div>
              </div>

              <div className="grid grid-cols-3 gap-4 bg-slate-50 p-3 rounded-xl border border-slate-200">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Taxable Amount (₹)</label>
                  <input
                    type="number"
                    step="0.01"
                    value={invSubTotal || ''}
                    onChange={(e) => handleInvoiceTotalsChange(parseFloat(e.target.value) || 0, invTaxAmount)}
                    className="w-full text-xs border border-slate-300 rounded p-1.5 font-mono"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">GST Tax Amount (₹)</label>
                  <input
                    type="number"
                    step="0.01"
                    value={invTaxAmount || ''}
                    onChange={(e) => handleInvoiceTotalsChange(invSubTotal, parseFloat(e.target.value) || 0)}
                    className="w-full text-xs border border-slate-300 rounded p-1.5 font-mono"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1">Grand Total (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    value={invGrandTotal || ''}
                    onChange={(e) => setInvGrandTotal(parseFloat(e.target.value) || 0)}
                    className="w-full text-xs border border-slate-300 rounded p-1.5 font-mono font-black text-slate-900"
                    required
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">Notes</label>
                <input
                  type="text"
                  value={invNotes}
                  onChange={(e) => setInvNotes(e.target.value)}
                  className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-indigo-500"
                  placeholder="Optional remarks"
                />
              </div>

              <div className="flex justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowInvoiceModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 rounded-lg text-xs font-bold hover:bg-slate-50 transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-5 py-2 bg-slate-900 hover:bg-black text-white rounded-lg text-xs font-bold transition shadow-xs"
                >
                  Post Vendor Invoice
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Supplier Account Details & Ledger Modal */}
      {showSupplierDetailsModal && selectedSupplier && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4 overflow-y-auto">
          <div className="bg-white rounded-2xl max-w-4xl w-full p-6 shadow-2xl space-y-4 my-8 max-h-[90vh] flex flex-col">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div>
                <h3 className="text-base font-extrabold text-slate-900">{selectedSupplier.supplierName}</h3>
                <p className="text-xs text-slate-500">Code: {selectedSupplier.supplierCode} | GSTIN: {selectedSupplier.gstin || 'None'}</p>
              </div>
              <button onClick={() => setShowSupplierDetailsModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto space-y-4">
              {supplierInvoices.length > 0 && (
                <div>
                  <h4 className="text-xs font-bold uppercase text-slate-500 tracking-wider mb-2">Vendor Invoices ({supplierInvoices.length})</h4>
                  <div className="border border-slate-200 rounded-lg overflow-hidden max-h-36 overflow-y-auto">
                    <table className="w-full text-left text-xs">
                      <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase">
                        <tr>
                          <th className="py-2 px-3">Invoice #</th>
                          <th className="py-2 px-3">Date</th>
                          <th className="py-2 px-3 text-right">Total</th>
                          <th className="py-2 px-3 text-right">Paid</th>
                          <th className="py-2 px-3 text-right">Balance Due</th>
                          <th className="py-2 px-3 text-center">Status</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {supplierInvoices.map(inv => (
                          <tr key={inv.id}>
                            <td className="py-1.5 px-3 font-mono font-bold text-indigo-700">{inv.supplierInvoiceNumber}</td>
                            <td className="py-1.5 px-3">{new Date(inv.invoiceDate).toLocaleDateString()}</td>
                            <td className="py-1.5 px-3 text-right font-mono">₹{inv.grandTotal.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
                            <td className="py-1.5 px-3 text-right font-mono text-emerald-600">₹{inv.paidAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
                            <td className="py-1.5 px-3 text-right font-mono font-bold text-rose-600">₹{inv.balanceDue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
                            <td className="py-1.5 px-3 text-center">
                              <span className="px-1.5 py-0.5 rounded text-[10px] font-bold bg-slate-100">{inv.statusName}</span>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}

              <h4 className="text-xs font-bold uppercase text-slate-500 tracking-wider">AP Account Ledger History</h4>
              <div className="border border-slate-200 rounded-lg overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-bold uppercase">
                    <tr>
                      <th className="py-2.5 px-3">Date</th>
                      <th className="py-2.5 px-3">Ref #</th>
                      <th className="py-2.5 px-3">Entry Type</th>
                      <th className="py-2.5 px-3">Description</th>
                      <th className="py-2.5 px-3 text-right">Debit (Payment/Ret)</th>
                      <th className="py-2.5 px-3 text-right">Credit (Bill)</th>
                      <th className="py-2.5 px-3 text-right">Running Balance</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {supplierLedger.map((l) => (
                      <tr key={l.id} className="hover:bg-slate-50">
                        <td className="py-2 px-3">{new Date(l.entryDate).toLocaleDateString()}</td>
                        <td className="py-2 px-3 font-mono font-bold text-slate-800">{l.referenceNumber}</td>
                        <td className="py-2 px-3 font-semibold">{l.entryTypeName}</td>
                        <td className="py-2 px-3 text-slate-600">{l.description}</td>
                        <td className="py-2 px-3 text-right font-mono text-emerald-600 font-bold">
                          {l.debitAmount > 0 ? `₹${l.debitAmount.toLocaleString('en-IN')}` : '-'}
                        </td>
                        <td className="py-2 px-3 text-right font-mono text-slate-900 font-bold">
                          {l.creditAmount > 0 ? `₹${l.creditAmount.toLocaleString('en-IN')}` : '-'}
                        </td>
                        <td className="py-2 px-3 text-right font-mono font-black text-indigo-700">
                          ₹{l.runningBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                      </tr>
                    ))}
                    {supplierLedger.length === 0 && (
                      <tr>
                        <td colSpan={7} className="py-6 text-center text-slate-400">
                          No ledger entries found.
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="flex justify-end pt-3 border-t border-slate-200">
              <button
                onClick={() => setShowSupplierDetailsModal(false)}
                className="px-4 py-2 bg-slate-100 text-slate-700 rounded-lg text-xs font-bold hover:bg-slate-200 transition"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Printable Supplier Statement Modal */}
      {showStatementModal && statementData && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4 overflow-y-auto">
          <div className="bg-white rounded-2xl max-w-3xl w-full p-8 shadow-2xl space-y-6 my-8 max-h-[90vh] flex flex-col">
            <div className="flex items-center justify-between pb-4 border-b border-slate-200 no-print">
              <div className="flex items-center space-x-2">
                <FileText className="w-5 h-5 text-indigo-600" />
                <h3 className="text-base font-extrabold text-slate-900">Formal Supplier Statement</h3>
              </div>
              <div className="flex items-center space-x-2">
                <input
                  type="date"
                  value={statementFromDate}
                  onChange={(e) => setStatementFromDate(e.target.value)}
                  className="text-xs border border-slate-300 rounded px-2 py-1"
                />
                <span className="text-xs text-slate-400">to</span>
                <input
                  type="date"
                  value={statementToDate}
                  onChange={(e) => setStatementToDate(e.target.value)}
                  className="text-xs border border-slate-300 rounded px-2 py-1"
                />
                <button
                  type="button"
                  onClick={reloadStatement}
                  className="px-2.5 py-1 bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-semibold rounded transition"
                >
                  Filter
                </button>
                <button
                  onClick={() => window.print()}
                  className="flex items-center space-x-1.5 px-3 py-1.5 bg-slate-800 text-white rounded-lg text-xs font-bold hover:bg-black transition ml-2"
                >
                  <Printer className="w-4 h-4" />
                  <span>Print</span>
                </button>
                <button onClick={() => setShowStatementModal(false)} className="text-slate-400 hover:text-slate-600">
                  <X className="w-5 h-5" />
                </button>
              </div>
            </div>

            {/* Printable Area */}
            <div className="flex-1 overflow-y-auto space-y-6 p-2 printable-statement">
              {/* Company & Supplier Header */}
              <div className="grid grid-cols-2 gap-6 pb-4 border-b-2 border-slate-800">
                <div>
                  <h2 className="text-lg font-black text-slate-900">{statementData.sellerCompanyName}</h2>
                  <p className="text-xs text-slate-600">{statementData.sellerAddress}</p>
                  <p className="text-xs font-mono font-bold text-slate-800 mt-1">GSTIN: {statementData.sellerGSTIN}</p>
                  <p className="text-xs text-slate-500">Phone: {statementData.sellerPhone} | Email: {statementData.sellerEmail}</p>
                </div>
                <div className="text-right">
                  <span className="text-xs uppercase font-extrabold text-slate-400">Statement For:</span>
                  <h3 className="text-base font-extrabold text-slate-900">{statementData.supplierName}</h3>
                  <p className="text-xs text-slate-600">Code: {statementData.supplierCode}</p>
                  <p className="text-xs font-mono font-bold text-slate-800">GSTIN: {statementData.supplierGSTIN || 'Unregistered'}</p>
                  <p className="text-xs text-slate-500">{statementData.supplierPhone}</p>
                </div>
              </div>

              {/* Statement Balances Summary */}
              <div className="grid grid-cols-4 gap-3 bg-slate-50 p-3 rounded-lg border border-slate-200 text-center text-xs">
                <div>
                  <span className="text-slate-500">Opening Balance</span>
                  <p className="font-bold text-slate-800 font-mono mt-0.5">
                    ₹{statementData.openingBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
                <div>
                  <span className="text-slate-500">Total Bills (Credit)</span>
                  <p className="font-bold text-slate-800 font-mono mt-0.5">
                    ₹{statementData.totalCredits.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
                <div>
                  <span className="text-slate-500">Total Payments (Debit)</span>
                  <p className="font-bold text-emerald-600 font-mono mt-0.5">
                    ₹{statementData.totalDebits.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
                <div>
                  <span className="text-slate-500 font-extrabold">Closing Payable Balance</span>
                  <p className="font-black text-rose-600 font-mono mt-0.5 text-sm">
                    ₹{statementData.closingBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
              </div>

              {/* Transaction Lines */}
              <div className="border border-slate-200 rounded-lg overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-100 font-bold uppercase text-slate-600 border-b border-slate-200">
                    <tr>
                      <th className="py-2 px-3">Date</th>
                      <th className="py-2 px-3">Doc #</th>
                      <th className="py-2 px-3">Description</th>
                      <th className="py-2 px-3 text-right">Debit (₹)</th>
                      <th className="py-2 px-3 text-right">Credit (₹)</th>
                      <th className="py-2 px-3 text-right">Balance (₹)</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {statementData.lines.map((ln: any, idx: number) => (
                      <tr key={idx}>
                        <td className="py-2 px-3">{new Date(ln.date).toLocaleDateString()}</td>
                        <td className="py-2 px-3 font-mono font-semibold">{ln.documentNumber}</td>
                        <td className="py-2 px-3 text-slate-600">{ln.description}</td>
                        <td className="py-2 px-3 text-right font-mono text-emerald-600 font-bold">
                          {ln.debit > 0 ? ln.debit.toLocaleString('en-IN', { minimumFractionDigits: 2 }) : '-'}
                        </td>
                        <td className="py-2 px-3 text-right font-mono text-slate-900 font-bold">
                          {ln.credit > 0 ? ln.credit.toLocaleString('en-IN', { minimumFractionDigits: 2 }) : '-'}
                        </td>
                        <td className="py-2 px-3 text-right font-mono font-black text-slate-900">
                          {ln.balance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Payment Reversal Modal */}
      {showReverseModal && selectedPayment && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-xs flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex items-center space-x-2 text-rose-600 pb-2 border-b border-rose-100">
              <ShieldAlert className="w-5 h-5" />
              <h3 className="text-base font-extrabold text-slate-900">Confirm Payment Reversal</h3>
            </div>

            <p className="text-xs text-slate-600 leading-relaxed">
              Reversing voucher <strong className="font-mono">{selectedPayment.paymentNumber}</strong> will restore the original balances on all allocated supplier invoices and adjust supplier balances.
            </p>

            <form onSubmit={handleReverseSubmit} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-700 mb-1">Mandatory Reversal Reason *</label>
                <textarea
                  value={reversalReason}
                  onChange={(e) => setReversalReason(e.target.value)}
                  className="w-full text-xs border border-slate-300 rounded-lg p-2 focus:ring-2 focus:ring-rose-500"
                  rows={3}
                  placeholder="e.g. Cheque bounced / incorrect amount transferred"
                  required
                />
              </div>

              <div className="flex justify-end space-x-3 pt-2">
                <button
                  type="button"
                  onClick={() => setShowReverseModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 rounded-lg text-xs font-bold hover:bg-slate-50 transition"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-5 py-2 bg-rose-600 hover:bg-rose-700 text-white rounded-lg text-xs font-bold transition shadow-xs"
                >
                  Confirm Reversal
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default SupplierApPage;

import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import { useFeatures } from '../../context/FeatureConfigContext';
import api from '../../api/client';
import CustomerFormModal from '../../components/CustomerFormModal';
import GstinHistoryModal from '../../components/GstinHistoryModal';
import { WhatsAppShareModal } from '../../components/WhatsAppShareModal';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import { formatCustomerDueWhatsAppMessage } from '../../utils/whatsapp';
import { getVerificationBadgeStyle, CustomerRecord } from '../../utils/gstin';
import {
  UpiQrSvg,
  OFFICIAL_BANK_DETAILS,
  buildUpiPaymentUri,
  getBrandUpiId,
  getBrandGpayNumber,
  printDocumentElement,
} from '../../components/BillBankQrSection';
import { BrandKey } from '../../components/BrandLogo';
import {
  Users,
  CreditCard,
  Search,
  Plus,
  RefreshCw,
  AlertTriangle,
  DollarSign,
  FileText,
  Printer,
  X,
  Building2,
  Clock,
  RotateCcw,
  ShieldAlert,
  Pencil,
  History,
  ArrowDownLeft,
  Sliders,
  Wallet,
  MessageCircle
} from 'lucide-react';

interface CustomerSummary {
  customerId: string;
  customerCode: string;
  customerName: string;
  customerPhone: string;
  creditLimit: number;
  creditDays: number;
  isCreditBlocked: boolean;
  creditStatus: number;
  creditStatusName: string;
  totalOutstandingBalance: number;
  totalOverdueBalance: number;
  unallocatedAdvanceBalance: number;
  netReceivableBalance: number;
  companyBalances: {
    companyId: string;
    companyName: string;
    companyGstin?: string;
    outstandingBalance: number;
    overdueBalance: number;
    unallocatedAdvance: number;
  }[];
  branchBalances?: {
    branchId: string;
    branchName: string;
    branchCode: string;
    companyId: string;
    companyName: string;
    companyGstin?: string;
    outstandingBalance: number;
    overdueBalance: number;
    unallocatedAdvance: number;
  }[];
}

interface CustomerPayment {
  id: string;
  paymentNumber: string;
  customerId: string;
  customerName: string;
  customerPhone?: string;
  companyId: string;
  companyName: string;
  companyGstin?: string;
  branchId: string;
  branchName: string;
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
  receivedByUserName?: string;
  reversedAt?: string;
  reversedByUserName?: string;
  reversalReason?: string;
  allocations: {
    id: string;
    saleId: string;
    invoiceNumber: string;
    invoiceDate: string;
    invoiceTotal: number;
    allocatedAmount: number;
    isReversed: boolean;
  }[];
}

interface OutstandingInvoice {
  saleId: string;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate?: string;
  companyId: string;
  companyName: string;
  companyGstin?: string;
  branchId: string;
  branchName: string;
  grandTotal: number;
  paidAtSale: number;
  allocatedAmount: number;
  remainingBalanceDue: number;
  daysOverdue: number;
  isOverdue: boolean;
}

interface LedgerEntry {
  id: string;
  customerId: string;
  companyName?: string;
  branchName?: string;
  entryType: number;
  entryTypeName: string;
  entryDate: string;
  invoiceDate?: string;
  paymentMethodName?: string;
  referenceNumber: string;
  debitAmount: number;
  creditAmount: number;
  runningBalance: number;
  description: string;
  createdByUserName?: string;
}

interface AgingReport {
  asOfDate: string;
  totalReceivable: number;
  currentBucket: number;
  bucket31To60: number;
  bucket61To90: number;
  bucketOver90: number;
  customerRows: {
    customerId: string;
    customerCode: string;
    customerName: string;
    customerPhone: string;
    companyId: string;
    companyName: string;
    totalOutstanding: number;
    currentBucket: number;
    bucket31To60: number;
    bucket61To90: number;
    bucketOver90: number;
    oldestInvoiceDate?: string;
    creditLimit: number;
    creditDays: number;
  }[];
}

interface ArDashboard {
  totalReceivables: number;
  totalOverdue: number;
  totalUnallocatedAdvances: number;
  totalCreditCustomers: number;
  overLimitCustomersCount: number;
  overdueCustomersCount: number;
  companySummaries: {
    companyId: string;
    companyName: string;
    companyGstin?: string;
    totalReceivable: number;
    totalOverdue: number;
    currentMonthCollected: number;
    unallocatedAdvances: number;
  }[];
  topDebtors: CustomerSummary[];
  recentPayments: CustomerPayment[];
}

export const CustomerCreditPage: React.FC = () => {
  const { user, selectedBranchId } = useAuth();
  const { hasFeature } = useFeatures();

  const [activeTab, setActiveTab] = useState<'customers' | 'payments' | 'aging'>('customers');
  const [loading, setLoading] = useState<boolean>(true);
  const [searchTerm, setSearchTerm] = useState<string>('');

  // Dashboard & list states
  const [dashboard, setDashboard] = useState<ArDashboard | null>(null);
  const [customers, setCustomers] = useState<any[]>([]);
  const [payments, setPayments] = useState<CustomerPayment[]>([]);
  const [agingReport, setAgingReport] = useState<AgingReport | null>(null);

  // Modals
  const [showPaymentModal, setShowPaymentModal] = useState<boolean>(false);
  const [showDetailsModal, setShowDetailsModal] = useState<boolean>(false);
  const [showStatementModal, setShowStatementModal] = useState<boolean>(false);
  const [showConfigModal, setShowConfigModal] = useState<boolean>(false);
  const [showReverseModal, setShowReverseModal] = useState<boolean>(false);
  const [showNewCustomerModal, setShowNewCustomerModal] = useState<boolean>(false);
  const [editingCustomer, setEditingCustomer] = useState<CustomerRecord | null>(null);
  const [showGstinHistoryModal, setShowGstinHistoryModal] = useState<boolean>(false);
  const [historyCustomer, setHistoryCustomer] = useState<CustomerRecord | null>(null);
  const [whatsAppCustomer, setWhatsAppCustomer] = useState<any | null>(null);

  // Active selected entity for modals
  const [selectedCustomer, setSelectedCustomer] = useState<any | null>(null);
  const [selectedCustomerSummary, setSelectedCustomerSummary] = useState<CustomerSummary | null>(null);
  const [customerLedger, setCustomerLedger] = useState<LedgerEntry[]>([]);
  const [customerInvoices, setCustomerInvoices] = useState<OutstandingInvoice[]>([]);
  const [selectedPaymentToReverse, setSelectedPaymentToReverse] = useState<CustomerPayment | null>(null);
  const [reversalReason, setReversalReason] = useState<string>('');

  // Payment form state
  const [payCustomerId, setPayCustomerId] = useState<string>('');
  const [payCompanyId, setPayCompanyId] = useState<string>('');
  const [payBranchId, setPayBranchId] = useState<string>('');
  const [payAmount, setPayAmount] = useState<number>(0);
  const [payMethod, setPayMethod] = useState<number>(1);
  const [payRef, setPayRef] = useState<string>('');
  const [payNotes, setPayNotes] = useState<string>('');
  const [openInvoicesForPay, setOpenInvoicesForPay] = useState<OutstandingInvoice[]>([]);
  const [invoiceAllocations, setInvoiceAllocations] = useState<{ [saleId: string]: number }>({});

  // Credit config state
  const [configCreditLimit, setConfigCreditLimit] = useState<number>(0);
  const [configCreditDays, setConfigCreditDays] = useState<number>(30);
  const [configIsBlocked, setConfigIsBlocked] = useState<boolean>(false);

  // Statement state (Branch-wise + Date presets with Lifetime default)
  const [statementBranchId, setStatementBranchId] = useState<string>(''); // '' = All Branches
  const [statementPreset, setStatementPreset] = useState<'today' | 'week' | 'month' | 'year' | 'lifetime' | 'custom'>('lifetime');
  const [statementStartDate, setStatementStartDate] = useState<string>('');
  const [statementEndDate, setStatementEndDate] = useState<string>(
    new Date().toISOString().split('T')[0]
  );
  const [statementData, setStatementData] = useState<any | null>(null);
  const [statementLoading, setStatementLoading] = useState<boolean>(false);

  const [detailsBranchFilter, setDetailsBranchFilter] = useState<string>(''); // '' = All Branches
  const [detailsPreset, setDetailsPreset] = useState<'today' | 'week' | 'month' | 'year' | 'lifetime' | 'custom'>('lifetime');
  const [detailsStartDate, setDetailsStartDate] = useState<string>('');
  const [detailsEndDate, setDetailsEndDate] = useState<string>(new Date().toISOString().split('T')[0]);

  const computeDatePresetRange = (preset: 'today' | 'week' | 'month' | 'year' | 'lifetime') => {
    const today = new Date();
    const toIso = (d: Date) => d.toISOString().split('T')[0];
    if (preset === 'lifetime') {
      return { start: '', end: toIso(today), isLifetime: true };
    }
    if (preset === 'today') {
      return { start: toIso(today), end: toIso(today), isLifetime: false };
    }
    if (preset === 'week') {
      const start = new Date(today);
      start.setDate(today.getDate() - 6);
      return { start: toIso(start), end: toIso(today), isLifetime: false };
    }
    if (preset === 'month') {
      const start = new Date(today.getFullYear(), today.getMonth(), 1);
      return { start: toIso(start), end: toIso(today), isLifetime: false };
    }
    // year (financial year or calendar year: Jan 1 to today)
    const start = new Date(today.getFullYear(), 0, 1);
    return { start: toIso(start), end: toIso(today), isLifetime: false };
  };

  // Load initial data
  useEffect(() => {
    loadAllArData();
  }, [selectedBranchId]);

  const loadAllArData = async () => {
    setLoading(true);
    try {
      const [dashRes, custRes, payRes, agingRes] = await Promise.all([
        api.get('/customers/ar/dashboard'),
        api.get('/customers'),
        api.get('/customers/payments'),
        api.get('/customers/ar/aging-report'),
      ]);

      setDashboard(dashRes.data);
      setCustomers(custRes.data);
      setPayments(payRes.data);
      setAgingReport(agingRes.data);
    } catch (err) {
      console.error('Error loading AR data:', err);
    } finally {
      setLoading(false);
    }
  };

  // Companies list from user branches
  const availableCompanies = useMemo(() => {
    const map = new Map<string, { id: string; name: string; gstin?: string }>();
    if (user?.branches) {
      user.branches.forEach((b) => {
        if (b.companyId && b.companyName) {
          map.set(b.companyId, {
            id: b.companyId,
            name: b.companyName,
            gstin: b.companyGstin,
          });
        }
      });
    }
    return Array.from(map.values());
  }, [user?.branches]);

  // Handle open customer details
  const loadCustomerDetailsData = async (
    custId: string,
    branchId: string,
    start: string,
    end: string,
    isLifetime: boolean
  ) => {
    try {
      const ledgerParams: Record<string, string> = {};
      if (branchId) ledgerParams.branchId = branchId;
      if (!isLifetime && start) ledgerParams.fromDate = `${start}T00:00:00Z`;
      if (!isLifetime && end) ledgerParams.toDate = `${end}T23:59:59Z`;

      const invParams: Record<string, string> = {};
      if (branchId) invParams.branchId = branchId;

      const [summaryRes, ledgerRes, invRes] = await Promise.all([
        api.get(`/customers/${custId}/ar-summary`),
        api.get(`/customers/${custId}/ledger`, { params: ledgerParams }),
        api.get(`/customers/${custId}/invoices/outstanding`, { params: invParams }),
      ]);
      setSelectedCustomerSummary(summaryRes.data);
      setCustomerLedger(ledgerRes.data);
      setCustomerInvoices(invRes.data);
    } catch (err) {
      console.error('Error loading customer AR details:', err);
    }
  };

  const handleOpenCustomerDetails = async (c: any) => {
    setSelectedCustomer(c);
    setDetailsBranchFilter('');
    setDetailsPreset('lifetime');
    setDetailsStartDate('');
    setDetailsEndDate(new Date().toISOString().split('T')[0]);
    setShowDetailsModal(true);
    await loadCustomerDetailsData(c.id, '', '', '', true);
  };

  // Open statement modal (defaults to Lifetime & All Branches)
  const handleOpenStatement = async (c: any) => {
    setSelectedCustomer(c);
    setStatementBranchId('');
    setStatementPreset('lifetime');
    setStatementStartDate('');
    const todayStr = new Date().toISOString().split('T')[0];
    setStatementEndDate(todayStr);
    setShowStatementModal(true);
    fetchStatement(c.id, '', '', todayStr, true);
  };

  const fetchStatement = async (
    custId: string,
    branchId: string,
    start: string,
    end: string,
    isLifetime = false
  ) => {
    if (!custId) return;
    setStatementLoading(true);
    try {
      const params: Record<string, string | boolean> = { lifetime: isLifetime };
      if (branchId) params.branchId = branchId;
      if (!isLifetime && start) params.startDate = `${start}T00:00:00Z`;
      if (!isLifetime && end) params.endDate = `${end}T23:59:59Z`;

      const res = await api.get(`/customers/${custId}/statement`, { params });
      setStatementData(res.data);
    } catch (err) {
      console.error('Error fetching statement:', err);
      setStatementData(null);
    } finally {
      setStatementLoading(false);
    }
  };

  // Open credit config modal
  const handleOpenCreditConfig = (c: any) => {
    setSelectedCustomer(c);
    setConfigCreditLimit(c.creditLimit || 0);
    setConfigCreditDays(c.creditDays || 30);
    setConfigIsBlocked(c.isCreditBlocked || false);
    setShowConfigModal(true);
  };

  // Save credit config
  const handleSaveCreditConfig = async () => {
    if (!selectedCustomer) return;
    try {
      await api.put(`/customers/${selectedCustomer.id}/credit-config`, {
        creditLimit: Number(configCreditLimit),
        creditDays: Number(configCreditDays),
        isCreditBlocked: configIsBlocked,
      });
      setShowConfigModal(false);
      loadAllArData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to update credit configuration');
    }
  };

  // Handle open record payment
  const handleOpenRecordPayment = async (customer?: any) => {
    const custId = customer?.id || customers[0]?.id || '';
    const compId = availableCompanies[0]?.id || '';
    const brId = selectedBranchId || user?.branches?.[0]?.branchId || '';

    setPayCustomerId(custId);
    setPayCompanyId(compId);
    setPayBranchId(brId);
    setPayAmount(0);
    setPayMethod(1);
    setPayRef('');
    setPayNotes('');
    setInvoiceAllocations({});
    setShowPaymentModal(true);

    if (custId && compId) {
      fetchOpenInvoicesForPayment(custId, compId);
    }
  };

  // Fetch open invoices when customer or company changes in payment modal
  const fetchOpenInvoicesForPayment = async (custId: string, compId: string) => {
    try {
      const res = await api.get(`/customers/${custId}/invoices/outstanding`, {
        params: { companyId: compId },
      });
      setOpenInvoicesForPay(res.data);
      setInvoiceAllocations({});
    } catch (err) {
      console.error('Error fetching open invoices:', err);
      setOpenInvoicesForPay([]);
    }
  };

  // Auto-allocate payment FIFO
  const handleAutoAllocate = () => {
    let remaining = Number(payAmount);
    const newAlloc: { [saleId: string]: number } = {};

    for (const inv of openInvoicesForPay) {
      if (remaining <= 0) break;
      const alloc = Math.min(remaining, inv.remainingBalanceDue);
      newAlloc[inv.saleId] = alloc;
      remaining -= alloc;
    }
    setInvoiceAllocations(newAlloc);
  };

  // Total allocated in modal
  const totalAllocatedInModal = useMemo(() => {
    return Object.values(invoiceAllocations).reduce((sum, val) => sum + (Number(val) || 0), 0);
  }, [invoiceAllocations]);

  const unallocatedAdvanceInModal = useMemo(() => {
    return Math.max(0, Number(payAmount) - totalAllocatedInModal);
  }, [payAmount, totalAllocatedInModal]);

  // Submit payment
  const handleSubmitPayment = async () => {
    if (Number(payAmount) <= 0) {
      alert('Payment amount must be greater than zero.');
      return;
    }
    if (!payCustomerId || !payCompanyId || !payBranchId) {
      alert('Customer, company and branch are required.');
      return;
    }

    const allocationsList = Object.entries(invoiceAllocations)
      .filter(([_, amt]) => Number(amt) > 0)
      .map(([saleId, amt]) => ({
        saleId,
        allocatedAmount: Number(amt),
      }));

    try {
      await api.post('/customers/payments', {
        customerId: payCustomerId,
        companyId: payCompanyId,
        branchId: payBranchId,
        amount: Number(payAmount),
        paymentMethod: payMethod,
        referenceNumber: payRef || null,
        notes: payNotes || null,
        allocations: allocationsList.length > 0 ? allocationsList : null,
      });

      setShowPaymentModal(false);
      loadAllArData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to record payment');
    }
  };

  // Handle open reversal
  const handleOpenReversePayment = (p: CustomerPayment) => {
    setSelectedPaymentToReverse(p);
    setReversalReason('');
    setShowReverseModal(true);
  };

  // Submit payment reversal
  const handleSubmitReversal = async () => {
    if (!selectedPaymentToReverse) return;
    try {
      await api.post(`/customers/payments/${selectedPaymentToReverse.id}/reverse`, {
        reason: reversalReason || 'Payment cancelled by manager',
      });
      setShowReverseModal(false);
      loadAllArData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to reverse payment');
    }
  };

  // Filtered customers
  const filteredCustomers = useMemo(() => {
    return customers.filter((c) => {
      const matchesSearch =
        c.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
        c.phone.includes(searchTerm) ||
        (c.code && c.code.toLowerCase().includes(searchTerm.toLowerCase())) ||
        (c.gstin && c.gstin.toLowerCase().includes(searchTerm.toLowerCase()));

      return matchesSearch;
    });
  }, [customers, searchTerm]);

  const customersTable = useTableSort(filteredCustomers);
  const paymentsTable = useTableSort(payments);
  const agingTable = useTableSort(agingReport?.customerRows || []);

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Top Banner & Header */}
      <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4 bg-white p-6 rounded-xl border border-slate-200 shadow-sm">
        <div>
          <div className="flex items-center gap-3">
            <div className="p-2.5 bg-indigo-50 text-indigo-700 rounded-lg">
              <Users className="w-6 h-6" />
            </div>
            <div>
              <h1 className="text-xl font-bold text-slate-900">
                Customer Credit & Accounts Receivable (Khata)
              </h1>
              <p className="text-xs text-slate-500 mt-0.5">
                Multi-Company Credit Balances, Ledger Entries, Payment Allocations & Aging Reports
              </p>
            </div>
          </div>
        </div>

        <div className="flex items-center gap-2">
          <button
            onClick={() => {
              setEditingCustomer(null);
              setShowNewCustomerModal(true);
            }}
            className="flex items-center gap-1.5 px-3.5 py-2 bg-slate-100 text-slate-700 hover:bg-slate-200 rounded-lg text-xs font-semibold transition cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            <span>Add Customer</span>
          </button>

          <button
            onClick={() => handleOpenRecordPayment()}
            className="flex items-center gap-1.5 px-4 py-2 bg-indigo-600 text-white hover:bg-indigo-700 rounded-lg text-xs font-semibold shadow-sm transition"
          >
            <DollarSign className="w-4 h-4" />
            <span>Record Payment</span>
          </button>

          <button
            onClick={loadAllArData}
            disabled={loading}
            className="p-2 text-slate-500 hover:text-slate-800 hover:bg-slate-100 rounded-lg transition"
            title="Refresh AR Data"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
          </button>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* Total Receivables */}
        <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm flex flex-col justify-between">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium uppercase tracking-wider">Total Receivables</span>
            <Wallet className="w-4 h-4 text-indigo-600" />
          </div>
          <div className="text-2xl font-bold text-slate-900">
            ₹{(
              (dashboard?.totalReceivables || 0) > 0
                ? dashboard!.totalReceivables
                : customers.reduce((sum, c) => sum + Math.max(0, c.outstandingBalance || 0), 0)
            ).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-xs text-slate-500 mt-2 flex items-center justify-between">
            <span>
              {(dashboard?.totalCreditCustomers || 0) > 0
                ? dashboard!.totalCreditCustomers
                : customers.filter((c) => (c.outstandingBalance || 0) > 0).length} active credit accounts
            </span>
            <span className="text-indigo-600 font-semibold">Net Khata</span>
          </div>
        </div>

        {/* Total Overdue */}
        <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm flex flex-col justify-between">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium uppercase tracking-wider">Overdue Receivables</span>
            <AlertTriangle className="w-4 h-4 text-amber-500" />
          </div>
          <div className="text-2xl font-bold text-amber-600">
            ₹{(dashboard?.totalOverdue || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-xs text-slate-500 mt-2 flex items-center justify-between">
            <span>{dashboard?.overdueCustomersCount || 0} customers overdue</span>
            <span className="text-amber-600 font-semibold">Aging Risk</span>
          </div>
        </div>

        {/* Unallocated Advances */}
        <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm flex flex-col justify-between">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium uppercase tracking-wider">Unallocated Advances</span>
            <ArrowDownLeft className="w-4 h-4 text-emerald-600" />
          </div>
          <div className="text-2xl font-bold text-emerald-600">
            ₹{(dashboard?.totalUnallocatedAdvances || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-xs text-slate-500 mt-2">
            <span>Customer advances awaiting invoice allocation</span>
          </div>
        </div>

        {/* Over Limit Accounts */}
        <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm flex flex-col justify-between">
          <div className="flex items-center justify-between text-slate-500 mb-2">
            <span className="text-xs font-medium uppercase tracking-wider">Over Limit Accounts</span>
            <ShieldAlert className="w-4 h-4 text-rose-500" />
          </div>
          <div className="text-2xl font-bold text-rose-600">
            {dashboard?.overLimitCustomersCount || 0}
          </div>
          <div className="text-xs text-slate-500 mt-2">
            <span>Accounts exceeding approved credit threshold</span>
          </div>
        </div>
      </div>

      {/* Multi-Company Breakdown Cards */}
      {dashboard?.companySummaries && dashboard.companySummaries.length > 0 && (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {dashboard.companySummaries.map((comp) => (
            <div
              key={comp.companyId}
              className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm flex flex-col justify-between"
            >
              <div className="flex items-center justify-between pb-3 border-b border-slate-100">
                <div className="flex items-center gap-2">
                  <Building2 className="w-4 h-4 text-slate-400" />
                  <span className="font-bold text-slate-900 text-sm">{comp.companyName}</span>
                </div>
                {comp.companyGstin && (
                  <span className="px-2 py-0.5 bg-slate-100 text-slate-600 text-[11px] font-mono rounded">
                    GSTIN: {comp.companyGstin}
                  </span>
                )}
              </div>

              <div className="grid grid-cols-3 gap-2 mt-3 pt-1 text-center">
                <div>
                  <span className="text-[11px] text-slate-400 uppercase font-medium">Receivable</span>
                  <p className="text-sm font-bold text-slate-800">
                    ₹{comp.totalReceivable.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
                <div>
                  <span className="text-[11px] text-slate-400 uppercase font-medium">Overdue</span>
                  <p className="text-sm font-bold text-amber-600">
                    ₹{comp.totalOverdue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
                <div>
                  <span className="text-[11px] text-slate-400 uppercase font-medium">This Month Collected</span>
                  <p className="text-sm font-bold text-emerald-600">
                    ₹{comp.currentMonthCollected.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </p>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Navigation Tabs */}
      <div className="flex border-b border-slate-200 gap-6">
        <button
          onClick={() => setActiveTab('customers')}
          className={`pb-3 text-sm font-semibold flex items-center gap-2 border-b-2 transition ${
            activeTab === 'customers'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Users className="w-4 h-4" />
          <span>Customer Accounts & Balances</span>
          <span className="px-1.5 py-0.2 bg-slate-100 text-slate-600 rounded-full text-xs font-mono">
            {filteredCustomers.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('payments')}
          className={`pb-3 text-sm font-semibold flex items-center gap-2 border-b-2 transition ${
            activeTab === 'payments'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <CreditCard className="w-4 h-4" />
          <span>Payment Receipts & Allocations</span>
          <span className="px-1.5 py-0.2 bg-slate-100 text-slate-600 rounded-full text-xs font-mono">
            {payments.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('aging')}
          className={`pb-3 text-sm font-semibold flex items-center gap-2 border-b-2 transition ${
            activeTab === 'aging'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Clock className="w-4 h-4" />
          <span>Receivables Aging Report</span>
        </button>
      </div>

      {/* TAB 1: CUSTOMERS & BALANCES */}
      {activeTab === 'customers' && (
        <div className="space-y-4">
          {/* Search bar */}
          <div className="flex flex-col sm:flex-row items-center justify-between gap-3">
            <div className="relative w-full sm:w-96">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                placeholder="Search by customer name, phone, code or GSTIN..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className="w-full pl-9 pr-4 py-2 border border-slate-200 rounded-lg text-sm bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>
          </div>

          {/* Customers Table */}
          <div className="bg-white border border-slate-200 rounded-xl overflow-hidden shadow-sm">
            <TableToolbar
              sort={customersTable.sort}
              filterText={customersTable.filterText}
              onFilterTextChange={customersTable.setFilterText}
              placeholder="Quick filter customers..."
              totalCount={filteredCustomers.length}
              filteredCount={customersTable.processedRows.length}
              hasExtraFilters={Boolean(searchTerm)}
              extraClear={() => setSearchTerm('')}
              onClear={customersTable.clearSortAndFilter}
            />
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-sm">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold text-xs uppercase tracking-wider">
                    <SortableTh label="Code / Customer" sortKey="name" sort={customersTable.sort} onSort={customersTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Contact" sortKey="phone" sort={customersTable.sort} onSort={customersTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Outstanding (Khata)" sortKey="outstandingBalance" sort={customersTable.sort} onSort={customersTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Credit Limit" sortKey="creditLimit" sort={customersTable.sort} onSort={customersTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Credit Days" sortKey="creditDays" sort={customersTable.sort} onSort={customersTable.toggleSort} align="center" className="py-3 px-4" />
                    <th className="py-3 px-4 text-center">Status</th>
                    <th className="py-3 px-4 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 text-slate-700">
                  {customersTable.processedRows.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="text-center py-8 text-slate-400 text-sm">
                        No customer accounts found matching your query.
                      </td>
                    </tr>
                  ) : (
                    customersTable.processedRows.map((c) => {
                      const isOverLimit = c.creditLimit > 0 && c.outstandingBalance > c.creditLimit;
                      const isNearLimit = c.creditLimit > 0 && c.outstandingBalance >= c.creditLimit * 0.9;
                      const verStyle = getVerificationBadgeStyle(c.verificationStatus);

                      return (
                        <tr key={c.id} className="hover:bg-slate-50/80 transition">
                          <td className="py-3 px-4">
                            <div className="font-semibold text-slate-900">{c.name}</div>
                            {c.legalName && c.legalName !== c.name && (
                              <div className="text-[11px] text-slate-500">Legal: {c.legalName}</div>
                            )}
                            <div className="text-xs text-slate-400 font-mono mt-0.5">{c.code}</div>
                          </td>

                          <td className="py-3 px-4">
                            <div className="text-xs text-slate-800">{c.phone}</div>
                            {c.gstin && (
                              <div className="mt-0.5 flex flex-wrap items-center gap-1.5">
                                <span className="text-[11px] text-slate-600 font-mono font-semibold">
                                  {c.gstin}
                                </span>
                                <span className={`px-1.5 py-0.2 rounded-full border text-[9px] font-bold ${verStyle.badgeClass}`}>
                                  {verStyle.label}
                                </span>
                              </div>
                            )}
                          </td>

                          <td className="py-3 px-4 text-right">
                            <div
                              className={`font-bold font-mono text-sm ${
                                c.outstandingBalance > 0 ? 'text-rose-600' : 'text-slate-700'
                              }`}
                            >
                              ₹{c.outstandingBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                            </div>
                          </td>

                          <td className="py-3 px-4 text-right">
                            <div className="font-mono text-xs text-slate-600">
                              {c.creditLimit > 0
                                ? `₹${c.creditLimit.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`
                                : 'No Limit'}
                            </div>
                          </td>

                          <td className="py-3 px-4 text-center">
                            <span className="px-2 py-0.5 bg-slate-100 text-slate-700 text-xs font-mono rounded">
                              {c.creditDays || 30} days
                            </span>
                          </td>

                          <td className="py-3 px-4 text-center">
                            {c.isCreditBlocked ? (
                              <span className="px-2.5 py-1 bg-rose-100 text-rose-700 rounded-full text-xs font-semibold">
                                Blocked
                              </span>
                            ) : isOverLimit ? (
                              <span className="px-2.5 py-1 bg-amber-100 text-amber-800 rounded-full text-xs font-semibold">
                                Over Limit
                              </span>
                            ) : isNearLimit ? (
                              <span className="px-2.5 py-1 bg-yellow-100 text-yellow-800 rounded-full text-xs font-semibold">
                                Near Limit
                              </span>
                            ) : (
                              <span className="px-2.5 py-1 bg-emerald-100 text-emerald-800 rounded-full text-xs font-semibold">
                                Good Standing
                              </span>
                            )}
                          </td>

                          <td className="py-3 px-4 text-right">
                            <div className="flex items-center justify-end gap-1.5">
                              <button
                                onClick={() => handleOpenCustomerDetails(c)}
                                className="px-2.5 py-1 bg-indigo-50 text-indigo-700 hover:bg-indigo-100 rounded text-xs font-medium transition"
                                title="View Ledger & Invoices"
                              >
                                Ledger
                              </button>

                              <button
                                onClick={() => handleOpenStatement(c)}
                                className="px-2.5 py-1 bg-slate-100 text-slate-700 hover:bg-slate-200 rounded text-xs font-medium transition"
                                title="View Customer Statement"
                              >
                                Statement
                              </button>

                              <button
                                onClick={() => setWhatsAppCustomer(c)}
                                className="p-1 text-emerald-600 hover:bg-emerald-50 rounded transition cursor-pointer"
                                title="Send WhatsApp Due Reminder"
                              >
                                <MessageCircle className="w-3.5 h-3.5" />
                              </button>

                              <button
                                onClick={() => handleOpenRecordPayment(c)}
                                className="px-2.5 py-1 bg-emerald-50 text-emerald-700 hover:bg-emerald-100 rounded text-xs font-medium transition"
                                title="Receive Payment"
                              >
                                Pay
                              </button>

                              <button
                                onClick={() => {
                                  setEditingCustomer(c as CustomerRecord);
                                  setShowNewCustomerModal(true);
                                }}
                                className="p-1 text-slate-400 hover:text-indigo-600 rounded transition cursor-pointer"
                                title="Edit Customer & Verify GSTIN"
                              >
                                <Pencil className="w-3.5 h-3.5" />
                              </button>

                              <button
                                onClick={() => {
                                  setHistoryCustomer(c as CustomerRecord);
                                  setShowGstinHistoryModal(true);
                                }}
                                className="p-1 text-slate-400 hover:text-emerald-600 rounded transition cursor-pointer"
                                title="View GSTIN Verification History"
                              >
                                <History className="w-3.5 h-3.5" />
                              </button>

                              <button
                                onClick={() => handleOpenCreditConfig(c)}
                                className="p-1 text-slate-400 hover:text-slate-600 rounded transition cursor-pointer"
                                title="Adjust Credit Limit & Terms"
                              >
                                <Sliders className="w-3.5 h-3.5" />
                              </button>
                            </div>
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* TAB 2: PAYMENT RECEIPTS & ALLOCATIONS */}
      {activeTab === 'payments' && (
        <div className="space-y-4">
          <div className="bg-white border border-slate-200 rounded-xl overflow-hidden shadow-sm">
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-sm">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold text-xs uppercase tracking-wider">
                    <SortableTh label="Receipt # / Date" sortKey="paymentDate" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Customer" sortKey="customerName" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Company & Branch" sortKey="branchName" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Amount Paid" sortKey="amount" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Allocated" sortKey="allocatedAmount" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Advance Balance" sortKey="unallocatedAmount" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Method" sortKey="paymentMethodName" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} align="center" className="py-3 px-4" />
                    <SortableTh label="Status" sortKey="statusName" sort={paymentsTable.sort} onSort={paymentsTable.toggleSort} align="center" className="py-3 px-4" />
                    <th className="py-3 px-4 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 text-slate-700">
                  {paymentsTable.processedRows.length === 0 ? (
                    <tr>
                      <td colSpan={9} className="text-center py-8 text-slate-400 text-sm">
                        No customer payment receipts recorded yet.
                      </td>
                    </tr>
                  ) : (
                    paymentsTable.processedRows.map((p) => (
                      <tr key={p.id} className="hover:bg-slate-50/80 transition">
                        <td className="py-3 px-4">
                          <div className="font-semibold text-slate-900 font-mono">{p.paymentNumber}</div>
                          <div className="text-xs text-slate-400 mt-0.5">
                            {new Date(p.paymentDate).toLocaleDateString('en-IN', {
                              day: '2-digit',
                              month: 'short',
                              year: 'numeric',
                            })}
                          </div>
                        </td>

                        <td className="py-3 px-4">
                          <div className="font-semibold text-slate-800">{p.customerName}</div>
                          {p.customerPhone && (
                            <div className="text-xs text-slate-400">{p.customerPhone}</div>
                          )}
                        </td>

                        <td className="py-3 px-4">
                          <div className="font-medium text-slate-900 text-xs">{p.companyName}</div>
                          <div className="text-[11px] text-slate-500">{p.branchName}</div>
                        </td>

                        <td className="py-3 px-4 text-right font-bold font-mono text-emerald-600">
                          ₹{p.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>

                        <td className="py-3 px-4 text-right font-mono text-slate-600 text-xs">
                          ₹{p.allocatedAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>

                        <td className="py-3 px-4 text-right font-mono text-xs text-indigo-600 font-semibold">
                          ₹{p.unallocatedAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>

                        <td className="py-3 px-4 text-center">
                          <span className="px-2 py-0.5 bg-slate-100 text-slate-700 text-xs rounded">
                            {p.paymentMethodName}
                          </span>
                        </td>

                        <td className="py-3 px-4 text-center">
                          {p.status === 2 ? (
                            <span className="px-2 py-0.5 bg-rose-100 text-rose-700 rounded text-xs font-semibold">
                              Reversed
                            </span>
                          ) : (
                            <span className="px-2 py-0.5 bg-emerald-100 text-emerald-700 rounded text-xs font-semibold">
                              Active
                            </span>
                          )}
                        </td>

                        <td className="py-3 px-4 text-right">
                          {p.status === 1 && (
                            <button
                              onClick={() => handleOpenReversePayment(p)}
                              className="px-2.5 py-1 bg-rose-50 text-rose-700 hover:bg-rose-100 rounded text-xs font-medium transition"
                              title="Reverse Payment"
                            >
                              Reverse
                            </button>
                          )}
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

      {/* TAB 3: RECEIVABLES AGING REPORT */}
      {activeTab === 'aging' && agingReport && (
        <div className="space-y-4">
          {/* Aging buckets cards */}
          <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
            <div className="bg-emerald-50 border border-emerald-200 p-4 rounded-xl">
              <span className="text-xs font-semibold uppercase text-emerald-700">0 - 30 Days (Current)</span>
              <p className="text-xl font-bold text-emerald-800 mt-1">
                ₹{agingReport.currentBucket.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </p>
            </div>

            <div className="bg-amber-50 border border-amber-200 p-4 rounded-xl">
              <span className="text-xs font-semibold uppercase text-amber-700">31 - 60 Days</span>
              <p className="text-xl font-bold text-amber-800 mt-1">
                ₹{agingReport.bucket31To60.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </p>
            </div>

            <div className="bg-orange-50 border border-orange-200 p-4 rounded-xl">
              <span className="text-xs font-semibold uppercase text-orange-700">61 - 90 Days</span>
              <p className="text-xl font-bold text-orange-800 mt-1">
                ₹{agingReport.bucket61To90.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </p>
            </div>

            <div className="bg-rose-50 border border-rose-200 p-4 rounded-xl">
              <span className="text-xs font-semibold uppercase text-rose-700">90+ Days (Overdue)</span>
              <p className="text-xl font-bold text-rose-800 mt-1">
                ₹{agingReport.bucketOver90.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </p>
            </div>
          </div>

          {/* Aging table */}
          <div className="bg-white border border-slate-200 rounded-xl overflow-hidden shadow-sm">
            <TableToolbar
              sort={agingTable.sort}
              filterText={agingTable.filterText}
              onFilterTextChange={agingTable.setFilterText}
              placeholder="Quick filter aging report..."
              totalCount={agingReport.customerRows.length}
              filteredCount={agingTable.processedRows.length}
              onClear={agingTable.clearSortAndFilter}
            />
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-sm">
                <thead>
                  <tr className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold text-xs uppercase tracking-wider">
                    <SortableTh label="Customer" sortKey="customerName" sort={agingTable.sort} onSort={agingTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Company" sortKey="companyName" sort={agingTable.sort} onSort={agingTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Total Due" sortKey="totalOutstanding" sort={agingTable.sort} onSort={agingTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="0-30 Days" sortKey="currentBucket" sort={agingTable.sort} onSort={agingTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="31-60 Days" sortKey="bucket31To60" sort={agingTable.sort} onSort={agingTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="61-90 Days" sortKey="bucket61To90" sort={agingTable.sort} onSort={agingTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="90+ Days" sortKey="bucketOver90" sort={agingTable.sort} onSort={agingTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Oldest Bill" sortKey="oldestInvoiceDate" sort={agingTable.sort} onSort={agingTable.toggleSort} align="center" className="py-3 px-4" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 text-slate-700">
                  {agingTable.processedRows.length === 0 ? (
                    <tr>
                      <td colSpan={8} className="text-center py-8 text-slate-400 text-sm">
                        No outstanding receivables in aging register.
                      </td>
                    </tr>
                  ) : (
                    agingTable.processedRows.map((r, idx) => (
                      <tr key={idx} className="hover:bg-slate-50/80 transition">
                        <td className="py-3 px-4">
                          <div className="font-semibold text-slate-900">{r.customerName}</div>
                          <div className="text-xs text-slate-400">{r.customerPhone}</div>
                        </td>

                        <td className="py-3 px-4 text-xs font-medium text-slate-600">
                          {r.companyName}
                        </td>

                        <td className="py-3 px-4 text-right font-bold font-mono text-slate-900">
                          ₹{r.totalOutstanding.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>

                        <td className="py-3 px-4 text-right font-mono text-emerald-700 text-xs">
                          {r.currentBucket > 0
                            ? `₹${r.currentBucket.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`
                            : '—'}
                        </td>

                        <td className="py-3 px-4 text-right font-mono text-amber-700 text-xs">
                          {r.bucket31To60 > 0
                            ? `₹${r.bucket31To60.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`
                            : '—'}
                        </td>

                        <td className="py-3 px-4 text-right font-mono text-orange-700 text-xs">
                          {r.bucket61To90 > 0
                            ? `₹${r.bucket61To90.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`
                            : '—'}
                        </td>

                        <td className="py-3 px-4 text-right font-mono text-rose-700 text-xs font-bold">
                          {r.bucketOver90 > 0
                            ? `₹${r.bucketOver90.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`
                            : '—'}
                        </td>

                        <td className="py-3 px-4 text-center text-xs text-slate-400">
                          {r.oldestInvoiceDate
                            ? new Date(r.oldestInvoiceDate).toLocaleDateString('en-IN', {
                                day: '2-digit',
                                month: 'short',
                                year: 'numeric',
                              })
                            : '—'}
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

      {/* ============================================================== */}
      {/* MODAL 1: RECORD CUSTOMER PAYMENT                               */}
      {/* ============================================================== */}
      {showPaymentModal && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-2xl w-full p-6 shadow-2xl max-h-[90vh] overflow-y-auto space-y-5">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div className="flex items-center gap-2">
                <DollarSign className="w-5 h-5 text-indigo-600" />
                <h3 className="text-lg font-bold text-slate-900">Record Customer Payment</h3>
              </div>
              <button
                onClick={() => setShowPaymentModal(false)}
                className="text-slate-400 hover:text-slate-600"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">Customer *</label>
                <select
                  value={payCustomerId}
                  onChange={(e) => {
                    setPayCustomerId(e.target.value);
                    if (e.target.value && payCompanyId) {
                      fetchOpenInvoicesForPayment(e.target.value, payCompanyId);
                    }
                  }}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm bg-white focus:ring-2 focus:ring-indigo-500"
                >
                  <option value="">-- Select Customer --</option>
                  {customers.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name} ({c.phone}) - Due: ₹{c.outstandingBalance.toFixed(2)}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">Company Receiving Payment *</label>
                <select
                  value={payCompanyId}
                  onChange={(e) => {
                    setPayCompanyId(e.target.value);
                    if (payCustomerId && e.target.value) {
                      fetchOpenInvoicesForPayment(payCustomerId, e.target.value);
                    }
                  }}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm bg-white focus:ring-2 focus:ring-indigo-500"
                >
                  <option value="">-- Select Company --</option>
                  {availableCompanies.map((comp) => (
                    <option key={comp.id} value={comp.id}>
                      {comp.name} {comp.gstin ? `[${comp.gstin}]` : ''}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">Branch *</label>
                <select
                  value={payBranchId}
                  onChange={(e) => setPayBranchId(e.target.value)}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm bg-white focus:ring-2 focus:ring-indigo-500"
                >
                  {user?.branches?.map((b) => (
                    <option key={b.branchId} value={b.branchId}>
                      {b.branchName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">Payment Method</label>
                <select
                  value={payMethod}
                  onChange={(e) => setPayMethod(Number(e.target.value))}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm bg-white focus:ring-2 focus:ring-indigo-500"
                >
                  <option value={1}>Cash</option>
                  <option value={2}>UPI</option>
                  <option value={3}>Card</option>
                  <option value={6}>Bank Transfer / Cheque</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">Amount Paid (₹) *</label>
                <input
                  type="number"
                  min="0"
                  step="any"
                  value={payAmount}
                  onChange={(e) => setPayAmount(Number(e.target.value))}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm font-bold font-mono focus:ring-2 focus:ring-indigo-500"
                  placeholder="0.00"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">Reference / UTR / Cheque #</label>
                <input
                  type="text"
                  value={payRef}
                  onChange={(e) => setPayRef(e.target.value)}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm focus:ring-2 focus:ring-indigo-500"
                  placeholder="Optional reference number"
                />
              </div>
            </div>

            {/* Invoices allocation section */}
            <div className="space-y-3 pt-2">
              <div className="flex items-center justify-between">
                <div>
                  <h4 className="text-xs font-bold text-slate-900 uppercase tracking-wider">
                    Allocate to Open Invoices
                  </h4>
                  <p className="text-[11px] text-slate-500">
                    Allocations apply only to invoices belonging to the selected company
                  </p>
                </div>
                {openInvoicesForPay.length > 0 && (
                  <button
                    type="button"
                    onClick={handleAutoAllocate}
                    className="px-2.5 py-1 bg-indigo-50 text-indigo-700 hover:bg-indigo-100 rounded text-xs font-semibold transition"
                  >
                    Auto-Allocate FIFO
                  </button>
                )}
              </div>

              {openInvoicesForPay.length === 0 ? (
                <div className="p-3 bg-slate-50 border border-slate-200 rounded-lg text-xs text-slate-500 text-center">
                  No unpaid invoices found for this customer under the selected company. Entire payment will be recorded as an unallocated customer advance.
                </div>
              ) : (
                <div className="border border-slate-200 rounded-lg overflow-hidden max-h-48 overflow-y-auto">
                  <table className="w-full text-xs text-left">
                    <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase">
                      <tr>
                        <th className="py-2 px-3">Invoice #</th>
                        <th className="py-2 px-3">Date</th>
                        <th className="py-2 px-3 text-right">Due Balance</th>
                        <th className="py-2 px-3 text-right">Allocate Amount</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {openInvoicesForPay.map((inv) => (
                        <tr key={inv.saleId}>
                          <td className="py-2 px-3 font-mono font-medium text-slate-900">
                            {inv.invoiceNumber}
                          </td>
                          <td className="py-2 px-3 text-slate-500">
                            {new Date(inv.invoiceDate).toLocaleDateString()}
                          </td>
                          <td className="py-2 px-3 text-right font-mono font-bold text-rose-600">
                            ₹{inv.remainingBalanceDue.toFixed(2)}
                          </td>
                          <td className="py-2 px-3 text-right">
                            <input
                              type="number"
                              min="0"
                              max={inv.remainingBalanceDue}
                              step="any"
                              value={invoiceAllocations[inv.saleId] || ''}
                              onChange={(e) => {
                                const val = Number(e.target.value);
                                setInvoiceAllocations({
                                  ...invoiceAllocations,
                                  [inv.saleId]: Math.min(val, inv.remainingBalanceDue),
                                });
                              }}
                              className="w-24 p-1 border border-slate-300 rounded text-right font-mono font-semibold"
                              placeholder="0.00"
                            />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {/* Allocation summary */}
              <div className="p-3 bg-slate-50 border border-slate-200 rounded-lg flex items-center justify-between text-xs">
                <div>
                  <span className="text-slate-500">Total Allocated: </span>
                  <span className="font-bold font-mono text-slate-900">₹{totalAllocatedInModal.toFixed(2)}</span>
                </div>
                <div>
                  <span className="text-slate-500">Unallocated Customer Advance: </span>
                  <span className="font-bold font-mono text-emerald-600">₹{unallocatedAdvanceInModal.toFixed(2)}</span>
                </div>
              </div>
            </div>

            <div className="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button
                type="button"
                onClick={() => setShowPaymentModal(false)}
                className="px-4 py-2 border border-slate-300 text-slate-700 hover:bg-slate-100 rounded-lg text-sm font-semibold transition"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleSubmitPayment}
                className="px-5 py-2 bg-indigo-600 text-white hover:bg-indigo-700 rounded-lg text-sm font-semibold shadow-sm transition"
              >
                Record Payment
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* MODAL 2: CUSTOMER AR LEDGER & INVOICES DETAILS                 */}
      {/* ============================================================== */}
      {showDetailsModal && selectedCustomer && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-4xl w-full p-6 shadow-2xl max-h-[90vh] overflow-y-auto space-y-5">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="text-lg font-bold text-slate-900">{selectedCustomer.name}</h3>
                  <span className="text-xs px-2 py-0.5 bg-slate-100 text-slate-600 rounded font-mono">
                    {selectedCustomer.code}
                  </span>
                </div>
                <p className="text-xs text-slate-500 mt-0.5">
                  Phone: {selectedCustomer.phone} | GSTIN: {selectedCustomer.gstin || 'None'} | Credit Limit: ₹{selectedCustomer.creditLimit?.toFixed(2)}
                </p>
              </div>
              <button
                onClick={() => setShowDetailsModal(false)}
                className="text-slate-400 hover:text-slate-600"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Balances breakdown */}
            {selectedCustomerSummary && (
              <div className="space-y-3">
                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div className="p-3 bg-slate-50 border border-slate-200 rounded-lg">
                    <span className="text-[11px] text-slate-500 uppercase font-semibold">Total Outstanding</span>
                    <p className="text-lg font-bold text-rose-600 mt-0.5">
                      ₹{selectedCustomerSummary.totalOutstandingBalance.toFixed(2)}
                    </p>
                  </div>
                  <div className="p-3 bg-slate-50 border border-slate-200 rounded-lg">
                    <span className="text-[11px] text-slate-500 uppercase font-semibold">Total Overdue</span>
                    <p className="text-lg font-bold text-amber-600 mt-0.5">
                      ₹{selectedCustomerSummary.totalOverdueBalance.toFixed(2)}
                    </p>
                  </div>
                  <div className="p-3 bg-slate-50 border border-slate-200 rounded-lg">
                    <span className="text-[11px] text-slate-500 uppercase font-semibold">Advance Balance</span>
                    <p className="text-lg font-bold text-emerald-600 mt-0.5">
                      ₹{selectedCustomerSummary.unallocatedAdvanceBalance.toFixed(2)}
                    </p>
                  </div>
                </div>

                {/* Branch-wise & Company-level Breakdown */}
                {selectedCustomerSummary.branchBalances && selectedCustomerSummary.branchBalances.length > 0 && (
                  <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2">
                    {selectedCustomerSummary.branchBalances.map((bb) => (
                      <div
                        key={bb.branchId}
                        onClick={() => {
                          const next = detailsBranchFilter === bb.branchId ? '' : bb.branchId;
                          setDetailsBranchFilter(next);
                          loadCustomerDetailsData(
                            selectedCustomer.id,
                            next,
                            detailsStartDate,
                            detailsEndDate,
                            detailsPreset === 'lifetime'
                          );
                        }}
                        className={`p-2.5 rounded-lg border text-xs cursor-pointer transition ${
                          detailsBranchFilter === bb.branchId
                            ? 'bg-indigo-50 border-indigo-400 ring-1 ring-indigo-300'
                            : 'bg-white border-slate-200 hover:border-indigo-200'
                        }`}
                      >
                        <div className="flex items-center justify-between gap-1">
                          <span className="font-bold text-slate-900 truncate">{bb.branchName}</span>
                          <span className="text-[9px] font-mono px-1.5 py-0.5 rounded bg-slate-100 text-slate-600">
                            {bb.branchCode}
                          </span>
                        </div>
                        <div className="text-[10px] text-slate-500 truncate mt-0.5">{bb.companyName}</div>
                        <div className="flex items-center justify-between mt-1.5 font-mono font-bold">
                          <span className={bb.outstandingBalance > 0 ? 'text-rose-600' : 'text-emerald-600'}>
                            Due: ₹{bb.outstandingBalance.toFixed(2)}
                          </span>
                          {bb.unallocatedAdvance > 0 && (
                            <span className="text-indigo-600 text-[10px]">
                              Adv: ₹{bb.unallocatedAdvance.toFixed(2)}
                            </span>
                          )}
                        </div>
                      </div>
                    ))}
                  </div>
                )}

                {/* Filter Bar: Branch Dropdown + Date Presets */}
                <div className="bg-slate-50 border border-slate-200 rounded-xl p-3 space-y-2.5">
                  <div className="flex flex-wrap items-center gap-1.5">
                    {(
                      [
                        { id: 'today', label: 'Today' },
                        { id: 'week', label: 'Week' },
                        { id: 'month', label: 'Monthly' },
                        { id: 'year', label: 'Year' },
                        { id: 'lifetime', label: 'Lifetime' },
                      ] as const
                    ).map((p) => (
                      <button
                        key={p.id}
                        type="button"
                        onClick={() => {
                          setDetailsPreset(p.id);
                          const range = computeDatePresetRange(p.id);
                          setDetailsStartDate(range.start);
                          setDetailsEndDate(range.end);
                          loadCustomerDetailsData(selectedCustomer.id, detailsBranchFilter, range.start, range.end, range.isLifetime);
                        }}
                        className={`px-2.5 py-1 rounded-lg text-[11px] font-bold border transition cursor-pointer ${
                          detailsPreset === p.id
                            ? 'bg-indigo-600 text-white border-indigo-600 shadow-xs'
                            : 'bg-white text-slate-600 border-slate-200 hover:bg-slate-100'
                        }`}
                      >
                        {p.label}
                      </button>
                    ))}
                  </div>
                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
                    <div>
                      <label className="block text-[10px] font-bold uppercase text-slate-500 mb-0.5">Branch</label>
                      <select
                        value={detailsBranchFilter}
                        onChange={(e) => {
                          setDetailsBranchFilter(e.target.value);
                          loadCustomerDetailsData(
                            selectedCustomer.id,
                            e.target.value,
                            detailsStartDate,
                            detailsEndDate,
                            detailsPreset === 'lifetime'
                          );
                        }}
                        className="w-full p-1.5 border border-slate-300 rounded text-xs bg-white"
                      >
                        <option value="">All Branches (All Companies)</option>
                        {(user?.branches || []).map((b) => (
                          <option key={b.branchId} value={b.branchId}>
                            {b.branchCode ? `${b.branchCode} — ` : ''}{b.branchName} ({b.companyName})
                          </option>
                        ))}
                      </select>
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold uppercase text-slate-500 mb-0.5">From Date</label>
                      <input
                        type="date"
                        value={detailsStartDate}
                        onChange={(e) => {
                          setDetailsPreset('custom');
                          setDetailsStartDate(e.target.value);
                          loadCustomerDetailsData(selectedCustomer.id, detailsBranchFilter, e.target.value, detailsEndDate, false);
                        }}
                        className="w-full p-1.5 border border-slate-300 rounded text-xs bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold uppercase text-slate-500 mb-0.5">To Date</label>
                      <input
                        type="date"
                        value={detailsEndDate}
                        onChange={(e) => {
                          setDetailsPreset('custom');
                          setDetailsEndDate(e.target.value);
                          loadCustomerDetailsData(selectedCustomer.id, detailsBranchFilter, detailsStartDate, e.target.value, false);
                        }}
                        className="w-full p-1.5 border border-slate-300 rounded text-xs bg-white"
                      />
                    </div>
                  </div>
                </div>
              </div>
            )}

            {/* Ledger table */}
            <div className="space-y-2">
              <h4 className="text-xs font-bold text-slate-900 uppercase tracking-wider">
                Accounts Receivable Ledger Entries (Pending &amp; Payment History)
              </h4>
              <div className="border border-slate-200 rounded-lg overflow-hidden max-h-64 overflow-y-auto">
                <table className="w-full text-left text-xs border-collapse">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase">
                    <tr>
                      <th className="py-2.5 px-3">Invoice / Txn Date</th>
                      <th className="py-2.5 px-3">Ref #</th>
                      <th className="py-2.5 px-3">Branch / Company</th>
                      <th className="py-2.5 px-3">Type / Mode</th>
                      <th className="py-2.5 px-3">Description</th>
                      <th className="py-2.5 px-3 text-right">Debit (₹)</th>
                      <th className="py-2.5 px-3 text-right">Credit (₹)</th>
                      <th className="py-2.5 px-3 text-right">Running Balance</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 text-slate-700">
                    {customerLedger.length === 0 ? (
                      <tr>
                        <td colSpan={8} className="text-center py-6 text-slate-400">
                          No ledger transactions recorded for this customer.
                        </td>
                      </tr>
                    ) : (
                      customerLedger.map((l) => (
                        <tr key={l.id} className="hover:bg-slate-50/80">
                          <td className="py-2 px-3 text-slate-700 whitespace-nowrap font-medium">
                            {new Date(l.invoiceDate || l.entryDate).toLocaleDateString('en-IN')}
                            {l.invoiceDate && (
                              <span className="block text-[9px] text-indigo-600 font-semibold">Invoice Date</span>
                            )}
                          </td>
                          <td className="py-2 px-3 font-mono font-medium text-slate-900">
                            {l.referenceNumber}
                          </td>
                          <td className="py-2 px-3 text-[11px]">
                            <div className="font-semibold text-slate-800">{l.branchName || '—'}</div>
                            <div className="text-[10px] text-slate-400">{l.companyName || ''}</div>
                          </td>
                          <td className="py-2 px-3 text-slate-600 font-medium">
                            <div>{l.entryTypeName}</div>
                            {l.paymentMethodName && (
                              <span className="inline-block mt-0.5 px-1.5 py-0.2 rounded bg-indigo-50 text-indigo-700 text-[9px] font-bold">
                                {l.paymentMethodName}
                              </span>
                            )}
                          </td>
                          <td className="py-2 px-3 text-slate-500 max-w-xs truncate">{l.description}</td>
                          <td className="py-2 px-3 text-right font-mono font-semibold text-rose-600">
                            {l.debitAmount > 0 ? `₹${l.debitAmount.toFixed(2)}` : '—'}
                          </td>
                          <td className="py-2 px-3 text-right font-mono font-semibold text-emerald-600">
                            {l.creditAmount > 0 ? `₹${l.creditAmount.toFixed(2)}` : '—'}
                          </td>
                          <td className="py-2 px-3 text-right font-mono font-bold text-slate-900">
                            ₹{l.runningBalance.toFixed(2)}
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>

            {/* Unpaid invoices */}
            <div className="space-y-2">
              <h4 className="text-xs font-bold text-slate-900 uppercase tracking-wider">
                Unpaid Invoices Breakdown
              </h4>
              <div className="border border-slate-200 rounded-lg overflow-hidden max-h-48 overflow-y-auto">
                <table className="w-full text-left text-xs border-collapse">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase">
                    <tr>
                      <th className="py-2 px-3">Invoice #</th>
                      <th className="py-2 px-3">Date</th>
                      <th className="py-2 px-3">Due Date</th>
                      <th className="py-2 px-3">Company</th>
                      <th className="py-2 px-3 text-right">Grand Total</th>
                      <th className="py-2 px-3 text-right">Balance Due</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {customerInvoices.length === 0 ? (
                      <tr>
                        <td colSpan={6} className="text-center py-4 text-slate-400">
                          All invoices are fully paid.
                        </td>
                      </tr>
                    ) : (
                      customerInvoices.map((inv) => (
                        <tr key={inv.saleId}>
                          <td className="py-2 px-3 font-mono font-medium text-slate-900">
                            {inv.invoiceNumber}
                          </td>
                          <td className="py-2 px-3 text-slate-500">
                            {new Date(inv.invoiceDate).toLocaleDateString()}
                          </td>
                          <td className="py-2 px-3 text-slate-500">
                            {inv.dueDate ? new Date(inv.dueDate).toLocaleDateString() : '—'}
                          </td>
                          <td className="py-2 px-3 text-slate-600">{inv.companyName}</td>
                          <td className="py-2 px-3 text-right font-mono">
                            ₹{inv.grandTotal.toFixed(2)}
                          </td>
                          <td className="py-2 px-3 text-right font-mono font-bold text-rose-600">
                            ₹{inv.remainingBalanceDue.toFixed(2)}
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="flex justify-end pt-3 border-t border-slate-200">
              <button
                type="button"
                onClick={() => setShowDetailsModal(false)}
                className="px-4 py-2 bg-slate-100 text-slate-700 hover:bg-slate-200 rounded-lg text-sm font-semibold transition"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* MODAL 3: CUSTOMER STATEMENT (DISTINCT PRINTABLE A4 LAYOUT)     */}
      {/* ============================================================== */}
      {showStatementModal && selectedCustomer && (() => {
        const isUnitechStmt =
          (statementData?.companyName || '').toUpperCase().includes('UNITECH') ||
          (statementData?.branchCode || '').toUpperCase().startsWith('UT');
        const brandKey: BrandKey = isUnitechStmt ? 'UNITECH' : 'THARUN';
        const activeUpiId = getBrandUpiId(brandKey);
        const activeGpayNo = getBrandGpayNumber(brandKey);
        const payableAmt = Math.max(0, Number(statementData?.closingBalance || 0));
        const upiUri = buildUpiPaymentUri({
          upiId: activeUpiId,
          payeeName: statementData?.companyName || 'T.S. Tharun Paints',
          amount: payableAmt,
          docNumber: `KHATA-${statementData?.customerCode || ''}`,
        });

        return (
          <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
            <div className="bg-white rounded-2xl max-w-4xl w-full p-6 shadow-2xl max-h-[92vh] overflow-y-auto space-y-4">
              <div className="flex items-center justify-between pb-3 border-b border-slate-200">
                <div className="flex items-center gap-2">
                  <FileText className="w-5 h-5 text-indigo-600" />
                  <h3 className="text-lg font-bold text-slate-900">Customer Ledger Statement</h3>
                </div>
                <div className="flex items-center gap-2">
                  <button
                    onClick={() => {
                      if (selectedCustomer) {
                        setWhatsAppCustomer({
                          ...selectedCustomer,
                          companyName: statementData?.companyName,
                          outstandingBalance: statementData?.closingBalance ?? selectedCustomer.outstandingBalance,
                        });
                      }
                    }}
                    className="flex items-center gap-1.5 px-3 py-1.5 bg-emerald-600 text-white hover:bg-emerald-700 rounded-lg text-xs font-semibold transition cursor-pointer"
                  >
                    <MessageCircle className="w-3.5 h-3.5" />
                    <span>WhatsApp</span>
                  </button>
                  {hasFeature('customer.statement_print') && (
                    <button
                      onClick={() =>
                        printDocumentElement(
                          'customer-ledger-statement-print',
                          'ledger-statement-print-frame',
                          `Ledger Statement - ${statementData?.customerName || 'Customer'}`
                        )
                      }
                      className="flex items-center gap-1.5 px-3.5 py-1.5 bg-indigo-600 text-white hover:bg-indigo-700 rounded-lg text-xs font-bold shadow transition cursor-pointer"
                    >
                      <Printer className="w-3.5 h-3.5" />
                      <span>Print Ledger Statement</span>
                    </button>
                  )}
                  <button
                    onClick={() => setShowStatementModal(false)}
                    className="text-slate-400 hover:text-slate-600 cursor-pointer"
                  >
                    <X className="w-5 h-5" />
                  </button>
                </div>
              </div>

              {/* Filter controls: Presets (Lifetime default) + Branch Dropdown + Dates */}
              <div className="bg-slate-50 p-3.5 rounded-xl border border-slate-200 space-y-2.5">
                <div className="flex flex-wrap items-center gap-1.5">
                  <span className="text-[10px] font-bold uppercase text-slate-500 mr-1">Period:</span>
                  {(
                    [
                      { id: 'today', label: 'Today' },
                      { id: 'week', label: 'Week' },
                      { id: 'month', label: 'Monthly' },
                      { id: 'year', label: 'Year' },
                      { id: 'lifetime', label: 'Lifetime' },
                    ] as const
                  ).map((p) => (
                    <button
                      key={p.id}
                      type="button"
                      onClick={() => {
                        setStatementPreset(p.id);
                        const range = computeDatePresetRange(p.id);
                        setStatementStartDate(range.start);
                        setStatementEndDate(range.end);
                        fetchStatement(selectedCustomer.id, statementBranchId, range.start, range.end, range.isLifetime);
                      }}
                      className={`px-3 py-1 rounded-lg text-xs font-bold border transition cursor-pointer ${
                        statementPreset === p.id
                          ? 'bg-indigo-600 text-white border-indigo-600 shadow-xs'
                          : 'bg-white text-slate-600 border-slate-200 hover:bg-slate-100'
                      }`}
                    >
                      {p.label}
                    </button>
                  ))}
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div>
                    <label className="block text-[11px] font-semibold text-slate-600 mb-1">Branch (Shows Company in Details)</label>
                    <select
                      value={statementBranchId}
                      onChange={(e) => {
                        setStatementBranchId(e.target.value);
                        fetchStatement(
                          selectedCustomer.id,
                          e.target.value,
                          statementStartDate,
                          statementEndDate,
                          statementPreset === 'lifetime'
                        );
                      }}
                      className="w-full p-2 border border-slate-300 rounded-lg text-xs bg-white font-semibold"
                    >
                      <option value="">All Branches (All Companies)</option>
                      {(user?.branches || []).map((b) => (
                        <option key={b.branchId} value={b.branchId}>
                          {b.branchCode ? `${b.branchCode} — ` : ''}{b.branchName} ({b.companyName})
                        </option>
                      ))}
                    </select>
                  </div>

                  <div>
                    <label className="block text-[11px] font-semibold text-slate-600 mb-1">From Date</label>
                    <input
                      type="date"
                      value={statementStartDate}
                      onChange={(e) => {
                        setStatementPreset('custom');
                        setStatementStartDate(e.target.value);
                        fetchStatement(selectedCustomer.id, statementBranchId, e.target.value, statementEndDate, false);
                      }}
                      className="w-full p-2 border border-slate-300 rounded-lg text-xs bg-white"
                    />
                  </div>

                  <div>
                    <label className="block text-[11px] font-semibold text-slate-600 mb-1">To Date</label>
                    <input
                      type="date"
                      value={statementEndDate}
                      onChange={(e) => {
                        setStatementPreset('custom');
                        setStatementEndDate(e.target.value);
                        fetchStatement(selectedCustomer.id, statementBranchId, statementStartDate, e.target.value, false);
                      }}
                      className="w-full p-2 border border-slate-300 rounded-lg text-xs bg-white"
                    />
                  </div>
                </div>
              </div>

              {/* Distinct Printable Ledger Statement Sheet */}
              {statementLoading ? (
                <div className="p-10 text-center text-xs text-slate-500 border border-slate-200 rounded-xl">
                  Generating ledger statement...
                </div>
              ) : statementData ? (
                <div
                  id="customer-ledger-statement-print"
                  className="bg-white border border-slate-300 rounded-xl overflow-hidden shadow-xs text-slate-900"
                >
                  {/* Accent Top Statement Header (distinct from bill) */}
                  <div className="bg-slate-900 text-white px-6 py-4 flex justify-between items-start gap-4">
                    <div>
                      <div className="text-[10px] font-bold uppercase tracking-[0.2em] text-indigo-300">
                        Account Ledger Statement
                      </div>
                      <h2 className="text-xl font-black tracking-tight mt-0.5">
                        {statementData.companyName}
                      </h2>
                      {statementData.branchName && (
                        <p className="text-xs font-semibold text-amber-300 mt-0.5">
                          Branch: {statementData.branchCode ? `${statementData.branchCode} · ` : ''}{statementData.branchName}
                        </p>
                      )}
                      {statementData.companyGstin && (
                        <p className="text-[11px] font-mono text-slate-300 mt-0.5">
                          GSTIN: {statementData.companyGstin}
                        </p>
                      )}
                      <p className="text-[11px] text-slate-300 max-w-md mt-0.5">
                        {statementData.branchAddress || statementData.companyAddress}
                      </p>
                      {(statementData.branchPhone || statementData.companyPhone) && (
                        <p className="text-[11px] text-slate-300">
                          Ph: {statementData.branchPhone || statementData.companyPhone}
                        </p>
                      )}
                    </div>

                    <div className="text-right shrink-0">
                      <span className="inline-block px-3 py-1 bg-indigo-500/20 border border-indigo-400/50 text-indigo-100 rounded-md text-[11px] font-bold uppercase tracking-wider">
                        {statementData.isLifetime ? 'Lifetime Statement' : 'Period Statement'}
                      </span>
                      <p className="text-[11px] text-slate-300 mt-2">
                        From: <strong className="text-white">{new Date(statementData.startDate).toLocaleDateString('en-IN')}</strong>
                      </p>
                      <p className="text-[11px] text-slate-300">
                        To: <strong className="text-white">{new Date(statementData.endDate).toLocaleDateString('en-IN')}</strong>
                      </p>
                      <p className="text-[10px] text-slate-400 mt-1">
                        Generated: {new Date().toLocaleDateString('en-IN')}
                      </p>
                    </div>
                  </div>

                  <div className="p-5 space-y-4">
                    {/* Customer & Account Summary Band */}
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 bg-indigo-50/50 border border-indigo-100 rounded-lg p-3.5 text-xs">
                      <div>
                        <span className="text-[10px] text-indigo-600 uppercase font-bold tracking-wider">Statement For</span>
                        <p className="text-sm font-extrabold text-slate-900 mt-0.5">{statementData.customerName}</p>
                        <p className="text-slate-600">Phone: {statementData.customerPhone || '—'}</p>
                        {statementData.customerAddress && (
                          <p className="text-slate-600 text-[11px] mt-0.5">{statementData.customerAddress}</p>
                        )}
                        {statementData.customerGstin && (
                          <p className="font-mono text-slate-700 font-semibold mt-0.5">GSTIN: {statementData.customerGstin}</p>
                        )}
                      </div>
                      <div className="sm:text-right flex flex-col justify-between">
                        <div>
                          <span className="text-[10px] text-indigo-600 uppercase font-bold tracking-wider">Account Code</span>
                          <p className="text-sm font-black font-mono text-slate-900 mt-0.5">{statementData.customerCode}</p>
                        </div>
                        <div className="mt-2">
                          <span className="text-[10px] text-slate-500 uppercase font-bold">Net Amount Payable</span>
                          <p className={`text-lg font-black font-mono ${payableAmt > 0 ? 'text-rose-700' : 'text-emerald-700'}`}>
                            ₹{Number(statementData.closingBalance || 0).toFixed(2)}
                          </p>
                        </div>
                      </div>
                    </div>

                    {/* Statement KPI Strip */}
                    <div className="grid grid-cols-4 border border-slate-200 rounded-lg divide-x divide-slate-200 text-center text-xs bg-slate-50/70">
                      <div className="py-2.5 px-2">
                        <span className="text-[10px] text-slate-500 uppercase font-bold block">Opening Bal</span>
                        <span className="text-sm font-bold font-mono text-slate-800">
                          ₹{Number(statementData.openingBalance || 0).toFixed(2)}
                        </span>
                      </div>
                      <div className="py-2.5 px-2">
                        <span className="text-[10px] text-slate-500 uppercase font-bold block">Total Billed (+)</span>
                        <span className="text-sm font-bold font-mono text-rose-600">
                          ₹{Number(statementData.totalDebits || 0).toFixed(2)}
                        </span>
                      </div>
                      <div className="py-2.5 px-2">
                        <span className="text-[10px] text-slate-500 uppercase font-bold block">Total Received (-)</span>
                        <span className="text-sm font-bold font-mono text-emerald-600">
                          ₹{Number(statementData.totalCredits || 0).toFixed(2)}
                        </span>
                      </div>
                      <div className="py-2.5 px-2 bg-indigo-50/70">
                        <span className="text-[10px] text-indigo-700 uppercase font-bold block">Closing Due</span>
                        <span className="text-sm font-black font-mono text-indigo-900">
                          ₹{Number(statementData.closingBalance || 0).toFixed(2)}
                        </span>
                      </div>
                    </div>

                    {/* Entries Table with Actual Invoice Date + Payment Method + Branch */}
                    <table className="w-full text-[11px] text-left border border-slate-200 border-collapse">
                      <thead className="bg-slate-800 text-white uppercase text-[10px]">
                        <tr>
                          <th className="py-2 px-2.5 border-r border-slate-700">Invoice / Date</th>
                          <th className="py-2 px-2.5 border-r border-slate-700">Ref #</th>
                          <th className="py-2 px-2.5 border-r border-slate-700">Branch</th>
                          <th className="py-2 px-2.5 border-r border-slate-700">Particulars &amp; Mode</th>
                          <th className="py-2 px-2.5 border-r border-slate-700 text-right">Debit (₹)</th>
                          <th className="py-2 px-2.5 border-r border-slate-700 text-right">Credit (₹)</th>
                          <th className="py-2 px-2.5 text-right">Balance (₹)</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-200">
                        {statementData.entries.length === 0 ? (
                          <tr>
                            <td colSpan={7} className="py-6 text-center text-slate-400">
                              No transactions found for the selected branch and period.
                            </td>
                          </tr>
                        ) : (
                          statementData.entries.map((entry: any, idx: number) => (
                            <tr key={idx} className={idx % 2 === 1 ? 'bg-slate-50/60' : 'bg-white'}>
                              <td className="py-1.5 px-2.5 border-r border-slate-200 whitespace-nowrap font-medium">
                                {new Date(entry.invoiceDate || entry.date).toLocaleDateString('en-IN')}
                              </td>
                              <td className="py-1.5 px-2.5 border-r border-slate-200 font-mono font-semibold text-slate-900 whitespace-nowrap">
                                {entry.referenceNumber}
                              </td>
                              <td className="py-1.5 px-2.5 border-r border-slate-200 text-slate-600 text-[10px]">
                                <div>{entry.branchName || '—'}</div>
                                {entry.companyName && !statementData.branchName && (
                                  <div className="text-[9px] text-slate-400">{entry.companyName}</div>
                                )}
                              </td>
                              <td className="py-1.5 px-2.5 border-r border-slate-200">
                                <span className="font-semibold text-slate-800">{entry.transactionType}</span>
                                {entry.paymentMethodName && (
                                  <span className="ml-1.5 px-1.5 py-0.2 rounded bg-indigo-50 text-indigo-700 border border-indigo-200 text-[9px] font-bold">
                                    {entry.paymentMethodName}
                                  </span>
                                )}
                                <div className="text-[10px] text-slate-500">{entry.description}</div>
                              </td>
                              <td className="py-1.5 px-2.5 border-r border-slate-200 text-right font-mono text-rose-600 font-semibold whitespace-nowrap">
                                {entry.debit > 0 ? `₹${Number(entry.debit).toFixed(2)}` : '—'}
                              </td>
                              <td className="py-1.5 px-2.5 border-r border-slate-200 text-right font-mono text-emerald-600 font-semibold whitespace-nowrap">
                                {entry.credit > 0 ? `₹${Number(entry.credit).toFixed(2)}` : '—'}
                              </td>
                              <td className="py-1.5 px-2.5 text-right font-mono font-bold text-slate-900 whitespace-nowrap">
                                ₹{Number(entry.runningBalance).toFixed(2)}
                              </td>
                            </tr>
                          ))
                        )}
                      </tbody>
                    </table>

                    {/* Payment Method + Bank Details + UPI QR Code Block */}
                    <div className="avoid-break border border-slate-300 rounded-lg p-3.5 bg-slate-50/60 flex flex-col sm:flex-row items-center justify-between gap-4">
                      <div className="w-full">
                        <div className="text-[10px] font-extrabold uppercase tracking-wider text-indigo-800 border-b border-slate-300 pb-1 mb-1.5">
                          Payment Methods &amp; Bank Transfer Details
                        </div>
                        <table className="text-[10.5px] leading-[1.45] w-full text-slate-800">
                          <tbody>
                            <tr>
                              <td className="font-semibold pr-3 text-slate-500 w-28">Accepted Modes</td>
                              <td className="font-bold text-slate-900">Cash · UPI / G-Pay · Bank Transfer (NEFT / IMPS) · Card / Cheque</td>
                            </tr>
                            <tr>
                              <td className="font-semibold pr-3 text-slate-500">Bank Name</td>
                              <td className="font-semibold">{OFFICIAL_BANK_DETAILS.bankName}</td>
                            </tr>
                            <tr>
                              <td className="font-semibold pr-3 text-slate-500">Branch / IFSC</td>
                              <td className="font-mono font-bold">
                                {OFFICIAL_BANK_DETAILS.branch} · {OFFICIAL_BANK_DETAILS.ifsc}
                              </td>
                            </tr>
                            <tr>
                              <td className="font-semibold pr-3 text-slate-500">Account Number</td>
                              <td className="font-mono font-bold">{OFFICIAL_BANK_DETAILS.accountNumber}</td>
                            </tr>
                            <tr>
                              <td className="font-semibold pr-3 text-slate-500">UPI ID / G-Pay</td>
                              <td className="font-mono font-bold text-indigo-800">
                                {activeUpiId} &nbsp;|&nbsp; G-Pay: {activeGpayNo}
                              </td>
                            </tr>
                          </tbody>
                        </table>
                      </div>

                      <div className="flex flex-col items-center shrink-0 bg-white border border-slate-300 rounded-lg p-2.5">
                        <UpiQrSvg uri={upiUri} size={88} />
                        <div className="text-[9.5px] font-extrabold text-slate-900 mt-1">
                          Scan &amp; Pay via UPI
                        </div>
                        <div className="text-[10px] font-mono font-bold text-indigo-700">
                          {payableAmt > 0 ? `₹${payableAmt.toFixed(2)}` : 'Enter Amount'}
                        </div>
                      </div>
                    </div>

                    {/* Distinct Statement Footer */}
                    <div className="avoid-break flex items-end justify-between pt-2 text-[10px] text-slate-500 border-t border-slate-200">
                      <p>
                        This is a computer-generated account ledger statement (not a tax invoice). Please notify us within 7 days for any discrepancy.
                      </p>
                      <div className="text-right shrink-0 pl-4">
                        <div className="h-8" />
                        <div className="font-bold text-slate-800 border-t border-slate-400 pt-1 px-4">
                          Authorized Signatory
                        </div>
                      </div>
                    </div>
                  </div>
                </div>
              ) : (
                <div className="p-10 text-center text-xs text-slate-400 border border-slate-200 rounded-xl">
                  Unable to load statement data.
                </div>
              )}
            </div>
          </div>
        );
      })()}

      {/* ============================================================== */}
      {/* MODAL 4: CREDIT CONFIGURATION                                  */}
      {/* ============================================================== */}
      {showConfigModal && selectedCustomer && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <h3 className="text-base font-bold text-slate-900">
                Configure Credit Terms: {selectedCustomer.name}
              </h3>
              <button onClick={() => setShowConfigModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="space-y-3 text-sm">
              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">
                  Credit Limit (₹)
                </label>
                <input
                  type="number"
                  min="0"
                  step="any"
                  value={configCreditLimit}
                  onChange={(e) => setConfigCreditLimit(Number(e.target.value))}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm font-mono font-bold"
                />
                <span className="text-[11px] text-slate-400">Set to 0 for unlimited credit.</span>
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-600 mb-1">
                  Credit Days (Invoice Due Term)
                </label>
                <input
                  type="number"
                  min="1"
                  max="365"
                  value={configCreditDays}
                  onChange={(e) => setConfigCreditDays(Number(e.target.value))}
                  className="w-full p-2.5 border border-slate-300 rounded-lg text-sm font-mono"
                />
              </div>

              <div className="flex items-center gap-2 pt-2">
                <input
                  type="checkbox"
                  id="blockCredit"
                  checked={configIsBlocked}
                  onChange={(e) => setConfigIsBlocked(e.target.checked)}
                  className="w-4 h-4 text-rose-600 rounded"
                />
                <label htmlFor="blockCredit" className="text-xs font-semibold text-rose-700">
                  Block Credit Purchases for this Customer
                </label>
              </div>
            </div>

            <div className="flex justify-end gap-2 pt-3 border-t border-slate-200">
              <button
                type="button"
                onClick={() => setShowConfigModal(false)}
                className="px-4 py-2 border border-slate-300 text-slate-700 hover:bg-slate-100 rounded-lg text-xs font-semibold"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleSaveCreditConfig}
                className="px-4 py-2 bg-indigo-600 text-white hover:bg-indigo-700 rounded-lg text-xs font-semibold shadow-sm"
              >
                Save Changes
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* MODAL 5: PAYMENT REVERSAL                                      */}
      {/* ============================================================== */}
      {showReverseModal && selectedPaymentToReverse && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div className="flex items-center gap-2 text-rose-600">
                <RotateCcw className="w-5 h-5" />
                <h3 className="text-base font-bold">Reverse Payment Receipt</h3>
              </div>
              <button onClick={() => setShowReverseModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="p-3 bg-rose-50 border border-rose-200 rounded-lg text-xs text-rose-800 space-y-1">
              <p className="font-semibold">
                Receipt: {selectedPaymentToReverse.paymentNumber} — ₹{selectedPaymentToReverse.amount.toFixed(2)}
              </p>
              <p>
                Reversing this payment will restore the customer's outstanding balance and restore balance due on all allocated invoices.
              </p>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-600 mb-1">
                Reason for Reversal *
              </label>
              <textarea
                value={reversalReason}
                onChange={(e) => setReversalReason(e.target.value)}
                placeholder="e.g. Cheque bounced, entered incorrect amount, duplicate receipt"
                rows={3}
                className="w-full p-2.5 border border-slate-300 rounded-lg text-xs focus:ring-2 focus:ring-rose-500"
              />
            </div>

            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setShowReverseModal(false)}
                className="px-4 py-2 border border-slate-300 text-slate-700 hover:bg-slate-100 rounded-lg text-xs font-semibold"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleSubmitReversal}
                className="px-4 py-2 bg-rose-600 text-white hover:bg-rose-700 rounded-lg text-xs font-semibold shadow-sm"
              >
                Confirm Reversal
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================== */}
      {/* MODAL 6: ADD / EDIT CUSTOMER WITH GSTIN VERIFICATION           */}
      {/* ============================================================== */}
      <CustomerFormModal
        isOpen={showNewCustomerModal}
        onClose={() => {
          setShowNewCustomerModal(false);
          setEditingCustomer(null);
        }}
        onSaved={() => {
          loadAllArData();
        }}
        initialCustomer={editingCustomer}
        companyId={user?.branches?.find((b) => b.branchId === selectedBranchId)?.companyId || user?.branches?.[0]?.companyId || null}
        branchId={selectedBranchId || user?.branches?.[0]?.branchId || null}
        companyName={user?.branches?.find((b) => b.branchId === selectedBranchId)?.companyName || null}
      />

      <GstinHistoryModal
        isOpen={showGstinHistoryModal}
        onClose={() => {
          setShowGstinHistoryModal(false);
          setHistoryCustomer(null);
        }}
        customerId={historyCustomer?.id}
        customerName={historyCustomer?.name}
        companyId={historyCustomer?.companyId || user?.branches?.find((b) => b.branchId === selectedBranchId)?.companyId || null}
      />

      {whatsAppCustomer && (
        <WhatsAppShareModal
          isOpen={!!whatsAppCustomer}
          onClose={() => setWhatsAppCustomer(null)}
          title={`WhatsApp Khata Statement: ${whatsAppCustomer.name}`}
          customerLabel={whatsAppCustomer.companyName || whatsAppCustomer.name}
          defaultPhone={whatsAppCustomer.phone || ''}
          initialMessage={formatCustomerDueWhatsAppMessage({
            customerName: whatsAppCustomer.name,
            phone: whatsAppCustomer.phone || undefined,
            branchOrCompany: whatsAppCustomer.companyName || 'T.S. Tharun Paints / UniTech',
            netBalance: Number(whatsAppCustomer.outstandingBalance ?? whatsAppCustomer.totalOutstandingBalance ?? 0),
            creditLimit: Number(whatsAppCustomer.creditLimit || 0),
          })}
        />
      )}
    </div>
  );
};

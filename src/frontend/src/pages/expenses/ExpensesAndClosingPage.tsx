import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  Banknote,
  Building2,
  MapPin,
  RefreshCw,
  Plus,
  CheckCircle2,
  AlertTriangle,
  XCircle,
  Clock,
  Check,
  Tag,
  Coins,
  Receipt,
  Lock,
  PieChart
} from 'lucide-react';

interface ExpenseCategory {
  id: string;
  companyId: string;
  companyName: string;
  branchId?: string;
  branchName?: string;
  categoryCode: string;
  categoryName: string;
  description?: string;
  linkedGeneralLedgerAccountId?: string;
  linkedGeneralLedgerAccountCode?: string;
  linkedGeneralLedgerAccountName?: string;
  isActive: boolean;
}

interface ExpenseVoucher {
  id: string;
  companyId: string;
  companyName: string;
  branchId: string;
  branchName: string;
  voucherNumber: string;
  expenseDate: string;
  expenseCategoryId: string;
  categoryCode: string;
  categoryName: string;
  payee: string;
  description: string;
  amount: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  isGstClaimable: boolean;
  paymentMethod: number;
  paymentMethodName: string;
  cashBankAccountId?: string;
  cashBankAccountName?: string;
  referenceNumber?: string;
  attachmentReference?: string;
  createdByUserName: string;
  approvedByUserName?: string;
  approvedAt?: string;
  rejectionReason?: string;
  reversalReason?: string;
  reversedAt?: string;
  reversedByUserName?: string;
  status: number;
  statusName: string;
  journalNumber?: string;
  createdAt: string;
}

interface PettyCashFund {
  id: string;
  companyId: string;
  companyName: string;
  branchId: string;
  branchName: string;
  fundName: string;
  openingFloat: number;
  currentBalance: number;
  lastReconciliationDate?: string;
  isActive: boolean;
}

interface PettyCashTransaction {
  id: string;
  transactionType: number;
  transactionTypeName: string;
  transactionDate: string;
  amount: number;
  runningBalance: number;
  referenceNumber?: string;
  description: string;
  voucherNumber?: string;
  createdByUserName: string;
}

interface DailyBranchClosing {
  id: string;
  companyId: string;
  companyName: string;
  branchId: string;
  branchName: string;
  closingNumber: string;
  closingDate: string;
  openingCash: number;
  cashSales: number;
  cashCustomerReceipts: number;
  cashSupplierPayments: number;
  cashExpenses: number;
  cashDeposits: number;
  cashWithdrawals: number;
  cashAdditions: number;
  cashRemovals: number;
  expectedClosingCash: number;
  physicalCashCount: number;
  discrepancy: number;
  status: number;
  statusName: string;
  closingUserName: string;
  closedAt?: string;
  reopenedByUserName?: string;
  reopenedAt?: string;
  reopenReason?: string;
  notes?: string;
}

interface PreviewClosing {
  openingCash: number;
  cashSales: number;
  cashCustomerReceipts: number;
  cashSupplierPayments: number;
  cashExpenses: number;
  cashDeposits: number;
  cashWithdrawals: number;
  cashAdditions: number;
  cashRemovals: number;
  expectedClosingCash: number;
  isAlreadyClosed: boolean;
  existingClosingId?: string;
}

interface ExpenseSummaryReport {
  totalExpenses: number;
  totalTaxableAmount: number;
  totalGstAmount: number;
  totalVouchersCount: number;
  categoryBreakdown: {
    categoryId: string;
    categoryCode: string;
    categoryName: string;
    totalAmount: number;
    voucherCount: number;
    percentage: number;
  }[];
  branchBreakdown: {
    branchId: string;
    branchName: string;
    totalAmount: number;
    voucherCount: number;
  }[];
}

interface CashDiscrepancyReport {
  totalShortage: number;
  totalExcess: number;
  netDiscrepancy: number;
  totalClosingsAnalyzed: number;
  discrepancyClosingsCount: number;
  closingsWithDiscrepancies: DailyBranchClosing[];
}

export const ExpensesAndClosingPage: React.FC = () => {
  const { user } = useAuth();

  // Legal Entities & Active Context
  const companies = useMemo(() => {
    if (!user?.branches) return [];
    const unique = new Map<string, { id: string; name: string; gstin?: string }>();
    user.branches.forEach(b => {
      if (b.companyId && !unique.has(b.companyId)) {
        unique.set(b.companyId, {
          id: b.companyId,
          name: b.companyName || 'Company',
          gstin: b.companyGstin
        });
      }
    });
    return Array.from(unique.values());
  }, [user?.branches]);

  const [selectedCompanyId, setSelectedCompanyId] = useState<string>(() => {
    return companies[0]?.id || user?.branches?.[0]?.companyId || '';
  });

  const [selectedBranchId, setSelectedBranchId] = useState<string>('');

  // Tab State
  type ActiveTab = 'vouchers' | 'categories' | 'petty-cash' | 'daily-closing' | 'reports';
  const [activeTab, setActiveTab] = useState<ActiveTab>('vouchers');

  // Loading & Alert Messages
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Data State
  const [vouchers, setVouchers] = useState<ExpenseVoucher[]>([]);
  const vouchersTable = useTableSort(vouchers);
  const [categories, setCategories] = useState<ExpenseCategory[]>([]);
  const [pettyFunds, setPettyFunds] = useState<PettyCashFund[]>([]);
  const [activeFundId, setActiveFundId] = useState<string>('');
  const [pettyTransactions, setPettyTransactions] = useState<PettyCashTransaction[]>([]);
  const [dailyClosings, setDailyClosings] = useState<DailyBranchClosing[]>([]);
  const [closingPreview, setClosingPreview] = useState<PreviewClosing | null>(null);
  const [previewDate, setPreviewDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [summaryReport, setSummaryReport] = useState<ExpenseSummaryReport | null>(null);
  const [discrepancyReport, setDiscrepancyReport] = useState<CashDiscrepancyReport | null>(null);

  // Cash/Bank Accounts for payment selector
  const [cashBankAccounts, setCashBankAccounts] = useState<any[]>([]);

  // Modals
  const [showCreateVoucherModal, setShowCreateVoucherModal] = useState<boolean>(false);
  const [showCreateCategoryModal, setShowCreateCategoryModal] = useState<boolean>(false);
  const [showReplenishModal, setShowReplenishModal] = useState<boolean>(false);
  const [showPettyCountModal, setShowPettyCountModal] = useState<boolean>(false);
  const [showSubmitClosingModal, setShowSubmitClosingModal] = useState<boolean>(false);
  const [showReopenClosingModal, setShowReopenClosingModal] = useState<boolean>(false);
  const [showDrawerActionModal, setShowDrawerActionModal] = useState<boolean>(false);
  const [actionVoucher, setActionVoucher] = useState<ExpenseVoucher | null>(null);
  const [rejectReason, setRejectReason] = useState<string>('');
  const [reverseReason, setReverseReason] = useState<string>('');
  const [showRejectModal, setShowRejectModal] = useState<boolean>(false);
  const [showReverseModal, setShowReverseModal] = useState<boolean>(false);

  // Form states: Create Voucher
  const [voucherBranchId, setVoucherBranchId] = useState<string>('');
  const [voucherCategoryId, setVoucherCategoryId] = useState<string>('');
  const [voucherDate, setVoucherDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [voucherPayee, setVoucherPayee] = useState<string>('');
  const [voucherDesc, setVoucherDesc] = useState<string>('');
  const [voucherAmount, setVoucherAmount] = useState<number>(0);
  const [voucherTaxable, setVoucherTaxable] = useState<number>(0);
  const [voucherCgst, setVoucherCgst] = useState<number>(0);
  const [voucherSgst, setVoucherSgst] = useState<number>(0);
  const [voucherGstClaim, setVoucherGstClaim] = useState<boolean>(false);
  const [voucherPaymentMethod, setVoucherPaymentMethod] = useState<number>(1); // Cash = 1, PettyCash = 5
  const [voucherAccountId, setVoucherAccountId] = useState<string>('');
  const [voucherRef, setVoucherRef] = useState<string>('');
  const [voucherSubmitNow, setVoucherSubmitNow] = useState<boolean>(true);
  const [voucherPostNow, setVoucherPostNow] = useState<boolean>(false);

  // Form states: Category
  const [catCode, setCatCode] = useState<string>('');
  const [catName, setCatName] = useState<string>('');
  const [catDesc, setCatDesc] = useState<string>('');

  // Form states: Replenish
  const [repAmount, setRepAmount] = useState<number>(0);
  const [repSourceAccId, setRepSourceAccId] = useState<string>('');
  const [repRef, setRepRef] = useState<string>('');
  const [repDesc, setRepDesc] = useState<string>('');

  // Form states: Petty count
  const [pettyPhysicalCount, setPettyPhysicalCount] = useState<number>(0);
  const [pettyCountNotes, setPettyCountNotes] = useState<string>('');

  // Form states: Daily Closing
  const [closingPhysicalCount, setClosingPhysicalCount] = useState<number>(0);
  const [closingNotes, setClosingNotes] = useState<string>('');
  const [selectedClosingToReopen, setSelectedClosingToReopen] = useState<DailyBranchClosing | null>(null);
  const [reopenReason, setReopenReason] = useState<string>('');

  // Form states: Cash drawer action
  const [drawerActionType, setDrawerActionType] = useState<number>(7); // CashAddition = 7, CashRemoval = 8
  const [drawerAmount, setDrawerAmount] = useState<number>(0);
  const [drawerDesc, setDrawerDesc] = useState<string>('');
  const [drawerRef, setDrawerRef] = useState<string>('');

  // Branches list for current company
  const companyBranches = useMemo(() => {
    if (!user?.branches) return [];
    return user.branches.filter(b => b.companyId === selectedCompanyId);
  }, [user?.branches, selectedCompanyId]);

  // Load Data
  const fetchData = async () => {
    if (!selectedCompanyId) return;
    setIsLoading(true);
    setErrorMessage(null);
    try {
      const branchParam = selectedBranchId ? `&branchId=${selectedBranchId}` : '';

      // 1. Categories
      const catRes = await api.get(`/expense-cash/categories?companyId=${selectedCompanyId}${branchParam}`);
      setCategories(catRes.data);

      // 2. Expenses
      const expRes = await api.get(`/expense-cash/expenses?companyId=${selectedCompanyId}${branchParam}&limit=100`);
      setVouchers(expRes.data);

      // 3. Petty Cash Funds
      const fundsRes = await api.get(`/expense-cash/petty-cash/funds?companyId=${selectedCompanyId}${branchParam}`);
      setPettyFunds(fundsRes.data);
      if (fundsRes.data.length > 0 && !activeFundId) {
        setActiveFundId(fundsRes.data[0].id);
      }

      // 4. Daily Closings
      const closingsRes = await api.get(`/expense-cash/daily-closing?companyId=${selectedCompanyId}${branchParam}&limit=50`);
      setDailyClosings(closingsRes.data);

      // 5. Cash/Bank accounts for payment options
      const accRes = await api.get(`/cash-bank/accounts?companyId=${selectedCompanyId}`);
      setCashBankAccounts(accRes.data);

      // 6. Reports
      const repRes = await api.get(`/expense-cash/reports/expenses-summary?companyId=${selectedCompanyId}${branchParam}`);
      setSummaryReport(repRes.data);

      const discRes = await api.get(`/expense-cash/reports/cash-discrepancies?companyId=${selectedCompanyId}${branchParam}`);
      setDiscrepancyReport(discRes.data);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load expense and closing data.');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchData();
  }, [selectedCompanyId, selectedBranchId]);

  // Load Petty Cash Transactions when activeFundId changes
  useEffect(() => {
    if (!activeFundId) return;
    const fetchPettyTx = async () => {
      try {
        const res = await api.get(`/expense-cash/petty-cash/funds/${activeFundId}/transactions?limit=100`);
        setPettyTransactions(res.data);
      } catch (err) {
        // silently ignore
      }
    };
    fetchPettyTx();
  }, [activeFundId]);

  // Load Preview when Daily Closing date or branch changes
  useEffect(() => {
    if (!selectedCompanyId || !selectedBranchId) return;
    const fetchPreview = async () => {
      try {
        const res = await api.get(`/expense-cash/daily-closing/preview?companyId=${selectedCompanyId}&branchId=${selectedBranchId}&closingDate=${previewDate}`);
        setClosingPreview(res.data);
      } catch (err) {
        setClosingPreview(null);
      }
    };
    fetchPreview();
  }, [selectedCompanyId, selectedBranchId, previewDate]);

  // Actions
  const handleEnsureDefaultCategories = async () => {
    if (!selectedCompanyId) return;
    setIsLoading(true);
    try {
      await api.post(`/expense-cash/categories/ensure-defaults/${selectedCompanyId}`);
      setSuccessMessage('Default expense categories initialized.');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to initialize categories.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleCreateCategory = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !catCode || !catName) return;
    setIsLoading(true);
    try {
      await api.post('/expense-cash/categories', {
        companyId: selectedCompanyId,
        branchId: selectedBranchId || null,
        categoryCode: catCode.trim(),
        categoryName: catName.trim(),
        description: catDesc.trim() || null
      });
      setSuccessMessage(`Category ${catCode} created.`);
      setShowCreateCategoryModal(false);
      setCatCode('');
      setCatName('');
      setCatDesc('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to create category.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleCreateVoucher = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !voucherBranchId || !voucherCategoryId || voucherAmount <= 0) return;
    setIsLoading(true);
    try {
      await api.post('/expense-cash/expenses', {
        companyId: selectedCompanyId,
        branchId: voucherBranchId,
        expenseDate: voucherDate,
        expenseCategoryId: voucherCategoryId,
        payee: voucherPayee.trim(),
        description: voucherDesc.trim(),
        amount: Number(voucherAmount),
        taxableAmount: Number(voucherTaxable || voucherAmount),
        cgstAmount: Number(voucherCgst || 0),
        sgstAmount: Number(voucherSgst || 0),
        isGstClaimable: voucherGstClaim,
        paymentMethod: Number(voucherPaymentMethod),
        cashBankAccountId: voucherAccountId || null,
        referenceNumber: voucherRef.trim() || null,
        submitImmediately: voucherSubmitNow,
        postImmediatelyIfAuthorized: voucherPostNow
      });
      setSuccessMessage('Expense voucher created successfully.');
      setShowCreateVoucherModal(false);
      // Reset form
      setVoucherPayee('');
      setVoucherDesc('');
      setVoucherAmount(0);
      setVoucherTaxable(0);
      setVoucherCgst(0);
      setVoucherSgst(0);
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to create expense voucher.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleApproveExpense = async (id: string) => {
    setIsLoading(true);
    try {
      await api.post(`/expense-cash/expenses/${id}/approve`);
      setSuccessMessage('Expense voucher approved and posted to General Ledger.');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Approval failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleRejectExpense = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!actionVoucher || !rejectReason.trim()) return;
    setIsLoading(true);
    try {
      await api.post(`/expense-cash/expenses/${actionVoucher.id}/reject`, { reason: rejectReason.trim() });
      setSuccessMessage(`Expense ${actionVoucher.voucherNumber} rejected.`);
      setShowRejectModal(false);
      setActionVoucher(null);
      setRejectReason('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Rejection failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleReverseExpense = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!actionVoucher || !reverseReason.trim()) return;
    setIsLoading(true);
    try {
      await api.post(`/expense-cash/expenses/${actionVoucher.id}/reverse`, { reason: reverseReason.trim() });
      setSuccessMessage(`Expense ${actionVoucher.voucherNumber} reversed. Reversing GL journal created.`);
      setShowReverseModal(false);
      setActionVoucher(null);
      setReverseReason('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Reversal failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleReplenishPettyCash = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeFundId || repAmount <= 0) return;
    setIsLoading(true);
    try {
      await api.post('/expense-cash/petty-cash/replenish', {
        pettyCashFundId: activeFundId,
        amount: Number(repAmount),
        replenishDate: new Date().toISOString(),
        sourceCashBankAccountId: repSourceAccId || null,
        referenceNumber: repRef.trim() || null,
        description: repDesc.trim() || null
      });
      setSuccessMessage('Petty cash fund replenished successfully.');
      setShowReplenishModal(false);
      setRepAmount(0);
      setRepRef('');
      setRepDesc('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Replenishment failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleRecordPettyCount = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeFundId) return;
    setIsLoading(true);
    try {
      await api.post('/expense-cash/petty-cash/counts', {
        pettyCashFundId: activeFundId,
        countDate: new Date().toISOString(),
        physicalCashCount: Number(pettyPhysicalCount),
        notes: pettyCountNotes.trim() || null
      });
      setSuccessMessage('Petty cash physical count recorded and reconciled.');
      setShowPettyCountModal(false);
      setPettyPhysicalCount(0);
      setPettyCountNotes('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Count recording failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleSubmitClosing = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !selectedBranchId) return;
    setIsLoading(true);
    try {
      await api.post('/expense-cash/daily-closing/submit', {
        companyId: selectedCompanyId,
        branchId: selectedBranchId,
        closingDate: previewDate,
        physicalCashCount: Number(closingPhysicalCount),
        notes: closingNotes.trim() || null
      });
      setSuccessMessage(`Daily branch closing submitted for ${previewDate}.`);
      setShowSubmitClosingModal(false);
      setClosingPhysicalCount(0);
      setClosingNotes('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Closing submission failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleReopenClosing = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedClosingToReopen || !reopenReason.trim()) return;
    setIsLoading(true);
    try {
      await api.post(`/expense-cash/daily-closing/${selectedClosingToReopen.id}/reopen`, {
        reason: reopenReason.trim()
      });
      setSuccessMessage(`Daily branch closing ${selectedClosingToReopen.closingNumber} reopened.`);
      setShowReopenClosingModal(false);
      setSelectedClosingToReopen(null);
      setReopenReason('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Reopening failed.');
    } finally {
      setIsLoading(false);
    }
  };

  const handleDrawerAction = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !selectedBranchId || drawerAmount <= 0 || !drawerDesc.trim()) return;
    setIsLoading(true);
    try {
      await api.post('/expense-cash/cash-drawer/action', {
        companyId: selectedCompanyId,
        branchId: selectedBranchId,
        actionType: Number(drawerActionType),
        amount: Number(drawerAmount),
        actionDate: new Date().toISOString(),
        referenceNumber: drawerRef.trim() || null,
        description: drawerDesc.trim()
      });
      setSuccessMessage('Cash drawer operation recorded.');
      setShowDrawerActionModal(false);
      setDrawerAmount(0);
      setDrawerDesc('');
      setDrawerRef('');
      await fetchData();
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Cash drawer operation failed.');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Top Banner & Selectors */}
      <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-center space-x-3">
          <div className="p-3 bg-amber-50 border border-amber-100 rounded-lg text-amber-600">
            <Banknote className="w-6 h-6" />
          </div>
          <div>
            <h1 className="text-xl font-bold text-slate-900">Expenses, Petty Cash & Daily Closing</h1>
            <p className="text-xs text-slate-500">
              Branch operating expense vouchers, approval controls, petty cash floats & daily cash drawer reconciliation
            </p>
          </div>
        </div>

        {/* Company and Branch Dropdowns */}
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
              className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-lg text-sm font-medium text-slate-800 focus:outline-none focus:ring-2 focus:ring-amber-500"
            >
              {companies.map(c => (
                <option key={c.id} value={c.id}>
                  {c.name} ({c.gstin || 'No GSTIN'})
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
              className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-lg text-sm font-medium text-slate-800 focus:outline-none focus:ring-2 focus:ring-amber-500"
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
            onClick={fetchData}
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

      {/* Tab Navigation */}
      <div className="flex items-center space-x-2 border-b border-slate-200">
        <button
          onClick={() => setActiveTab('vouchers')}
          className={`px-4 py-2.5 text-sm font-semibold rounded-t-lg flex items-center space-x-2 transition-colors ${
            activeTab === 'vouchers'
              ? 'bg-white border-t border-x border-slate-200 text-amber-700 -mb-px'
              : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
          }`}
        >
          <Receipt className="w-4 h-4" />
          <span>Expense Vouchers</span>
          <span className="px-2 py-0.5 text-xs bg-slate-100 text-slate-700 rounded-full font-mono">
            {vouchers.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('categories')}
          className={`px-4 py-2.5 text-sm font-semibold rounded-t-lg flex items-center space-x-2 transition-colors ${
            activeTab === 'categories'
              ? 'bg-white border-t border-x border-slate-200 text-amber-700 -mb-px'
              : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
          }`}
        >
          <Tag className="w-4 h-4" />
          <span>Expense Categories</span>
          <span className="px-2 py-0.5 text-xs bg-slate-100 text-slate-700 rounded-full font-mono">
            {categories.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('petty-cash')}
          className={`px-4 py-2.5 text-sm font-semibold rounded-t-lg flex items-center space-x-2 transition-colors ${
            activeTab === 'petty-cash'
              ? 'bg-white border-t border-x border-slate-200 text-amber-700 -mb-px'
              : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
          }`}
        >
          <Coins className="w-4 h-4" />
          <span>Petty Cash Float</span>
        </button>

        <button
          onClick={() => setActiveTab('daily-closing')}
          className={`px-4 py-2.5 text-sm font-semibold rounded-t-lg flex items-center space-x-2 transition-colors ${
            activeTab === 'daily-closing'
              ? 'bg-white border-t border-x border-slate-200 text-amber-700 -mb-px'
              : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
          }`}
        >
          <Lock className="w-4 h-4" />
          <span>Daily Branch Closing</span>
        </button>

        <button
          onClick={() => setActiveTab('reports')}
          className={`px-4 py-2.5 text-sm font-semibold rounded-t-lg flex items-center space-x-2 transition-colors ${
            activeTab === 'reports'
              ? 'bg-white border-t border-x border-slate-200 text-amber-700 -mb-px'
              : 'text-slate-600 hover:text-slate-900 hover:bg-slate-100'
          }`}
        >
          <PieChart className="w-4 h-4" />
          <span>Expense & Cash Reports</span>
        </button>
      </div>

      {/* TAB 1: EXPENSE VOUCHERS */}
      {activeTab === 'vouchers' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-base font-bold text-slate-900">Branch Operating Expense Vouchers</h2>
              <p className="text-xs text-slate-500">
                Staff submitted operating expenses, manager approvals, GST claim tracking & double-entry posting
              </p>
            </div>
            <button
              onClick={() => {
                setVoucherBranchId(selectedBranchId || companyBranches[0]?.branchId || '');
                setVoucherCategoryId(categories[0]?.id || '');
                setShowCreateVoucherModal(true);
              }}
              className="px-4 py-2 bg-amber-600 hover:bg-amber-700 text-white rounded-lg text-sm font-semibold flex items-center gap-1.5 shadow-sm"
            >
              <Plus className="w-4 h-4" />
              <span>Record Expense</span>
            </button>
          </div>

          {/* Vouchers Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <TableToolbar
              sort={vouchersTable.sort}
              filterText={vouchersTable.filterText}
              onFilterTextChange={vouchersTable.setFilterText}
              placeholder="Quick filter expense vouchers..."
              totalCount={vouchers.length}
              filteredCount={vouchersTable.processedRows.length}
              onClear={vouchersTable.clearSortAndFilter}
            />
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm text-slate-700">
                <thead className="bg-slate-50 text-slate-500 text-xs font-semibold uppercase tracking-wider border-b border-slate-200">
                  <tr>
                    <SortableTh label="Voucher #" sortKey="voucherNumber" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} className="px-4 py-3" />
                    <SortableTh label="Date" sortKey="voucherDate" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} className="px-4 py-3" />
                    <SortableTh label="Branch" sortKey="branchName" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} className="px-4 py-3" />
                    <SortableTh label="Category" sortKey="categoryName" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} className="px-4 py-3" />
                    <SortableTh label="Payee / Description" sortKey="payeeName" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} className="px-4 py-3" />
                    <SortableTh label="Payment" sortKey="paymentMethodName" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} className="px-4 py-3" />
                    <SortableTh label="Amount (₹)" sortKey="totalAmount" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} align="right" className="px-4 py-3" />
                    <SortableTh label="Status" sortKey="statusName" sort={vouchersTable.sort} onSort={vouchersTable.toggleSort} align="center" className="px-4 py-3" />
                    <th className="px-4 py-3 text-center">GL Voucher</th>
                    <th className="px-4 py-3 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200 font-normal">
                  {vouchersTable.processedRows.length === 0 ? (
                    <tr>
                      <td colSpan={10} className="px-4 py-8 text-center text-slate-400">
                        No expense vouchers recorded for the selected filter.
                      </td>
                    </tr>
                  ) : (
                    vouchersTable.processedRows.map(v => (
                      <tr key={v.id} className="hover:bg-slate-50 transition-colors">
                        <td className="px-4 py-3 font-mono font-medium text-slate-900">{v.voucherNumber}</td>
                        <td className="px-4 py-3 text-xs text-slate-500">
                          {new Date(v.expenseDate).toLocaleDateString('en-IN')}
                        </td>
                        <td className="px-4 py-3 text-xs font-medium text-slate-700">{v.branchName}</td>
                        <td className="px-4 py-3">
                          <span className="px-2 py-0.5 text-xs bg-amber-50 text-amber-700 border border-amber-200 rounded font-medium">
                            {v.categoryName}
                          </span>
                        </td>
                        <td className="px-4 py-3 max-w-xs">
                          <div className="font-medium text-slate-900 text-xs truncate">{v.payee}</div>
                          <div className="text-xs text-slate-500 truncate">{v.description}</div>
                        </td>
                        <td className="px-4 py-3 text-xs text-slate-600">
                          <div>{v.paymentMethodName}</div>
                          {v.referenceNumber && (
                            <span className="text-[10px] font-mono text-slate-400">Ref: {v.referenceNumber}</span>
                          )}
                        </td>
                        <td className="px-4 py-3 text-right font-mono font-bold text-slate-900">
                          ₹{v.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="px-4 py-3 text-center">
                          <span
                            className={`px-2 py-0.5 text-[11px] rounded-full font-medium ${
                              v.status === 4 // Posted
                                ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                                : v.status === 2 // Submitted
                                ? 'bg-blue-50 text-blue-700 border border-blue-200'
                                : v.status === 6 // Reversed
                                ? 'bg-amber-50 text-amber-800 border border-amber-300'
                                : v.status === 5 // Rejected
                                ? 'bg-rose-50 text-rose-700 border border-rose-200'
                                : 'bg-slate-100 text-slate-600'
                            }`}
                          >
                            {v.statusName}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-center">
                          {v.journalNumber ? (
                            <span className="px-1.5 py-0.5 text-[10px] bg-slate-100 text-slate-700 font-mono rounded">
                              {v.journalNumber}
                            </span>
                          ) : (
                            <span className="text-xs text-slate-400">—</span>
                          )}
                        </td>
                        <td className="px-4 py-3 text-right space-x-1">
                          {v.status === 2 && ( // Submitted -> Approve or Reject
                            <>
                              <button
                                onClick={() => handleApproveExpense(v.id)}
                                className="px-2.5 py-1 bg-emerald-600 hover:bg-emerald-700 text-white rounded text-xs font-semibold"
                                title="Approve & Post to GL"
                              >
                                Approve
                              </button>
                              <button
                                onClick={() => {
                                  setActionVoucher(v);
                                  setShowRejectModal(true);
                                }}
                                className="px-2.5 py-1 bg-rose-50 hover:bg-rose-100 text-rose-700 border border-rose-200 rounded text-xs font-semibold"
                                title="Reject Expense"
                              >
                                Reject
                              </button>
                            </>
                          )}
                          {v.status === 4 && ( // Posted -> Reverse
                            <button
                              onClick={() => {
                                setActionVoucher(v);
                                setShowReverseModal(true);
                              }}
                              className="px-2 py-1 bg-slate-50 hover:bg-slate-100 text-slate-600 border border-slate-300 rounded text-xs font-medium"
                              title="Reverse Posted Expense"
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

      {/* TAB 2: EXPENSE CATEGORIES */}
      {activeTab === 'categories' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-base font-bold text-slate-900">Configurable Expense Categories</h2>
              <p className="text-xs text-slate-500">
                Company-wide and branch-specific expense classifications mapped to the General Ledger Chart of Accounts
              </p>
            </div>
            <div className="flex items-center space-x-2">
              <button
                onClick={handleEnsureDefaultCategories}
                className="px-3 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-sm font-semibold flex items-center gap-1.5"
              >
                <RefreshCw className="w-4 h-4" />
                <span>Initialize Standard Categories</span>
              </button>
              <button
                onClick={() => setShowCreateCategoryModal(true)}
                className="px-4 py-2 bg-amber-600 hover:bg-amber-700 text-white rounded-lg text-sm font-semibold flex items-center gap-1.5 shadow-sm"
              >
                <Plus className="w-4 h-4" />
                <span>New Category</span>
              </button>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {categories.map(c => (
              <div key={c.id} className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm space-y-2">
                <div className="flex items-center justify-between">
                  <span className="font-mono text-xs font-bold px-2 py-0.5 bg-amber-50 text-amber-700 border border-amber-200 rounded">
                    {c.categoryCode}
                  </span>
                  {c.branchName ? (
                    <span className="text-[10px] text-slate-500 bg-slate-100 px-2 py-0.5 rounded">
                      {c.branchName}
                    </span>
                  ) : (
                    <span className="text-[10px] text-emerald-600 bg-emerald-50 px-2 py-0.5 rounded font-medium">
                      Company Wide
                    </span>
                  )}
                </div>
                <div className="font-bold text-slate-900 text-sm">{c.categoryName}</div>
                {c.description && <p className="text-xs text-slate-500 line-clamp-2">{c.description}</p>}
                <div className="pt-2 border-t border-slate-100 flex items-center justify-between text-xs text-slate-600">
                  <span>Linked GL:</span>
                  <span className="font-mono font-medium text-slate-800">
                    {c.linkedGeneralLedgerAccountCode ? `${c.linkedGeneralLedgerAccountCode} - ${c.linkedGeneralLedgerAccountName}` : '5100 Operating Expenses'}
                  </span>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* TAB 3: PETTY CASH FLOAT */}
      {activeTab === 'petty-cash' && (
        <div className="space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-base font-bold text-slate-900">Branch Petty Cash Floats</h2>
              <p className="text-xs text-slate-500">
                Opening float tracking, cash replenishments, disbursement ledger & physical cash count reconciliations
              </p>
            </div>
            <div className="flex items-center space-x-2">
              <button
                onClick={() => setShowReplenishModal(true)}
                className="px-3.5 py-2 bg-emerald-600 hover:bg-emerald-700 text-white rounded-lg text-sm font-semibold flex items-center gap-1.5 shadow-sm"
              >
                <Plus className="w-4 h-4" />
                <span>Replenish Float</span>
              </button>
              <button
                onClick={() => setShowPettyCountModal(true)}
                className="px-3.5 py-2 bg-blue-600 hover:bg-blue-700 text-white rounded-lg text-sm font-semibold flex items-center gap-1.5 shadow-sm"
              >
                <Check className="w-4 h-4" />
                <span>Record Cash Count</span>
              </button>
            </div>
          </div>

          {/* Fund Cards */}
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
            {pettyFunds.map(f => (
              <div
                key={f.id}
                onClick={() => setActiveFundId(f.id)}
                className={`p-4 rounded-xl border cursor-pointer transition-all ${
                  activeFundId === f.id
                    ? 'bg-amber-50/50 border-amber-400 shadow-sm'
                    : 'bg-white border-slate-200 hover:border-slate-300'
                }`}
              >
                <div className="flex items-center justify-between mb-2">
                  <span className="text-xs font-semibold text-slate-600">{f.branchName}</span>
                  <span className="text-[10px] px-2 py-0.5 bg-slate-100 rounded text-slate-500 font-mono">
                    Float: ₹{f.openingFloat.toLocaleString('en-IN')}
                  </span>
                </div>
                <div className="text-xs text-slate-500">{f.fundName}</div>
                <div className="text-2xl font-bold font-mono text-slate-900 mt-1">
                  ₹{f.currentBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                {f.lastReconciliationDate && (
                  <div className="text-[10px] text-slate-400 mt-2 flex items-center gap-1">
                    <Clock className="w-3 h-3" />
                    <span>Last count: {new Date(f.lastReconciliationDate).toLocaleDateString('en-IN')}</span>
                  </div>
                )}
              </div>
            ))}
          </div>

          {/* Transactions Ledger for Active Fund */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-sm font-bold text-slate-800">Petty Cash Transaction Ledger</h3>
              <span className="text-xs text-slate-400">Formula: Float + Replenishments - Disbursements = Expected</span>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm text-slate-700">
                <thead className="bg-slate-50 text-slate-500 text-xs font-semibold uppercase tracking-wider border-b border-slate-200">
                  <tr>
                    <th className="px-4 py-3">Date</th>
                    <th className="px-4 py-3">Type</th>
                    <th className="px-4 py-3">Description</th>
                    <th className="px-4 py-3">Voucher / Ref</th>
                    <th className="px-4 py-3 text-right">Inflow (₹)</th>
                    <th className="px-4 py-3 text-right">Outflow (₹)</th>
                    <th className="px-4 py-3 text-right">Running Balance (₹)</th>
                    <th className="px-4 py-3">Recorded By</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200">
                  {pettyTransactions.length === 0 ? (
                    <tr>
                      <td colSpan={8} className="px-4 py-8 text-center text-slate-400">
                        No transactions recorded for this petty cash float.
                      </td>
                    </tr>
                  ) : (
                    pettyTransactions.map(tx => (
                      <tr key={tx.id} className="hover:bg-slate-50">
                        <td className="px-4 py-3 text-xs text-slate-500">
                          {new Date(tx.transactionDate).toLocaleDateString('en-IN')}
                        </td>
                        <td className="px-4 py-3">
                          <span
                            className={`px-2 py-0.5 text-[11px] rounded font-medium ${
                              tx.transactionType === 2 // Replenishment
                                ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                                : tx.transactionType === 3 // Disbursement
                                ? 'bg-amber-50 text-amber-700 border border-amber-200'
                                : 'bg-slate-100 text-slate-700'
                            }`}
                          >
                            {tx.transactionTypeName}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-xs text-slate-800 font-medium">{tx.description}</td>
                        <td className="px-4 py-3 font-mono text-xs text-slate-500">
                          {tx.voucherNumber || tx.referenceNumber || '—'}
                        </td>
                        <td className="px-4 py-3 text-right font-mono text-emerald-600 font-medium">
                          {tx.transactionType === 2 ? `₹${tx.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}` : '—'}
                        </td>
                        <td className="px-4 py-3 text-right font-mono text-rose-600 font-medium">
                          {tx.transactionType === 3 ? `₹${tx.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}` : '—'}
                        </td>
                        <td className="px-4 py-3 text-right font-mono font-bold text-slate-900">
                          ₹{tx.runningBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="px-4 py-3 text-xs text-slate-500">{tx.createdByUserName}</td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* TAB 4: DAILY BRANCH CLOSING */}
      {activeTab === 'daily-closing' && (
        <div className="space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-base font-bold text-slate-900">Daily Branch Cash Closing & Drawer Controls</h2>
              <p className="text-xs text-slate-500">
                End-of-day cash reconciliation, drawer additions/drops, shortage/excess detection & closed-day locking
              </p>
            </div>
            <div className="flex items-center space-x-2">
              <button
                onClick={() => setShowDrawerActionModal(true)}
                className="px-3.5 py-2 bg-slate-100 hover:bg-slate-200 text-slate-800 rounded-lg text-sm font-semibold flex items-center gap-1.5 border border-slate-300"
              >
                <Plus className="w-4 h-4" />
                <span>Cash Drawer In/Out</span>
              </button>
            </div>
          </div>

          {/* Date & Branch Selector for Live Closing Preview */}
          <div className="bg-slate-50 border border-slate-200 p-4 rounded-xl flex flex-wrap items-center justify-between gap-4">
            <div className="flex items-center space-x-3">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Closing Date</label>
                <input
                  type="date"
                  value={previewDate}
                  onChange={(e) => setPreviewDate(e.target.value)}
                  className="px-3 py-1.5 text-sm border border-slate-300 rounded-lg bg-white"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Target Branch</label>
                <select
                  value={selectedBranchId}
                  onChange={(e) => setSelectedBranchId(e.target.value)}
                  className="px-3 py-1.5 text-sm border border-slate-300 rounded-lg bg-white font-medium"
                >
                  <option value="">Select Branch...</option>
                  {companyBranches.map(b => (
                    <option key={b.branchId} value={b.branchId}>
                      {b.branchName} ({b.branchCode})
                    </option>
                  ))}
                </select>
              </div>
            </div>

            {closingPreview && selectedBranchId && (
              <div>
                {closingPreview.isAlreadyClosed ? (
                  <div className="flex items-center gap-2">
                    <span className="px-3 py-1.5 bg-emerald-50 text-emerald-700 border border-emerald-200 rounded-lg text-xs font-bold flex items-center gap-1.5">
                      <Lock className="w-4 h-4" />
                      <span>Day Closed & Locked</span>
                    </span>
                  </div>
                ) : (
                  <button
                    onClick={() => {
                      setClosingPhysicalCount(closingPreview.expectedClosingCash);
                      setShowSubmitClosingModal(true);
                    }}
                    className="px-5 py-2 bg-amber-600 hover:bg-amber-700 text-white rounded-lg text-sm font-semibold shadow-sm flex items-center gap-1.5"
                  >
                    <CheckCircle2 className="w-4 h-4" />
                    <span>Perform Daily Closing</span>
                  </button>
                )}
              </div>
            )}
          </div>

          {/* Live Reconciliation Formula Box */}
          {closingPreview && selectedBranchId ? (
            <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 space-y-4">
              <h3 className="text-sm font-bold text-slate-800">
                Live Physical Cash Invariant for {new Date(previewDate).toLocaleDateString('en-IN', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })}
              </h3>

              <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 text-sm">
                <div className="p-3 bg-slate-50 border border-slate-100 rounded-lg">
                  <span className="text-xs text-slate-500">Opening Cash Float</span>
                  <div className="font-mono font-bold text-slate-800 mt-1">₹{closingPreview.openingCash.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-emerald-50/50 border border-emerald-100 rounded-lg">
                  <span className="text-xs text-emerald-700 font-semibold">+ Cash Sales (No UPI/Card)</span>
                  <div className="font-mono font-bold text-emerald-700 mt-1">₹{closingPreview.cashSales.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-emerald-50/50 border border-emerald-100 rounded-lg">
                  <span className="text-xs text-emerald-700 font-semibold">+ Cash Customer Receipts</span>
                  <div className="font-mono font-bold text-emerald-700 mt-1">₹{closingPreview.cashCustomerReceipts.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-emerald-50/50 border border-emerald-100 rounded-lg">
                  <span className="text-xs text-emerald-700 font-semibold">+ Bank Encashment / In</span>
                  <div className="font-mono font-bold text-emerald-700 mt-1">₹{(closingPreview.cashWithdrawals + closingPreview.cashAdditions).toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-rose-50/50 border border-rose-100 rounded-lg">
                  <span className="text-xs text-rose-700 font-semibold">- Cash Supplier Payouts</span>
                  <div className="font-mono font-bold text-rose-700 mt-1">₹{closingPreview.cashSupplierPayments.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-rose-50/50 border border-rose-100 rounded-lg">
                  <span className="text-xs text-rose-700 font-semibold">- Cash Operating Expenses</span>
                  <div className="font-mono font-bold text-rose-700 mt-1">₹{closingPreview.cashExpenses.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-rose-50/50 border border-rose-100 rounded-lg">
                  <span className="text-xs text-rose-700 font-semibold">- Cash Banked / Removals</span>
                  <div className="font-mono font-bold text-rose-700 mt-1">₹{(closingPreview.cashDeposits + closingPreview.cashRemovals).toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>

                <div className="p-3 bg-amber-50 border border-amber-200 rounded-lg">
                  <span className="text-xs text-amber-800 font-bold">= Expected Closing Cash</span>
                  <div className="font-mono font-extrabold text-amber-900 mt-1">₹{closingPreview.expectedClosingCash.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
                </div>
              </div>
            </div>
          ) : (
            <div className="p-8 text-center text-slate-400 bg-white rounded-xl border border-slate-200">
              Please select a specific branch above to preview its live daily cash drawer status.
            </div>
          )}

          {/* Historical Closings Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200">
              <h3 className="text-sm font-bold text-slate-800">Historical Daily Closings & Audit Log</h3>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm text-slate-700">
                <thead className="bg-slate-50 text-slate-500 text-xs font-semibold uppercase tracking-wider border-b border-slate-200">
                  <tr>
                    <th className="px-4 py-3">Closing #</th>
                    <th className="px-4 py-3">Date</th>
                    <th className="px-4 py-3">Branch</th>
                    <th className="px-4 py-3 text-right">Expected Cash (₹)</th>
                    <th className="px-4 py-3 text-right">Physical Count (₹)</th>
                    <th className="px-4 py-3 text-right">Discrepancy (₹)</th>
                    <th className="px-4 py-3 text-center">Status</th>
                    <th className="px-4 py-3">Closed By</th>
                    <th className="px-4 py-3 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-200 font-normal">
                  {dailyClosings.length === 0 ? (
                    <tr>
                      <td colSpan={9} className="px-4 py-8 text-center text-slate-400">
                        No historical branch closings recorded yet.
                      </td>
                    </tr>
                  ) : (
                    dailyClosings.map(c => (
                      <tr key={c.id} className="hover:bg-slate-50">
                        <td className="px-4 py-3 font-mono font-medium text-slate-900">{c.closingNumber}</td>
                        <td className="px-4 py-3 text-xs text-slate-500">
                          {new Date(c.closingDate).toLocaleDateString('en-IN')}
                        </td>
                        <td className="px-4 py-3 text-xs font-medium text-slate-700">{c.branchName}</td>
                        <td className="px-4 py-3 text-right font-mono font-medium text-slate-700">
                          ₹{c.expectedClosingCash.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="px-4 py-3 text-right font-mono font-bold text-slate-900">
                          ₹{c.physicalCashCount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="px-4 py-3 text-right font-mono font-bold">
                          {Math.abs(c.discrepancy) < 0.01 ? (
                            <span className="text-emerald-600">Balanced (₹0.00)</span>
                          ) : c.discrepancy < 0 ? (
                            <span className="text-rose-600">Shortage (₹{Math.abs(c.discrepancy).toFixed(2)})</span>
                          ) : (
                            <span className="text-blue-600">Excess (+₹{c.discrepancy.toFixed(2)})</span>
                          )}
                        </td>
                        <td className="px-4 py-3 text-center">
                          <span
                            className={`px-2 py-0.5 text-[11px] rounded font-medium ${
                              c.status === 2
                                ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                                : c.status === 3
                                ? 'bg-amber-50 text-amber-700 border border-amber-300'
                                : 'bg-slate-100 text-slate-600'
                            }`}
                          >
                            {c.statusName}
                          </span>
                        </td>
                        <td className="px-4 py-3 text-xs text-slate-500">{c.closingUserName}</td>
                        <td className="px-4 py-3 text-right">
                          {c.status === 2 && (
                            <button
                              onClick={() => {
                                setSelectedClosingToReopen(c);
                                setShowReopenClosingModal(true);
                              }}
                              className="px-2.5 py-1 text-xs bg-slate-100 hover:bg-slate-200 text-slate-700 rounded border border-slate-300 font-medium"
                              title="Reopen Day (Manager permission required)"
                            >
                              Reopen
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

      {/* TAB 5: EXPENSE & CASH REPORTS */}
      {activeTab === 'reports' && (
        <div className="space-y-6">
          <div className="flex items-center justify-between">
            <div>
              <h2 className="text-base font-bold text-slate-900">Branch Financial Expense & Cash Discrepancy Audits</h2>
              <p className="text-xs text-slate-500">
                Operating expense cost centers, category breakdown, cash shortage analysis & physical variance reporting
              </p>
            </div>
          </div>

          {/* KPI Summary Cards */}
          {summaryReport && (
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div className="p-4 bg-white rounded-xl border border-slate-200 shadow-sm">
                <span className="text-xs text-slate-500 font-semibold uppercase">Total Operating Expenses</span>
                <div className="text-2xl font-bold font-mono text-slate-900 mt-1">
                  ₹{summaryReport.totalExpenses.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <span className="text-xs text-slate-400 mt-1 block">
                  {summaryReport.totalVouchersCount} posted expense vouchers
                </span>
              </div>

              <div className="p-4 bg-white rounded-xl border border-slate-200 shadow-sm">
                <span className="text-xs text-slate-500 font-semibold uppercase">Claimable Input GST</span>
                <div className="text-2xl font-bold font-mono text-emerald-600 mt-1">
                  ₹{summaryReport.totalGstAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
                <span className="text-xs text-slate-400 mt-1 block">Available for tax credit offset</span>
              </div>

              {discrepancyReport && (
                <div className="p-4 bg-white rounded-xl border border-slate-200 shadow-sm">
                  <span className="text-xs text-slate-500 font-semibold uppercase">Net Cash Discrepancy</span>
                  <div
                    className={`text-2xl font-bold font-mono mt-1 ${
                      discrepancyReport.netDiscrepancy < 0
                        ? 'text-rose-600'
                        : discrepancyReport.netDiscrepancy > 0
                        ? 'text-blue-600'
                        : 'text-emerald-600'
                    }`}
                  >
                    {discrepancyReport.netDiscrepancy < 0
                      ? `-₹${Math.abs(discrepancyReport.netDiscrepancy).toFixed(2)}`
                      : `+₹${discrepancyReport.netDiscrepancy.toFixed(2)}`}
                  </div>
                  <span className="text-xs text-slate-400 mt-1 block">
                    Shortages: ₹{discrepancyReport.totalShortage.toFixed(2)} | Excess: ₹{discrepancyReport.totalExcess.toFixed(2)}
                  </span>
                </div>
              )}
            </div>
          )}

          {/* Category Breakdown Table */}
          {summaryReport && (
            <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
              <div className="p-4 border-b border-slate-200 font-bold text-sm text-slate-800">
                Expense Category Breakdown
              </div>
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm text-slate-700">
                  <thead className="bg-slate-50 text-slate-500 text-xs font-semibold uppercase tracking-wider border-b border-slate-200">
                    <tr>
                      <th className="px-4 py-3">Category Code</th>
                      <th className="px-4 py-3">Category Name</th>
                      <th className="px-4 py-3 text-center">Vouchers</th>
                      <th className="px-4 py-3 text-right">Total Amount (₹)</th>
                      <th className="px-4 py-3 text-right">Percentage (%)</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200">
                    {summaryReport.categoryBreakdown.map(cat => (
                      <tr key={cat.categoryId} className="hover:bg-slate-50">
                        <td className="px-4 py-3 font-mono text-xs font-bold text-slate-800">{cat.categoryCode}</td>
                        <td className="px-4 py-3 text-xs font-medium text-slate-900">{cat.categoryName}</td>
                        <td className="px-4 py-3 text-center font-mono text-xs text-slate-600">{cat.voucherCount}</td>
                        <td className="px-4 py-3 text-right font-mono font-bold text-slate-900">
                          ₹{cat.totalAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="px-4 py-3 text-right font-mono text-xs text-slate-500">{cat.percentage}%</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}

      {/* MODAL: CREATE EXPENSE VOUCHER */}
      {showCreateVoucherModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-lg w-full p-6 space-y-4 max-h-[90vh] overflow-y-auto">
            <h3 className="text-base font-bold text-slate-900">Record Operating Expense Voucher</h3>
            <form onSubmit={handleCreateVoucher} className="space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Branch</label>
                  <select
                    value={voucherBranchId}
                    onChange={(e) => setVoucherBranchId(e.target.value)}
                    required
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    {companyBranches.map(b => (
                      <option key={b.branchId} value={b.branchId}>
                        {b.branchName}
                      </option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Date</label>
                  <input
                    type="date"
                    required
                    value={voucherDate}
                    onChange={(e) => setVoucherDate(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Expense Category</label>
                <select
                  value={voucherCategoryId}
                  onChange={(e) => setVoucherCategoryId(e.target.value)}
                  required
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                >
                  {categories.map(c => (
                    <option key={c.id} value={c.id}>
                      {c.categoryCode} - {c.categoryName}
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Payee Name</label>
                  <input
                    type="text"
                    required
                    value={voucherPayee}
                    onChange={(e) => setVoucherPayee(e.target.value)}
                    placeholder="e.g. EB Tamil Nadu / Tea Stall"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Bill / Ref #</label>
                  <input
                    type="text"
                    value={voucherRef}
                    onChange={(e) => setVoucherRef(e.target.value)}
                    placeholder="e.g. EB-BILL-9901"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Description / Notes</label>
                <input
                  type="text"
                  required
                  value={voucherDesc}
                  onChange={(e) => setVoucherDesc(e.target.value)}
                  placeholder="e.g. Monthly electricity bill for November"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Total Amount (₹)</label>
                  <input
                    type="number"
                    min="0.01"
                    step="0.01"
                    required
                    value={voucherAmount || ''}
                    onChange={(e) => {
                      const val = parseFloat(e.target.value) || 0;
                      setVoucherAmount(val);
                      if (!voucherGstClaim) setVoucherTaxable(val);
                    }}
                    placeholder="0.00"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Payment Method</label>
                  <select
                    value={voucherPaymentMethod}
                    onChange={(e) => setVoucherPaymentMethod(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    <option value={1}>Cash In Hand</option>
                    <option value={5}>Petty Cash Float</option>
                    <option value={2}>Bank Transfer / NEFT</option>
                    <option value={3}>UPI / QR</option>
                    <option value={4}>Cheque</option>
                  </select>
                </div>
              </div>

              {voucherPaymentMethod !== 5 && (
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">
                    Specific Cash / Bank Account (Optional)
                  </label>
                  <select
                    value={voucherAccountId}
                    onChange={(e) => setVoucherAccountId(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    <option value="">Auto-select by Branch</option>
                    {cashBankAccounts.map(a => (
                      <option key={a.id} value={a.id}>
                        {a.accountCode} - {a.accountName} (₹{a.currentBalance.toFixed(2)})
                      </option>
                    ))}
                  </select>
                </div>
              )}

              <div className="flex items-center space-x-2 pt-2">
                <input
                  type="checkbox"
                  id="gstClaim"
                  checked={voucherGstClaim}
                  onChange={(e) => setVoucherGstClaim(e.target.checked)}
                  className="rounded text-amber-600 focus:ring-amber-500"
                />
                <label htmlFor="gstClaim" className="text-xs font-semibold text-slate-700">
                  Claim Input GST for this expense
                </label>
              </div>

              {voucherGstClaim && (
                <div className="grid grid-cols-3 gap-2 p-3 bg-slate-50 border border-slate-200 rounded-lg">
                  <div>
                    <label className="block text-[10px] font-bold text-slate-500 uppercase">Taxable (₹)</label>
                    <input
                      type="number"
                      step="0.01"
                      value={voucherTaxable || ''}
                      onChange={(e) => setVoucherTaxable(parseFloat(e.target.value) || 0)}
                      className="w-full px-2 py-1 text-xs border rounded font-mono"
                    />
                  </div>
                  <div>
                    <label className="block text-[10px] font-bold text-slate-500 uppercase">CGST (₹)</label>
                    <input
                      type="number"
                      step="0.01"
                      value={voucherCgst || ''}
                      onChange={(e) => setVoucherCgst(parseFloat(e.target.value) || 0)}
                      className="w-full px-2 py-1 text-xs border rounded font-mono"
                    />
                  </div>
                  <div>
                    <label className="block text-[10px] font-bold text-slate-500 uppercase">SGST (₹)</label>
                    <input
                      type="number"
                      step="0.01"
                      value={voucherSgst || ''}
                      onChange={(e) => setVoucherSgst(parseFloat(e.target.value) || 0)}
                      className="w-full px-2 py-1 text-xs border rounded font-mono"
                    />
                  </div>
                </div>
              )}

              <div className="flex items-center space-x-6 text-xs text-slate-700 pt-1">
                <label className="flex items-center space-x-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={voucherSubmitNow}
                    onChange={(e) => setVoucherSubmitNow(e.target.checked)}
                    className="rounded border-slate-300 text-amber-600 focus:ring-amber-500"
                  />
                  <span>Submit for Manager Approval</span>
                </label>
                <label className="flex items-center space-x-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={voucherPostNow}
                    onChange={(e) => setVoucherPostNow(e.target.checked)}
                    className="rounded border-slate-300 text-amber-600 focus:ring-amber-500"
                  />
                  <span>Post to Ledger Directly (Managers)</span>
                </label>
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowCreateVoucherModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading || voucherAmount <= 0}
                  className="px-5 py-2 bg-amber-600 text-white rounded-lg text-sm font-semibold hover:bg-amber-700 shadow-sm disabled:opacity-50"
                >
                  Create Voucher
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: CREATE CATEGORY */}
      {showCreateCategoryModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Add New Expense Category</h3>
            <form onSubmit={handleCreateCategory} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Category Code</label>
                <input
                  type="text"
                  required
                  value={catCode}
                  onChange={(e) => setCatCode(e.target.value)}
                  placeholder="e.g. EXP-COURIER"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono uppercase"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Category Display Name</label>
                <input
                  type="text"
                  required
                  value={catName}
                  onChange={(e) => setCatName(e.target.value)}
                  placeholder="e.g. Courier & Speed Post"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Description (Optional)</label>
                <input
                  type="text"
                  value={catDesc}
                  onChange={(e) => setCatDesc(e.target.value)}
                  placeholder="e.g. Inter-branch document couriers"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowCreateCategoryModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading}
                  className="px-5 py-2 bg-amber-600 text-white rounded-lg text-sm font-semibold hover:bg-amber-700 shadow-sm"
                >
                  Save Category
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: REPLENISH PETTY CASH */}
      {showReplenishModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Replenish Petty Cash Float</h3>
            <form onSubmit={handleReplenishPettyCash} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Replenishment Amount (₹)</label>
                <input
                  type="number"
                  min="0.01"
                  step="0.01"
                  required
                  value={repAmount || ''}
                  onChange={(e) => setRepAmount(parseFloat(e.target.value) || 0)}
                  placeholder="0.00"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Funding Account</label>
                <select
                  value={repSourceAccId}
                  onChange={(e) => setRepSourceAccId(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                >
                  <option value="">Main Counter Cash Drawer</option>
                  {cashBankAccounts.map(a => (
                    <option key={a.id} value={a.id}>
                      {a.accountCode} - {a.accountName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Slip / Cheque Reference</label>
                <input
                  type="text"
                  value={repRef}
                  onChange={(e) => setRepRef(e.target.value)}
                  placeholder="e.g. CHQ-9901 / Cash Slip"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowReplenishModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading || repAmount <= 0}
                  className="px-5 py-2 bg-emerald-600 text-white rounded-lg text-sm font-semibold hover:bg-emerald-700 shadow-sm disabled:opacity-50"
                >
                  Post Replenishment
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: PETTY CASH COUNT */}
      {showPettyCountModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Record Petty Cash Physical Count</h3>
            <p className="text-xs text-slate-500">
              Count actual physical currency notes and coins. Any shortage or excess will be auditably logged without altering expected figures.
            </p>
            <form onSubmit={handleRecordPettyCount} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Physical Cash Count (₹)</label>
                <input
                  type="number"
                  min="0"
                  step="0.01"
                  required
                  value={pettyPhysicalCount || ''}
                  onChange={(e) => setPettyPhysicalCount(parseFloat(e.target.value) || 0)}
                  placeholder="0.00"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Notes / Discrepancy Reason</label>
                <input
                  type="text"
                  value={pettyCountNotes}
                  onChange={(e) => setPettyCountNotes(e.target.value)}
                  placeholder="e.g. End of month physical verification"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowPettyCountModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading}
                  className="px-5 py-2 bg-blue-600 text-white rounded-lg text-sm font-semibold hover:bg-blue-700 shadow-sm"
                >
                  Record & Reconcile
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: SUBMIT DAILY CLOSING */}
      {showSubmitClosingModal && closingPreview && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Finalize Daily Branch Closing</h3>
            <div className="p-3 bg-amber-50 border border-amber-200 rounded-lg text-xs space-y-1">
              <div className="flex justify-between">
                <span>Calculated Expected Cash:</span>
                <span className="font-mono font-bold">₹{closingPreview.expectedClosingCash.toFixed(2)}</span>
              </div>
              <div className="text-[11px] text-amber-800">
                Formula: Opening + Cash Sales + Receipts + Cash In - (Supplier Payouts + Cash Expenses + Banked)
              </div>
            </div>

            <form onSubmit={handleSubmitClosing} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Physical Cash Count (₹)</label>
                <input
                  type="number"
                  min="0"
                  step="0.01"
                  required
                  value={closingPhysicalCount || ''}
                  onChange={(e) => setClosingPhysicalCount(parseFloat(e.target.value) || 0)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                />
              </div>

              <div className="text-xs">
                <span className="font-medium text-slate-600">Calculated Discrepancy: </span>
                <span className="font-mono font-bold">
                  {(closingPhysicalCount - closingPreview.expectedClosingCash).toFixed(2)} INR
                </span>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Closing Notes</label>
                <input
                  type="text"
                  value={closingNotes}
                  onChange={(e) => setClosingNotes(e.target.value)}
                  placeholder="e.g. Day closed with all cash tills verified"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowSubmitClosingModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading}
                  className="px-5 py-2 bg-amber-600 text-white rounded-lg text-sm font-semibold hover:bg-amber-700 shadow-sm"
                >
                  Confirm & Lock Day
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: REOPEN CLOSING */}
      {showReopenClosingModal && selectedClosingToReopen && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">
              Reopen Closed Business Day ({selectedClosingToReopen.closingNumber})
            </h3>
            <p className="text-xs text-slate-500">
              Reopening a closed day permits bill revisions or late cash entries. A mandatory audit justification is required.
            </p>
            <form onSubmit={handleReopenClosing} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reason for Reopening</label>
                <input
                  type="text"
                  required
                  value={reopenReason}
                  onChange={(e) => setReopenReason(e.target.value)}
                  placeholder="e.g. Correct late cash invoice #2026-098"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowReopenClosingModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading || !reopenReason.trim()}
                  className="px-5 py-2 bg-rose-600 text-white rounded-lg text-sm font-semibold hover:bg-rose-700 shadow-sm disabled:opacity-50"
                >
                  Reopen Day
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: CASH DRAWER IN / OUT ACTION */}
      {showDrawerActionModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Cash Drawer Manual Addition / Removal</h3>
            <form onSubmit={handleDrawerAction} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Action Type</label>
                <select
                  value={drawerActionType}
                  onChange={(e) => setDrawerActionType(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-medium"
                >
                  <option value={7}>Cash Addition (Cash In)</option>
                  <option value={8}>Cash Removal / Drop (Cash Out)</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Amount (₹)</label>
                <input
                  type="number"
                  min="0.01"
                  step="0.01"
                  required
                  value={drawerAmount || ''}
                  onChange={(e) => setDrawerAmount(parseFloat(e.target.value) || 0)}
                  placeholder="0.00"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Description / Reason</label>
                <input
                  type="text"
                  required
                  value={drawerDesc}
                  onChange={(e) => setDrawerDesc(e.target.value)}
                  placeholder="e.g. Mid-day safe drop or change fund addition"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowDrawerActionModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading || drawerAmount <= 0}
                  className="px-5 py-2 bg-slate-900 text-white rounded-lg text-sm font-semibold hover:bg-slate-800 shadow-sm disabled:opacity-50"
                >
                  Record Drawer Action
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: REJECT EXPENSE */}
      {showRejectModal && actionVoucher && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">
              Reject Expense Voucher ({actionVoucher.voucherNumber})
            </h3>
            <form onSubmit={handleRejectExpense} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reason for Rejection</label>
                <input
                  type="text"
                  required
                  value={rejectReason}
                  onChange={(e) => setRejectReason(e.target.value)}
                  placeholder="e.g. Missing GST tax invoice attachment"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>
              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowRejectModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading || !rejectReason.trim()}
                  className="px-5 py-2 bg-rose-600 text-white rounded-lg text-sm font-semibold hover:bg-rose-700 shadow-sm disabled:opacity-50"
                >
                  Reject Expense
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: REVERSE EXPENSE */}
      {showReverseModal && actionVoucher && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">
              Reverse Posted Expense ({actionVoucher.voucherNumber})
            </h3>
            <p className="text-xs text-slate-500">
              Reversing this posted expense will create a compensating General Ledger journal and refund ₹{actionVoucher.amount.toFixed(2)} to {actionVoucher.paymentMethodName}.
            </p>
            <form onSubmit={handleReverseExpense} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reason for Reversal</label>
                <input
                  type="text"
                  required
                  value={reverseReason}
                  onChange={(e) => setReverseReason(e.target.value)}
                  placeholder="e.g. Duplicate entry / vendor reimbursed cash"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>
              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowReverseModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading || !reverseReason.trim()}
                  className="px-5 py-2 bg-rose-600 text-white rounded-lg text-sm font-semibold hover:bg-rose-700 shadow-sm disabled:opacity-50"
                >
                  Reverse & Recredit
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default ExpensesAndClosingPage;

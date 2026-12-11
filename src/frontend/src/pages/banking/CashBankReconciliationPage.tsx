import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import {
  Wallet,
  Building2,
  RefreshCw,
  Plus,
  ArrowRightLeft,
  CheckCircle2,
  AlertTriangle,
  XCircle,
  FileText,
  Upload,
  Check,
  CreditCard,
  Layers,
  ShieldCheck
} from 'lucide-react';

interface CashBankAccount {
  id: string;
  companyId: string;
  companyName: string;
  branchId?: string;
  branchName?: string;
  accountCode: string;
  accountName: string;
  accountType: number;
  accountTypeName: string;
  bankName?: string;
  accountNumberMasked?: string;
  ifsc?: string;
  bankBranchName?: string;
  linkedGeneralLedgerAccountId: string;
  linkedGeneralLedgerAccountCode: string;
  linkedGeneralLedgerAccountName: string;
  openingBalance: number;
  openingBalanceDate: string;
  currentBalance: number;
  isActive: boolean;
  isDefault: boolean;
}

interface CashBankTransaction {
  id: string;
  companyId: string;
  companyName: string;
  branchId?: string;
  branchName?: string;
  cashBankAccountId: string;
  accountCode: string;
  accountName: string;
  transactionType: number;
  transactionTypeName: string;
  transactionDate: string;
  referenceNumber?: string;
  debitAmount: number;
  creditAmount: number;
  runningBalance: number;
  description: string;
  sourceDocumentType?: string;
  sourceDocumentNumber?: string;
  journalEntryId?: string;
  journalNumber?: string;
  isReconciled: boolean;
  reconciledAt?: string;
}

interface InternalTransfer {
  id: string;
  companyId: string;
  companyName: string;
  transferNumber: string;
  sourceAccountId: string;
  sourceAccountName: string;
  destinationAccountId: string;
  destinationAccountName: string;
  transferDate: string;
  amount: number;
  referenceNumber?: string;
  notes?: string;
  status: number;
  statusName: string;
  journalNumber?: string;
}

interface BankStatementLine {
  id: string;
  bankReconciliationId: string;
  cashBankAccountId: string;
  transactionDate: string;
  description: string;
  referenceNumber?: string;
  debitAmount: number;
  creditAmount: number;
  balanceAfter: number;
  isMatched: boolean;
  matchedCashBankTransactionId?: string;
}

interface BankReconciliation {
  id: string;
  companyId: string;
  cashBankAccountId: string;
  accountName: string;
  accountNumberMasked: string;
  reconciliationNumber: string;
  statementStartDate: string;
  statementEndDate: string;
  statementOpeningBalance: number;
  statementClosingBalance: number;
  bookBalance: number;
  matchedAmount: number;
  unmatchedStatementAmount: number;
  unmatchedBookAmount: number;
  reconciliationDifference: number;
  status: number;
  statusName: string;
  notes?: string;
  completedAt?: string;
  completedByUserName?: string;
  totalStatementLines: number;
  matchedStatementLines: number;
  statementLines: BankStatementLine[];
  unmatchedBookTransactions?: CashBankTransaction[];
}

export const CashBankReconciliationPage: React.FC = () => {
  const { user } = useAuth();

  // Extract companies from user context
  const companies = useMemo(() => {
    if (!user?.branches) return [];
    const map = new Map<string, { id: string; name: string; gstin: string }>();
    user.branches.forEach(b => {
      if (b.companyId && !map.has(b.companyId)) {
        map.set(b.companyId, {
          id: b.companyId,
          name: b.companyName || 'Default Company',
          gstin: b.companyGstin || '',
        });
      }
    });
    return Array.from(map.values());
  }, [user?.branches]);

  const [selectedCompanyId, setSelectedCompanyId] = useState<string>('');

  useEffect(() => {
    if (companies.length > 0 && !selectedCompanyId) {
      setSelectedCompanyId(companies[0].id);
    }
  }, [companies, selectedCompanyId]);

  // Tab: 'accounts' | 'ledger' | 'transfers' | 'reconciliation'
  const [activeTab, setActiveTab] = useState<'accounts' | 'ledger' | 'transfers' | 'reconciliation'>('accounts');
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [errorMessage, setErrorMessage] = useState<string>('');
  const [successMessage, setSuccessMessage] = useState<string>('');

  // Accounts & Ledger state
  const [accounts, setAccounts] = useState<CashBankAccount[]>([]);
  const [selectedLedgerAccountId, setSelectedLedgerAccountId] = useState<string>('');
  const [transactions, setTransactions] = useState<CashBankTransaction[]>([]);
  const [transfers, setTransfers] = useState<InternalTransfer[]>([]);

  // Modals state
  const [showNewAccountModal, setShowNewAccountModal] = useState<boolean>(false);
  const [newAccCode, setNewAccCode] = useState<string>('');
  const [newAccName, setNewAccName] = useState<string>('');
  const [newAccType, setNewAccType] = useState<number>(1); // Cash = 1, Bank = 2, UPI = 3
  const [newAccBankName, setNewAccBankName] = useState<string>('');
  const [newAccNumber, setNewAccNumber] = useState<string>('');
  const [newAccIfsc, setNewAccIfsc] = useState<string>('');
  const [newAccBranchName, setNewAccBranchName] = useState<string>('');
  const [newAccOpeningBal, setNewAccOpeningBal] = useState<number>(0);
  const [newAccBranchId, setNewAccBranchId] = useState<string>('');

  // New Transfer Modal state
  const [showTransferModal, setShowTransferModal] = useState<boolean>(false);
  const [trfSourceId, setTrfSourceId] = useState<string>('');
  const [trfDestId, setTrfDestId] = useState<string>('');
  const [trfAmount, setTrfAmount] = useState<number>(0);
  const [trfDate, setTrfDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [trfRef, setTrfRef] = useState<string>('');
  const [trfNotes, setTrfNotes] = useState<string>('');

  // Bank Adjustment Modal
  const [showAdjustmentModal, setShowAdjustmentModal] = useState<boolean>(false);
  const [adjType, setAdjType] = useState<number>(6); // BankCharge = 6, Interest = 7, Adjustment = 8
  const [adjAmount, setAdjAmount] = useState<number>(0);
  const [adjRef, setAdjRef] = useState<string>('');
  const [adjDesc, setAdjDesc] = useState<string>('');

  // Bank Reconciliation state
  const [selectedBankAccountId, setSelectedBankAccountId] = useState<string>('');
  const [reconciliations, setReconciliations] = useState<BankReconciliation[]>([]);
  const [activeReconciliation, setActiveReconciliation] = useState<BankReconciliation | null>(null);
  const [showStartReconModal, setShowStartReconModal] = useState<boolean>(false);
  const [reconStartDate, setReconStartDate] = useState<string>(() => {
    const d = new Date();
    d.setMonth(d.getMonth() - 1);
    return d.toISOString().split('T')[0];
  });
  const [reconEndDate, setReconEndDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [reconOpenBal, setReconOpenBal] = useState<number>(0);
  const [reconCloseBal, setReconCloseBal] = useState<number>(0);
  const [reconNotes, setReconNotes] = useState<string>('');

  // Statement CSV Import
  const [showImportCsvModal, setShowImportCsvModal] = useState<boolean>(false);
  const [csvContent, setCsvContent] = useState<string>('');
  const [csvDateFormat, setCsvDateFormat] = useState<string>('dd/MM/yyyy');

  // Match selection
  const [selectedStatementLine, setSelectedStatementLine] = useState<BankStatementLine | null>(null);
  const [selectedErpTx, setSelectedErpTx] = useState<CashBankTransaction | null>(null);
  const [outstandingNotes, setOutstandingNotes] = useState<string>('');

  // Auto-dismiss messages
  useEffect(() => {
    if (successMessage) {
      const t = setTimeout(() => setSuccessMessage(''), 4000);
      return () => clearTimeout(t);
    }
  }, [successMessage]);

  // Fetch Accounts
  const fetchAccounts = async (companyId: string) => {
    if (!companyId) return;
    setIsLoading(true);
    setErrorMessage('');
    try {
      const res = await api.get(`/cash-bank/accounts?companyId=${companyId}`);
      setAccounts(res.data || []);
      if (res.data?.length > 0 && !selectedLedgerAccountId) {
        setSelectedLedgerAccountId(res.data[0].id);
      }
      const bankAcc = res.data?.find((a: CashBankAccount) => a.accountType === 2 || a.accountType === 3);
      if (bankAcc && !selectedBankAccountId) {
        setSelectedBankAccountId(bankAcc.id);
      }
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load cash and bank accounts.');
    } finally {
      setIsLoading(false);
    }
  };

  // Fetch Transactions
  const fetchTransactions = async (accountId: string) => {
    if (!accountId) return;
    setIsLoading(true);
    try {
      const res = await api.get(`/cash-bank/transactions?accountId=${accountId}&limit=100`);
      setTransactions(res.data || []);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load transaction ledger.');
    } finally {
      setIsLoading(false);
    }
  };

  // Fetch Transfers
  const fetchTransfers = async (companyId: string) => {
    if (!companyId) return;
    setIsLoading(true);
    try {
      const res = await api.get(`/cash-bank/transfers?companyId=${companyId}&limit=50`);
      setTransfers(res.data || []);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load internal transfers.');
    } finally {
      setIsLoading(false);
    }
  };

  // Fetch Reconciliations
  const fetchReconciliations = async (accountId: string) => {
    if (!accountId) return;
    setIsLoading(true);
    try {
      const res = await api.get(`/cash-bank/reconciliations?accountId=${accountId}`);
      setReconciliations(res.data || []);
      if (res.data?.length > 0 && !activeReconciliation) {
        // Load latest
        const latest = res.data[0];
        const detailRes = await api.get(`/cash-bank/reconciliations/${latest.id}`);
        setActiveReconciliation(detailRes.data);
      }
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load bank reconciliations.');
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    if (selectedCompanyId) {
      fetchAccounts(selectedCompanyId);
      if (activeTab === 'transfers') fetchTransfers(selectedCompanyId);
    }
  }, [selectedCompanyId, activeTab]);

  useEffect(() => {
    if (selectedLedgerAccountId && activeTab === 'ledger') {
      fetchTransactions(selectedLedgerAccountId);
    }
  }, [selectedLedgerAccountId, activeTab]);

  useEffect(() => {
    if (selectedBankAccountId && activeTab === 'reconciliation') {
      fetchReconciliations(selectedBankAccountId);
    }
  }, [selectedBankAccountId, activeTab]);

  // Seed default accounts
  const handleEnsureDefaultAccounts = async () => {
    if (!selectedCompanyId) return;
    setIsLoading(true);
    try {
      await api.post(`/cash-bank/accounts/ensure-defaults/${selectedCompanyId}`);
      setSuccessMessage('Default Cash drawers and Bank accounts successfully initialized.');
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to initialize default accounts.');
    } finally {
      setIsLoading(false);
    }
  };

  // Create account
  const handleCreateAccount = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !newAccCode || !newAccName) return;
    setIsLoading(true);
    try {
      await api.post('/cash-bank/accounts', {
        companyId: selectedCompanyId,
        branchId: newAccBranchId || null,
        accountCode: newAccCode.trim(),
        accountName: newAccName.trim(),
        accountType: newAccType,
        bankName: newAccBankName.trim() || null,
        accountNumber: newAccNumber.trim() || null,
        ifsc: newAccIfsc.trim() || null,
        bankBranchName: newAccBranchName.trim() || null,
        openingBalance: Number(newAccOpeningBal || 0)
      });
      setSuccessMessage(`Account ${newAccCode} created successfully.`);
      setShowNewAccountModal(false);
      setNewAccCode('');
      setNewAccName('');
      setNewAccNumber('');
      setNewAccIfsc('');
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to create account.');
    } finally {
      setIsLoading(false);
    }
  };

  // Create internal transfer
  const handleCreateTransfer = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !trfSourceId || !trfDestId || trfAmount <= 0) return;
    if (trfSourceId === trfDestId) {
      setErrorMessage('Source and Destination accounts must be different.');
      return;
    }
    setIsLoading(true);
    try {
      await api.post('/cash-bank/transfers', {
        companyId: selectedCompanyId,
        sourceAccountId: trfSourceId,
        destinationAccountId: trfDestId,
        transferDate: trfDate,
        amount: Number(trfAmount),
        referenceNumber: trfRef.trim() || null,
        notes: trfNotes.trim() || null
      });
      setSuccessMessage(`Internal transfer of ₹${trfAmount.toFixed(2)} completed successfully.`);
      setShowTransferModal(false);
      setTrfAmount(0);
      setTrfRef('');
      setTrfNotes('');
      await fetchAccounts(selectedCompanyId);
      if (activeTab === 'transfers') await fetchTransfers(selectedCompanyId);
      if (activeTab === 'ledger') await fetchTransactions(selectedLedgerAccountId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to process internal transfer.');
    } finally {
      setIsLoading(false);
    }
  };

  // Post bank adjustment (bank charge / interest)
  const handleCreateAdjustment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedLedgerAccountId || adjAmount <= 0 || !adjDesc.trim()) return;
    setIsLoading(true);
    try {
      await api.post('/cash-bank/transactions/adjustment', {
        cashBankAccountId: selectedLedgerAccountId,
        transactionType: adjType,
        amount: Number(adjAmount),
        referenceNumber: adjRef.trim() || null,
        description: adjDesc.trim()
      });
      setSuccessMessage('Bank adjustment / charge recorded with balanced GL entry.');
      setShowAdjustmentModal(false);
      setAdjAmount(0);
      setAdjRef('');
      setAdjDesc('');
      await fetchAccounts(selectedCompanyId);
      await fetchTransactions(selectedLedgerAccountId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to record bank adjustment.');
    } finally {
      setIsLoading(false);
    }
  };

  // Start reconciliation
  const handleStartReconciliation = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedBankAccountId) return;
    setIsLoading(true);
    try {
      const res = await api.post('/cash-bank/reconciliations/start', {
        cashBankAccountId: selectedBankAccountId,
        statementStartDate: reconStartDate,
        statementEndDate: reconEndDate,
        statementOpeningBalance: Number(reconOpenBal || 0),
        statementClosingBalance: Number(reconCloseBal || 0),
        notes: reconNotes.trim() || null
      });
      setSuccessMessage(`Reconciliation ${res.data.reconciliationNumber} started.`);
      setShowStartReconModal(false);
      setActiveReconciliation(res.data);
      await fetchReconciliations(selectedBankAccountId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to start reconciliation.');
    } finally {
      setIsLoading(false);
    }
  };

  // Import CSV
  const handleImportCsv = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedBankAccountId || !csvContent.trim()) return;
    setIsLoading(true);
    try {
      const res = await api.post('/cash-bank/reconciliations/import-csv', {
        cashBankAccountId: selectedBankAccountId,
        bankReconciliationId: activeReconciliation?.id || null,
        csvContent: csvContent.trim(),
        dateFormat: csvDateFormat
      });
      setSuccessMessage(
        `Import complete: ${res.data.successfullyImported} transactions imported, ${res.data.duplicatesSkipped} duplicates skipped.`
      );
      setShowImportCsvModal(false);
      setCsvContent('');
      if (activeReconciliation) {
        const detailRes = await api.get(`/cash-bank/reconciliations/${activeReconciliation.id}`);
        setActiveReconciliation(detailRes.data);
      }
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to import CSV.');
    } finally {
      setIsLoading(false);
    }
  };

  // Match selected statement line and ERP tx
  const handleMatch = async () => {
    if (!activeReconciliation || !selectedStatementLine || !selectedErpTx) return;
    setIsLoading(true);
    try {
      const res = await api.post('/cash-bank/reconciliations/match', {
        bankReconciliationId: activeReconciliation.id,
        statementLineId: selectedStatementLine.id,
        cashBankTransactionId: selectedErpTx.id
      });
      setSuccessMessage('Transaction matched successfully.');
      setActiveReconciliation(res.data);
      setSelectedStatementLine(null);
      setSelectedErpTx(null);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to match transactions.');
    } finally {
      setIsLoading(false);
    }
  };

  // Unmatch statement line
  const handleUnmatch = async (stmtLineId: string) => {
    if (!activeReconciliation) return;
    setIsLoading(true);
    try {
      const res = await api.post(`/cash-bank/reconciliations/${activeReconciliation.id}/unmatch/${stmtLineId}`);
      setSuccessMessage('Transaction unmatched.');
      setActiveReconciliation(res.data);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to unmatch transaction.');
    } finally {
      setIsLoading(false);
    }
  };

  // Complete reconciliation
  const handleCompleteReconciliation = async () => {
    if (!activeReconciliation) return;
    setIsLoading(true);
    try {
      const res = await api.post(`/cash-bank/reconciliations/${activeReconciliation.id}/complete`, {
        outstandingExplanationNotes: outstandingNotes.trim() || null
      });
      setSuccessMessage(`Bank reconciliation ${res.data.reconciliationNumber} finalized successfully!`);
      setActiveReconciliation(res.data);
      await fetchReconciliations(selectedBankAccountId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to finalize bank reconciliation.');
    } finally {
      setIsLoading(false);
    }
  };

  // KPI Overview calculations
  const stats = useMemo(() => {
    let totalCash = 0;
    let totalBank = 0;
    accounts.forEach(a => {
      if (a.accountType === 1) totalCash += a.currentBalance;
      else totalBank += a.currentBalance;
    });
    return { totalCash, totalBank, totalLiquid: totalCash + totalBank };
  }, [accounts]);

  const selectedAccountObj = useMemo(() => {
    return accounts.find(a => a.id === selectedLedgerAccountId);
  }, [accounts, selectedLedgerAccountId]);

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Top Banner & Company Selector */}
      <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-center space-x-3">
          <div className="p-3 bg-emerald-50 border border-emerald-100 rounded-lg text-emerald-600">
            <Wallet className="w-6 h-6" />
          </div>
          <div>
            <h1 className="text-xl font-bold text-slate-900">Cash, Bank & Bank Reconciliation</h1>
            <p className="text-xs text-slate-500">
              Branch cash drawers, company bank accounts, fund transfers, CSV statement import & auditable matching
            </p>
          </div>
        </div>

        {/* Legal Company Selector */}
        <div className="flex items-center space-x-3">
          <label className="text-xs font-semibold text-slate-600 uppercase tracking-wider flex items-center gap-1">
            <Building2 className="w-3.5 h-3.5 text-slate-500" /> Company:
          </label>
          <select
            value={selectedCompanyId}
            onChange={(e) => setSelectedCompanyId(e.target.value)}
            className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-lg text-sm font-medium text-slate-800 focus:outline-none focus:ring-2 focus:ring-emerald-500"
          >
            {companies.map(c => (
              <option key={c.id} value={c.id}>
                {c.name} ({c.gstin || 'No GSTIN'})
              </option>
            ))}
          </select>
          <button
            onClick={() => {
              if (selectedCompanyId) {
                fetchAccounts(selectedCompanyId);
                if (activeTab === 'transfers') fetchTransfers(selectedCompanyId);
                if (activeTab === 'ledger') fetchTransactions(selectedLedgerAccountId);
                if (activeTab === 'reconciliation') fetchReconciliations(selectedBankAccountId);
              }
            }}
            disabled={isLoading}
            className="p-2 text-slate-600 hover:text-emerald-600 hover:bg-slate-100 rounded-lg border border-slate-200 transition-colors"
            title="Refresh Data"
          >
            <RefreshCw className={`w-4 h-4 ${isLoading ? 'animate-spin' : ''}`} />
          </button>
        </div>
      </div>

      {/* Alerts */}
      {errorMessage && (
        <div className="p-4 bg-rose-50 border border-rose-200 rounded-xl flex items-start space-x-3 text-rose-800 text-sm animate-fadeIn">
          <AlertTriangle className="w-5 h-5 flex-shrink-0 text-rose-600 mt-0.5" />
          <div className="flex-1 font-medium">{errorMessage}</div>
          <button onClick={() => setErrorMessage('')} className="text-rose-500 hover:text-rose-700">
            <XCircle className="w-4 h-4" />
          </button>
        </div>
      )}
      {successMessage && (
        <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-xl flex items-start space-x-3 text-emerald-800 text-sm animate-fadeIn">
          <CheckCircle2 className="w-5 h-5 flex-shrink-0 text-emerald-600 mt-0.5" />
          <div className="flex-1 font-medium">{successMessage}</div>
        </div>
      )}

      {/* KPI Overview Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 text-xs font-semibold uppercase">
            <span>Branch Cash Drawers</span>
            <Wallet className="w-4 h-4 text-emerald-500" />
          </div>
          <div className="text-xl font-bold text-slate-900 mt-1">
            ₹{stats.totalCash.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">Physical Counter Cash on Hand</div>
        </div>

        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 text-xs font-semibold uppercase">
            <span>Bank & Virtual Accounts</span>
            <CreditCard className="w-4 h-4 text-blue-500" />
          </div>
          <div className="text-xl font-bold text-slate-900 mt-1">
            ₹{stats.totalBank.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">Current Accounts & UPI Collections</div>
        </div>

        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <div className="flex items-center justify-between text-slate-500 text-xs font-semibold uppercase">
            <span>Total Liquid Liquidity</span>
            <Layers className="w-4 h-4 text-indigo-500" />
          </div>
          <div className="text-xl font-bold text-indigo-700 mt-1">
            ₹{stats.totalLiquid.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">Consolidated Cash + Bank Assets</div>
        </div>
      </div>

      {/* Navigation Tabs */}
      <div className="border-b border-slate-200 flex space-x-6">
        <button
          onClick={() => setActiveTab('accounts')}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'accounts'
              ? 'border-emerald-600 text-emerald-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Layers className="w-4 h-4" />
          <span>Cash & Bank Accounts</span>
          <span className="ml-1 px-2 py-0.5 text-xs bg-slate-100 text-slate-600 rounded-full font-medium">
            {accounts.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('ledger')}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'ledger'
              ? 'border-emerald-600 text-emerald-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <FileText className="w-4 h-4" />
          <span>Account Transaction Ledger</span>
        </button>

        <button
          onClick={() => {
            setActiveTab('transfers');
            fetchTransfers(selectedCompanyId);
          }}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'transfers'
              ? 'border-emerald-600 text-emerald-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <ArrowRightLeft className="w-4 h-4" />
          <span>Internal Fund Transfers (Contra)</span>
          <span className="ml-1 px-2 py-0.5 text-xs bg-slate-100 text-slate-600 rounded-full font-medium">
            {transfers.length}
          </span>
        </button>

        <button
          onClick={() => {
            setActiveTab('reconciliation');
            if (selectedBankAccountId) fetchReconciliations(selectedBankAccountId);
          }}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'reconciliation'
              ? 'border-emerald-600 text-emerald-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <ShieldCheck className="w-4 h-4" />
          <span>Bank Statement Reconciliation</span>
        </button>
      </div>

      {/* TAB 1: ACCOUNTS LIST */}
      {activeTab === 'accounts' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div className="text-xs text-slate-500">
              Manage physical cash counters, bank accounts, and UPI settlement VPAs for this company.
            </div>

            <div className="flex items-center space-x-2">
              <button
                onClick={handleEnsureDefaultAccounts}
                className="px-3 py-1.5 text-xs font-semibold text-emerald-700 bg-emerald-50 border border-emerald-200 rounded-lg hover:bg-emerald-100 flex items-center space-x-1.5 transition-colors"
              >
                <ShieldCheck className="w-3.5 h-3.5" />
                <span>Verify / Seed Default Accounts</span>
              </button>
              <button
                onClick={() => setShowNewAccountModal(true)}
                className="px-3 py-1.5 text-xs font-semibold text-white bg-emerald-600 hover:bg-emerald-700 rounded-lg flex items-center space-x-1.5 transition-colors shadow-sm"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>New Account</span>
              </button>
            </div>
          </div>

          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase tracking-wider">
                <tr>
                  <th className="py-3 px-4">Account Code</th>
                  <th className="py-3 px-4">Account Name</th>
                  <th className="py-3 px-4">Type</th>
                  <th className="py-3 px-4">Bank / Branch</th>
                  <th className="py-3 px-4">Masked A/C & IFSC</th>
                  <th className="py-3 px-4">Linked GL Account</th>
                  <th className="py-3 px-4 text-right">Current Balance</th>
                  <th className="py-3 px-4 text-center">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {accounts.length === 0 ? (
                  <tr>
                    <td colSpan={8} className="py-8 text-center text-slate-400">
                      No cash or bank accounts found. Click "Verify / Seed Default Accounts" to initialize retail accounts.
                    </td>
                  </tr>
                ) : (
                  accounts.map(a => (
                    <tr key={a.id} className="hover:bg-slate-50/70 transition-colors">
                      <td className="py-3 px-4 font-mono font-bold text-slate-900">{a.accountCode}</td>
                      <td className="py-3 px-4 font-medium text-slate-900">
                        {a.accountName}
                        {a.isDefault && (
                          <span className="ml-2 px-1.5 py-0.5 text-[10px] bg-emerald-100 text-emerald-800 font-bold rounded">
                            Default
                          </span>
                        )}
                      </td>
                      <td className="py-3 px-4">
                        <span className={`inline-flex px-2 py-0.5 rounded text-xs font-medium ${
                          a.accountType === 1 ? 'bg-amber-50 text-amber-700' :
                          a.accountType === 2 ? 'bg-blue-50 text-blue-700' :
                          'bg-purple-50 text-purple-700'
                        }`}>
                          {a.accountTypeName}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-xs text-slate-600">
                        {a.bankName || a.branchName || 'Company-Wide'}
                      </td>
                      <td className="py-3 px-4 text-xs font-mono text-slate-600">
                        {a.accountNumberMasked || '—'}
                        {a.ifsc && <span className="block text-[11px] text-slate-400 font-sans">{a.ifsc}</span>}
                      </td>
                      <td className="py-3 px-4 text-xs font-mono text-indigo-700">
                        {a.linkedGeneralLedgerAccountCode} - {a.linkedGeneralLedgerAccountName}
                      </td>
                      <td className="py-3 px-4 text-right font-mono font-bold text-slate-900">
                        ₹{a.currentBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-center space-x-2">
                        <button
                          onClick={() => {
                            setSelectedLedgerAccountId(a.id);
                            setActiveTab('ledger');
                            fetchTransactions(a.id);
                          }}
                          className="text-xs font-semibold text-emerald-600 hover:text-emerald-800"
                        >
                          Ledger
                        </button>
                        {a.accountType !== 1 && (
                          <button
                            onClick={() => {
                              setSelectedBankAccountId(a.id);
                              setActiveTab('reconciliation');
                              fetchReconciliations(a.id);
                            }}
                            className="text-xs font-semibold text-blue-600 hover:text-blue-800"
                          >
                            Reconcile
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
      )}

      {/* TAB 2: TRANSACTION LEDGER */}
      {activeTab === 'ledger' && (
        <div className="space-y-4">
          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm flex flex-col md:flex-row items-center justify-between gap-4">
            <div className="flex-1 w-full flex items-center space-x-3">
              <label className="text-xs font-bold text-slate-600 uppercase">Select Account:</label>
              <select
                value={selectedLedgerAccountId}
                onChange={(e) => {
                  setSelectedLedgerAccountId(e.target.value);
                  fetchTransactions(e.target.value);
                }}
                className="flex-1 px-3 py-1.5 text-sm bg-slate-50 border border-slate-300 rounded-lg font-medium"
              >
                {accounts.map(a => (
                  <option key={a.id} value={a.id}>
                    {a.accountCode} - {a.accountName} (Balance: ₹{a.currentBalance.toFixed(2)})
                  </option>
                ))}
              </select>
            </div>

            <div className="flex items-center space-x-3 self-end md:self-auto">
              <button
                onClick={() => setShowAdjustmentModal(true)}
                className="px-3 py-1.5 text-xs font-semibold text-slate-700 bg-slate-100 hover:bg-slate-200 border border-slate-300 rounded-lg flex items-center space-x-1"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>Bank Charge / Adjustment</span>
              </button>
              <button
                onClick={() => {
                  setTrfSourceId(selectedLedgerAccountId);
                  setShowTransferModal(true);
                }}
                className="px-3 py-1.5 text-xs font-semibold text-white bg-emerald-600 hover:bg-emerald-700 rounded-lg flex items-center space-x-1 shadow-sm"
              >
                <ArrowRightLeft className="w-3.5 h-3.5" />
                <span>New Fund Transfer</span>
              </button>
            </div>
          </div>

          {/* Transactions Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200 flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">
                  {selectedAccountObj?.accountName} — Activity Ledger
                </h3>
                <span className="text-xs text-slate-500 font-mono">
                  Linked GL Account: {selectedAccountObj?.linkedGeneralLedgerAccountCode} - {selectedAccountObj?.linkedGeneralLedgerAccountName}
                </span>
              </div>
              <div className="text-right">
                <span className="text-xs text-slate-500 uppercase font-semibold">Current Book Balance</span>
                <div className="text-base font-mono font-bold text-slate-900">
                  ₹{selectedAccountObj?.currentBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </div>
              </div>
            </div>

            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase tracking-wider">
                <tr>
                  <th className="py-2.5 px-4">Date</th>
                  <th className="py-2.5 px-4">Type</th>
                  <th className="py-2.5 px-4">Ref #</th>
                  <th className="py-2.5 px-4">Description</th>
                  <th className="py-2.5 px-4 text-right">Funds In (₹)</th>
                  <th className="py-2.5 px-4 text-right">Funds Out (₹)</th>
                  <th className="py-2.5 px-4 text-right">Balance (₹)</th>
                  <th className="py-2.5 px-4 text-center">Reconciled</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {transactions.length === 0 ? (
                  <tr>
                    <td colSpan={8} className="py-8 text-center text-slate-400">
                      No transactions recorded in this account yet.
                    </td>
                  </tr>
                ) : (
                  transactions.map(t => (
                    <tr key={t.id} className="hover:bg-slate-50/70">
                      <td className="py-2.5 px-4 whitespace-nowrap text-slate-600">
                        {new Date(t.transactionDate).toLocaleDateString('en-IN')}
                      </td>
                      <td className="py-2.5 px-4">
                        <span className="px-2 py-0.5 bg-slate-100 rounded text-slate-700 font-medium">
                          {t.transactionTypeName}
                        </span>
                      </td>
                      <td className="py-2.5 px-4 font-mono font-bold text-slate-800">
                        {t.referenceNumber || t.sourceDocumentNumber || '—'}
                      </td>
                      <td className="py-2.5 px-4 text-slate-800 font-medium">{t.description}</td>
                      <td className="py-2.5 px-4 text-right font-mono font-bold text-emerald-600">
                        {t.debitAmount > 0 ? `₹${t.debitAmount.toFixed(2)}` : '—'}
                      </td>
                      <td className="py-2.5 px-4 text-right font-mono font-bold text-rose-600">
                        {t.creditAmount > 0 ? `₹${t.creditAmount.toFixed(2)}` : '—'}
                      </td>
                      <td className="py-2.5 px-4 text-right font-mono font-bold text-slate-900">
                        ₹{t.runningBalance.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-4 text-center">
                        <span className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                          t.isReconciled ? 'bg-emerald-100 text-emerald-800' : 'bg-slate-100 text-slate-500'
                        }`}>
                          {t.isReconciled ? 'Reconciled' : 'Open'}
                        </span>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 3: INTERNAL TRANSFERS */}
      {activeTab === 'transfers' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div className="text-xs text-slate-500">
              Contra transfers between physical cash counters and company bank accounts.
            </div>

            <button
              onClick={() => setShowTransferModal(true)}
              className="px-3 py-1.5 text-xs font-semibold text-white bg-emerald-600 hover:bg-emerald-700 rounded-lg flex items-center space-x-1.5 transition-colors shadow-sm self-start sm:self-auto"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>New Internal Transfer</span>
            </button>
          </div>

          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase tracking-wider">
                <tr>
                  <th className="py-3 px-4">Transfer #</th>
                  <th className="py-3 px-4">Date</th>
                  <th className="py-3 px-4">From Account (Source)</th>
                  <th className="py-3 px-4">To Account (Destination)</th>
                  <th className="py-3 px-4 text-right">Amount (₹)</th>
                  <th className="py-3 px-4">Reference / Notes</th>
                  <th className="py-3 px-4 text-center">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-xs">
                {transfers.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-slate-400">
                      No internal transfers recorded for this company yet.
                    </td>
                  </tr>
                ) : (
                  transfers.map(trf => (
                    <tr key={trf.id} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4 font-mono font-bold text-slate-900">{trf.transferNumber}</td>
                      <td className="py-3 px-4 text-slate-600">
                        {new Date(trf.transferDate).toLocaleDateString('en-IN')}
                      </td>
                      <td className="py-3 px-4 font-medium text-rose-700">{trf.sourceAccountName}</td>
                      <td className="py-3 px-4 font-medium text-emerald-700">{trf.destinationAccountName}</td>
                      <td className="py-3 px-4 text-right font-mono font-bold text-slate-900">
                        ₹{trf.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-slate-600">{trf.referenceNumber || trf.notes || '—'}</td>
                      <td className="py-3 px-4 text-center">
                        <span className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                          trf.status === 1 ? 'bg-emerald-100 text-emerald-800' : 'bg-rose-100 text-rose-800'
                        }`}>
                          {trf.statusName}
                        </span>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 4: BANK RECONCILIATION */}
      {activeTab === 'reconciliation' && (
        <div className="space-y-4">
          {/* Bank Selector Bar */}
          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm flex flex-col md:flex-row items-center justify-between gap-4">
            <div className="flex-1 w-full flex items-center space-x-3">
              <label className="text-xs font-bold text-slate-600 uppercase">Bank Account:</label>
              <select
                value={selectedBankAccountId}
                onChange={(e) => {
                  setSelectedBankAccountId(e.target.value);
                  fetchReconciliations(e.target.value);
                }}
                className="flex-1 px-3 py-1.5 text-sm bg-slate-50 border border-slate-300 rounded-lg font-medium"
              >
                {accounts.filter(a => a.accountType !== 1).map(a => (
                  <option key={a.id} value={a.id}>
                    {a.accountCode} - {a.accountName} ({a.bankName || 'Bank'} | {a.accountNumberMasked})
                  </option>
                ))}
              </select>
            </div>

            <div className="flex items-center space-x-2">
              <button
                onClick={() => setShowImportCsvModal(true)}
                className="px-3 py-1.5 text-xs font-semibold text-slate-700 bg-slate-100 hover:bg-slate-200 border border-slate-300 rounded-lg flex items-center space-x-1"
              >
                <Upload className="w-3.5 h-3.5" />
                <span>Import Statement CSV</span>
              </button>
              <button
                onClick={() => setShowStartReconModal(true)}
                className="px-3 py-1.5 text-xs font-semibold text-white bg-blue-600 hover:bg-blue-700 rounded-lg flex items-center space-x-1 shadow-sm"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>Start Reconciliation</span>
              </button>
            </div>
          </div>

          {/* Active Reconciliation Workspace */}
          {activeReconciliation ? (
            <div className="space-y-4">
              {/* Summary Bar */}
              <div className="bg-slate-900 text-white rounded-xl p-5 shadow-sm space-y-4">
                <div className="flex flex-col md:flex-row md:items-center justify-between border-b border-slate-800 pb-3 gap-2">
                  <div>
                    <h2 className="text-base font-bold text-white flex items-center gap-2">
                      <span>Reconciliation: {activeReconciliation.reconciliationNumber}</span>
                      <span className={`px-2 py-0.5 rounded text-[11px] font-bold ${
                        activeReconciliation.status === 2 ? 'bg-emerald-500/20 text-emerald-400' : 'bg-amber-500/20 text-amber-400'
                      }`}>
                        {activeReconciliation.statusName}
                      </span>
                    </h2>
                    <p className="text-xs text-slate-400">
                      Period: {new Date(activeReconciliation.statementStartDate).toLocaleDateString('en-IN')} — {new Date(activeReconciliation.statementEndDate).toLocaleDateString('en-IN')}
                    </p>
                  </div>

                  {activeReconciliation.status === 1 && (
                    <div className="flex items-center space-x-3">
                      <button
                        onClick={handleCompleteReconciliation}
                        className="px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-lg shadow-sm transition-colors"
                      >
                        Finalize & Close Reconciliation
                      </button>
                    </div>
                  )}
                </div>

                <div className="grid grid-cols-2 sm:grid-cols-5 gap-4 text-xs">
                  <div>
                    <span className="text-slate-400 uppercase font-semibold">Statement Closing</span>
                    <div className="text-base font-mono font-bold text-white mt-0.5">
                      ₹{activeReconciliation.statementClosingBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div>
                    <span className="text-slate-400 uppercase font-semibold">ERP Book Balance</span>
                    <div className="text-base font-mono font-bold text-white mt-0.5">
                      ₹{activeReconciliation.bookBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div>
                    <span className="text-slate-400 uppercase font-semibold">Matched Items</span>
                    <div className="text-base font-mono font-bold text-emerald-400 mt-0.5">
                      ₹{activeReconciliation.matchedAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div>
                    <span className="text-slate-400 uppercase font-semibold">Unmatched Stmt</span>
                    <div className="text-base font-mono font-bold text-amber-400 mt-0.5">
                      ₹{activeReconciliation.unmatchedStatementAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </div>
                  </div>
                  <div>
                    <span className="text-slate-400 uppercase font-semibold">Difference</span>
                    <div className={`text-base font-mono font-bold mt-0.5 ${
                      Math.abs(activeReconciliation.reconciliationDifference) < 0.01 ? 'text-emerald-400' : 'text-rose-400'
                    }`}>
                      ₹{activeReconciliation.reconciliationDifference.toFixed(2)}
                    </div>
                  </div>
                </div>

                {Math.abs(activeReconciliation.reconciliationDifference) > 0.01 && activeReconciliation.status === 1 && (
                  <div className="pt-2 border-t border-slate-800">
                    <label className="block text-[11px] font-semibold text-slate-300 uppercase mb-1">
                      Outstanding Invariant Explanation (Required if closing with non-zero difference):
                    </label>
                    <input
                      type="text"
                      value={outstandingNotes}
                      onChange={(e) => setOutstandingNotes(e.target.value)}
                      placeholder="e.g. ₹5,000 Cheque #1024 deposited in transit, will clear on 2nd"
                      className="w-full px-3 py-1.5 text-xs bg-slate-800 border border-slate-700 rounded-lg text-white"
                    />
                  </div>
                )}
              </div>

              {/* Side-by-Side Matching Panel */}
              <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
                {/* Left: Statement Lines */}
                <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-4 space-y-3">
                  <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                    <h3 className="text-xs font-bold text-slate-800 uppercase tracking-wider">
                      Bank Statement Lines ({activeReconciliation.statementLines.length})
                    </h3>
                    <span className="text-xs text-slate-500 font-medium">
                      Matched: {activeReconciliation.statementLines.filter(l => l.isMatched).length}
                    </span>
                  </div>

                  <div className="space-y-2 max-h-96 overflow-y-auto pr-1">
                    {activeReconciliation.statementLines.length === 0 ? (
                      <div className="py-8 text-center text-xs text-slate-400">
                        No statement lines imported for this period yet. Click "Import Statement CSV" to upload bank transactions.
                      </div>
                    ) : (
                      activeReconciliation.statementLines.map(line => {
                        const isSelected = selectedStatementLine?.id === line.id;
                        return (
                          <div
                            key={line.id}
                            onClick={() => !line.isMatched && setSelectedStatementLine(isSelected ? null : line)}
                            className={`p-3 rounded-lg border text-xs transition-all cursor-pointer ${
                              line.isMatched
                                ? 'bg-emerald-50/50 border-emerald-200 opacity-70'
                                : isSelected
                                ? 'bg-blue-50 border-blue-500 ring-2 ring-blue-200'
                                : 'bg-slate-50/60 border-slate-200 hover:border-slate-300'
                            }`}
                          >
                            <div className="flex items-center justify-between font-semibold">
                              <span className="text-slate-600">{new Date(line.transactionDate).toLocaleDateString('en-IN')}</span>
                              <span className={line.creditAmount > 0 ? 'text-emerald-700 font-mono font-bold' : 'text-rose-700 font-mono font-bold'}>
                                {line.creditAmount > 0 ? `+₹${line.creditAmount.toFixed(2)} (Dep)` : `-₹${line.debitAmount.toFixed(2)} (Wdl)`}
                              </span>
                            </div>
                            <div className="text-slate-800 font-medium mt-1 truncate">{line.description}</div>
                            {line.referenceNumber && (
                              <div className="text-[11px] font-mono text-slate-500 mt-0.5">Ref: {line.referenceNumber}</div>
                            )}

                            <div className="flex items-center justify-between mt-2 pt-1 border-t border-slate-100 text-[10px]">
                              <span className="font-mono text-slate-500">Bal: ₹{line.balanceAfter.toFixed(2)}</span>
                              {line.isMatched ? (
                                <button
                                  type="button"
                                  onClick={(e) => {
                                    e.stopPropagation();
                                    handleUnmatch(line.id);
                                  }}
                                  className="text-rose-600 hover:text-rose-800 font-bold"
                                >
                                  Unmatch
                                </button>
                              ) : (
                                <span className={isSelected ? 'text-blue-700 font-bold' : 'text-slate-400 font-medium'}>
                                  {isSelected ? 'Selected for matching' : 'Click to select'}
                                </span>
                              )}
                            </div>
                          </div>
                        );
                      })
                    )}
                  </div>
                </div>

                {/* Right: ERP Book Transactions */}
                <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-4 space-y-3">
                  <div className="flex items-center justify-between border-b border-slate-100 pb-2">
                    <h3 className="text-xs font-bold text-slate-800 uppercase tracking-wider">
                      Unmatched ERP Book Transactions ({activeReconciliation.unmatchedBookTransactions?.length || 0})
                    </h3>
                    {selectedStatementLine && selectedErpTx && (
                      <button
                        onClick={handleMatch}
                        className="px-3 py-1 bg-emerald-600 hover:bg-emerald-700 text-white rounded text-xs font-bold flex items-center space-x-1 shadow-sm"
                      >
                        <Check className="w-3.5 h-3.5" />
                        <span>Confirm Match</span>
                      </button>
                    )}
                  </div>

                  <div className="space-y-2 max-h-96 overflow-y-auto pr-1">
                    {(activeReconciliation.unmatchedBookTransactions?.length || 0) === 0 ? (
                      <div className="py-8 text-center text-xs text-slate-400">
                        No unmatched ERP transactions for this bank account in the period.
                      </div>
                    ) : (
                      activeReconciliation.unmatchedBookTransactions?.map(tx => {
                        const isSelected = selectedErpTx?.id === tx.id;
                        return (
                          <div
                            key={tx.id}
                            onClick={() => setSelectedErpTx(isSelected ? null : tx)}
                            className={`p-3 rounded-lg border text-xs transition-all cursor-pointer ${
                              isSelected
                                ? 'bg-blue-50 border-blue-500 ring-2 ring-blue-200'
                                : 'bg-slate-50/60 border-slate-200 hover:border-slate-300'
                            }`}
                          >
                            <div className="flex items-center justify-between font-semibold">
                              <span className="text-slate-600">{new Date(tx.transactionDate).toLocaleDateString('en-IN')}</span>
                              <span className={tx.debitAmount > 0 ? 'text-emerald-700 font-mono font-bold' : 'text-rose-700 font-mono font-bold'}>
                                {tx.debitAmount > 0 ? `+₹${tx.debitAmount.toFixed(2)} (Rec)` : `-₹${tx.creditAmount.toFixed(2)} (Pay)`}
                              </span>
                            </div>
                            <div className="text-slate-800 font-medium mt-1 truncate">{tx.description}</div>
                            {tx.referenceNumber && (
                              <div className="text-[11px] font-mono text-slate-500 mt-0.5">Ref: {tx.referenceNumber}</div>
                            )}
                            <div className="flex items-center justify-between mt-2 pt-1 border-t border-slate-100 text-[10px]">
                              <span className="text-slate-500">{tx.transactionTypeName}</span>
                              <span className={isSelected ? 'text-blue-700 font-bold' : 'text-slate-400 font-medium'}>
                                {isSelected ? 'Selected' : 'Click to select'}
                              </span>
                            </div>
                          </div>
                        );
                      })
                    )}
                  </div>
                </div>
              </div>
            </div>
          ) : (
            <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-8 text-center text-slate-400 text-sm">
              No reconciliation selected. Click "Start Reconciliation" to create a new session or choose one from the history below.
            </div>
          )}

          {/* History of Past Reconciliations */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-200">
              <h3 className="text-xs font-bold text-slate-800 uppercase tracking-wider">
                Reconciliation History
              </h3>
            </div>
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase font-semibold">
                <tr>
                  <th className="py-2.5 px-4">Reconciliation #</th>
                  <th className="py-2.5 px-4">Period</th>
                  <th className="py-2.5 px-4 text-right">Statement Balance</th>
                  <th className="py-2.5 px-4 text-right">Book Balance</th>
                  <th className="py-2.5 px-4 text-right">Difference</th>
                  <th className="py-2.5 px-4 text-center">Status</th>
                  <th className="py-2.5 px-4 text-center">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {reconciliations.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-6 text-center text-slate-400">
                      No reconciliations recorded yet.
                    </td>
                  </tr>
                ) : (
                  reconciliations.map(r => (
                    <tr key={r.id} className="hover:bg-slate-50/70">
                      <td className="py-2.5 px-4 font-mono font-bold text-slate-900">{r.reconciliationNumber}</td>
                      <td className="py-2.5 px-4 text-slate-600">
                        {new Date(r.statementStartDate).toLocaleDateString('en-IN')} — {new Date(r.statementEndDate).toLocaleDateString('en-IN')}
                      </td>
                      <td className="py-2.5 px-4 text-right font-mono font-bold text-slate-900">
                        ₹{r.statementClosingBalance.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-4 text-right font-mono font-bold text-slate-900">
                        ₹{r.bookBalance.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-4 text-right font-mono font-bold">
                        <span className={Math.abs(r.reconciliationDifference) < 0.01 ? 'text-emerald-600' : 'text-rose-600'}>
                          ₹{r.reconciliationDifference.toFixed(2)}
                        </span>
                      </td>
                      <td className="py-2.5 px-4 text-center">
                        <span className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                          r.status === 2 ? 'bg-emerald-100 text-emerald-800' : 'bg-amber-100 text-amber-800'
                        }`}>
                          {r.statusName}
                        </span>
                      </td>
                      <td className="py-2.5 px-4 text-center">
                        <button
                          onClick={async () => {
                            const res = await api.get(`/cash-bank/reconciliations/${r.id}`);
                            setActiveReconciliation(res.data);
                          }}
                          className="text-xs font-semibold text-blue-600 hover:text-blue-800"
                        >
                          Open Session
                        </button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* MODAL: START RECONCILIATION */}
      {showStartReconModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Start Bank Reconciliation Session</h3>
            <form onSubmit={handleStartReconciliation} className="space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Period Start</label>
                  <input
                    type="date"
                    required
                    value={reconStartDate}
                    onChange={(e) => setReconStartDate(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Period End</label>
                  <input
                    type="date"
                    required
                    value={reconEndDate}
                    onChange={(e) => setReconEndDate(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Opening Balance (₹)</label>
                  <input
                    type="number"
                    step="0.01"
                    value={reconOpenBal}
                    onChange={(e) => setReconOpenBal(parseFloat(e.target.value) || 0)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Closing Balance (₹)</label>
                  <input
                    type="number"
                    step="0.01"
                    required
                    value={reconCloseBal}
                    onChange={(e) => setReconCloseBal(parseFloat(e.target.value) || 0)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Session Notes (Optional)</label>
                <input
                  type="text"
                  value={reconNotes}
                  onChange={(e) => setReconNotes(e.target.value)}
                  placeholder="e.g. November 2026 Monthly Statement"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowStartReconModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading}
                  className="px-5 py-2 bg-blue-600 text-white rounded-lg text-sm font-semibold hover:bg-blue-700 shadow-sm"
                >
                  Start Reconciliation
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: IMPORT STATEMENT CSV */}
      {showImportCsvModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-lg w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Import Bank Statement CSV</h3>
            <p className="text-xs text-slate-500">
              Paste CSV contents from your bank statement. Standard columns: Date, Description, Ref, Withdrawal (Debit), Deposit (Credit), Balance.
            </p>

            <form onSubmit={handleImportCsv} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Date Format in CSV</label>
                <select
                  value={csvDateFormat}
                  onChange={(e) => setCsvDateFormat(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                >
                  <option value="dd/MM/yyyy">dd/MM/yyyy (e.g. 25/11/2026)</option>
                  <option value="yyyy-MM-dd">yyyy-MM-dd (e.g. 2026-11-25)</option>
                  <option value="MM/dd/yyyy">MM/dd/yyyy (e.g. 11/25/2026)</option>
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">CSV Content</label>
                <textarea
                  rows={8}
                  required
                  value={csvContent}
                  onChange={(e) => setCsvContent(e.target.value)}
                  placeholder="Date,Description,Reference,Debit,Credit,Balance&#10;25/11/2026,UPI Transfer from Muthu,UPI78129,,15000,115000&#10;26/11/2026,Bank Service Charges,CHG9981,500,,114500"
                  className="w-full px-3 py-2 text-xs font-mono border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowImportCsvModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={!csvContent.trim() || isLoading}
                  className="px-5 py-2 bg-emerald-600 text-white rounded-lg text-sm font-semibold hover:bg-emerald-700 shadow-sm"
                >
                  Import Transactions
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: NEW INTERNAL TRANSFER */}
      {showTransferModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Internal Fund Transfer (Contra)</h3>
            <form onSubmit={handleCreateTransfer} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Source Account (Funds Out)</label>
                <select
                  required
                  value={trfSourceId}
                  onChange={(e) => setTrfSourceId(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-medium"
                >
                  <option value="">-- Select Source Account --</option>
                  {accounts.map(a => (
                    <option key={a.id} value={a.id}>
                      {a.accountCode} - {a.accountName} (₹{a.currentBalance.toFixed(2)})
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Destination Account (Funds In)</label>
                <select
                  required
                  value={trfDestId}
                  onChange={(e) => setTrfDestId(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-medium"
                >
                  <option value="">-- Select Destination Account --</option>
                  {accounts.filter(a => a.id !== trfSourceId).map(a => (
                    <option key={a.id} value={a.id}>
                      {a.accountCode} - {a.accountName} (₹{a.currentBalance.toFixed(2)})
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Transfer Date</label>
                  <input
                    type="date"
                    required
                    value={trfDate}
                    onChange={(e) => setTrfDate(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Amount (₹)</label>
                  <input
                    type="number"
                    min="0.01"
                    step="0.01"
                    required
                    value={trfAmount || ''}
                    onChange={(e) => setTrfAmount(parseFloat(e.target.value) || 0)}
                    placeholder="0.00"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reference Number (Optional)</label>
                <input
                  type="text"
                  value={trfRef}
                  onChange={(e) => setTrfRef(e.target.value)}
                  placeholder="e.g. Cash Deposit Slip / Cheque #1024"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Notes (Optional)</label>
                <input
                  type="text"
                  value={trfNotes}
                  onChange={(e) => setTrfNotes(e.target.value)}
                  placeholder="e.g. Daily Cash sales banked"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowTransferModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={trfAmount <= 0 || !trfSourceId || !trfDestId || isLoading}
                  className="px-5 py-2 bg-emerald-600 text-white rounded-lg text-sm font-semibold hover:bg-emerald-700 shadow-sm disabled:opacity-50"
                >
                  Post Transfer
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: BANK CHARGE / ADJUSTMENT */}
      {showAdjustmentModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Record Bank Fee or Interest</h3>
            <form onSubmit={handleCreateAdjustment} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Adjustment Type</label>
                <select
                  value={adjType}
                  onChange={(e) => setAdjType(Number(e.target.value))}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                >
                  <option value={6}>Bank Charges / Service Fee (Withdrawal)</option>
                  <option value={7}>Interest Received (Deposit)</option>
                  <option value={8}>General Account Adjustment</option>
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Amount (₹)</label>
                  <input
                    type="number"
                    min="0.01"
                    step="0.01"
                    required
                    value={adjAmount || ''}
                    onChange={(e) => setAdjAmount(parseFloat(e.target.value) || 0)}
                    placeholder="0.00"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono font-bold"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reference Number</label>
                  <input
                    type="text"
                    value={adjRef}
                    onChange={(e) => setAdjRef(e.target.value)}
                    placeholder="e.g. CHG-NOV-01"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Description</label>
                <input
                  type="text"
                  required
                  value={adjDesc}
                  onChange={(e) => setAdjDesc(e.target.value)}
                  placeholder="e.g. Quarterly SMS alert charges"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowAdjustmentModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={adjAmount <= 0 || !adjDesc.trim() || isLoading}
                  className="px-5 py-2 bg-emerald-600 text-white rounded-lg text-sm font-semibold hover:bg-emerald-700 shadow-sm disabled:opacity-50"
                >
                  Save & Post
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: NEW CASH/BANK ACCOUNT */}
      {showNewAccountModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">Add Cash Counter or Bank Account</h3>
            <form onSubmit={handleCreateAccount} className="space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Code</label>
                  <input
                    type="text"
                    required
                    value={newAccCode}
                    onChange={(e) => setNewAccCode(e.target.value)}
                    placeholder="e.g. CASH-SKL-02 or BANK-HDFC"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Type</label>
                  <select
                    value={newAccType}
                    onChange={(e) => setNewAccType(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    <option value={1}>Cash Counter</option>
                    <option value={2}>Bank Current Account</option>
                    <option value={3}>UPI Settlement VPA</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Display Name</label>
                <input
                  type="text"
                  required
                  value={newAccName}
                  onChange={(e) => setNewAccName(e.target.value)}
                  placeholder="e.g. HDFC Bank Madurai Branch"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              {newAccType === 1 && user?.branches && user.branches.length > 0 && (
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Branch (Optional)</label>
                  <select
                    value={newAccBranchId}
                    onChange={(e) => setNewAccBranchId(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    <option value="">All / Company Wide Cash</option>
                    {user.branches
                      .filter(b => b.companyId === selectedCompanyId)
                      .map(b => (
                        <option key={b.branchId} value={b.branchId}>
                          {b.branchName} ({b.branchCode})
                        </option>
                      ))}
                  </select>
                </div>
              )}

              {newAccType !== 1 && (
                <>
                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Bank Name</label>
                      <input
                        type="text"
                        value={newAccBankName}
                        onChange={(e) => setNewAccBankName(e.target.value)}
                        placeholder="e.g. HDFC Bank"
                        className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Number</label>
                      <input
                        type="text"
                        value={newAccNumber}
                        onChange={(e) => setNewAccNumber(e.target.value)}
                        placeholder="Auto-masked as XXXX-1234"
                        className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-bold text-slate-600 uppercase mb-1">IFSC Code</label>
                      <input
                        type="text"
                        value={newAccIfsc}
                        onChange={(e) => setNewAccIfsc(e.target.value)}
                        placeholder="e.g. HDFC0001234"
                        className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Bank Branch</label>
                      <input
                        type="text"
                        value={newAccBranchName}
                        onChange={(e) => setNewAccBranchName(e.target.value)}
                        placeholder="e.g. Madurai West"
                        className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                      />
                    </div>
                  </div>
                </>
              )}

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Opening Balance (₹)</label>
                <input
                  type="number"
                  step="0.01"
                  value={newAccOpeningBal || ''}
                  onChange={(e) => setNewAccOpeningBal(parseFloat(e.target.value) || 0)}
                  placeholder="0.00"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                />
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowNewAccountModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isLoading}
                  className="px-5 py-2 bg-emerald-600 text-white rounded-lg text-sm font-semibold hover:bg-emerald-700 shadow-sm"
                >
                  Create Account
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default CashBankReconciliationPage;

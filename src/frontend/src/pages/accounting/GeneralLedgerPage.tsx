import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import {
  BookOpen,
  RefreshCw,
  Plus,
  ArrowRightLeft,
  Search,
  CheckCircle2,
  AlertTriangle,
  XCircle,
  FileText,
  Building2,
  Layers,
  ShieldCheck,
  ChevronRight,
  ChevronDown,
  Info
} from 'lucide-react';

interface Account {
  id: string;
  companyId: string;
  companyName?: string;
  accountCode: string;
  accountName: string;
  accountType: number;
  accountTypeName: string;
  nature: number;
  natureName: string;
  parentAccountId?: string;
  parentAccountName?: string;
  systemRole: number;
  systemRoleName: string;
  description?: string;
  isActive: boolean;
  currentBalance: number;
  childAccounts?: Account[];
}

interface JournalLine {
  id?: string;
  accountId: string;
  accountCode?: string;
  accountName?: string;
  accountTypeName?: string;
  description?: string;
  debitAmount: number;
  creditAmount: number;
}

interface JournalEntry {
  id: string;
  companyId: string;
  companyName: string;
  branchId?: string;
  branchName?: string;
  journalNumber: string;
  journalDate: string;
  status: number;
  statusName: string;
  sourceModule: number;
  sourceModuleName: string;
  sourceDocumentType?: string;
  sourceDocumentNumber?: string;
  referenceNumber?: string;
  narration?: string;
  totalDebit: number;
  totalCredit: number;
  isBalanced: boolean;
  reversalReason?: string;
  reversedJournalId?: string;
  lines: JournalLine[];
}

interface GeneralLedgerReport {
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: number;
  accountTypeName: string;
  normalNature: number;
  normalNatureName: string;
  fromDate?: string;
  toDate?: string;
  openingBalance: number;
  totalDebits: number;
  totalCredits: number;
  closingBalance: number;
  entries: {
    journalId: string;
    journalNumber: string;
    journalDate: string;
    sourceModuleName: string;
    sourceDocumentNumber?: string;
    referenceNumber?: string;
    narration?: string;
    lineDescription?: string;
    debitAmount: number;
    creditAmount: number;
    runningBalance: number;
  }[];
}

export const GeneralLedgerPage: React.FC = () => {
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

  // Active Tab: 'coa' | 'journals' | 'ledger' | 'opening'
  const [activeTab, setActiveTab] = useState<'coa' | 'journals' | 'ledger' | 'opening'>('coa');
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [errorMessage, setErrorMessage] = useState<string>('');
  const [successMessage, setSuccessMessage] = useState<string>('');

  // Accounts state
  const [accounts, setAccounts] = useState<Account[]>([]);
  const [coaSearch, setCoaSearch] = useState<string>('');
  const [coaTypeFilter, setCoaTypeFilter] = useState<number | 'all'>('all');

  // Journals state
  const [journals, setJournals] = useState<JournalEntry[]>([]);
  const [journalStatusFilter, setJournalStatusFilter] = useState<string>('all');
  const [journalSearch, setJournalSearch] = useState<string>('');
  const [expandedJournalId, setExpandedJournalId] = useState<string | null>(null);

  // New Journal Modal
  const [showNewJournalModal, setShowNewJournalModal] = useState<boolean>(false);
  const [newJournalDate, setNewJournalDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [newJournalRef, setNewJournalRef] = useState<string>('');
  const [newJournalNarration, setNewJournalNarration] = useState<string>('');
  const [newJournalLines, setNewJournalLines] = useState<JournalLine[]>([
    { accountId: '', debitAmount: 0, creditAmount: 0, description: '' },
    { accountId: '', debitAmount: 0, creditAmount: 0, description: '' }
  ]);

  // Reversal Modal
  const [reversingJournal, setReversingJournal] = useState<JournalEntry | null>(null);
  const [reversalReason, setReversalReason] = useState<string>('');

  // Account Ledger Statement state
  const [selectedLedgerAccountId, setSelectedLedgerAccountId] = useState<string>('');
  const [ledgerFromDate, setLedgerFromDate] = useState<string>(() => {
    const d = new Date();
    d.setMonth(d.getMonth() - 1);
    return d.toISOString().split('T')[0];
  });
  const [ledgerToDate, setLedgerToDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [ledgerReport, setLedgerReport] = useState<GeneralLedgerReport | null>(null);

  // Opening Balances state
  const [openingDate, setOpeningDate] = useState<string>(() => new Date().toISOString().split('T')[0]);
  const [openingNotes, setOpeningNotes] = useState<string>('Initial Opening Balances Migration');
  const [openingBalances, setOpeningBalances] = useState<{ [accountId: string]: { debit: number; credit: number } }>({});

  // New Account Modal
  const [showNewAccountModal, setShowNewAccountModal] = useState<boolean>(false);
  const [newAccountCode, setNewAccountCode] = useState<string>('');
  const [newAccountName, setNewAccountName] = useState<string>('');
  const [newAccountType, setNewAccountType] = useState<number>(1);
  const [newAccountNature, setNewAccountNature] = useState<number>(1);
  const [newAccountParentId, setNewAccountParentId] = useState<string>('');
  const [newAccountDescription, setNewAccountDescription] = useState<string>('');

  // Auto-dismiss messages
  useEffect(() => {
    if (successMessage) {
      const timer = setTimeout(() => setSuccessMessage(''), 4000);
      return () => clearTimeout(timer);
    }
  }, [successMessage]);

  // Fetch Accounts
  const fetchAccounts = async (companyId: string) => {
    if (!companyId) return;
    setIsLoading(true);
    setErrorMessage('');
    try {
      const res = await api.get(`/general-ledger/accounts?companyId=${companyId}`);
      setAccounts(res.data?.accounts || (Array.isArray(res.data) ? res.data : []));
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load chart of accounts.');
    } finally {
      setIsLoading(false);
    }
  };

  // Fetch Journals
  const fetchJournals = async (companyId: string) => {
    if (!companyId) return;
    setIsLoading(true);
    setErrorMessage('');
    try {
      const res = await api.get(`/general-ledger/journals?companyId=${companyId}&limit=100`);
      setJournals(res.data || []);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load journal entries.');
    } finally {
      setIsLoading(false);
    }
  };

  // Fetch Account Ledger
  const fetchAccountLedger = async (companyId: string, accountId: string) => {
    if (!companyId || !accountId) return;
    setIsLoading(true);
    setErrorMessage('');
    try {
      const params = new URLSearchParams({
        companyId,
        accountId,
        fromDate: ledgerFromDate,
        toDate: ledgerToDate
      });
      const res = await api.get(`/general-ledger/report?${params.toString()}`);
      setLedgerReport(res.data);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to load account ledger.');
    } finally {
      setIsLoading(false);
    }
  };

  // Reload when company changes
  useEffect(() => {
    if (selectedCompanyId) {
      fetchAccounts(selectedCompanyId);
      if (activeTab === 'journals') {
        fetchJournals(selectedCompanyId);
      }
    }
  }, [selectedCompanyId, activeTab]);

  // Ensure default accounts
  const handleEnsureDefaultAccounts = async () => {
    if (!selectedCompanyId) return;
    setIsLoading(true);
    try {
      await api.post(`/general-ledger/accounts/ensure-defaults/${selectedCompanyId}`);
      setSuccessMessage('Default Chart of Accounts successfully initialized/verified.');
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to seed default accounts.');
    } finally {
      setIsLoading(false);
    }
  };

  // Create custom account
  const handleCreateAccount = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !newAccountCode || !newAccountName) return;
    setIsLoading(true);
    try {
      await api.post('/general-ledger/accounts', {
        companyId: selectedCompanyId,
        accountCode: newAccountCode.trim(),
        accountName: newAccountName.trim(),
        accountType: newAccountType,
        nature: newAccountNature,
        parentAccountId: newAccountParentId || null,
        description: newAccountDescription.trim() || null
      });
      setSuccessMessage(`Account ${newAccountCode} - ${newAccountName} created successfully.`);
      setShowNewAccountModal(false);
      setNewAccountCode('');
      setNewAccountName('');
      setNewAccountDescription('');
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to create account.');
    } finally {
      setIsLoading(false);
    }
  };

  // Live journal totals calculation
  const newJournalTotals = useMemo(() => {
    let debits = 0;
    let credits = 0;
    newJournalLines.forEach(l => {
      debits += Number(l.debitAmount || 0);
      credits += Number(l.creditAmount || 0);
    });
    const diff = Math.abs(debits - credits);
    const isBalanced = debits > 0 && credits > 0 && diff < 0.01;
    return { debits, credits, diff, isBalanced };
  }, [newJournalLines]);

  // Post manual journal entry
  const handlePostJournalEntry = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedCompanyId || !newJournalTotals.isBalanced) return;

    // Filter out empty lines
    const validLines = newJournalLines.filter(l => l.accountId && (l.debitAmount > 0 || l.creditAmount > 0));
    if (validLines.length < 2) {
      setErrorMessage('A balanced journal entry must contain at least 2 valid lines.');
      return;
    }

    setIsLoading(true);
    try {
      const payload = {
        companyId: selectedCompanyId,
        journalDate: newJournalDate,
        referenceNumber: newJournalRef.trim() || null,
        narration: newJournalNarration.trim() || null,
        autoPost: true,
        lines: validLines.map(l => ({
          accountId: l.accountId,
          description: l.description || null,
          debitAmount: Number(l.debitAmount || 0),
          creditAmount: Number(l.creditAmount || 0)
        }))
      };

      const res = await api.post('/general-ledger/journals', payload);
      setSuccessMessage(`Journal entry ${res.data.journalNumber} posted successfully.`);
      setShowNewJournalModal(false);
      setNewJournalRef('');
      setNewJournalNarration('');
      setNewJournalLines([
        { accountId: '', debitAmount: 0, creditAmount: 0, description: '' },
        { accountId: '', debitAmount: 0, creditAmount: 0, description: '' }
      ]);
      await fetchJournals(selectedCompanyId);
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to post journal entry.');
    } finally {
      setIsLoading(false);
    }
  };

  // Reverse journal entry
  const handleReverseJournal = async () => {
    if (!reversingJournal || !reversalReason.trim()) return;
    setIsLoading(true);
    try {
      await api.post(`/general-ledger/journals/${reversingJournal.id}/reverse`, {
        reason: reversalReason.trim()
      });
      setSuccessMessage(`Journal entry ${reversingJournal.journalNumber} reversed successfully.`);
      setReversingJournal(null);
      setReversalReason('');
      await fetchJournals(selectedCompanyId);
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to reverse journal entry.');
    } finally {
      setIsLoading(false);
    }
  };

  // Opening Balances Calculation
  const openingTotals = useMemo(() => {
    let debits = 0;
    let credits = 0;
    Object.values(openingBalances).forEach(b => {
      debits += Number(b.debit || 0);
      credits += Number(b.credit || 0);
    });
    const diff = Math.abs(debits - credits);
    const isBalanced = debits > 0 && credits > 0 && diff < 0.01;
    return { debits, credits, diff, isBalanced };
  }, [openingBalances]);

  // Post opening balances
  const handlePostOpeningBalances = async () => {
    if (!selectedCompanyId) return;
    if (!openingTotals.isBalanced) {
      setErrorMessage(`Opening balances must be balanced! Difference: ₹${openingTotals.diff.toFixed(2)}`);
      return;
    }

    const lines = Object.entries(openingBalances)
      .filter(([_, b]) => (b.debit > 0 || b.credit > 0))
      .map(([accId, b]) => ({
        accountId: accId,
        debitAmount: Number(b.debit || 0),
        creditAmount: Number(b.credit || 0),
        description: 'Opening Balance Entry'
      }));

    if (lines.length < 2) {
      setErrorMessage('At least two non-zero balances are required.');
      return;
    }

    setIsLoading(true);
    try {
      const res = await api.post('/general-ledger/opening-balances', {
        companyId: selectedCompanyId,
        asOfDate: openingDate,
        notes: openingNotes,
        lines: lines
      });

      setSuccessMessage(`Opening balances posted under journal ${res.data.journalNumber}.`);
      setOpeningBalances({});
      await fetchAccounts(selectedCompanyId);
    } catch (err: any) {
      setErrorMessage(err.response?.data?.message || 'Failed to post opening balances.');
    } finally {
      setIsLoading(false);
    }
  };

  // Filtered accounts for COA tab
  const filteredAccounts = useMemo(() => {
    return accounts.filter(a => {
      const matchesSearch =
        a.accountCode.toLowerCase().includes(coaSearch.toLowerCase()) ||
        a.accountName.toLowerCase().includes(coaSearch.toLowerCase());
      const matchesType = coaTypeFilter === 'all' || a.accountType === coaTypeFilter;
      return matchesSearch && matchesType;
    });
  }, [accounts, coaSearch, coaTypeFilter]);

  // Filtered journals for Register tab
  const filteredJournals = useMemo(() => {
    return journals.filter(j => {
      const matchesSearch =
        j.journalNumber.toLowerCase().includes(journalSearch.toLowerCase()) ||
        (j.referenceNumber && j.referenceNumber.toLowerCase().includes(journalSearch.toLowerCase())) ||
        (j.narration && j.narration.toLowerCase().includes(journalSearch.toLowerCase()));
      const matchesStatus =
        journalStatusFilter === 'all' ||
        (journalStatusFilter === 'posted' && j.status === 2) ||
        (journalStatusFilter === 'reversed' && j.status === 3);
      return matchesSearch && matchesStatus;
    });
  }, [journals, journalSearch, journalStatusFilter]);

  // Overall statistics for top cards
  const stats = useMemo(() => {
    let assets = 0;
    let liabilities = 0;
    let equity = 0;
    let income = 0;
    let expenses = 0;

    accounts.forEach(a => {
      if (a.accountType === 1) assets += a.currentBalance;
      else if (a.accountType === 2) liabilities += a.currentBalance;
      else if (a.accountType === 3) equity += a.currentBalance;
      else if (a.accountType === 4) income += a.currentBalance;
      else if (a.accountType === 5) expenses += a.currentBalance;
    });

    return { assets, liabilities, equity, income, expenses };
  }, [accounts]);

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Top Banner & Company Selector */}
      <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-center space-x-3">
          <div className="p-3 bg-indigo-50 border border-indigo-100 rounded-lg text-indigo-600">
            <BookOpen className="w-6 h-6" />
          </div>
          <div>
            <h1 className="text-xl font-bold text-slate-900">General Ledger & Double-Entry Accounting</h1>
            <p className="text-xs text-slate-500">
              Company-isolated Chart of Accounts, balanced journal registers, and automated subledger posting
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
            className="px-3 py-2 bg-slate-50 border border-slate-300 rounded-lg text-sm font-medium text-slate-800 focus:outline-none focus:ring-2 focus:ring-indigo-500"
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
                if (activeTab === 'journals') fetchJournals(selectedCompanyId);
              }
            }}
            disabled={isLoading}
            className="p-2 text-slate-600 hover:text-indigo-600 hover:bg-slate-100 rounded-lg border border-slate-200 transition-colors"
            title="Refresh Data"
          >
            <RefreshCw className={`w-4 h-4 ${isLoading ? 'animate-spin' : ''}`} />
          </button>
        </div>
      </div>

      {/* Alert Messages */}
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
      <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3">
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <span className="text-xs font-medium text-slate-500 uppercase tracking-wider">Total Assets</span>
          <div className="text-lg font-bold text-slate-900 mt-1">₹{stats.assets.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
          <div className="text-[11px] text-emerald-600 mt-0.5 font-medium">Cash, Bank, AR, Stock</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <span className="text-xs font-medium text-slate-500 uppercase tracking-wider">Total Liabilities</span>
          <div className="text-lg font-bold text-slate-900 mt-1">₹{stats.liabilities.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
          <div className="text-[11px] text-amber-600 mt-0.5 font-medium">AP, Taxes, Dues</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <span className="text-xs font-medium text-slate-500 uppercase tracking-wider">Equity</span>
          <div className="text-lg font-bold text-slate-900 mt-1">₹{stats.equity.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
          <div className="text-[11px] text-indigo-600 mt-0.5 font-medium">Capital, Retained Earnings</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <span className="text-xs font-medium text-slate-500 uppercase tracking-wider">Revenue</span>
          <div className="text-lg font-bold text-slate-900 mt-1">₹{stats.income.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
          <div className="text-[11px] text-emerald-600 mt-0.5 font-medium">Billed Sales & Incomes</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
          <span className="text-xs font-medium text-slate-500 uppercase tracking-wider">Expenses</span>
          <div className="text-lg font-bold text-slate-900 mt-1">₹{stats.expenses.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</div>
          <div className="text-[11px] text-rose-600 mt-0.5 font-medium">COGS & Operating Costs</div>
        </div>
      </div>

      {/* Tabs Header */}
      <div className="border-b border-slate-200 flex space-x-6">
        <button
          onClick={() => setActiveTab('coa')}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'coa'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Layers className="w-4 h-4" />
          <span>Chart of Accounts</span>
          <span className="ml-1 px-2 py-0.5 text-xs bg-slate-100 text-slate-600 rounded-full font-medium">
            {accounts.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('journals')}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'journals'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <FileText className="w-4 h-4" />
          <span>Journal Register</span>
          <span className="ml-1 px-2 py-0.5 text-xs bg-slate-100 text-slate-600 rounded-full font-medium">
            {journals.length}
          </span>
        </button>

        <button
          onClick={() => setActiveTab('ledger')}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'ledger'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <BookOpen className="w-4 h-4" />
          <span>General Ledger Report</span>
        </button>

        <button
          onClick={() => setActiveTab('opening')}
          className={`pb-3 font-semibold text-sm flex items-center space-x-2 border-b-2 transition-colors ${
            activeTab === 'opening'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <ArrowRightLeft className="w-4 h-4" />
          <span>Opening Balances</span>
        </button>
      </div>

      {/* TAB 1: CHART OF ACCOUNTS */}
      {activeTab === 'coa' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div className="flex items-center space-x-3 flex-1 max-w-md">
              <div className="relative flex-1">
                <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                <input
                  type="text"
                  placeholder="Search code or account name..."
                  value={coaSearch}
                  onChange={(e) => setCoaSearch(e.target.value)}
                  className="w-full pl-9 pr-3 py-1.5 text-sm bg-white border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
              <select
                value={coaTypeFilter}
                onChange={(e) => setCoaTypeFilter(e.target.value === 'all' ? 'all' : Number(e.target.value))}
                className="px-3 py-1.5 text-sm bg-white border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500 font-medium text-slate-700"
              >
                <option value="all">All Types</option>
                <option value="1">1. Assets</option>
                <option value="2">2. Liabilities</option>
                <option value="3">3. Equity</option>
                <option value="4">4. Income</option>
                <option value="5">5. Expenses</option>
              </select>
            </div>

            <div className="flex items-center space-x-2">
              <button
                onClick={handleEnsureDefaultAccounts}
                className="px-3 py-1.5 text-xs font-semibold text-indigo-700 bg-indigo-50 border border-indigo-200 rounded-lg hover:bg-indigo-100 flex items-center space-x-1.5 transition-colors"
              >
                <ShieldCheck className="w-3.5 h-3.5" />
                <span>Verify / Seed Default COA</span>
              </button>
              <button
                onClick={() => setShowNewAccountModal(true)}
                className="px-3 py-1.5 text-xs font-semibold text-white bg-indigo-600 hover:bg-indigo-700 rounded-lg flex items-center space-x-1.5 transition-colors shadow-sm"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>New Account</span>
              </button>
            </div>
          </div>

          {/* Accounts Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase tracking-wider">
                <tr>
                  <th className="py-3 px-4">Account Code</th>
                  <th className="py-3 px-4">Account Name</th>
                  <th className="py-3 px-4">Type</th>
                  <th className="py-3 px-4">Nature</th>
                  <th className="py-3 px-4">System Role</th>
                  <th className="py-3 px-4 text-right">Current Balance</th>
                  <th className="py-3 px-4 text-center">Status</th>
                  <th className="py-3 px-4 text-center">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {filteredAccounts.length === 0 ? (
                  <tr>
                    <td colSpan={8} className="py-8 text-center text-slate-400">
                      No accounts found. Click "Verify / Seed Default COA" to initialize standard Indian retail accounts.
                    </td>
                  </tr>
                ) : (
                  filteredAccounts.map(acc => (
                    <tr key={acc.id} className="hover:bg-slate-50/70 transition-colors">
                      <td className="py-3 px-4 font-mono font-bold text-slate-800">{acc.accountCode}</td>
                      <td className="py-3 px-4 font-medium text-slate-900">
                        {acc.accountName}
                        {acc.description && (
                          <span className="block text-[11px] text-slate-400 font-normal">{acc.description}</span>
                        )}
                      </td>
                      <td className="py-3 px-4">
                        <span className={`inline-flex px-2 py-0.5 rounded text-xs font-medium ${
                          acc.accountType === 1 ? 'bg-blue-50 text-blue-700' :
                          acc.accountType === 2 ? 'bg-amber-50 text-amber-700' :
                          acc.accountType === 3 ? 'bg-purple-50 text-purple-700' :
                          acc.accountType === 4 ? 'bg-emerald-50 text-emerald-700' :
                          'bg-rose-50 text-rose-700'
                        }`}>
                          {acc.accountTypeName}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-xs font-semibold text-slate-600">
                        {acc.natureName}
                      </td>
                      <td className="py-3 px-4 text-xs text-slate-500 font-mono">
                        {acc.systemRoleName !== 'None' ? (
                          <span className="px-2 py-0.5 bg-slate-100 rounded text-slate-700 font-sans font-medium text-[11px]">
                            {acc.systemRoleName}
                          </span>
                        ) : '—'}
                      </td>
                      <td className="py-3 px-4 text-right font-mono font-bold text-slate-900">
                        ₹{acc.currentBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-center">
                        <span className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                          acc.isActive ? 'bg-emerald-100 text-emerald-800' : 'bg-slate-100 text-slate-600'
                        }`}>
                          {acc.isActive ? 'Active' : 'Archived'}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-center">
                        <button
                          onClick={() => {
                            setSelectedLedgerAccountId(acc.id);
                            setActiveTab('ledger');
                            fetchAccountLedger(selectedCompanyId, acc.id);
                          }}
                          className="text-xs text-indigo-600 hover:text-indigo-800 font-semibold"
                        >
                          View Ledger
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

      {/* TAB 2: JOURNAL REGISTER */}
      {activeTab === 'journals' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div className="flex items-center space-x-3 flex-1 max-w-md">
              <div className="relative flex-1">
                <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                <input
                  type="text"
                  placeholder="Search journal #, ref or narration..."
                  value={journalSearch}
                  onChange={(e) => setJournalSearch(e.target.value)}
                  className="w-full pl-9 pr-3 py-1.5 text-sm bg-white border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
              <select
                value={journalStatusFilter}
                onChange={(e) => setJournalStatusFilter(e.target.value)}
                className="px-3 py-1.5 text-sm bg-white border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500 font-medium text-slate-700"
              >
                <option value="all">All Status</option>
                <option value="posted">Posted Only</option>
                <option value="reversed">Reversed Only</option>
              </select>
            </div>

            <button
              onClick={() => setShowNewJournalModal(true)}
              className="px-3 py-1.5 text-xs font-semibold text-white bg-indigo-600 hover:bg-indigo-700 rounded-lg flex items-center space-x-1.5 transition-colors shadow-sm self-start sm:self-auto"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>New Journal Entry</span>
            </button>
          </div>

          {/* Journals Register Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase tracking-wider">
                <tr>
                  <th className="py-3 px-4 w-10"></th>
                  <th className="py-3 px-4">Journal #</th>
                  <th className="py-3 px-4">Date</th>
                  <th className="py-3 px-4">Source Module</th>
                  <th className="py-3 px-4">Reference / Memo</th>
                  <th className="py-3 px-4 text-right">Debit</th>
                  <th className="py-3 px-4 text-right">Credit</th>
                  <th className="py-3 px-4 text-center">Status</th>
                  <th className="py-3 px-4 text-center">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {filteredJournals.length === 0 ? (
                  <tr>
                    <td colSpan={9} className="py-8 text-center text-slate-400">
                      No journal entries found. Sales, purchases, payments, and opening balances will appear here automatically.
                    </td>
                  </tr>
                ) : (
                  filteredJournals.map(j => {
                    const isExpanded = expandedJournalId === j.id;
                    return (
                      <React.Fragment key={j.id}>
                        <tr className="hover:bg-slate-50/70 transition-colors">
                          <td className="py-3 px-2 text-center">
                            <button
                              onClick={() => setExpandedJournalId(isExpanded ? null : j.id)}
                              className="text-slate-400 hover:text-slate-600"
                            >
                              {isExpanded ? <ChevronDown className="w-4 h-4" /> : <ChevronRight className="w-4 h-4" />}
                            </button>
                          </td>
                          <td className="py-3 px-4 font-mono font-bold text-slate-900">{j.journalNumber}</td>
                          <td className="py-3 px-4 text-slate-600 whitespace-nowrap">
                            {new Date(j.journalDate).toLocaleDateString('en-IN')}
                          </td>
                          <td className="py-3 px-4">
                            <span className="px-2 py-0.5 bg-slate-100 rounded text-xs font-medium text-slate-700">
                              {j.sourceModuleName}
                            </span>
                            {j.sourceDocumentNumber && (
                              <span className="block text-[11px] font-mono text-slate-500">{j.sourceDocumentNumber}</span>
                            )}
                          </td>
                          <td className="py-3 px-4 text-slate-700 text-xs">
                            {j.narration || j.referenceNumber || '—'}
                          </td>
                          <td className="py-3 px-4 text-right font-mono font-bold text-slate-900">
                            ₹{j.totalDebit.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                          </td>
                          <td className="py-3 px-4 text-right font-mono font-bold text-slate-900">
                            ₹{j.totalCredit.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                          </td>
                          <td className="py-3 px-4 text-center">
                            <span className={`inline-flex px-2 py-0.5 rounded-full text-[10px] font-bold ${
                              j.status === 2 ? 'bg-emerald-100 text-emerald-800' :
                              j.status === 3 ? 'bg-rose-100 text-rose-800' :
                              'bg-amber-100 text-amber-800'
                            }`}>
                              {j.statusName}
                            </span>
                          </td>
                          <td className="py-3 px-4 text-center">
                            {j.status === 2 ? (
                              <button
                                onClick={() => {
                                  setReversingJournal(j);
                                  setReversalReason('');
                                }}
                                className="text-xs font-semibold text-rose-600 hover:text-rose-800"
                              >
                                Reverse
                              </button>
                            ) : (
                              <span className="text-xs text-slate-400">—</span>
                            )}
                          </td>
                        </tr>

                        {/* Expanded Journal Lines Detail */}
                        {isExpanded && (
                          <tr className="bg-slate-50/90">
                            <td colSpan={9} className="p-4">
                              <div className="bg-white rounded-lg border border-slate-200 overflow-hidden shadow-inner p-3">
                                <h4 className="text-xs font-bold text-slate-700 uppercase tracking-wider mb-2">
                                  Journal Lines Breakdown — {j.journalNumber}
                                </h4>
                                <table className="w-full text-xs">
                                  <thead className="bg-slate-100 text-slate-600 font-semibold border-b border-slate-200">
                                    <tr>
                                      <th className="py-2 px-3 text-left">Account Code & Name</th>
                                      <th className="py-2 px-3 text-left">Line Memo</th>
                                      <th className="py-2 px-3 text-right">Debit (₹)</th>
                                      <th className="py-2 px-3 text-right">Credit (₹)</th>
                                    </tr>
                                  </thead>
                                  <tbody className="divide-y divide-slate-100">
                                    {j.lines.map((l, idx) => (
                                      <tr key={idx} className="hover:bg-slate-50">
                                        <td className="py-2 px-3 font-medium text-slate-900">
                                          <span className="font-mono font-bold text-indigo-700 mr-2">{l.accountCode}</span>
                                          {l.accountName}
                                        </td>
                                        <td className="py-2 px-3 text-slate-600">{l.description || '—'}</td>
                                        <td className="py-2 px-3 text-right font-mono font-semibold text-slate-800">
                                          {l.debitAmount > 0 ? `₹${l.debitAmount.toFixed(2)}` : '—'}
                                        </td>
                                        <td className="py-2 px-3 text-right font-mono font-semibold text-slate-800">
                                          {l.creditAmount > 0 ? `₹${l.creditAmount.toFixed(2)}` : '—'}
                                        </td>
                                      </tr>
                                    ))}
                                  </tbody>
                                  <tfoot className="bg-slate-100 font-bold border-t border-slate-200">
                                    <tr>
                                      <td colSpan={2} className="py-2 px-3 text-right uppercase">Total:</td>
                                      <td className="py-2 px-3 text-right font-mono text-slate-900">
                                        ₹{j.totalDebit.toFixed(2)}
                                      </td>
                                      <td className="py-2 px-3 text-right font-mono text-slate-900">
                                        ₹{j.totalCredit.toFixed(2)}
                                      </td>
                                    </tr>
                                  </tfoot>
                                </table>
                              </div>
                            </td>
                          </tr>
                        )}
                      </React.Fragment>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 3: GENERAL LEDGER REPORT */}
      {activeTab === 'ledger' && (
        <div className="space-y-4">
          {/* Account and Date Filter Bar */}
          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm flex flex-col md:flex-row items-center gap-4">
            <div className="flex-1 w-full">
              <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Select Account</label>
              <select
                value={selectedLedgerAccountId}
                onChange={(e) => {
                  setSelectedLedgerAccountId(e.target.value);
                  fetchAccountLedger(selectedCompanyId, e.target.value);
                }}
                className="w-full px-3 py-2 text-sm bg-slate-50 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500 font-medium"
              >
                <option value="">-- Choose Account --</option>
                {accounts.map(a => (
                  <option key={a.id} value={a.id}>
                    {a.accountCode} - {a.accountName} ({a.accountTypeName})
                  </option>
                ))}
              </select>
            </div>

            <div className="w-full md:w-44">
              <label className="block text-xs font-bold text-slate-600 uppercase mb-1">From Date</label>
              <input
                type="date"
                value={ledgerFromDate}
                onChange={(e) => setLedgerFromDate(e.target.value)}
                className="w-full px-3 py-2 text-sm bg-slate-50 border border-slate-300 rounded-lg"
              />
            </div>

            <div className="w-full md:w-44">
              <label className="block text-xs font-bold text-slate-600 uppercase mb-1">To Date</label>
              <input
                type="date"
                value={ledgerToDate}
                onChange={(e) => setLedgerToDate(e.target.value)}
                className="w-full px-3 py-2 text-sm bg-slate-50 border border-slate-300 rounded-lg"
              />
            </div>

            <div className="self-end">
              <button
                onClick={() => fetchAccountLedger(selectedCompanyId, selectedLedgerAccountId)}
                disabled={!selectedLedgerAccountId || isLoading}
                className="px-4 py-2 bg-indigo-600 text-white rounded-lg text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 transition-colors shadow-sm"
              >
                Generate Statement
              </button>
            </div>
          </div>

          {/* Statement View */}
          {ledgerReport && (
            <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden space-y-4 p-5">
              <div className="border-b border-slate-200 pb-4 flex flex-col md:flex-row md:items-center justify-between gap-2">
                <div>
                  <h2 className="text-lg font-bold text-slate-900">
                    <span className="font-mono text-indigo-600 mr-2">{ledgerReport.accountCode}</span>
                    {ledgerReport.accountName}
                  </h2>
                  <p className="text-xs text-slate-500">
                    Type: <span className="font-semibold text-slate-700">{ledgerReport.accountTypeName}</span> |
                    Normal Nature: <span className="font-semibold text-slate-700">{ledgerReport.normalNatureName}</span>
                  </p>
                </div>
                <div className="text-right">
                  <div className="text-xs text-slate-500 uppercase tracking-wider">Opening Balance</div>
                  <div className="text-base font-mono font-bold text-slate-900">
                    ₹{ledgerReport.openingBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                  </div>
                </div>
              </div>

              {/* Transactions Table */}
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase">
                    <tr>
                      <th className="py-2.5 px-3">Date</th>
                      <th className="py-2.5 px-3">Journal #</th>
                      <th className="py-2.5 px-3">Source</th>
                      <th className="py-2.5 px-3">Particulars / Memo</th>
                      <th className="py-2.5 px-3 text-right">Debit (₹)</th>
                      <th className="py-2.5 px-3 text-right">Credit (₹)</th>
                      <th className="py-2.5 px-3 text-right">Running Balance (₹)</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 text-xs">
                    {ledgerReport.entries.length === 0 ? (
                      <tr>
                        <td colSpan={7} className="py-6 text-center text-slate-400">
                          No transactions found for this account in the selected period.
                        </td>
                      </tr>
                    ) : (
                      ledgerReport.entries.map((e, idx) => (
                        <tr key={idx} className="hover:bg-slate-50/60">
                          <td className="py-2 px-3 whitespace-nowrap">{new Date(e.journalDate).toLocaleDateString('en-IN')}</td>
                          <td className="py-2 px-3 font-mono font-bold text-indigo-700">{e.journalNumber}</td>
                          <td className="py-2 px-3 text-slate-600">{e.sourceModuleName}</td>
                          <td className="py-2 px-3 text-slate-700">{e.narration || e.lineDescription || '—'}</td>
                          <td className="py-2 px-3 text-right font-mono font-medium text-slate-900">
                            {e.debitAmount > 0 ? e.debitAmount.toFixed(2) : '—'}
                          </td>
                          <td className="py-2 px-3 text-right font-mono font-medium text-slate-900">
                            {e.creditAmount > 0 ? e.creditAmount.toFixed(2) : '—'}
                          </td>
                          <td className="py-2 px-3 text-right font-mono font-bold text-slate-900">
                            {e.runningBalance.toFixed(2)}
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                  <tfoot className="bg-slate-100 font-bold border-t border-slate-300 text-xs">
                    <tr>
                      <td colSpan={4} className="py-2.5 px-3 text-right uppercase">Period Totals:</td>
                      <td className="py-2.5 px-3 text-right font-mono text-slate-900">
                        ₹{ledgerReport.totalDebits.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono text-slate-900">
                        ₹{ledgerReport.totalCredits.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono text-indigo-900 font-bold">
                        Closing: ₹{ledgerReport.closingBalance.toFixed(2)}
                      </td>
                    </tr>
                  </tfoot>
                </table>
              </div>
            </div>
          )}
        </div>
      )}

      {/* TAB 4: OPENING BALANCES */}
      {activeTab === 'opening' && (
        <div className="space-y-4">
          <div className="bg-amber-50 border border-amber-200 rounded-xl p-4 flex items-start space-x-3 text-amber-900 text-sm">
            <Info className="w-5 h-5 flex-shrink-0 text-amber-600 mt-0.5" />
            <div>
              <h4 className="font-bold">Opening Balances Initialization Invariant</h4>
              <p className="text-xs text-amber-800 mt-0.5">
                Total debits entered across all asset, liability, and equity accounts must strictly match total credits.
                Once confirmed and posted, opening balances create an auditable OpeningBalance journal entry.
              </p>
            </div>
          </div>

          <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-5 space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Opening Balance Date</label>
                <input
                  type="date"
                  value={openingDate}
                  onChange={(e) => setOpeningDate(e.target.value)}
                  className="w-full px-3 py-2 text-sm bg-slate-50 border border-slate-300 rounded-lg"
                />
              </div>
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Opening Batch Notes</label>
                <input
                  type="text"
                  value={openingNotes}
                  onChange={(e) => setOpeningNotes(e.target.value)}
                  placeholder="e.g. FY 2026-27 Opening Balance Migration"
                  className="w-full px-3 py-2 text-sm bg-slate-50 border border-slate-300 rounded-lg"
                />
              </div>
            </div>

            {/* Balances Entry Table */}
            <div className="border border-slate-200 rounded-lg overflow-hidden max-h-96 overflow-y-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 border-b border-slate-200 text-xs font-semibold text-slate-600 uppercase sticky top-0">
                  <tr>
                    <th className="py-2.5 px-3">Account Code & Name</th>
                    <th className="py-2.5 px-3">Type</th>
                    <th className="py-2.5 px-3">Normal Nature</th>
                    <th className="py-2.5 px-3 text-right w-40">Debit (₹)</th>
                    <th className="py-2.5 px-3 text-right w-40">Credit (₹)</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 text-xs">
                  {accounts.map(acc => {
                    const row = openingBalances[acc.id] || { debit: 0, credit: 0 };
                    return (
                      <tr key={acc.id} className="hover:bg-slate-50">
                        <td className="py-2 px-3 font-medium text-slate-900">
                          <span className="font-mono font-bold text-indigo-700 mr-2">{acc.accountCode}</span>
                          {acc.accountName}
                        </td>
                        <td className="py-2 px-3 text-slate-600">{acc.accountTypeName}</td>
                        <td className="py-2 px-3 font-semibold text-slate-600">{acc.natureName}</td>
                        <td className="py-2 px-3 text-right">
                          <input
                            type="number"
                            min="0"
                            step="0.01"
                            value={row.debit || ''}
                            onChange={(e) => {
                              const val = parseFloat(e.target.value) || 0;
                              setOpeningBalances(prev => ({
                                ...prev,
                                [acc.id]: { debit: val, credit: val > 0 ? 0 : (prev[acc.id]?.credit || 0) }
                              }));
                            }}
                            placeholder="0.00"
                            className="w-full text-right px-2 py-1 border border-slate-300 rounded font-mono text-xs focus:ring-1 focus:ring-indigo-500"
                          />
                        </td>
                        <td className="py-2 px-3 text-right">
                          <input
                            type="number"
                            min="0"
                            step="0.01"
                            value={row.credit || ''}
                            onChange={(e) => {
                              const val = parseFloat(e.target.value) || 0;
                              setOpeningBalances(prev => ({
                                ...prev,
                                [acc.id]: { credit: val, debit: val > 0 ? 0 : (prev[acc.id]?.debit || 0) }
                              }));
                            }}
                            placeholder="0.00"
                            className="w-full text-right px-2 py-1 border border-slate-300 rounded font-mono text-xs focus:ring-1 focus:ring-indigo-500"
                          />
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            {/* Invariant Footer */}
            <div className="bg-slate-50 p-4 rounded-lg border border-slate-200 flex flex-col sm:flex-row items-center justify-between gap-4">
              <div className="flex items-center space-x-6">
                <div>
                  <span className="text-xs text-slate-500 uppercase font-bold">Total Debits</span>
                  <div className="text-base font-mono font-bold text-slate-900">
                    ₹{openingTotals.debits.toFixed(2)}
                  </div>
                </div>
                <div>
                  <span className="text-xs text-slate-500 uppercase font-bold">Total Credits</span>
                  <div className="text-base font-mono font-bold text-slate-900">
                    ₹{openingTotals.credits.toFixed(2)}
                  </div>
                </div>
                <div>
                  <span className="text-xs text-slate-500 uppercase font-bold">Difference</span>
                  <div className={`text-base font-mono font-bold ${openingTotals.diff < 0.01 ? 'text-emerald-600' : 'text-rose-600'}`}>
                    ₹{openingTotals.diff.toFixed(2)}
                  </div>
                </div>
              </div>

              <button
                onClick={handlePostOpeningBalances}
                disabled={!openingTotals.isBalanced || isLoading}
                className="px-5 py-2.5 bg-indigo-600 text-white rounded-lg text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 transition-colors shadow-sm"
              >
                Post Opening Balances
              </button>
            </div>
          </div>
        </div>
      )}

      {/* MODAL: NEW JOURNAL ENTRY */}
      {showNewJournalModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-3xl w-full p-6 space-y-4 max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between border-b border-slate-200 pb-3">
              <h3 className="text-base font-bold text-slate-900">Create Manual Journal Entry</h3>
              <button onClick={() => setShowNewJournalModal(false)} className="text-slate-400 hover:text-slate-600">
                <XCircle className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handlePostJournalEntry} className="space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Journal Date</label>
                  <input
                    type="date"
                    required
                    value={newJournalDate}
                    onChange={(e) => setNewJournalDate(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reference Number</label>
                  <input
                    type="text"
                    value={newJournalRef}
                    onChange={(e) => setNewJournalRef(e.target.value)}
                    placeholder="e.g. JV-2026-001 or Cheque Ref"
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Narration / Description</label>
                <textarea
                  rows={2}
                  value={newJournalNarration}
                  onChange={(e) => setNewJournalNarration(e.target.value)}
                  placeholder="Explain transaction details..."
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              {/* Journal Lines Table */}
              <div className="border border-slate-200 rounded-lg overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase font-semibold">
                    <tr>
                      <th className="py-2 px-3">Account</th>
                      <th className="py-2 px-3">Line Memo</th>
                      <th className="py-2 px-3 text-right w-28">Debit (₹)</th>
                      <th className="py-2 px-3 text-right w-28">Credit (₹)</th>
                      <th className="py-2 px-2 w-10 text-center"></th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {newJournalLines.map((line, idx) => (
                      <tr key={idx} className="hover:bg-slate-50/60">
                        <td className="py-2 px-3">
                          <select
                            required
                            value={line.accountId}
                            onChange={(e) => {
                              const val = e.target.value;
                              setNewJournalLines(prev => prev.map((l, i) => i === idx ? { ...l, accountId: val } : l));
                            }}
                            className="w-full px-2 py-1 border border-slate-300 rounded text-xs"
                          >
                            <option value="">-- Select Account --</option>
                            {accounts.map(a => (
                              <option key={a.id} value={a.id}>
                                {a.accountCode} - {a.accountName}
                              </option>
                            ))}
                          </select>
                        </td>
                        <td className="py-2 px-3">
                          <input
                            type="text"
                            value={line.description || ''}
                            onChange={(e) => {
                              const val = e.target.value;
                              setNewJournalLines(prev => prev.map((l, i) => i === idx ? { ...l, description: val } : l));
                            }}
                            placeholder="Optional memo"
                            className="w-full px-2 py-1 border border-slate-300 rounded text-xs"
                          />
                        </td>
                        <td className="py-2 px-3 text-right">
                          <input
                            type="number"
                            min="0"
                            step="0.01"
                            value={line.debitAmount || ''}
                            onChange={(e) => {
                              const val = parseFloat(e.target.value) || 0;
                              setNewJournalLines(prev => prev.map((l, i) => i === idx ? {
                                ...l,
                                debitAmount: val,
                                creditAmount: val > 0 ? 0 : l.creditAmount
                              } : l));
                            }}
                            placeholder="0.00"
                            className="w-full text-right px-2 py-1 border border-slate-300 rounded font-mono text-xs"
                          />
                        </td>
                        <td className="py-2 px-3 text-right">
                          <input
                            type="number"
                            min="0"
                            step="0.01"
                            value={line.creditAmount || ''}
                            onChange={(e) => {
                              const val = parseFloat(e.target.value) || 0;
                              setNewJournalLines(prev => prev.map((l, i) => i === idx ? {
                                ...l,
                                creditAmount: val,
                                debitAmount: val > 0 ? 0 : l.debitAmount
                              } : l));
                            }}
                            placeholder="0.00"
                            className="w-full text-right px-2 py-1 border border-slate-300 rounded font-mono text-xs"
                          />
                        </td>
                        <td className="py-2 px-2 text-center">
                          {newJournalLines.length > 2 && (
                            <button
                              type="button"
                              onClick={() => setNewJournalLines(prev => prev.filter((_, i) => i !== idx))}
                              className="text-rose-500 hover:text-rose-700"
                            >
                              <XCircle className="w-4 h-4" />
                            </button>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="flex items-center justify-between">
                <button
                  type="button"
                  onClick={() => setNewJournalLines(prev => [
                    ...prev,
                    { accountId: '', debitAmount: 0, creditAmount: 0, description: '' }
                  ])}
                  className="px-3 py-1.5 text-xs font-semibold text-indigo-600 bg-indigo-50 border border-indigo-200 rounded hover:bg-indigo-100 flex items-center space-x-1"
                >
                  <Plus className="w-3.5 h-3.5" />
                  <span>Add Line</span>
                </button>

                <div className="text-right space-x-4 text-xs font-semibold">
                  <span>Debits: <strong className="font-mono text-slate-900">₹{newJournalTotals.debits.toFixed(2)}</strong></span>
                  <span>Credits: <strong className="font-mono text-slate-900">₹{newJournalTotals.credits.toFixed(2)}</strong></span>
                  <span className={newJournalTotals.isBalanced ? 'text-emerald-600' : 'text-rose-600'}>
                    Diff: <strong className="font-mono">₹{newJournalTotals.diff.toFixed(2)}</strong>
                  </span>
                </div>
              </div>

              <div className="flex items-center justify-end space-x-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowNewJournalModal(false)}
                  className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={!newJournalTotals.isBalanced || isLoading}
                  className="px-5 py-2 bg-indigo-600 text-white rounded-lg text-sm font-semibold hover:bg-indigo-700 disabled:opacity-50 shadow-sm"
                >
                  Post Journal Entry
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: REVERSE ENTRY */}
      {reversingJournal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-900">
              Reverse Journal Entry {reversingJournal.journalNumber}
            </h3>
            <p className="text-xs text-slate-500">
              An offsetting reversal journal entry will be posted, swapping all debits and credits and marking this entry reversed.
            </p>

            <div>
              <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Reason for Reversal</label>
              <textarea
                rows={3}
                required
                value={reversalReason}
                onChange={(e) => setReversalReason(e.target.value)}
                placeholder="State why this journal entry is being reversed..."
                className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
              />
            </div>

            <div className="flex items-center justify-end space-x-3 pt-2">
              <button
                type="button"
                onClick={() => setReversingJournal(null)}
                className="px-4 py-2 text-sm text-slate-600 hover:text-slate-800"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleReverseJournal}
                disabled={!reversalReason.trim() || isLoading}
                className="px-4 py-2 bg-rose-600 text-white rounded-lg text-sm font-semibold hover:bg-rose-700 disabled:opacity-50"
              >
                Confirm Reversal
              </button>
            </div>
          </div>
        </div>
      )}

      {/* MODAL: NEW CUSTOM ACCOUNT */}
      {showNewAccountModal && (
        <div className="fixed inset-0 bg-slate-900/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl border border-slate-200 max-w-md w-full p-6 space-y-4">
            <div className="flex items-center justify-between border-b border-slate-200 pb-3">
              <h3 className="text-base font-bold text-slate-900">Create Sub-Account</h3>
              <button onClick={() => setShowNewAccountModal(false)} className="text-slate-400 hover:text-slate-600">
                <XCircle className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleCreateAccount} className="space-y-4">
              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Code</label>
                <input
                  type="text"
                  required
                  value={newAccountCode}
                  onChange={(e) => setNewAccountCode(e.target.value)}
                  placeholder="e.g. 1010-01 or 5010"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg font-mono"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Name</label>
                <input
                  type="text"
                  required
                  value={newAccountName}
                  onChange={(e) => setNewAccountName(e.target.value)}
                  placeholder="e.g. ICICI Bank Current Account"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Account Type</label>
                  <select
                    value={newAccountType}
                    onChange={(e) => {
                      const t = Number(e.target.value);
                      setNewAccountType(t);
                      // Default nature: Assets & Expenses = Debit(1), Liabilities, Equity & Income = Credit(2)
                      if (t === 1 || t === 5) setNewAccountNature(1);
                      else setNewAccountNature(2);
                    }}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    <option value={1}>1. Asset</option>
                    <option value={2}>2. Liability</option>
                    <option value={3}>3. Equity</option>
                    <option value={4}>4. Income</option>
                    <option value={5}>5. Expense</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Normal Nature</label>
                  <select
                    value={newAccountNature}
                    onChange={(e) => setNewAccountNature(Number(e.target.value))}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  >
                    <option value={1}>Debit</option>
                    <option value={2}>Credit</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Parent Account (Optional)</label>
                <select
                  value={newAccountParentId}
                  onChange={(e) => setNewAccountParentId(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                >
                  <option value="">-- No Parent (Top Level) --</option>
                  {accounts.map(a => (
                    <option key={a.id} value={a.id}>
                      {a.accountCode} - {a.accountName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-bold text-slate-600 uppercase mb-1">Description</label>
                <input
                  type="text"
                  value={newAccountDescription}
                  onChange={(e) => setNewAccountDescription(e.target.value)}
                  placeholder="Optional details"
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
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
                  className="px-5 py-2 bg-indigo-600 text-white rounded-lg text-sm font-semibold hover:bg-indigo-700 shadow-sm"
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

export default GeneralLedgerPage;

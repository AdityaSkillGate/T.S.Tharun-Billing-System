import React, { useEffect, useState, useCallback } from 'react';
import api from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { useFeatures } from '../../context/FeatureConfigContext';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  FileText,
  Plus,
  Search,
  Printer,
  Edit3,
  Send,
  CheckCircle2,
  XCircle,
  Clock,
  ArrowRightCircle,
  Eye,
  Trash2,
  X,
  ShieldCheck,
  AlertTriangle,
  UserPlus,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
} from 'lucide-react';
import {
  CustomerRecord,
  getGstinBillingWarning,
  getVerificationBadgeStyle,
} from '../../utils/gstin';
import {
  CreateOrUpdateEstimateRequest,
  DraftLineInput,
  ESTIMATE_STATUS,
  EstimateDto,
  EstimatePagedResponseDto,
  computeEstimateDraftPreview,
  formatDateShort,
  formatInr,
  getEstimateStatusBadge,
} from '../../utils/estimates';
import EstimatePrintModal from '../../components/EstimatePrintModal';
import EstimateConversionModal from '../../components/EstimateConversionModal';
import { A4InvoiceModal, SaleInvoice } from '../../components/A4InvoiceModal';
import CustomerFormModal from '../../components/CustomerFormModal';
import QuantityStepper from '../../components/QuantityStepper';

interface ProductLookupRow {
  variantId: string;
  productId: string;
  productName?: string;
  name?: string;
  variantName: string;
  sku: string;
  hsnCode?: string;
  unitName?: string;
  unitSymbol?: string;
  sellingPrice: number;
  taxRatePercentage: number;
}

const DEFAULT_TERMS =
  '1. This is an Estimate / Price Quotation only and is NOT a Tax Invoice.\n' +
  '2. Rates are valid until the expiry date shown above.\n' +
  '3. Stock availability and delivery schedule are confirmed upon conversion to Tax Invoice.';

export const EstimatesPage: React.FC<{ onNavigateToReports?: () => void }> = ({
  onNavigateToReports,
}) => {
  const { user, selectedBranchId, selectedBranch } = useAuth();
  const { hasFeature } = useFeatures();
  const [data, setData] = useState<EstimatePagedResponseDto | null>(null);
  const estimateTable = useTableSort(data?.items || []);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Filters
  const [branchFilter, setBranchFilter] = useState<string>(selectedBranchId || '');
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [search, setSearch] = useState<string>('');
  const [financialYear, setFinancialYear] = useState<string>('');
  const [fromDate, setFromDate] = useState<string>('');
  const [toDate, setToDate] = useState<string>('');
  const [sortBy, setSortBy] = useState<string>('EstimateDate');
  const [sortDir, setSortDir] = useState<string>('desc');
  const [page, setPage] = useState<number>(1);
  const pageSize = 15;

  // Modals
  const [printEstimate, setPrintEstimate] = useState<EstimateDto | null>(null);
  const [convertEstimate, setConvertEstimate] = useState<EstimateDto | null>(null);
  const [detailEstimate, setDetailEstimate] = useState<EstimateDto | null>(null);
  const [convertedInvoiceModal, setConvertedInvoiceModal] = useState<SaleInvoice | null>(null);

  // Builder Modal State
  const [builderOpen, setBuilderOpen] = useState(false);
  const [editingEstimateId, setEditingEstimateId] = useState<string | null>(null);
  const [savingDraft, setSavingDraft] = useState(false);
  const [builderError, setBuilderError] = useState<string | null>(null);

  const [formBranchId, setFormBranchId] = useState<string>(selectedBranchId || '');
  const [formCustomerId, setFormCustomerId] = useState<string | null>(null);
  const [formCustomerRecord, setFormCustomerRecord] = useState<CustomerRecord | null>(null);
  const [formCustomerName, setFormCustomerName] = useState<string>('Walk-in Customer');
  const [formCustomerLegalName, setFormCustomerLegalName] = useState<string>('');
  const [formCustomerTradeName, setFormCustomerTradeName] = useState<string>('');
  const [formCustomerPhone, setFormCustomerPhone] = useState<string>('');
  const [formCustomerGstin, setFormCustomerGstin] = useState<string>('');
  const [formCustomerBillingAddr, setFormCustomerBillingAddr] = useState<string>('');
  const [formCustomerDeliveryAddr, setFormCustomerDeliveryAddr] = useState<string>('');
  const [formCustomerState, setFormCustomerState] = useState<string>('Tamil Nadu');
  const [formEstimateDate, setFormEstimateDate] = useState<string>(() => new Date().toISOString().slice(0, 10));
  const [formValidUntil, setFormValidUntil] = useState<string>(() => {
    const d = new Date();
    d.setDate(d.getDate() + 15);
    return d.toISOString().slice(0, 10);
  });
  const [formTaxMode, setFormTaxMode] = useState<number>(1);
  const [formReference, setFormReference] = useState<string>('');
  const [formOverallDiscPct, setFormOverallDiscPct] = useState<number>(0);
  const [formOtherCharges, setFormOtherCharges] = useState<number>(0);
  const [formOtherChargesDesc, setFormOtherChargesDesc] = useState<string>('');
  const [formTerms, setFormTerms] = useState<string>(DEFAULT_TERMS);
  const [formNotes, setFormNotes] = useState<string>('');
  const [formItems, setFormItems] = useState<DraftLineInput[]>([]);

  // Lookups inside builder
  const [customerSearch, setCustomerSearch] = useState('');
  const [customerResults, setCustomerResults] = useState<CustomerRecord[]>([]);
  const [showNewCustomerModal, setShowNewCustomerModal] = useState(false);
  const [productSearch, setProductSearch] = useState('');
  const [productResults, setProductResults] = useState<ProductLookupRow[]>([]);

  useEffect(() => {
    if (selectedBranchId && !branchFilter) {
      setBranchFilter(selectedBranchId);
    }
    if (selectedBranchId && !formBranchId) {
      setFormBranchId(selectedBranchId);
    }
  }, [selectedBranchId]);

  const fetchEstimates = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await api.get<EstimatePagedResponseDto>('/estimates', {
        params: {
          branchId: branchFilter || undefined,
          status: statusFilter ? Number(statusFilter) : undefined,
          search: search.trim() || undefined,
          financialYear: financialYear || undefined,
          fromDate: fromDate ? new Date(fromDate).toISOString() : undefined,
          toDate: toDate ? new Date(`${toDate}T23:59:59`).toISOString() : undefined,
          page,
          pageSize,
          sortBy,
          sortDir,
        },
      });
      setData(res.data);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to load estimates.');
    } finally {
      setLoading(false);
    }
  }, [branchFilter, statusFilter, search, financialYear, fromDate, toDate, page, sortBy, sortDir]);

  useEffect(() => {
    fetchEstimates();
  }, [fetchEstimates]);

  // Customer search inside builder
  useEffect(() => {
    if (!builderOpen || customerSearch.trim().length < 2) {
      setCustomerResults([]);
      return;
    }
    const timer = setTimeout(async () => {
      try {
        const res = await api.get<CustomerRecord[]>('/customers', {
          params: { search: customerSearch.trim() },
        });
        setCustomerResults(res.data || []);
      } catch {
        setCustomerResults([]);
      }
    }, 200);
    return () => clearTimeout(timer);
  }, [customerSearch, builderOpen]);

  // Product search inside builder
  useEffect(() => {
    const activeBranch = formBranchId || selectedBranchId;
    if (!builderOpen || !activeBranch || productSearch.trim().length < 2) {
      setProductResults([]);
      return;
    }
    const timer = setTimeout(async () => {
      try {
        const res = await api.get<ProductLookupRow[]>('/products/lookup', {
          params: { search: productSearch.trim(), branchId: activeBranch },
        });
        setProductResults(res.data || []);
      } catch {
        setProductResults([]);
      }
    }, 200);
    return () => clearTimeout(timer);
  }, [productSearch, formBranchId, selectedBranchId, builderOpen]);

  const applyCustomer = (c: CustomerRecord) => {
    setFormCustomerId(c.id);
    setFormCustomerRecord(c);
    setFormCustomerName(c.name);
    setFormCustomerLegalName(c.legalName || '');
    setFormCustomerTradeName(c.tradeName || '');
    setFormCustomerPhone(c.phone || '');
    setFormCustomerGstin(c.gstin || '');
    const billing = c.billingAddress || c.registeredAddress || c.address || '';
    setFormCustomerBillingAddr(billing);
    setFormCustomerDeliveryAddr(c.deliveryAddress?.trim() ? c.deliveryAddress : billing);
    setFormCustomerState(c.state || 'Tamil Nadu');
    setCustomerSearch('');
    setCustomerResults([]);
  };

  const openNewBuilder = () => {
    setEditingEstimateId(null);
    setBuilderError(null);
    setFormBranchId(branchFilter || selectedBranchId || user?.branches?.[0]?.branchId || '');
    setFormCustomerId(null);
    setFormCustomerRecord(null);
    setFormCustomerName('Walk-in Customer');
    setFormCustomerLegalName('');
    setFormCustomerTradeName('');
    setFormCustomerPhone('');
    setFormCustomerGstin('');
    setFormCustomerBillingAddr('');
    setFormCustomerDeliveryAddr('');
    setFormCustomerState('Tamil Nadu');
    setFormEstimateDate(new Date().toISOString().slice(0, 10));
    const v = new Date();
    v.setDate(v.getDate() + 15);
    setFormValidUntil(v.toISOString().slice(0, 10));
    setFormTaxMode(1);
    setFormReference('');
    setFormOverallDiscPct(0);
    setFormOtherCharges(0);
    setFormOtherChargesDesc('');
    setFormTerms(DEFAULT_TERMS);
    setFormNotes('');
    setFormItems([]);
    setBuilderOpen(true);
  };

  const openEditBuilder = (est: EstimateDto) => {
    setEditingEstimateId(est.id);
    setBuilderError(null);
    setFormBranchId(est.branchId);
    setFormCustomerId(est.customerId || null);
    setFormCustomerRecord(null);
    setFormCustomerName(est.customerName);
    setFormCustomerLegalName(est.customerLegalName || '');
    setFormCustomerTradeName(est.customerTradeName || '');
    setFormCustomerPhone(est.customerPhone || '');
    setFormCustomerGstin(est.customerGstin || '');
    setFormCustomerBillingAddr(est.customerBillingAddress || '');
    setFormCustomerDeliveryAddr(est.customerDeliveryAddress || '');
    setFormCustomerState(est.customerState || 'Tamil Nadu');
    setFormEstimateDate(est.estimateDate.slice(0, 10));
    setFormValidUntil(est.validUntil.slice(0, 10));
    setFormTaxMode(est.taxMode || 1);
    setFormReference(est.referenceNumber || '');
    setFormOverallDiscPct(est.overallDiscountPercentage || 0);
    setFormOtherCharges(est.otherCharges || 0);
    setFormOtherChargesDesc(est.otherChargesDescription || '');
    setFormTerms(est.termsAndConditions || DEFAULT_TERMS);
    setFormNotes(est.customerNotes || '');
    setFormItems(
      est.items.map((i) => ({
        productVariantId: i.productVariantId,
        productName: i.productName,
        variantName: i.variantName,
        sku: i.sku,
        hsnCode: i.hsnCode,
        unitName: i.unitName,
        description: i.description || '',
        quantity: i.quantity,
        unitPrice: i.unitPrice,
        discountPercentage: i.discountPercentage,
        taxRatePercentage: i.taxRatePercentage,
      }))
    );
    setBuilderOpen(true);
  };

  const addProductLine = (p: ProductLookupRow) => {
    setFormItems((prev) => {
      const idx = prev.findIndex((x) => x.productVariantId === p.variantId);
      if (idx >= 0) {
        const next = [...prev];
        next[idx] = { ...next[idx], quantity: Number((next[idx].quantity + 1).toFixed(2)) };
        return next;
      }
      return [
        ...prev,
        {
          productVariantId: p.variantId,
          productName: p.productName || p.name || 'Item',
          variantName: p.variantName,
          sku: p.sku,
          hsnCode: p.hsnCode,
          unitName: p.unitSymbol || p.unitName || 'PCS',
          quantity: 1,
          unitPrice: p.sellingPrice,
          discountPercentage: 0,
          taxRatePercentage: p.taxRatePercentage ?? 18,
        },
      ];
    });
    setProductSearch('');
    setProductResults([]);
  };

  const handleSaveEstimate = async (andMarkSent: boolean) => {
    if (!formBranchId) {
      setBuilderError('Please select a branch.');
      return;
    }
    if (formItems.length === 0) {
      setBuilderError('Add at least one product line to save the estimate.');
      return;
    }
    setSavingDraft(true);
    setBuilderError(null);
    try {
      const payload: CreateOrUpdateEstimateRequest = {
        branchId: formBranchId,
        customerId: formCustomerId,
        estimateDate: new Date(`${formEstimateDate}T10:00:00Z`).toISOString(),
        validUntil: new Date(`${formValidUntil}T23:59:59Z`).toISOString(),
        taxMode: formTaxMode,
        customerName: formCustomerName.trim() || 'Walk-in Customer',
        customerLegalName: formCustomerLegalName.trim() || null,
        customerTradeName: formCustomerTradeName.trim() || null,
        customerPhone: formCustomerPhone.trim() || null,
        customerGstin: formCustomerGstin.trim().toUpperCase() || null,
        customerBillingAddress: formCustomerBillingAddr.trim() || null,
        customerDeliveryAddress: formCustomerDeliveryAddr.trim() || formCustomerBillingAddr.trim() || null,
        customerState: formCustomerState.trim() || null,
        referenceNumber: formReference.trim() || null,
        termsAndConditions: formTerms.trim() || null,
        customerNotes: formNotes.trim() || null,
        overallDiscountPercentage: Number(formOverallDiscPct || 0),
        overallDiscountAmount: 0,
        otherCharges: Number(formOtherCharges || 0),
        otherChargesDescription: formOtherChargesDesc.trim() || null,
        items: formItems.map((i) => ({
          productVariantId: i.productVariantId,
          description: i.description?.trim() || null,
          quantity: Number(i.quantity),
          unitPrice: Number(i.unitPrice),
          discountPercentage: Number(i.discountPercentage || 0),
          discountAmount: 0,
        })),
      };

      const saved = editingEstimateId
        ? await api.put<EstimateDto>(`/estimates/${editingEstimateId}`, payload)
        : await api.post<EstimateDto>('/estimates', payload);

      if (andMarkSent) {
        await api.post(`/estimates/${saved.data.id}/send`, { reasonOrNotes: 'Marked sent from Estimate Builder' });
      }
      setBuilderOpen(false);
      await fetchEstimates();
    } catch (err: any) {
      setBuilderError(err?.response?.data?.message || 'Failed to save estimate.');
    } finally {
      setSavingDraft(false);
    }
  };

  const runLifecycleAction = async (
    est: EstimateDto,
    action: 'send' | 'accept' | 'reject' | 'expire'
  ) => {
    let reasonOrNotes: string | undefined;
    if (action === 'reject') {
      const promptVal = window.prompt(`Enter rejection reason for ${est.estimateNumber}:`, 'Customer declined quote');
      if (promptVal === null) return;
      reasonOrNotes = promptVal;
    }
    try {
      await api.post(`/estimates/${est.id}/${action}`, { reasonOrNotes });
      await fetchEstimates();
      if (detailEstimate?.id === est.id) {
        const refreshed = await api.get<EstimateDto>(`/estimates/${est.id}`);
        setDetailEstimate(refreshed.data);
      }
    } catch (err: any) {
      setError(err?.response?.data?.message || `Failed to ${action} estimate.`);
    }
  };

  const openConvertedInvoice = async (saleId: string) => {
    try {
      const res = await api.get<SaleInvoice>(`/sales/${saleId}`);
      setConvertedInvoiceModal(res.data);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Unable to load converted Tax Invoice.');
    }
  };

  const activeBranchObj = user?.branches?.find((b) => b.branchId === formBranchId) || selectedBranch;
  const isInterStatePreview = Boolean(
    formCustomerState &&
      formCustomerState.trim().toLowerCase() !== 'tamil nadu' &&
      formCustomerState.trim().toLowerCase() !== 'tn'
  );
  const draftCalc = computeEstimateDraftPreview({
    items: formItems,
    overallDiscountPercentage: formOverallDiscPct,
    otherCharges: formOtherCharges,
    taxMode: formTaxMode,
    isInterState: isInterStatePreview,
    isTaxInclusive: true,
  });

  const customerWarning = getGstinBillingWarning(formCustomerRecord);
  const summary = data?.summary;
  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <div className="p-6 max-w-[1600px] mx-auto space-y-6">
      {/* Header Banner */}
      <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4 bg-white p-5 rounded-2xl border border-slate-200 shadow-sm">
        <div className="flex items-start space-x-3">
          <div className="p-3 rounded-xl bg-amber-100 text-amber-800 shrink-0">
            <FileText className="w-6 h-6" />
          </div>
          <div>
            <div className="flex items-center space-x-2">
              <h1 className="text-xl font-black text-slate-900">Estimates & Quotations</h1>
              <span className="px-2 py-0.5 text-[10px] font-bold uppercase rounded-full bg-amber-100 text-amber-800 border border-amber-200">
                Non-Posting Pipeline
              </span>
            </div>
            <p className="text-xs text-slate-600 mt-0.5">
              Prepare B2B & retail quotations across branches without deducting stock, affecting Customer Khata, or posting to GSTR-1 until converted.
            </p>
          </div>
        </div>
        <div className="flex items-center space-x-2.5 shrink-0">
          {onNavigateToReports && (
            <button
              onClick={onNavigateToReports}
              className="px-3.5 py-2 rounded-xl border border-slate-300 bg-white hover:bg-slate-50 text-slate-700 text-xs font-bold transition"
            >
              View 7 Estimate Reports
            </button>
          )}
          <button
            onClick={openNewBuilder}
            className="px-4 py-2.5 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-bold flex items-center space-x-2 shadow-sm transition"
          >
            <Plus className="w-4 h-4" />
            <span>New Estimate / Quote</span>
          </button>
        </div>
      </div>

      {/* Distinct KPI Pipeline Cards */}
      <div className="grid grid-cols-2 md:grid-cols-6 gap-3">
        <div className="bg-white p-4 rounded-xl border border-slate-200">
          <div className="text-[11px] font-bold text-slate-500 uppercase">Total Quotes</div>
          <div className="text-2xl font-black text-slate-900 mt-1">{summary?.totalEstimates ?? 0}</div>
          <div className="text-[11px] text-slate-500 mt-0.5">Pipeline: {formatInr(summary?.totalEstimateValue)}</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-slate-200">
          <div className="text-[11px] font-bold text-slate-500 uppercase">Drafts</div>
          <div className="text-2xl font-black text-slate-700 mt-1">{summary?.draftCount ?? 0}</div>
          <div className="text-[11px] text-slate-400 mt-0.5">Editable</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-sky-200 bg-sky-50/30">
          <div className="text-[11px] font-bold text-sky-700 uppercase">Sent / Follow-Up</div>
          <div className="text-2xl font-black text-sky-900 mt-1">{summary?.sentCount ?? 0}</div>
          <div className="text-[11px] text-sky-600 mt-0.5">Awaiting confirmation</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-emerald-200 bg-emerald-50/30">
          <div className="text-[11px] font-bold text-emerald-700 uppercase">Accepted</div>
          <div className="text-2xl font-black text-emerald-900 mt-1">{summary?.acceptedCount ?? 0}</div>
          <div className="text-[11px] text-emerald-600 mt-0.5">Ready for billing</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-amber-200 bg-amber-50/30">
          <div className="text-[11px] font-bold text-amber-700 uppercase">Rejected / Expired</div>
          <div className="text-2xl font-black text-amber-900 mt-1">
            {(summary?.rejectedCount ?? 0) + (summary?.expiredCount ?? 0)}
          </div>
          <div className="text-[11px] text-amber-600 mt-0.5">Closed without sale</div>
        </div>
        <div className="bg-white p-4 rounded-xl border border-indigo-200 bg-indigo-50/40">
          <div className="text-[11px] font-bold text-indigo-700 uppercase">Converted to Sales</div>
          <div className="text-2xl font-black text-indigo-900 mt-1">{summary?.convertedCount ?? 0}</div>
          <div className="text-[11px] text-indigo-700 font-semibold mt-0.5">
            Value: {formatInr(summary?.convertedEstimateValue)}
          </div>
        </div>
      </div>

      {/* Filters Bar */}
      <div className="bg-white p-4 rounded-2xl border border-slate-200 shadow-sm grid grid-cols-1 md:grid-cols-12 gap-3 items-end">
        <div className="md:col-span-3">
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Search</label>
          <div className="relative">
            <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5" />
            <input
              type="text"
              value={search}
              onChange={(e) => {
                setPage(1);
                setSearch(e.target.value);
              }}
              placeholder="Estimate #, customer, GSTIN..."
              className="w-full pl-8 pr-3 py-2 text-xs border border-slate-300 rounded-lg focus:ring-2 focus:ring-indigo-500 outline-none"
            />
          </div>
        </div>

        <div className="md:col-span-2">
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Branch</label>
          <select
            value={branchFilter}
            onChange={(e) => {
              setPage(1);
              setBranchFilter(e.target.value);
            }}
            className="w-full px-2.5 py-2 text-xs border border-slate-300 rounded-lg bg-white"
          >
            <option value="">All Authorized Branches</option>
            {user?.branches?.map((b) => (
              <option key={b.branchId} value={b.branchId}>
                {b.branchCode} — {b.companyName}
              </option>
            ))}
          </select>
        </div>

        <div className="md:col-span-2">
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Status</label>
          <select
            value={statusFilter}
            onChange={(e) => {
              setPage(1);
              setStatusFilter(e.target.value);
            }}
            className="w-full px-2.5 py-2 text-xs border border-slate-300 rounded-lg bg-white"
          >
            <option value="">All Statuses</option>
            <option value="1">Draft</option>
            <option value="2">Sent</option>
            <option value="3">Accepted</option>
            <option value="4">Rejected</option>
            <option value="5">Expired</option>
            <option value="6">Converted to Invoice</option>
          </select>
        </div>

        <div className="md:col-span-1">
          <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">FY</label>
          <select
            value={financialYear}
            onChange={(e) => {
              setPage(1);
              setFinancialYear(e.target.value);
            }}
            className="w-full px-2 py-2 text-xs border border-slate-300 rounded-lg bg-white"
          >
            <option value="">All FY</option>
            <option value="2026-27">2026-27</option>
            <option value="2025-26">2025-26</option>
          </select>
        </div>

        <div className="md:col-span-2 grid grid-cols-2 gap-1.5">
          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">From</label>
            <input
              type="date"
              value={fromDate}
              onChange={(e) => {
                setPage(1);
                setFromDate(e.target.value);
              }}
              className="w-full px-2 py-2 text-[11px] border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">To</label>
            <input
              type="date"
              value={toDate}
              onChange={(e) => {
                setPage(1);
                setToDate(e.target.value);
              }}
              className="w-full px-2 py-2 text-[11px] border border-slate-300 rounded-lg"
            />
          </div>
        </div>

        <div className="md:col-span-2 grid grid-cols-2 gap-1.5">
          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Sort By</label>
            <select
              value={sortBy}
              onChange={(e) => setSortBy(e.target.value)}
              className="w-full px-2 py-2 text-xs border border-slate-300 rounded-lg bg-white"
            >
              <option value="EstimateDate">Date</option>
              <option value="GrandTotal">Amount</option>
              <option value="ValidUntil">Valid Until</option>
              <option value="EstimateNumber">Estimate #</option>
            </select>
          </div>
          <div>
            <label className="block text-[10px] font-bold uppercase text-slate-500 mb-1">Order</label>
            <select
              value={sortDir}
              onChange={(e) => setSortDir(e.target.value)}
              className="w-full px-2 py-2 text-xs border border-slate-300 rounded-lg bg-white"
            >
              <option value="desc">Desc</option>
              <option value="asc">Asc</option>
            </select>
          </div>
        </div>
      </div>

      {error && (
        <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-semibold">
          {error}
        </div>
      )}

      {/* Estimates Table */}
      <div className="bg-white rounded-2xl border border-slate-200 shadow-sm overflow-hidden">
        <TableToolbar
          sort={estimateTable.sort}
          filterText={estimateTable.filterText}
          onFilterTextChange={estimateTable.setFilterText}
          placeholder="Quick filter estimates..."
          totalCount={data?.items?.length || 0}
          filteredCount={estimateTable.processedRows.length}
          hasExtraFilters={Boolean(search || statusFilter || fromDate || toDate || financialYear)}
          extraClear={() => {
            setSearch('');
            setStatusFilter('');
            setFromDate('');
            setToDate('');
            setFinancialYear('');
            setPage(1);
          }}
          onClear={estimateTable.clearSortAndFilter}
        />
        <div className="overflow-x-auto">
          <table className="w-full text-xs">
            <thead className="bg-slate-50 border-b border-slate-200 text-slate-600 uppercase text-[10px]">
              <tr>
                <SortableTh label="Estimate # & Date" sortKey="estimateNumber" sort={estimateTable.sort} onSort={estimateTable.toggleSort} className="py-3 px-4" />
                <SortableTh label="Company / Branch" sortKey="branchName" sort={estimateTable.sort} onSort={estimateTable.toggleSort} className="py-3 px-4" />
                <SortableTh label="Customer" sortKey="customerName" sort={estimateTable.sort} onSort={estimateTable.toggleSort} className="py-3 px-4" />
                <SortableTh label="Valid Until" sortKey="validUntil" sort={estimateTable.sort} onSort={estimateTable.toggleSort} className="py-3 px-4" />
                <SortableTh label="Tax / Quoted Total" sortKey="grandTotal" sort={estimateTable.sort} onSort={estimateTable.toggleSort} align="right" className="py-3 px-4" />
                <SortableTh label="Status" sortKey="status" sort={estimateTable.sort} onSort={estimateTable.toggleSort} align="center" className="py-3 px-4" />
                <th className="py-3 px-4 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {loading ? (
                <tr>
                  <td colSpan={7} className="py-12 text-center text-slate-400">
                    Loading estimates...
                  </td>
                </tr>
              ) : estimateTable.processedRows.length === 0 ? (
                <tr>
                  <td colSpan={7} className="py-12 text-center text-slate-400">
                    No estimates match the current filters.
                  </td>
                </tr>
              ) : (
                estimateTable.processedRows.map((est) => {
                  const badge = getEstimateStatusBadge(est.status, est.isExpired);
                  const canEdit = est.status === ESTIMATE_STATUS.Draft && hasFeature('estimate.edit');
                  const canSend = est.status === ESTIMATE_STATUS.Draft;
                  const canAcceptOrReject = est.status === ESTIMATE_STATUS.Draft || est.status === ESTIMATE_STATUS.Sent;
                  const canExpire =
                    est.status === ESTIMATE_STATUS.Draft ||
                    est.status === ESTIMATE_STATUS.Sent ||
                    est.status === ESTIMATE_STATUS.Accepted;
                  const canConvert = est.status === ESTIMATE_STATUS.Accepted && hasFeature('estimate.convert');
                  const canDelete = est.status !== ESTIMATE_STATUS.Converted && !est.convertedSaleId && hasFeature('estimate.delete');

                  return (
                    <tr key={est.id} className="hover:bg-slate-50/80 transition-colors">
                      <td className="py-3 px-4">
                        <div className="font-mono font-bold text-slate-900">{est.estimateNumber}</div>
                        <div className="text-[11px] text-slate-500">{formatDateShort(est.estimateDate)}</div>
                      </td>
                      <td className="py-3 px-4">
                        <div className="font-semibold text-slate-800">{est.branchCode || est.branchName}</div>
                        <div className="text-[10px] text-slate-500">{est.companyTradeName || est.companyLegalName}</div>
                      </td>
                      <td className="py-3 px-4">
                        <div className="font-semibold text-slate-900">{est.customerName}</div>
                        <div className="text-[10px] text-slate-500 flex items-center space-x-2">
                          {est.customerPhone && <span>{est.customerPhone}</span>}
                          {est.customerGstin && <span className="font-mono">{est.customerGstin}</span>}
                        </div>
                      </td>
                      <td className="py-3 px-4">
                        <div className={`font-semibold ${est.isExpired ? 'text-rose-700' : 'text-slate-700'}`}>
                          {formatDateShort(est.validUntil)}
                        </div>
                      </td>
                      <td className="py-3 px-4 text-right">
                        <div className="font-black text-slate-900">{formatInr(est.grandTotal)}</div>
                        <div className="text-[10px] text-slate-500">
                          GST: {formatInr(est.totalTaxAmount)} · {est.items.length} items
                        </div>
                      </td>
                      <td className="py-3 px-4 text-center">
                        <span className={`inline-flex px-2.5 py-0.5 rounded-full text-[10px] font-bold border ${badge.className}`}>
                          {badge.label}
                        </span>
                        {est.convertedInvoiceNumber && (
                          <button
                            onClick={() => est.convertedSaleId && openConvertedInvoice(est.convertedSaleId)}
                            className="mt-1 flex items-center justify-center mx-auto space-x-1 text-[10px] font-mono font-bold text-indigo-700 hover:underline"
                          >
                            <span>{est.convertedInvoiceNumber}</span>
                            <ExternalLink className="w-2.5 h-2.5" />
                          </button>
                        )}
                      </td>
                      <td className="py-3 px-4">
                        <div className="flex items-center justify-end space-x-1">
                          <button
                            onClick={() => setDetailEstimate(est)}
                            title="View Details & History"
                            className="p-1.5 rounded-lg text-slate-600 hover:bg-slate-100"
                          >
                            <Eye className="w-4 h-4" />
                          </button>
                          <button
                            onClick={() => setPrintEstimate(est)}
                            title="Print / Download A4 Quotation"
                            className="p-1.5 rounded-lg text-indigo-600 hover:bg-indigo-50"
                          >
                            <Printer className="w-4 h-4" />
                          </button>
                          {canEdit && (
                            <button
                              onClick={() => openEditBuilder(est)}
                              title="Edit Draft"
                              className="p-1.5 rounded-lg text-amber-700 hover:bg-amber-50"
                            >
                              <Edit3 className="w-4 h-4" />
                            </button>
                          )}
                          {canSend && (
                            <button
                              onClick={() => runLifecycleAction(est, 'send')}
                              title="Mark Sent"
                              className="p-1.5 rounded-lg text-sky-700 hover:bg-sky-50"
                            >
                              <Send className="w-4 h-4" />
                            </button>
                          )}
                          {canAcceptOrReject && (
                            <>
                              <button
                                onClick={() => runLifecycleAction(est, 'accept')}
                                title="Accept Quotation"
                                className="p-1.5 rounded-lg text-emerald-700 hover:bg-emerald-50"
                              >
                                <CheckCircle2 className="w-4 h-4" />
                              </button>
                              <button
                                onClick={() => runLifecycleAction(est, 'reject')}
                                title="Reject Quotation"
                                className="p-1.5 rounded-lg text-rose-700 hover:bg-rose-50"
                              >
                                <XCircle className="w-4 h-4" />
                              </button>
                            </>
                          )}
                          {canExpire && (
                            <button
                              onClick={() => runLifecycleAction(est, 'expire')}
                              title="Mark Expired"
                              className="p-1.5 rounded-lg text-slate-500 hover:bg-slate-100"
                            >
                              <Clock className="w-4 h-4" />
                            </button>
                          )}
                          {canConvert && (
                            <button
                              onClick={() => setConvertEstimate(est)}
                              title="Convert to Tax Invoice"
                              className="px-2.5 py-1 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-[11px] font-bold flex items-center space-x-1 shadow-sm"
                            >
                              <ArrowRightCircle className="w-3.5 h-3.5" />
                              <span>Convert</span>
                            </button>
                          )}
                          {canDelete && (
                            <button
                              onClick={async () => {
                                if (
                                  !window.confirm(
                                    `Delete estimate ${est.estimateNumber}?\n\nEstimates do not deduct store stock. Once deleted, it will not appear anywhere in the system.`
                                  )
                                ) {
                                  return;
                                }
                                try {
                                  await api.delete(`/estimates/${est.id}`);
                                  fetchEstimates();
                                } catch (err: any) {
                                  alert(err.response?.data?.message || 'Failed to delete estimate.');
                                }
                              }}
                              title="Delete Estimate / Quotation"
                              className="p-1.5 rounded-lg text-rose-600 hover:bg-rose-50 cursor-pointer"
                            >
                              <Trash2 className="w-4 h-4" />
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        {data && data.totalCount > 0 && (
          <div className="px-4 py-3 bg-slate-50 border-t border-slate-200 flex items-center justify-between text-xs text-slate-600">
            <div>
              Showing page <span className="font-bold">{page}</span> of <span className="font-bold">{totalPages}</span> ({data.totalCount} total)
            </div>
            <div className="flex items-center space-x-1">
              <button
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                disabled={page <= 1}
                className="p-1.5 rounded border border-slate-300 bg-white disabled:opacity-40"
              >
                <ChevronLeft className="w-4 h-4" />
              </button>
              <button
                onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                disabled={page >= totalPages}
                className="p-1.5 rounded border border-slate-300 bg-white disabled:opacity-40"
              >
                <ChevronRight className="w-4 h-4" />
              </button>
            </div>
          </div>
        )}
      </div>

      {/* Builder Modal (Create / Edit Draft) */}
      {builderOpen && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-slate-900/75 backdrop-blur-sm p-4 overflow-y-auto">
          <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-6xl max-h-[94vh] flex flex-col overflow-hidden">
            <div className="px-6 py-4 bg-slate-900 text-white flex items-center justify-between shrink-0">
              <div>
                <h2 className="text-base font-bold">
                  {editingEstimateId ? 'Edit Draft Estimate' : 'Create Customer Estimate / Quotation'}
                </h2>
                <p className="text-xs text-slate-300">
                  Stock, Customer AR, and GST Registers remain completely unaffected until converted.
                </p>
              </div>
              <button onClick={() => setBuilderOpen(false)} className="p-1.5 rounded-lg text-slate-400 hover:text-white">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto p-6 space-y-5">
              {builderError && (
                <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-semibold">
                  {builderError}
                </div>
              )}

              {/* Header Meta + Customer Search */}
              <div className="grid grid-cols-1 md:grid-cols-12 gap-4">
                <div className="md:col-span-4 space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200">
                  <div>
                    <label className="block text-[11px] font-bold text-slate-700 mb-1">Issuing Branch & Legal Entity</label>
                    <select
                      value={formBranchId}
                      onChange={(e) => setFormBranchId(e.target.value)}
                      disabled={Boolean(editingEstimateId)}
                      className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg bg-white font-semibold"
                    >
                      {user?.branches?.map((b) => (
                        <option key={b.branchId} value={b.branchId}>
                          {b.branchCode} — {b.companyName} ({b.companyGstin})
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="grid grid-cols-2 gap-2">
                    <div>
                      <label className="block text-[11px] font-bold text-slate-700 mb-1">Estimate Date</label>
                      <input
                        type="date"
                        value={formEstimateDate}
                        onChange={(e) => setFormEstimateDate(e.target.value)}
                        className="w-full px-2.5 py-2 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-bold text-slate-700 mb-1">Valid Until</label>
                      <input
                        type="date"
                        value={formValidUntil}
                        onChange={(e) => setFormValidUntil(e.target.value)}
                        className="w-full px-2.5 py-2 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-2">
                    <div>
                      <label className="block text-[11px] font-bold text-slate-700 mb-1">Tax Mode</label>
                      <select
                        value={formTaxMode}
                        onChange={(e) => setFormTaxMode(Number(e.target.value))}
                        className="w-full px-2.5 py-2 text-xs border border-slate-300 rounded-lg bg-white"
                      >
                        <option value={1}>GST Quotation</option>
                        <option value={2}>Non-GST Estimate</option>
                      </select>
                    </div>
                    <div>
                      <label className="block text-[11px] font-bold text-slate-700 mb-1">Enquiry / Ref #</label>
                      <input
                        type="text"
                        value={formReference}
                        onChange={(e) => setFormReference(e.target.value)}
                        placeholder="PO / Site Ref"
                        className="w-full px-2.5 py-2 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                  </div>
                </div>

                {/* Customer Details Card */}
                <div className="md:col-span-8 bg-slate-50 p-4 rounded-xl border border-slate-200 space-y-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="relative flex-1 min-w-[240px]">
                      <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5" />
                      <input
                        type="text"
                        value={customerSearch}
                        onChange={(e) => setCustomerSearch(e.target.value)}
                        placeholder="Search existing customer by name, phone, or GSTIN..."
                        className="w-full pl-8 pr-3 py-2 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                      {customerResults.length > 0 && (
                        <div className="absolute z-20 left-0 right-0 mt-1 bg-white border border-slate-300 rounded-xl shadow-lg max-h-56 overflow-y-auto divide-y divide-slate-100">
                          {customerResults.map((c) => {
                            const st = getVerificationBadgeStyle(c.verificationStatus);
                            return (
                              <button
                                key={c.id}
                                type="button"
                                onClick={() => applyCustomer(c)}
                                className="w-full text-left px-3 py-2 hover:bg-indigo-50 flex items-center justify-between text-xs"
                              >
                                <div>
                                  <div className="font-bold text-slate-900">{c.name}</div>
                                  <div className="text-[10px] text-slate-500">
                                    {c.phone} {c.gstin ? `· ${c.gstin}` : ''}
                                  </div>
                                </div>
                                {c.gstin && (
                                  <span className={`px-2 py-0.5 rounded border text-[10px] font-bold ${st.badgeClass}`}>
                                    {st.label}
                                  </span>
                                )}
                              </button>
                            );
                          })}
                        </div>
                      )}
                    </div>
                    <button
                      type="button"
                      onClick={() => setShowNewCustomerModal(true)}
                      className="px-3 py-2 rounded-lg bg-white border border-indigo-300 text-indigo-700 hover:bg-indigo-50 text-xs font-bold flex items-center space-x-1.5"
                    >
                      <UserPlus className="w-3.5 h-3.5" />
                      <span>New / Verify GSTIN</span>
                    </button>
                  </div>

                  {customerWarning && (
                    <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-300 text-amber-900 text-[11px] font-medium flex items-center space-x-2">
                      <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0" />
                      <span>{customerWarning}</span>
                    </div>
                  )}

                  <div className="grid grid-cols-1 md:grid-cols-3 gap-2.5">
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Customer Name *</label>
                      <input
                        type="text"
                        value={formCustomerName}
                        onChange={(e) => setFormCustomerName(e.target.value)}
                        className="w-full px-2.5 py-1.5 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Phone</label>
                      <input
                        type="text"
                        value={formCustomerPhone}
                        onChange={(e) => setFormCustomerPhone(e.target.value)}
                        className="w-full px-2.5 py-1.5 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Customer GSTIN</label>
                      <input
                        type="text"
                        value={formCustomerGstin}
                        onChange={(e) => setFormCustomerGstin(e.target.value.toUpperCase())}
                        maxLength={15}
                        placeholder="Optional 15-char GSTIN"
                        className="w-full px-2.5 py-1.5 text-xs font-mono border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">State (CGST vs IGST)</label>
                      <input
                        type="text"
                        value={formCustomerState}
                        onChange={(e) => setFormCustomerState(e.target.value)}
                        className="w-full px-2.5 py-1.5 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Billing Address</label>
                      <input
                        type="text"
                        value={formCustomerBillingAddr}
                        onChange={(e) => setFormCustomerBillingAddr(e.target.value)}
                        className="w-full px-2.5 py-1.5 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Delivery / Site Address</label>
                      <input
                        type="text"
                        value={formCustomerDeliveryAddr}
                        onChange={(e) => setFormCustomerDeliveryAddr(e.target.value)}
                        className="w-full px-2.5 py-1.5 text-xs border border-slate-300 rounded-lg bg-white"
                      />
                    </div>
                  </div>
                </div>
              </div>

              {/* Add Product Search */}
              <div className="relative">
                <Search className="w-4 h-4 text-indigo-500 absolute left-3.5 top-3" />
                <input
                  type="text"
                  value={productSearch}
                  onChange={(e) => setProductSearch(e.target.value)}
                  placeholder="Search product by SKU, barcode, or paint/chemical name to add line..."
                  className="w-full pl-10 pr-4 py-2.5 text-xs border-2 border-indigo-200 focus:border-indigo-500 rounded-xl outline-none"
                />
                {productResults.length > 0 && (
                  <div className="absolute z-20 left-0 right-0 mt-1 bg-white border border-slate-300 rounded-xl shadow-xl max-h-60 overflow-y-auto divide-y divide-slate-100">
                    {productResults.map((p) => (
                      <button
                        key={p.variantId}
                        type="button"
                        onClick={() => addProductLine(p)}
                        className="w-full text-left px-4 py-2.5 hover:bg-indigo-50 flex items-center justify-between text-xs"
                      >
                        <div>
                          <div className="font-bold text-slate-900">
                            {p.productName || p.name} — {p.variantName}
                          </div>
                          <div className="text-[10px] text-slate-500">
                            SKU: {p.sku} · HSN: {p.hsnCode || '3208'} · GST: {p.taxRatePercentage}%
                          </div>
                        </div>
                        <div className="font-black text-indigo-700">{formatInr(p.sellingPrice)}</div>
                      </button>
                    ))}
                  </div>
                )}
              </div>

              {/* Line Items Table */}
              <div className="border border-slate-200 rounded-xl overflow-hidden">
                <table className="w-full text-xs">
                  <thead className="bg-slate-100 text-slate-600 uppercase text-[10px]">
                    <tr>
                      <th className="py-2.5 px-3 text-left">Item & Line Notes</th>
                      <th className="py-2.5 px-2 text-center w-20">HSN</th>
                      <th className="py-2.5 px-2 text-center w-28">Qty</th>
                      <th className="py-2.5 px-2 text-right w-28">Quoted Rate (₹)</th>
                      <th className="py-2.5 px-2 text-right w-20">Disc %</th>
                      <th className="py-2.5 px-2 text-right w-16">GST %</th>
                      <th className="py-2.5 px-3 text-right w-28">Line Est.</th>
                      <th className="py-2.5 px-2 w-10"></th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {formItems.length === 0 ? (
                      <tr>
                        <td colSpan={8} className="py-8 text-center text-slate-400">
                          Search and add products above to populate this quotation.
                        </td>
                      </tr>
                    ) : (
                      formItems.map((line, idx) => {
                        const gross = line.quantity * line.unitPrice;
                        const net = gross * (1 - (line.discountPercentage || 0) / 100);
                        return (
                          <tr key={line.productVariantId}>
                            <td className="py-2 px-3">
                              <div className="font-bold text-slate-900">
                                {line.productName} ({line.variantName})
                              </div>
                              <input
                                type="text"
                                value={line.description || ''}
                                onChange={(e) => {
                                  const next = [...formItems];
                                  next[idx] = { ...line, description: e.target.value };
                                  setFormItems(next);
                                }}
                                placeholder="Optional shade / batch note..."
                                className="mt-1 w-full px-2 py-1 text-[11px] border border-slate-200 rounded"
                              />
                            </td>
                            <td className="py-2 px-2 text-center font-mono text-[11px]">{line.hsnCode || '—'}</td>
                            <td className="py-2 px-2 text-center">
                              <QuantityStepper
                                value={line.quantity}
                                min={1}
                                step={1}
                                size="sm"
                                ariaLabel={`${line.productName} quantity`}
                                onChange={(nextQty) => {
                                  const next = [...formItems];
                                  next[idx] = { ...line, quantity: nextQty };
                                  setFormItems(next);
                                }}
                              />
                            </td>
                            <td className="py-2 px-2">
                              <input
                                type="number"
                                step="0.01"
                                min="0"
                                value={line.unitPrice}
                                onChange={(e) => {
                                  const next = [...formItems];
                                  next[idx] = { ...line, unitPrice: Math.max(0, Number(e.target.value)) };
                                  setFormItems(next);
                                }}
                                className="w-full px-2 py-1 text-right border border-slate-300 rounded font-semibold"
                              />
                            </td>
                            <td className="py-2 px-2">
                              <input
                                type="number"
                                step="0.5"
                                min="0"
                                max="100"
                                value={line.discountPercentage}
                                onChange={(e) => {
                                  const next = [...formItems];
                                  next[idx] = { ...line, discountPercentage: Math.min(100, Math.max(0, Number(e.target.value))) };
                                  setFormItems(next);
                                }}
                                className="w-full px-2 py-1 text-right border border-slate-300 rounded"
                              />
                            </td>
                            <td className="py-2 px-2 text-right font-semibold text-slate-600">
                              {formTaxMode === 1 ? `${line.taxRatePercentage}%` : '0%'}
                            </td>
                            <td className="py-2 px-3 text-right font-bold text-slate-900">{formatInr(net)}</td>
                            <td className="py-2 px-2 text-center">
                              <button
                                type="button"
                                onClick={() => setFormItems((prev) => prev.filter((_, i) => i !== idx))}
                                className="p-1 text-rose-500 hover:bg-rose-50 rounded"
                              >
                                <Trash2 className="w-4 h-4" />
                              </button>
                            </td>
                          </tr>
                        );
                      })
                    )}
                  </tbody>
                </table>
              </div>

              {/* Terms + Charges + Live Summary */}
              <div className="grid grid-cols-1 md:grid-cols-12 gap-4">
                <div className="md:col-span-7 space-y-3">
                  <div>
                    <label className="block text-[11px] font-bold text-slate-700 mb-1">Terms & Conditions</label>
                    <textarea
                      rows={3}
                      value={formTerms}
                      onChange={(e) => setFormTerms(e.target.value)}
                      className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg"
                    />
                  </div>
                  <div>
                    <label className="block text-[11px] font-bold text-slate-700 mb-1">Customer Notes</label>
                    <input
                      type="text"
                      value={formNotes}
                      onChange={(e) => setFormNotes(e.target.value)}
                      placeholder="Optional delivery schedule or site remarks"
                      className="w-full px-3 py-2 text-xs border border-slate-300 rounded-lg"
                    />
                  </div>
                </div>

                <div className="md:col-span-5 bg-slate-50 p-4 rounded-xl border border-slate-200 space-y-2 text-xs">
                  <div className="grid grid-cols-2 gap-2 pb-2 border-b border-slate-200">
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Overall Discount %</label>
                      <input
                        type="number"
                        step="0.5"
                        min="0"
                        max="100"
                        value={formOverallDiscPct}
                        onChange={(e) => setFormOverallDiscPct(Math.min(100, Math.max(0, Number(e.target.value))))}
                        className="w-full px-2.5 py-1.5 border border-slate-300 rounded bg-white text-right font-semibold"
                      />
                    </div>
                    <div>
                      <label className="block text-[10px] font-bold text-slate-600 mb-0.5">Freight / Other Charges (₹)</label>
                      <input
                        type="number"
                        step="1"
                        min="0"
                        value={formOtherCharges}
                        onChange={(e) => setFormOtherCharges(Math.max(0, Number(e.target.value)))}
                        className="w-full px-2.5 py-1.5 border border-slate-300 rounded bg-white text-right font-semibold"
                      />
                    </div>
                  </div>
                  {formOtherCharges > 0 && (
                    <input
                      type="text"
                      value={formOtherChargesDesc}
                      onChange={(e) => setFormOtherChargesDesc(e.target.value)}
                      placeholder="Charge description (e.g. Tempo Delivery)"
                      className="w-full px-2.5 py-1 text-[11px] border border-slate-300 rounded bg-white"
                    />
                  )}
                  <div className="flex justify-between text-slate-600">
                    <span>Sub-Total:</span>
                    <span className="font-semibold">{formatInr(draftCalc.subTotal)}</span>
                  </div>
                  <div className="flex justify-between text-slate-600">
                    <span>Taxable Value:</span>
                    <span className="font-semibold">{formatInr(draftCalc.taxableAmount)}</span>
                  </div>
                  <div className="flex justify-between text-slate-600">
                    <span>{isInterStatePreview ? 'IGST:' : 'CGST + SGST:'}</span>
                    <span className="font-semibold">{formatInr(draftCalc.totalTaxAmount)}</span>
                  </div>
                  <div className="flex justify-between items-baseline pt-2 border-t border-slate-300">
                    <span className="font-black text-slate-900 uppercase">Estimated Total:</span>
                    <span className="text-lg font-black text-indigo-700">{formatInr(draftCalc.grandTotal)}</span>
                  </div>
                </div>
              </div>
            </div>

            <div className="px-6 py-4 bg-slate-50 border-t border-slate-200 flex items-center justify-end space-x-3 shrink-0">
              <button
                type="button"
                onClick={() => setBuilderOpen(false)}
                className="px-4 py-2 rounded-xl border border-slate-300 text-xs font-bold text-slate-700 hover:bg-slate-100"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={savingDraft}
                onClick={() => handleSaveEstimate(false)}
                className="px-4 py-2 rounded-xl bg-slate-800 hover:bg-slate-900 disabled:opacity-50 text-white text-xs font-bold"
              >
                {savingDraft ? 'Saving...' : 'Save as Draft'}
              </button>
              <button
                type="button"
                disabled={savingDraft}
                onClick={() => handleSaveEstimate(true)}
                className="px-4 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 disabled:opacity-50 text-white text-xs font-bold flex items-center space-x-1.5"
              >
                <Send className="w-3.5 h-3.5" />
                <span>Save & Mark Sent</span>
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Estimate Detail + Status History Modal */}
      {detailEstimate && (
        <div className="fixed inset-0 z-40 flex items-center justify-center bg-slate-900/70 backdrop-blur-sm p-4 overflow-y-auto">
          <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-3xl max-h-[90vh] flex flex-col overflow-hidden">
            <div className="px-6 py-4 bg-slate-900 text-white flex items-center justify-between">
              <div>
                <h3 className="text-base font-bold font-mono">{detailEstimate.estimateNumber}</h3>
                <p className="text-xs text-slate-300">
                  {detailEstimate.customerName} · {detailEstimate.branchName} · {formatInr(detailEstimate.grandTotal)}
                </p>
              </div>
              <button onClick={() => setDetailEstimate(null)} className="p-1.5 rounded-lg text-slate-400 hover:text-white">
                <X className="w-5 h-5" />
              </button>
            </div>
            <div className="flex-1 overflow-y-auto p-6 space-y-5 text-xs">
              <div className="grid grid-cols-2 gap-4 bg-slate-50 p-4 rounded-xl border border-slate-200">
                <div>
                  <div className="text-[10px] font-bold uppercase text-slate-500">Customer & GSTIN</div>
                  <div className="font-bold text-slate-900 mt-0.5">{detailEstimate.customerLegalName || detailEstimate.customerName}</div>
                  {detailEstimate.customerGstin && (
                    <div className="font-mono text-slate-700 mt-0.5 flex items-center space-x-1">
                      <span>{detailEstimate.customerGstin}</span>
                      {detailEstimate.customerVerificationStatusSnapshot && (
                        <span className="inline-flex items-center px-1.5 py-0.5 rounded bg-emerald-50 text-emerald-700 text-[10px] font-sans font-bold">
                          <ShieldCheck className="w-3 h-3 mr-0.5" />
                          {detailEstimate.customerVerificationStatusSnapshot}
                        </span>
                      )}
                    </div>
                  )}
                  <div className="text-slate-600 mt-1">{detailEstimate.customerBillingAddress || '—'}</div>
                </div>
                <div>
                  <div className="text-[10px] font-bold uppercase text-slate-500">Lifecycle & Conversion</div>
                  <div className="mt-0.5 font-bold text-slate-800">Status: {detailEstimate.statusName}</div>
                  <div className="text-slate-600">Valid Until: {formatDateShort(detailEstimate.validUntil)}</div>
                  {detailEstimate.convertedInvoiceNumber && (
                    <div className="mt-1 font-mono font-bold text-indigo-700">
                      Converted Invoice: {detailEstimate.convertedInvoiceNumber}
                    </div>
                  )}
                </div>
              </div>

              <div>
                <h4 className="text-xs font-bold uppercase text-slate-500 mb-2">Audit Status Timeline</h4>
                <div className="space-y-2">
                  {detailEstimate.statusHistories.map((h) => (
                    <div key={h.id} className="p-3 rounded-lg border border-slate-200 bg-white flex items-start justify-between">
                      <div>
                        <span className="font-bold text-slate-900">
                          {h.fromStatusName ? `${h.fromStatusName} → ${h.toStatusName}` : h.toStatusName}
                        </span>
                        {h.reasonOrNotes && <div className="text-slate-600 mt-0.5">{h.reasonOrNotes}</div>}
                      </div>
                      <div className="text-right text-[11px] text-slate-500">
                        <div>{h.changedByUserName || 'System'}</div>
                        <div>{new Date(h.changedAt).toLocaleString('en-IN')}</div>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Sub-Modals */}
      {printEstimate && (
        <EstimatePrintModal estimate={printEstimate} onClose={() => setPrintEstimate(null)} />
      )}

      {convertEstimate && (
        <EstimateConversionModal
          estimate={convertEstimate}
          onClose={() => setConvertEstimate(null)}
          onConverted={async (convertedEst) => {
            setConvertEstimate(null);
            await fetchEstimates();
            if (convertedEst.convertedSaleId) {
              await openConvertedInvoice(convertedEst.convertedSaleId);
            }
          }}
        />
      )}

      {convertedInvoiceModal && (
        <A4InvoiceModal invoice={convertedInvoiceModal} onClose={() => setConvertedInvoiceModal(null)} />
      )}

      {showNewCustomerModal && (
        <CustomerFormModal
          isOpen={showNewCustomerModal}
          onClose={() => setShowNewCustomerModal(false)}
          onSaved={(savedCustomer) => {
            setShowNewCustomerModal(false);
            applyCustomer(savedCustomer);
          }}
          companyId={activeBranchObj?.companyId || null}
          branchId={formBranchId || null}
          companyName={activeBranchObj?.companyName || null}
        />
      )}
    </div>
  );
};

export default EstimatesPage;

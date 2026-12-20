import React, { useState, useEffect } from 'react';
import { useAuth } from '../../context/AuthContext';
import { useFeatures } from '../../context/FeatureConfigContext';
import api from '../../api/client';
import { StockTransfersView } from './StockTransfersView';
import QuantityStepper from '../../components/QuantityStepper';
import { BulkStockPriceModal } from '../../components/BulkStockPriceModal';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  Boxes,
  History,
  AlertTriangle,
  ArrowRightLeft,
  ClipboardCheck,
  Plus,
  Search,
  Filter,
  Check,
  Eye,
  Building2,
  MapPin,
  Layers,
  ShieldAlert,
  IndianRupee,
  X,
  Info
} from 'lucide-react';

interface BranchStock {
  id: string;
  companyId?: string;
  companyName?: string;
  branchId: string;
  branchName: string;
  branchCode: string;
  productId?: string;
  productVariantId: string;
  productName: string;
  aliasName?: string;
  productCode?: string;
  variantName: string;
  sku: string;
  barcode?: string;
  categoryName: string;
  brandName: string;
  unitName: string;
  currentStock: number;
  allocatedStock: number;
  availableStock: number;
  minStockLevel: number;
  maxStockLevel?: number;
  purchasePrice: number;
  sellingPrice: number;
  stockValue: number;
  status: 'Healthy' | 'LowStock' | 'OutOfStock';
  lastStockMovementAt: string;
}

interface BranchStockItem {
  branchId: string;
  branchName: string;
  branchCode: string;
  companyId?: string;
  companyName: string;
  currentStock: number;
  allocatedStock: number;
  availableStock: number;
  minStockLevel: number;
  stockValue: number;
  status: 'Healthy' | 'LowStock' | 'OutOfStock';
  lastStockMovementAt: string;
}

interface ConsolidatedProductStock {
  productId: string;
  productName: string;
  aliasName?: string;
  productCode: string;
  categoryName: string;
  brandName: string;
  productVariantId: string;
  variantName: string;
  sku: string;
  barcode?: string;
  unitName: string;
  purchasePrice: number;
  sellingPrice: number;
  taxRatePercentage?: number;
  reorderLevel: number;
  totalAvailableStock: number;
  totalCurrentStock: number;
  totalStockValue: number;
  branchStocks: BranchStockItem[];
}

interface InventorySummary {
  totalDistinctProducts: number;
  totalDistinctVariants: number;
  totalStockQuantity: number;
  totalStockValue: number;
  lowStockCount: number;
  outOfStockCount: number;
  healthyStockCount: number;
  branchSummaries: Array<{
    branchId: string;
    branchName: string;
    branchCode: string;
    companyId?: string;
    companyName: string;
    totalStockQuantity: number;
    totalStockValue: number;
    distinctVariantCount: number;
    lowStockCount: number;
    outOfStockCount: number;
  }>;
  companySummaries: Array<{
    companyId: string;
    companyName: string;
    companyGstin: string;
    totalStockQuantity: number;
    totalStockValue: number;
    distinctVariantCount: number;
    lowStockCount: number;
    outOfStockCount: number;
  }>;
}

interface StockTransaction {
  id: string;
  companyId?: string;
  companyName: string;
  branchId: string;
  branchName: string;
  productId?: string;
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  transactionType: number;
  transactionTypeName: string;
  quantityBefore: number;
  quantityIn: number;
  quantityOut: number;
  quantityAfter: number;
  balanceAfter: number;
  sourceDocumentType?: string;
  sourceDocumentId?: string;
  sourceDocumentNumber?: string;
  referenceDocument?: string;
  reason?: string;
  notes?: string;
  userId?: string;
  transactionDate: string;
}

interface StockAdjustment {
  id: string;
  adjustmentNumber: string;
  adjustmentDate: string;
  reason: number;
  reasonName: string;
  notes?: string;
  isApproved: boolean;
  items: Array<{
    id: string;
    productName: string;
    sku: string;
    adjustmentType: number;
    quantity: number;
    unitCost: number;
    notes?: string;
  }>;
}

interface StockCount {
  id: string;
  countNumber: string;
  countDate: string;
  statusName: string;
  notes?: string;
  items: Array<{
    id: string;
    productName: string;
    sku: string;
    systemStock: number;
    physicalStock: number;
    discrepancy: number;
    isReconciled: boolean;
  }>;
}

export const InventoryPage: React.FC = () => {
  const { selectedBranchId, setSelectedBranchId, user } = useAuth();
  const { hasFeature } = useFeatures();
  const effectiveBranchId = selectedBranchId || (user?.branches && user.branches.length === 1 ? user.branches[0].branchId : '');

  // Tabs: 'consolidated' | 'levels' | 'ledger' | 'adjustments' | 'transfers' | 'counts'
  const [activeTab, setActiveTab] = useState<'consolidated' | 'levels' | 'ledger' | 'adjustments' | 'transfers' | 'counts'>('consolidated');
  const [loading, setLoading] = useState<boolean>(false);
  const [searchTerm, setSearchTerm] = useState<string>('');
  const [selectedCompanyFilter, setSelectedCompanyFilter] = useState<string>('');
  const [onlyLowStock, setOnlyLowStock] = useState<boolean>(false);
  const [onlyOutOfStock, setOnlyOutOfStock] = useState<boolean>(false);

  // Data states
  const [consolidatedStock, setConsolidatedStock] = useState<ConsolidatedProductStock[]>([]);
  const [stocks, setStocks] = useState<BranchStock[]>([]);
  const [ledger, setLedger] = useState<StockTransaction[]>([]);
  const [adjustments, setAdjustments] = useState<StockAdjustment[]>([]);
  const [counts, setCounts] = useState<StockCount[]>([]);
  const [summary, setSummary] = useState<InventorySummary | null>(null);
  const [showBulkModal, setShowBulkModal] = useState<boolean>(false);

  const consolidatedTable = useTableSort(consolidatedStock);
  const branchStockTable = useTableSort(stocks);
  const ledgerTable = useTableSort(ledger);
  const adjTable = useTableSort(adjustments);

  // Modals
  const [showAdjModal, setShowAdjModal] = useState<boolean>(false);
  const [showTransferModal, setShowTransferModal] = useState<boolean>(false);
  const [showCountModal, setShowCountModal] = useState<boolean>(false);
  const [selectedDetailVariant, setSelectedDetailVariant] = useState<ConsolidatedProductStock | null>(null);

  // Form states for Adjustment
  const [adjBranchId, setAdjBranchId] = useState<string>('');
  const [selectedVariantId, setSelectedVariantId] = useState<string>('');
  const [adjType, setAdjType] = useState<number>(1); // 1 = Increase, 2 = Decrease
  const [adjReason, setAdjReason] = useState<number>(7); // 7=New Stock, 1=Correction, 2=Damaged, 3=Expired, 4=Internal, 6=Other
  const [adjQty, setAdjQty] = useState<number>(1);
  const [adjCost, setAdjCost] = useState<number>(0);
  const [adjSellingPrice, setAdjSellingPrice] = useState<number>(0);
  const [adjSellingGstInclusive, setAdjSellingGstInclusive] = useState<boolean>(true);
  const [adjNotes, setAdjNotes] = useState<string>('');
  const [adjError, setAdjError] = useState<string>('');
  const [adjSubmitting, setAdjSubmitting] = useState<boolean>(false);
  const [adjProductSearch, setAdjProductSearch] = useState<string>('');
  const [adjBrandFilter, setAdjBrandFilter] = useState<string>('');
  const [adjCategoryFilter, setAdjCategoryFilter] = useState<string>('');
  const [adjPickerOpen, setAdjPickerOpen] = useState<boolean>(false);

  // Form states for Transfer & Count
  const [destBranchId, setDestBranchId] = useState<string>('');
  const [transferQty, setTransferQty] = useState<number>(1);
  const [transferNotes, setTransferNotes] = useState<string>('');
  const [countPhysicalQty, setCountPhysicalQty] = useState<number>(0);
  const [countNotes, setCountNotes] = useState<string>('');

  // Extract distinct companies from user branches
  const availableCompanies = React.useMemo(() => {
    if (!user?.branches) return [];
    const compMap = new Map<string, { id: string; name: string; gstin: string }>();
    user.branches.forEach((b) => {
      if (b.companyId && !compMap.has(b.companyId)) {
        compMap.set(b.companyId, {
          id: b.companyId,
          name: b.companyName || (b.branchCode.startsWith('TSTP') ? 'T.S. Tharun Paints' : 'UniTech Construction Chemicals'),
          gstin: b.companyGstin || '',
        });
      }
    });
    return Array.from(compMap.values());
  }, [user]);

  // Load Inventory Summary
  useEffect(() => {
    loadSummary();
  }, [selectedCompanyFilter, effectiveBranchId]);

  // Load Tab Data
  useEffect(() => {
    loadTabData();
  }, [effectiveBranchId, activeTab, selectedCompanyFilter, onlyLowStock, onlyOutOfStock]);

  const loadSummary = async () => {
    try {
      const res = await api.get('/inventory/summary', {
        params: {
          companyId: selectedCompanyFilter || undefined,
          branchId: effectiveBranchId || undefined,
        },
      });
      setSummary(res.data);
    } catch (err) {
      console.error('Failed to load inventory summary', err);
    }
  };

  const loadTabData = async () => {
    setLoading(true);
    try {
      if (activeTab === 'consolidated') {
        const res = await api.get('/inventory/consolidated', {
          params: {
            companyId: selectedCompanyFilter || undefined,
            branchId: effectiveBranchId || undefined,
            search: searchTerm || undefined,
            onlyLowStock: onlyLowStock,
            onlyOutOfStock: onlyOutOfStock,
          },
        });
        setConsolidatedStock(res.data);
      } else if (activeTab === 'levels') {
        if (effectiveBranchId) {
          const res = await api.get('/inventory/stock-levels', {
            params: {
              branchId: effectiveBranchId,
              search: searchTerm || undefined,
              onlyLowStock: onlyLowStock,
            },
          });
          setStocks(res.data);
        } else {
          // If in consolidated mode, load from first branch or switch to consolidated tab
          setStocks([]);
        }
      } else if (activeTab === 'ledger') {
        const res = await api.get('/inventory/ledger', {
          params: {
            companyId: selectedCompanyFilter || undefined,
            branchId: effectiveBranchId || undefined,
          },
        });
        setLedger(res.data);
      } else if (activeTab === 'adjustments') {
        const res = await api.get('/inventory/adjustments', {
          params: {
            branchId: effectiveBranchId || undefined,
          },
        });
        setAdjustments(res.data);
      } else if (activeTab === 'counts') {
        const res = await api.get('/inventory/stock-counts', {
          params: {
            branchId: effectiveBranchId || undefined,
          },
        });
        setCounts(res.data);
      }
    } catch (err) {
      console.error('Failed to load inventory tab data', err);
    } finally {
      setLoading(false);
    }
  };

  const handleOpenAdjustmentModal = async (branchId?: string, variantId?: string) => {
    const matched = variantId
      ? consolidatedStock.find((s) => s.productVariantId === variantId)
      : undefined;
    setAdjBranchId(branchId || effectiveBranchId || user?.branches?.[0]?.branchId || '');
    setSelectedVariantId(variantId || '');
    setAdjProductSearch('');
    setAdjBrandFilter('');
    setAdjCategoryFilter('');
    setAdjPickerOpen(!variantId);
    setAdjType(1);
    setAdjReason(7);
    setAdjQty(1);
    setAdjCost(matched ? matched.purchasePrice : 0);
    setAdjSellingPrice(matched ? matched.sellingPrice : 0);
    setAdjSellingGstInclusive(true);
    setAdjNotes('');
    setAdjError('');
    setShowAdjModal(true);

    if (consolidatedStock.length === 0) {
      try {
        const res = await api.get('/inventory/consolidated');
        setConsolidatedStock(res.data || []);
      } catch (err) {
        console.error('Failed to preload product variants for adjustment', err);
      }
    }
  };

  const selectedAdjVariant = React.useMemo(
    () => consolidatedStock.find((s) => s.productVariantId === selectedVariantId) || null,
    [consolidatedStock, selectedVariantId]
  );

  const adjBrandOptions = React.useMemo(() => {
    const set = new Set<string>();
    consolidatedStock.forEach((s) => {
      if (s.brandName) set.add(s.brandName);
    });
    return Array.from(set).sort();
  }, [consolidatedStock]);

  const adjCategoryOptions = React.useMemo(() => {
    const set = new Set<string>();
    consolidatedStock.forEach((s) => {
      if (s.categoryName) set.add(s.categoryName);
    });
    return Array.from(set).sort();
  }, [consolidatedStock]);

  const filteredAdjVariants = React.useMemo(() => {
    const tokens = adjProductSearch
      .trim()
      .toLowerCase()
      .split(/\s+/)
      .filter(Boolean);

    const list = consolidatedStock.filter((s) => {
      if (adjBrandFilter && s.brandName !== adjBrandFilter) return false;
      if (adjCategoryFilter && s.categoryName !== adjCategoryFilter) return false;
      if (tokens.length === 0) return true;
      const haystack = [
        s.productName,
        s.aliasName || '',
        s.variantName,
        s.sku,
        s.barcode || '',
        s.brandName,
        s.categoryName,
      ]
        .join(' ')
        .toLowerCase();
      return tokens.every((t) => haystack.includes(t));
    });
    return list.slice(0, 80);
  }, [consolidatedStock, adjProductSearch, adjBrandFilter, adjCategoryFilter]);

  const selectedAdjGstRate = selectedAdjVariant?.taxRatePercentage ?? 18;
  const computedAdjCatalogSellingPrice = React.useMemo(() => {
    if (!adjSellingPrice || adjSellingPrice <= 0) return 0;
    return adjSellingGstInclusive
      ? Math.round(adjSellingPrice * 100) / 100
      : Math.round(adjSellingPrice * (1 + selectedAdjGstRate / 100) * 100) / 100;
  }, [adjSellingPrice, adjSellingGstInclusive, selectedAdjGstRate]);

  const handleSelectAdjVariant = (variantId: string) => {
    setSelectedVariantId(variantId);
    setAdjPickerOpen(false);
    setAdjProductSearch('');
    const matched = consolidatedStock.find((s) => s.productVariantId === variantId);
    if (matched) {
      setAdjCost(matched.purchasePrice ?? 0);
      setAdjSellingPrice(matched.sellingPrice ?? 0);
      setAdjSellingGstInclusive(true);
    }
  };

  const handleCreateAdjustment = async (e: React.FormEvent) => {
    e.preventDefault();
    setAdjError('');

    if (!adjBranchId) {
      setAdjError('Please select a branch.');
      return;
    }
    if (!selectedVariantId) {
      setAdjError('Please select a product variant.');
      return;
    }
    if (adjQty <= 0) {
      setAdjError('Quantity must be greater than zero.');
      return;
    }
    if (adjReason === 5 && !adjNotes.trim()) {
      setAdjError('Notes/justification are mandatory when adjustment reason is "Other".');
      return;
    }

    const typeLabel = adjType === 1 ? 'INCREASE' : 'DECREASE';
    if (!window.confirm(`Confirm stock adjustment:\n${typeLabel} by ${adjQty} units?\nThis will create an irreversible stock ledger audit entry.`)) {
      return;
    }

    setAdjSubmitting(true);
    try {
      await api.post('/inventory/adjustments', {
        branchId: adjBranchId,
        reason: adjReason,
        notes: adjNotes,
        items: [
          {
            productVariantId: selectedVariantId,
            adjustmentType: adjType,
            quantity: Number(adjQty),
            unitCost: Number(adjCost),
            sellingPrice: Number(adjSellingPrice) > 0 ? Number(adjSellingPrice) : null,
            isSellingPriceGstInclusive: adjSellingGstInclusive,
            notes: adjNotes,
          },
        ],
      });
      setShowAdjModal(false);
      loadTabData();
      loadSummary();
    } catch (err: any) {
      const msg = err.response?.data?.message || err.message || 'Failed to submit adjustment';
      setAdjError(msg);
    } finally {
      setAdjSubmitting(false);
    }
  };

  const handleCreateTransfer = async (e: React.FormEvent) => {
    e.preventDefault();
    const srcId = effectiveBranchId || user?.branches?.[0]?.branchId;
    if (!srcId || !destBranchId || !selectedVariantId) return;
    try {
      await api.post('/inventory/transfers', {
        sourceBranchId: srcId,
        destinationBranchId: destBranchId,
        notes: transferNotes,
        items: [
          {
            productVariantId: selectedVariantId,
            quantity: Number(transferQty),
          },
        ],
      });
      setShowTransferModal(false);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to create transfer');
    }
  };

  const handleCreateStockCount = async (e: React.FormEvent) => {
    e.preventDefault();
    const branchId = effectiveBranchId || user?.branches?.[0]?.branchId;
    if (!branchId || !selectedVariantId) return;
    try {
      await api.post('/inventory/stock-counts', {
        branchId: branchId,
        notes: countNotes,
        items: [
          {
            productVariantId: selectedVariantId,
            physicalStock: Number(countPhysicalQty),
          },
        ],
      });
      setShowCountModal(false);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to record stock count');
    }
  };

  const handleReconcileCount = async (id: string) => {
    if (!confirm('Reconcile this physical stock count? The discrepancy will automatically adjust branch inventory.')) return;
    try {
      await api.post(`/inventory/stock-counts/${id}/reconcile`);
      loadTabData();
      loadSummary();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Reconciliation failed');
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-6 space-y-6">
      {/* Header Banner */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 bg-white p-6 rounded-xl shadow-sm border border-slate-200">
        <div>
          <div className="flex items-center space-x-2">
            <span className="p-2 bg-indigo-50 text-indigo-600 rounded-lg">
              <Boxes className="w-6 h-6" />
            </span>
            <div>
              <h1 className="text-xl font-bold text-slate-900 tracking-tight flex items-center gap-2">
                Centralized Multi-Branch Inventory
              </h1>
              <p className="text-xs text-slate-500 mt-0.5">
                Real-time stock isolation across 5 physical branches & 2 business identities, atomic balance protection, and immutable audit ledger.
              </p>
            </div>
          </div>
        </div>

        {/* Global Controls & Branch Switcher */}
        <div className="flex flex-wrap items-center gap-2.5">
          {/* Company Filter Dropdown */}
          <div className="flex items-center bg-slate-50 border border-slate-300 rounded-lg px-2.5 py-1 text-xs">
            <Building2 className="w-3.5 h-3.5 text-slate-500 mr-1.5" />
            <select
              value={selectedCompanyFilter}
              onChange={(e) => setSelectedCompanyFilter(e.target.value)}
              className="bg-transparent font-medium text-slate-800 focus:outline-none cursor-pointer"
            >
              <option value="">All Companies (Both)</option>
              {availableCompanies.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
          </div>

          {/* Branch Selector Dropdown */}
          {user?.branches && user.branches.length > 0 && (
            <div className="flex items-center bg-slate-50 border border-slate-300 rounded-lg px-2.5 py-1 text-xs">
              <MapPin className="w-3.5 h-3.5 text-slate-500 mr-1.5" />
              <select
                value={selectedBranchId ?? ''}
                onChange={(e) => setSelectedBranchId(e.target.value)}
                className="bg-transparent font-bold text-slate-900 focus:outline-none cursor-pointer"
              >
                {user.branches.length > 1 && (
                  <option value="">📍 All 5 Branches (Consolidated)</option>
                )}
                <optgroup label="T.S. Tharun Paints (33EXLPS0720R2ZV)">
                  {user.branches
                    .filter((b) => b.branchCode.startsWith('TSTP') || b.companyName?.includes('Tharun'))
                    .map((b) => (
                      <option key={b.branchId} value={b.branchId}>
                        {b.branchCode}: {b.branchName}
                      </option>
                    ))}
                </optgroup>
                <optgroup label="UniTech Construction Chemicals (33EXLPS0720R1ZW)">
                  {user.branches
                    .filter((b) => b.branchCode.startsWith('UT') || b.companyName?.includes('UniTech'))
                    .map((b) => (
                      <option key={b.branchId} value={b.branchId}>
                        {b.branchCode}: {b.branchName}
                      </option>
                    ))}
                </optgroup>
              </select>
            </div>
          )}

          <button
            type="button"
            onClick={() => setShowBulkModal(true)}
            className="px-3 py-1.5 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition shadow-sm cursor-pointer"
          >
            <Plus className="w-3.5 h-3.5" />
            <span>Bulk Qty &amp; Price Excel</span>
          </button>
          {hasFeature('inventory.adjust') && (
            <button
              onClick={() => handleOpenAdjustmentModal()}
              className="px-3 py-1.5 bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition shadow-sm"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>Stock Adjustment</span>
            </button>
          )}
        </div>
      </div>

      {/* Summary KPI Cards Bar */}
      {summary && (
        <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3">
          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
            <div className="flex items-center justify-between">
              <span className="text-slate-500 text-xs font-medium">Distinct Variants</span>
              <Layers className="w-4 h-4 text-indigo-500" />
            </div>
            <div className="text-xl font-bold text-slate-900 mt-1">
              {summary.totalDistinctVariants}
            </div>
            <div className="text-[10px] text-slate-400 mt-0.5">
              Across {summary.totalDistinctProducts} products
            </div>
          </div>

          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
            <div className="flex items-center justify-between">
              <span className="text-slate-500 text-xs font-medium">Total Stock Quantity</span>
              <Boxes className="w-4 h-4 text-emerald-500" />
            </div>
            <div className="text-xl font-bold text-slate-900 mt-1">
              {summary.totalStockQuantity.toLocaleString('en-IN', { maximumFractionDigits: 2 })}
            </div>
            <div className="text-[10px] text-slate-400 mt-0.5">Physical units in stock</div>
          </div>

          <div className="bg-white p-4 rounded-xl border border-slate-200 shadow-sm">
            <div className="flex items-center justify-between">
              <span className="text-slate-500 text-xs font-medium">Stock Valuation</span>
              <IndianRupee className="w-4 h-4 text-emerald-600" />
            </div>
            <div className="text-xl font-bold text-slate-900 mt-1">
              ₹{summary.totalStockValue.toLocaleString('en-IN', { maximumFractionDigits: 2 })}
            </div>
            <div className="text-[10px] text-slate-400 mt-0.5">At purchase cost</div>
          </div>

          <div className="bg-white p-4 rounded-xl border border-amber-200 bg-amber-50/30 shadow-sm">
            <div className="flex items-center justify-between">
              <span className="text-amber-800 text-xs font-semibold">Low Stock Warnings</span>
              <AlertTriangle className="w-4 h-4 text-amber-600" />
            </div>
            <div className="text-xl font-bold text-amber-900 mt-1">
              {summary.lowStockCount}
            </div>
            <div className="text-[10px] text-amber-700 mt-0.5">Below reorder threshold</div>
          </div>

          <div className="bg-white p-4 rounded-xl border border-rose-200 bg-rose-50/30 shadow-sm">
            <div className="flex items-center justify-between">
              <span className="text-rose-800 text-xs font-semibold">Out of Stock</span>
              <ShieldAlert className="w-4 h-4 text-rose-600" />
            </div>
            <div className="text-xl font-bold text-rose-900 mt-1">
              {summary.outOfStockCount}
            </div>
            <div className="text-[10px] text-rose-700 mt-0.5">Zero available units</div>
          </div>
        </div>
      )}

      {/* Navigation Tabs */}
      <div className="flex flex-wrap border-b border-slate-200 gap-x-2 sm:gap-x-4 gap-y-1 text-xs font-medium">
        <button
          onClick={() => setActiveTab('consolidated')}
          className={`pb-3 px-2.5 border-b-2 flex items-center space-x-2 whitespace-nowrap ${
            activeTab === 'consolidated'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Building2 className="w-4 h-4" />
          <span>Consolidated (All 5 Branches)</span>
        </button>

        <button
          onClick={() => setActiveTab('levels')}
          className={`pb-3 px-2.5 border-b-2 flex items-center space-x-2 whitespace-nowrap ${
            activeTab === 'levels'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Boxes className="w-4 h-4" />
          <span>Single Branch Levels</span>
        </button>

        <button
          onClick={() => setActiveTab('ledger')}
          className={`pb-3 px-2.5 border-b-2 flex items-center space-x-2 whitespace-nowrap ${
            activeTab === 'ledger'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <History className="w-4 h-4" />
          <span>Stock Ledger (Audit Trail)</span>
        </button>

        <button
          onClick={() => setActiveTab('adjustments')}
          className={`pb-3 px-2.5 border-b-2 flex items-center space-x-2 whitespace-nowrap ${
            activeTab === 'adjustments'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <AlertTriangle className="w-4 h-4" />
          <span>Stock Adjustments</span>
        </button>

        <button
          onClick={() => setActiveTab('transfers')}
          className={`pb-3 px-2.5 border-b-2 flex items-center space-x-2 whitespace-nowrap ${
            activeTab === 'transfers'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <ArrowRightLeft className="w-4 h-4" />
          <span>Branch Transfers</span>
        </button>

        <button
          onClick={() => setActiveTab('counts')}
          className={`pb-3 px-2.5 border-b-2 flex items-center space-x-2 whitespace-nowrap ${
            activeTab === 'counts'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <ClipboardCheck className="w-4 h-4" />
          <span>Physical Stock Counts</span>
        </button>
      </div>

      {/* TAB 1: CONSOLIDATED ALL 5 BRANCHES VIEW */}
      {activeTab === 'consolidated' && (
        <div className="space-y-4">
          {/* Filters Bar */}
          <div className="flex flex-col sm:flex-row gap-3 items-center justify-between bg-white p-4 rounded-xl border border-slate-200">
            <div className="relative w-full sm:w-80">
              <Search className="w-4 h-4 absolute left-3 top-2.5 text-slate-400" />
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                onKeyDown={(e) => e.key === 'Enter' && loadTabData()}
                placeholder="Search product, SKU, barcode..."
                className="w-full pl-9 pr-3 py-1.5 border border-slate-300 rounded-lg text-xs focus:ring-1 focus:ring-indigo-500"
              />
            </div>

            <div className="flex flex-wrap items-center gap-3 text-xs w-full sm:w-auto">
              <label className="flex items-center space-x-1.5 cursor-pointer text-slate-700 font-medium">
                <input
                  type="checkbox"
                  checked={onlyLowStock}
                  onChange={(e) => {
                    setOnlyLowStock(e.target.checked);
                    if (e.target.checked) setOnlyOutOfStock(false);
                  }}
                  className="rounded text-indigo-600 focus:ring-indigo-500 h-4 w-4"
                />
                <span>Low Stock</span>
              </label>

              <label className="flex items-center space-x-1.5 cursor-pointer text-slate-700 font-medium">
                <input
                  type="checkbox"
                  checked={onlyOutOfStock}
                  onChange={(e) => {
                    setOnlyOutOfStock(e.target.checked);
                    if (e.target.checked) setOnlyLowStock(false);
                  }}
                  className="rounded text-rose-600 focus:ring-rose-500 h-4 w-4"
                />
                <span>Out of Stock</span>
              </label>

              <button
                onClick={loadTabData}
                className="px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg flex items-center space-x-1 font-medium transition"
              >
                <Filter className="w-3.5 h-3.5" />
                <span>Filter</span>
              </button>
            </div>
          </div>

          {/* Consolidated Table */}
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <TableToolbar
              sort={consolidatedTable.sort}
              filterText={consolidatedTable.filterText}
              onFilterTextChange={consolidatedTable.setFilterText}
              placeholder="Quick filter consolidated stock..."
              totalCount={consolidatedStock.length}
              filteredCount={consolidatedTable.processedRows.length}
              hasExtraFilters={Boolean(searchTerm || onlyLowStock || onlyOutOfStock || selectedCompanyFilter)}
              extraClear={() => {
                setSearchTerm('');
                setOnlyLowStock(false);
                setOnlyOutOfStock(false);
                setSelectedCompanyFilter('');
              }}
              onClear={consolidatedTable.clearSortAndFilter}
            />
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs text-slate-600">
                <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                  <tr>
                    <SortableTh label="Product & Variant" sortKey="productName" sort={consolidatedTable.sort} onSort={consolidatedTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="SKU / Code" sortKey="sku" sort={consolidatedTable.sort} onSort={consolidatedTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Category & Brand" sortKey="categoryName" sort={consolidatedTable.sort} onSort={consolidatedTable.toggleSort} className="py-3 px-4" />
                    <th className="py-3 px-4 text-center">Branch Stock Distribution (5 Branches)</th>
                    <SortableTh label="Total Available" sortKey="totalAvailableStock" sort={consolidatedTable.sort} onSort={consolidatedTable.toggleSort} align="right" className="py-3 px-4" />
                    <SortableTh label="Total Value" sortKey="totalStockValue" sort={consolidatedTable.sort} onSort={consolidatedTable.toggleSort} align="right" className="py-3 px-4" />
                    <th className="py-3 px-4 text-center">Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {loading ? (
                    <tr>
                      <td colSpan={7} className="py-12 text-center text-slate-400">
                        Loading centralized multi-branch inventory...
                      </td>
                    </tr>
                  ) : consolidatedTable.processedRows.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="py-12 text-center text-slate-400">
                        No product stock records found for the selected scope.
                      </td>
                    </tr>
                  ) : (
                    consolidatedTable.processedRows.map((item) => (
                      <tr key={item.productVariantId} className="hover:bg-slate-50 transition">
                        <td className="py-3 px-4 font-medium text-slate-900">
                          <div>{item.productName}</div>
                          <div className="text-[11px] text-indigo-600 font-semibold">{item.variantName}</div>
                        </td>
                        <td className="py-3 px-4 font-mono text-[11px]">
                          <div>{item.sku}</div>
                          {item.barcode && <div className="text-slate-400 text-[10px]">{item.barcode}</div>}
                        </td>
                        <td className="py-3 px-4">
                          <div>{item.categoryName}</div>
                          <div className="text-slate-400 text-[10px]">{item.brandName}</div>
                        </td>
                        <td className="py-3 px-4 text-center">
                          <div className="flex flex-wrap items-center justify-center gap-1.5">
                            {item.branchStocks.map((b) => {
                              const isLow = b.status === 'LowStock';
                              const isOut = b.status === 'OutOfStock';
                              const badgeStyle = isOut
                                ? 'bg-rose-50 text-rose-700 border-rose-200'
                                : isLow
                                ? 'bg-amber-50 text-amber-700 border-amber-200'
                                : 'bg-slate-50 text-slate-800 border-slate-200';

                              return (
                                <span
                                  key={b.branchId}
                                  title={`${b.branchName} (${b.companyName}): ${b.availableStock} available`}
                                  className={`inline-flex items-center px-2 py-0.5 rounded text-[10px] font-mono border ${badgeStyle}`}
                                >
                                  <span className="font-bold mr-1">{b.branchCode}:</span>
                                  <span className={isOut ? 'font-black text-rose-600' : 'font-semibold'}>
                                    {b.availableStock}
                                  </span>
                                </span>
                              );
                            })}
                          </div>
                        </td>
                        <td className="py-3 px-4 text-right font-bold text-slate-900">
                          <span
                            className={
                              item.totalAvailableStock <= 0
                                ? 'text-rose-600 font-black'
                                : item.totalAvailableStock <= item.reorderLevel
                                ? 'text-amber-600 font-bold'
                                : 'text-slate-900'
                            }
                          >
                            {item.totalAvailableStock.toFixed(2)} {item.unitName}
                          </span>
                        </td>
                        <td className="py-3 px-4 text-right font-bold text-slate-800">
                          ₹{item.totalStockValue.toLocaleString('en-IN', { maximumFractionDigits: 2 })}
                        </td>
                        <td className="py-3 px-4 text-center">
                          <button
                            onClick={() => setSelectedDetailVariant(item)}
                            className="px-2.5 py-1 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 rounded text-[11px] font-semibold flex items-center space-x-1 mx-auto transition"
                          >
                            <Eye className="w-3.5 h-3.5" />
                            <span>Details</span>
                          </button>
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

      {/* TAB 2: SINGLE BRANCH CURRENT LEVELS */}
      {activeTab === 'levels' && (
        <div className="space-y-4">
          {!effectiveBranchId ? (
            <div className="bg-amber-50 border border-amber-200 rounded-xl p-6 text-center text-xs text-amber-900">
              <Info className="w-6 h-6 text-amber-600 mx-auto mb-2" />
              <p className="font-bold">Specific Branch Selection Required</p>
              <p className="mt-1 text-amber-700">
                You are currently in Consolidated View. Please pick a specific branch from the header selector to view single-branch current levels, or use the <strong>Consolidated (All 5 Branches)</strong> tab.
              </p>
            </div>
          ) : (
            <>
              <div className="flex flex-col sm:flex-row gap-3 items-center justify-between bg-white p-4 rounded-xl border border-slate-200">
                <div className="relative w-full sm:w-80">
                  <Search className="w-4 h-4 absolute left-3 top-2.5 text-slate-400" />
                  <input
                    type="text"
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                    onKeyDown={(e) => e.key === 'Enter' && loadTabData()}
                    placeholder="Search SKU or Product Name..."
                    className="w-full pl-9 pr-3 py-1.5 border border-slate-300 rounded-lg text-xs focus:ring-1 focus:ring-indigo-500"
                  />
                </div>

                <div className="flex items-center space-x-3 text-xs w-full sm:w-auto">
                  <label className="flex items-center space-x-1.5 cursor-pointer text-slate-700 font-medium">
                    <input
                      type="checkbox"
                      checked={onlyLowStock}
                      onChange={(e) => setOnlyLowStock(e.target.checked)}
                      className="rounded text-indigo-600 focus:ring-indigo-500 h-4 w-4"
                    />
                    <span>Only Low / Out of Stock</span>
                  </label>

                  <button
                    onClick={loadTabData}
                    className="px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg flex items-center space-x-1 font-medium transition"
                  >
                    <Filter className="w-3.5 h-3.5" />
                    <span>Apply</span>
                  </button>
                </div>
              </div>

              <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
                <TableToolbar
                  sort={branchStockTable.sort}
                  filterText={branchStockTable.filterText}
                  onFilterTextChange={branchStockTable.setFilterText}
                  placeholder="Quick filter branch stock..."
                  totalCount={stocks.length}
                  filteredCount={branchStockTable.processedRows.length}
                  onClear={branchStockTable.clearSortAndFilter}
                />
                <div className="overflow-x-auto">
                  <table className="w-full text-left text-xs text-slate-600">
                    <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                      <tr>
                        <SortableTh label="Product / Variant" sortKey="productName" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} className="py-3 px-4" />
                        <SortableTh label="SKU / Barcode" sortKey="sku" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} className="py-3 px-4" />
                        <SortableTh label="Category & Brand" sortKey="categoryName" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} className="py-3 px-4" />
                        <SortableTh label="Current Stock" sortKey="currentStock" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} align="right" className="py-3 px-4" />
                        <SortableTh label="Available Stock" sortKey="availableStock" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} align="right" className="py-3 px-4" />
                        <SortableTh label="Min Level" sortKey="minStockLevel" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} align="right" className="py-3 px-4" />
                        <SortableTh label="Stock Value" sortKey="stockValue" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} align="right" className="py-3 px-4" />
                        <SortableTh label="Status" sortKey="status" sort={branchStockTable.sort} onSort={branchStockTable.toggleSort} align="center" className="py-3 px-4" />
                        <th className="py-3 px-4 text-right">Action</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {loading ? (
                        <tr>
                          <td colSpan={9} className="py-8 text-center text-slate-400">
                            Loading branch stock data...
                          </td>
                        </tr>
                      ) : branchStockTable.processedRows.length === 0 ? (
                        <tr>
                          <td colSpan={9} className="py-8 text-center text-slate-400">
                            No stock records found for this branch.
                          </td>
                        </tr>
                      ) : (
                        branchStockTable.processedRows.map((item) => (
                          <tr key={item.id} className="hover:bg-slate-50 transition">
                            <td className="py-3 px-4 font-medium text-slate-900">
                              <div>{item.productName}</div>
                              <div className="text-[11px] text-slate-400">{item.variantName}</div>
                            </td>
                            <td className="py-3 px-4 font-mono text-[11px]">
                              <div>{item.sku}</div>
                              {item.barcode && <div className="text-slate-400 text-[10px]">{item.barcode}</div>}
                            </td>
                            <td className="py-3 px-4">
                              <div>{item.categoryName}</div>
                              <div className="text-slate-400 text-[10px]">{item.brandName}</div>
                            </td>
                            <td className="py-3 px-4 text-right font-bold text-slate-800">
                              {item.currentStock.toFixed(2)} {item.unitName}
                            </td>
                            <td className="py-3 px-4 text-right font-semibold text-slate-700">
                              {item.availableStock.toFixed(2)} {item.unitName}
                            </td>
                            <td className="py-3 px-4 text-right text-slate-500">
                              {item.minStockLevel.toFixed(2)} {item.unitName}
                            </td>
                            <td className="py-3 px-4 text-right font-bold text-slate-800">
                              ₹{item.stockValue.toLocaleString('en-IN', { maximumFractionDigits: 2 })}
                            </td>
                            <td className="py-3 px-4 text-center">
                              {item.status === 'Healthy' && (
                                <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-100 text-emerald-800 border border-emerald-200">
                                  In Stock
                                </span>
                              )}
                              {item.status === 'LowStock' && (
                                <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[10px] font-bold bg-amber-100 text-amber-800 border border-amber-200">
                                  Low Stock Warning
                                </span>
                              )}
                              {item.status === 'OutOfStock' && (
                                <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[10px] font-bold bg-rose-100 text-rose-800 border border-rose-200">
                                  Out of Stock
                                </span>
                              )}
                            </td>
                            <td className="py-3 px-4 text-right">
                              <button
                                onClick={() => handleOpenAdjustmentModal(item.branchId, item.productVariantId)}
                                className="px-2 py-1 bg-amber-50 hover:bg-amber-100 text-amber-700 rounded text-[11px] font-semibold transition"
                              >
                                Adjust
                              </button>
                            </td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}
        </div>
      )}

      {/* TAB 3: AUDIT STOCK LEDGER */}
      {activeTab === 'ledger' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-4 border-b border-slate-100 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-2">
            <div className="flex items-center space-x-2">
              <History className="w-4 h-4 text-indigo-600" />
              <div>
                <h2 className="text-sm font-bold text-slate-800">Stock Ledger & Audit Trail</h2>
                <p className="text-[11px] text-slate-400">Append-only ledger recording every stock-altering event with before/after balances</p>
              </div>
            </div>
            <button
              onClick={loadTabData}
              className="px-3 py-1 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded text-xs font-medium"
            >
              Refresh Ledger
            </button>
          </div>

          <TableToolbar
            sort={ledgerTable.sort}
            filterText={ledgerTable.filterText}
            onFilterTextChange={ledgerTable.setFilterText}
            placeholder="Quick filter stock ledger..."
            totalCount={ledger.length}
            filteredCount={ledgerTable.processedRows.length}
            onClear={ledgerTable.clearSortAndFilter}
          />
          <div className="overflow-x-auto">
            <table className="w-full text-left text-[11px] text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <SortableTh label="Date" sortKey="transactionDate" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} className="py-2.5 px-2 whitespace-nowrap" />
                  <SortableTh label="Branch" sortKey="branchName" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} className="py-2.5 px-2" />
                  <SortableTh label="Product / SKU" sortKey="productName" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} className="py-2.5 px-2" />
                  <SortableTh label="Type" sortKey="transactionTypeName" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} className="py-2.5 px-2 whitespace-nowrap" />
                  <SortableTh label="Source Doc" sortKey="sourceDocumentNumber" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} className="py-2.5 px-2" />
                  <SortableTh label="Before" sortKey="quantityBefore" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} align="right" className="py-2.5 px-2 whitespace-nowrap" />
                  <SortableTh label="Change" sortKey="quantityIn" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} align="right" className="py-2.5 px-2 whitespace-nowrap" />
                  <SortableTh label="After" sortKey="balanceAfter" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} align="right" className="py-2.5 px-2 whitespace-nowrap" />
                  <SortableTh label="Notes" sortKey="notes" sort={ledgerTable.sort} onSort={ledgerTable.toggleSort} className="py-2.5 px-2" />
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {ledgerTable.processedRows.length === 0 ? (
                  <tr>
                    <td colSpan={9} className="py-12 text-center text-slate-400">
                      No stock ledger transactions recorded yet.
                    </td>
                  </tr>
                ) : (
                  ledgerTable.processedRows.map((tx) => (
                    <tr key={tx.id} className="hover:bg-slate-50 transition">
                      <td className="py-2 px-2 text-[10px] text-slate-500 whitespace-nowrap">
                        <div>{new Date(tx.transactionDate).toLocaleDateString('en-IN')}</div>
                        <div className="text-slate-400">{new Date(tx.transactionDate).toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit' })}</div>
                      </td>
                      <td className="py-2 px-2 max-w-[140px]">
                        <div className="font-semibold text-slate-900 truncate" title={tx.branchName}>{tx.branchName}</div>
                        <div className="text-slate-400 text-[10px] truncate">{tx.companyName}</div>
                      </td>
                      <td className="py-2 px-2 max-w-[140px]">
                        <div className="font-semibold text-slate-900 truncate" title={tx.productName}>{tx.productName}</div>
                        <div className="text-slate-400 text-[10px] font-mono truncate">{tx.sku}</div>
                      </td>
                      <td className="py-2 px-2 font-medium text-slate-800 whitespace-nowrap">
                        <span className="px-1.5 py-0.5 bg-slate-100 text-slate-700 rounded text-[10px] font-semibold">
                          {tx.transactionTypeName}
                        </span>
                      </td>
                      <td className="py-2 px-2 font-mono text-[10px] text-indigo-600 max-w-[140px] truncate" title={`${tx.sourceDocumentType ? `${tx.sourceDocumentType}: ` : ''}${tx.sourceDocumentNumber || tx.referenceDocument || '-'}`}>
                        {tx.sourceDocumentNumber || tx.referenceDocument || '-'}
                      </td>
                      <td className="py-2 px-2 text-right font-medium text-slate-500 whitespace-nowrap">
                        {tx.quantityBefore.toFixed(2)}
                      </td>
                      <td className="py-2 px-2 text-right font-bold whitespace-nowrap">
                        {tx.quantityIn > 0 ? (
                          <span className="text-emerald-600">+{tx.quantityIn.toFixed(2)}</span>
                        ) : tx.quantityOut > 0 ? (
                          <span className="text-rose-600">-{tx.quantityOut.toFixed(2)}</span>
                        ) : (
                          <span className="text-slate-400">0.00</span>
                        )}
                      </td>
                      <td className="py-2 px-2 text-right font-black text-slate-900 whitespace-nowrap">
                        {tx.quantityAfter.toFixed(2)}
                      </td>
                      <td className="py-2 px-2 text-[10px] text-slate-500 max-w-[130px] truncate" title={tx.reason || tx.notes || ''}>
                        {tx.reason || tx.notes || '-'}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 4: STOCK ADJUSTMENTS */}
      {activeTab === 'adjustments' && (
        <div className="space-y-4">
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-100 flex items-center justify-between">
              <div>
                <h2 className="text-sm font-bold text-slate-800">Stock Adjustment Records</h2>
                <p className="text-[11px] text-slate-400">Formal adjustments for damage write-offs, expiry, and count corrections</p>
              </div>
              <button
                onClick={() => handleOpenAdjustmentModal()}
                className="px-3 py-1.5 bg-amber-600 hover:bg-amber-700 text-white text-xs font-semibold rounded-lg flex items-center space-x-1"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>New Adjustment</span>
              </button>
            </div>

            <TableToolbar
              sort={adjTable.sort}
              filterText={adjTable.filterText}
              onFilterTextChange={adjTable.setFilterText}
              placeholder="Quick filter adjustments..."
              totalCount={adjustments.length}
              filteredCount={adjTable.processedRows.length}
              onClear={adjTable.clearSortAndFilter}
            />
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs text-slate-600">
                <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                  <tr>
                    <SortableTh label="Adjustment #" sortKey="adjustmentNumber" sort={adjTable.sort} onSort={adjTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Date" sortKey="adjustmentDate" sort={adjTable.sort} onSort={adjTable.toggleSort} className="py-3 px-4" />
                    <SortableTh label="Reason" sortKey="reasonName" sort={adjTable.sort} onSort={adjTable.toggleSort} className="py-3 px-4" />
                    <th className="py-3 px-4">Items Count</th>
                    <SortableTh label="Notes" sortKey="notes" sort={adjTable.sort} onSort={adjTable.toggleSort} className="py-3 px-4" />
                    <th className="py-3 px-4 text-center">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {adjTable.processedRows.length === 0 ? (
                    <tr>
                      <td colSpan={6} className="py-8 text-center text-slate-400">
                        No adjustments recorded.
                      </td>
                    </tr>
                  ) : (
                    adjTable.processedRows.map((a) => (
                      <tr key={a.id} className="hover:bg-slate-50 transition">
                        <td className="py-3 px-4 font-mono font-bold text-indigo-600">{a.adjustmentNumber}</td>
                        <td className="py-3 px-4 text-slate-500">
                          {new Date(a.adjustmentDate).toLocaleDateString('en-IN')}
                        </td>
                        <td className="py-3 px-4 font-semibold text-slate-800">{a.reasonName}</td>
                        <td className="py-3 px-4">{a.items.length} item(s)</td>
                        <td className="py-3 px-4 text-slate-400">{a.notes || '-'}</td>
                        <td className="py-3 px-4 text-center">
                          <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-100 text-emerald-800">
                            Approved & Posted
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

      {/* TAB 5: BRANCH TRANSFERS WORKFLOW (PHASE 3B) */}
      {activeTab === 'transfers' && (
        <StockTransfersView
          user={user}
          effectiveBranchId={effectiveBranchId}
          availableBranches={user?.branches || []}
          availableVariants={consolidatedStock}
          onStockUpdated={() => {
            loadSummary();
            loadTabData();
          }}
        />
      )}

      {/* TAB 6: PHYSICAL STOCK COUNTS */}
      {activeTab === 'counts' && (
        <div className="space-y-4">
          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="p-4 border-b border-slate-100 flex items-center justify-between">
              <h2 className="text-sm font-bold text-slate-800">Physical Stock Count Verifications</h2>
              <button
                onClick={() => setShowCountModal(true)}
                className="px-3 py-1.5 bg-slate-800 hover:bg-slate-900 text-white text-xs font-semibold rounded-lg flex items-center space-x-1"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>New Verification</span>
              </button>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs text-slate-600">
                <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                  <tr>
                    <th className="py-3 px-4">Count #</th>
                    <th className="py-3 px-4">Date</th>
                    <th className="py-3 px-4">Item Details</th>
                    <th className="py-3 px-4 text-right">System Stock</th>
                    <th className="py-3 px-4 text-right">Physical Count</th>
                    <th className="py-3 px-4 text-right">Discrepancy</th>
                    <th className="py-3 px-4 text-center">Status</th>
                    <th className="py-3 px-4 text-right">Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {counts.length === 0 ? (
                    <tr>
                      <td colSpan={8} className="py-8 text-center text-slate-400">
                        No physical stock counts recorded.
                      </td>
                    </tr>
                  ) : (
                    counts.map((c) =>
                      c.items.map((item) => (
                        <tr key={item.id} className="hover:bg-slate-50 transition">
                          <td className="py-3 px-4 font-mono font-bold text-indigo-600">{c.countNumber}</td>
                          <td className="py-3 px-4 text-slate-500">
                            {new Date(c.countDate).toLocaleDateString('en-IN')}
                          </td>
                          <td className="py-3 px-4">
                            <div className="font-semibold text-slate-900">{item.productName}</div>
                            <div className="text-slate-400 text-[10px] font-mono">{item.sku}</div>
                          </td>
                          <td className="py-3 px-4 text-right font-medium text-slate-700">
                            {item.systemStock.toFixed(2)}
                          </td>
                          <td className="py-3 px-4 text-right font-bold text-slate-900">
                            {item.physicalStock.toFixed(2)}
                          </td>
                          <td className="py-3 px-4 text-right font-black">
                            {item.discrepancy === 0 ? (
                              <span className="text-emerald-600">0.00 (Match)</span>
                            ) : item.discrepancy > 0 ? (
                              <span className="text-emerald-600">+{item.discrepancy.toFixed(2)}</span>
                            ) : (
                              <span className="text-rose-600">{item.discrepancy.toFixed(2)}</span>
                            )}
                          </td>
                          <td className="py-3 px-4 text-center">
                            {item.isReconciled ? (
                              <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-100 text-emerald-800">
                                Reconciled
                              </span>
                            ) : (
                              <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-amber-100 text-amber-800">
                                Pending
                              </span>
                            )}
                          </td>
                          <td className="py-3 px-4 text-right">
                            {!item.isReconciled && item.discrepancy !== 0 && (
                              <button
                                onClick={() => handleReconcileCount(c.id)}
                                className="px-2.5 py-1 bg-indigo-600 hover:bg-indigo-700 text-white rounded text-[11px] font-semibold flex items-center space-x-1 ml-auto"
                              >
                                <Check className="w-3 h-3" />
                                <span>Reconcile Discrepancy</span>
                              </button>
                            )}
                          </td>
                        </tr>
                      ))
                    )
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* MODAL: PRODUCT STOCK DETAILS DRAWER */}
      {selectedDetailVariant && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-2xl w-full p-6 border border-slate-200 max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between pb-4 border-b border-slate-100">
              <div>
                <span className="text-[10px] font-mono uppercase px-2 py-0.5 bg-slate-100 text-slate-700 rounded font-bold">
                  SKU: {selectedDetailVariant.sku}
                </span>
                <h3 className="text-lg font-bold text-slate-900 mt-1">
                  {selectedDetailVariant.productName}
                </h3>
                <p className="text-xs text-indigo-600 font-semibold">{selectedDetailVariant.variantName}</p>
              </div>
              <button
                onClick={() => setSelectedDetailVariant(null)}
                className="p-1 text-slate-400 hover:text-slate-600 rounded-lg hover:bg-slate-100"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="py-4 space-y-4 text-xs">
              {/* Product Metadata Grid */}
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 bg-slate-50 p-3 rounded-lg border border-slate-200">
                <div>
                  <span className="text-[10px] text-slate-400 uppercase font-semibold">Category</span>
                  <div className="font-semibold text-slate-800">{selectedDetailVariant.categoryName || '-'}</div>
                </div>
                <div>
                  <span className="text-[10px] text-slate-400 uppercase font-semibold">Brand</span>
                  <div className="font-semibold text-slate-800">{selectedDetailVariant.brandName || '-'}</div>
                </div>
                <div>
                  <span className="text-[10px] text-slate-400 uppercase font-semibold">Purchase Price</span>
                  <div className="font-bold text-slate-900">₹{selectedDetailVariant.purchasePrice.toFixed(2)}</div>
                </div>
                <div>
                  <span className="text-[10px] text-slate-400 uppercase font-semibold">Selling Price</span>
                  <div className="font-bold text-emerald-600">₹{selectedDetailVariant.sellingPrice.toFixed(2)}</div>
                </div>
              </div>

              {/* Branch Distribution Table */}
              <div>
                <h4 className="font-bold text-slate-800 mb-2 flex items-center gap-1.5">
                  <MapPin className="w-4 h-4 text-indigo-600" />
                  <span>Stock Distribution Across All 5 Branches</span>
                </h4>
                <div className="border border-slate-200 rounded-lg overflow-hidden">
                  <table className="w-full text-left text-xs">
                    <thead className="bg-slate-50 text-[10px] uppercase font-semibold text-slate-600 border-b border-slate-200">
                      <tr>
                        <th className="py-2.5 px-3">Branch & Identity</th>
                        <th className="py-2.5 px-3 text-right">Current Stock</th>
                        <th className="py-2.5 px-3 text-right">Available</th>
                        <th className="py-2.5 px-3 text-right">Valuation</th>
                        <th className="py-2.5 px-3 text-center">Status</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {selectedDetailVariant.branchStocks.map((b) => (
                        <tr key={b.branchId} className="hover:bg-slate-50">
                          <td className="py-2.5 px-3">
                            <div className="font-semibold text-slate-900">
                              {b.branchCode} - {b.branchName}
                            </div>
                            <div className="text-[10px] text-slate-400">{b.companyName}</div>
                          </td>
                          <td className="py-2.5 px-3 text-right font-medium text-slate-700">
                            {b.currentStock.toFixed(2)} {selectedDetailVariant.unitName}
                          </td>
                          <td className="py-2.5 px-3 text-right font-bold text-slate-900">
                            <span
                              className={
                                b.availableStock <= 0
                                  ? 'text-rose-600'
                                  : b.availableStock <= b.minStockLevel
                                  ? 'text-amber-600'
                                  : 'text-emerald-700'
                              }
                            >
                              {b.availableStock.toFixed(2)} {selectedDetailVariant.unitName}
                            </span>
                          </td>
                          <td className="py-2.5 px-3 text-right font-semibold text-slate-800">
                            ₹{b.stockValue.toLocaleString('en-IN', { maximumFractionDigits: 2 })}
                          </td>
                          <td className="py-2.5 px-3 text-center">
                            <span
                              className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                                b.status === 'OutOfStock'
                                  ? 'bg-rose-100 text-rose-800'
                                  : b.status === 'LowStock'
                                  ? 'bg-amber-100 text-amber-800'
                                  : 'bg-emerald-100 text-emerald-800'
                              }`}
                            >
                              {b.status}
                            </span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                    <tfoot className="bg-slate-50 font-bold border-t border-slate-200">
                      <tr>
                        <td className="py-2.5 px-3 text-slate-900">Total Across All Branches</td>
                        <td className="py-2.5 px-3 text-right text-slate-900">
                          {selectedDetailVariant.totalCurrentStock.toFixed(2)} {selectedDetailVariant.unitName}
                        </td>
                        <td className="py-2.5 px-3 text-right text-emerald-700 font-black">
                          {selectedDetailVariant.totalAvailableStock.toFixed(2)} {selectedDetailVariant.unitName}
                        </td>
                        <td className="py-2.5 px-3 text-right text-slate-900 font-black">
                          ₹{selectedDetailVariant.totalStockValue.toLocaleString('en-IN', { maximumFractionDigits: 2 })}
                        </td>
                        <td></td>
                      </tr>
                    </tfoot>
                  </table>
                </div>
              </div>
            </div>

            <div className="flex justify-end pt-4 border-t border-slate-100">
              <button
                onClick={() => setSelectedDetailVariant(null)}
                className="px-4 py-2 bg-slate-800 text-white font-semibold rounded-lg hover:bg-slate-900 text-xs"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}

      {/* MODAL: NEW STOCK ADJUSTMENT */}
      {showAdjModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-lg w-full p-6 border border-slate-200 max-h-[92vh] overflow-y-auto">
            <div className="flex items-center justify-between mb-4">
              <h3 className="text-base font-bold text-slate-900 flex items-center space-x-2">
                <AlertTriangle className="w-5 h-5 text-amber-600" />
                <span>Record Stock Adjustment</span>
              </h3>
              <button
                type="button"
                onClick={() => setShowAdjModal(false)}
                className="text-slate-400 hover:text-slate-600"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            {adjError && (
              <div className="mb-4 p-3 bg-rose-50 border border-rose-200 rounded-lg text-xs text-rose-800">
                {adjError}
              </div>
            )}

            <form onSubmit={handleCreateAdjustment} className="space-y-4 text-xs">
              {/* Select Branch */}
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Target Branch *</label>
                <select
                  value={adjBranchId}
                  onChange={(e) => setAdjBranchId(e.target.value)}
                  required
                  disabled={user?.branches?.length === 1}
                  className="w-full border border-slate-300 rounded-lg p-2 focus:ring-1 focus:ring-indigo-500 disabled:bg-slate-100 disabled:text-slate-700"
                >
                  <option value="">-- Choose Branch --</option>
                  {user?.branches?.map((b) => (
                    <option key={b.branchId} value={b.branchId}>
                      {b.branchCode} - {b.branchName} ({b.companyName || (b.branchCode.startsWith('TSTP') ? 'T.S. Tharun Paints' : 'UniTech')})
                    </option>
                  ))}
                </select>
              </div>

              {/* Searchable Product Variant Selector */}
              <div className="relative">
                <label className="block text-slate-700 font-semibold mb-1">
                  Search &amp; Select Product Variant *
                </label>

                {selectedAdjVariant && !adjPickerOpen ? (
                  <div className="flex items-center justify-between border border-indigo-300 bg-indigo-50/60 rounded-lg px-3 py-2">
                    <div className="min-w-0 pr-2">
                      <div className="font-bold text-slate-900 truncate">
                        {selectedAdjVariant.productName} ({selectedAdjVariant.variantName})
                        {selectedAdjVariant.aliasName && (
                          <span className="ml-1.5 text-[10px] font-semibold text-indigo-700 bg-white border border-indigo-200 px-1.5 py-0.5 rounded">
                            {selectedAdjVariant.aliasName}
                          </span>
                        )}
                      </div>
                      <div className="text-[11px] text-slate-600 flex flex-wrap items-center gap-x-2 gap-y-0.5 mt-0.5">
                        <span className="font-mono font-semibold text-indigo-700">SKU: {selectedAdjVariant.sku}</span>
                        {selectedAdjVariant.categoryName && (
                          <span className="px-1.5 py-0.5 rounded bg-amber-50 border border-amber-200 text-amber-800 font-bold text-[10px]">
                            {selectedAdjVariant.categoryName}
                          </span>
                        )}
                        {selectedAdjVariant.brandName && (
                          <span>• {selectedAdjVariant.brandName}</span>
                        )}
                        <span>
                          • Branch Stock:{' '}
                          <strong>
                            {selectedAdjVariant.branchStocks.find((bs) => bs.branchId === adjBranchId)?.availableStock ?? 0}{' '}
                            {selectedAdjVariant.unitName}
                          </strong>
                        </span>
                      </div>
                    </div>
                    <button
                      type="button"
                      onClick={() => {
                        setAdjPickerOpen(true);
                        setAdjProductSearch('');
                      }}
                      className="px-2.5 py-1 bg-white border border-indigo-200 hover:bg-indigo-100 text-indigo-700 font-semibold rounded-md text-[11px] shrink-0 cursor-pointer"
                    >
                      Change
                    </button>
                  </div>
                ) : (
                  <div className="space-y-1.5">
                    <div className="relative">
                      <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5 pointer-events-none" />
                      <input
                        type="text"
                        value={adjProductSearch}
                        onFocus={() => setAdjPickerOpen(true)}
                        onChange={(e) => {
                          setAdjProductSearch(e.target.value);
                          setAdjPickerOpen(true);
                        }}
                        placeholder="Search anywhere in name, alias, variant, brand, category, SKU..."
                        className="w-full pl-8 pr-8 py-2 border border-slate-300 rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-indigo-500 outline-none"
                      />
                      {adjProductSearch && (
                        <button
                          type="button"
                          onClick={() => setAdjProductSearch('')}
                          className="absolute right-2.5 top-2.5 text-slate-400 hover:text-slate-700"
                        >
                          <X className="w-3.5 h-3.5" />
                        </button>
                      )}
                    </div>

                    {/* Brand & Category filters inside Stock Adjustment picker */}
                    <div className="grid grid-cols-2 gap-1.5">
                      <select
                        value={adjCategoryFilter}
                        onChange={(e) => {
                          setAdjCategoryFilter(e.target.value);
                          setAdjPickerOpen(true);
                        }}
                        className="w-full border border-slate-200 rounded-lg px-2 py-1.5 text-[11px] bg-slate-50 font-medium text-slate-700 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                      >
                        <option value="">All Categories</option>
                        {adjCategoryOptions.map((cat) => (
                          <option key={cat} value={cat}>{cat}</option>
                        ))}
                      </select>
                      <select
                        value={adjBrandFilter}
                        onChange={(e) => {
                          setAdjBrandFilter(e.target.value);
                          setAdjPickerOpen(true);
                        }}
                        className="w-full border border-slate-200 rounded-lg px-2 py-1.5 text-[11px] bg-slate-50 font-medium text-slate-700 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                      >
                        <option value="">All Brands</option>
                        {adjBrandOptions.map((br) => (
                          <option key={br} value={br}>{br}</option>
                        ))}
                      </select>
                    </div>

                    <div className="border border-slate-200 rounded-lg max-h-48 overflow-y-auto divide-y divide-slate-100 bg-white shadow-sm">
                      {filteredAdjVariants.length === 0 ? (
                        <div className="p-3 text-center text-slate-500">
                          No matching products found for &ldquo;{adjProductSearch}&rdquo;.
                        </div>
                      ) : (
                        filteredAdjVariants.map((s) => {
                          const branchAvail =
                            s.branchStocks.find((bs) => bs.branchId === adjBranchId)?.availableStock ?? 0;
                          const isSelected = s.productVariantId === selectedVariantId;
                          return (
                            <button
                              key={s.productVariantId}
                              type="button"
                              onClick={() => handleSelectAdjVariant(s.productVariantId)}
                              className={`w-full text-left px-3 py-2 flex items-center justify-between hover:bg-indigo-50 transition cursor-pointer ${
                                isSelected ? 'bg-indigo-50/90' : ''
                              }`}
                            >
                              <div className="min-w-0 pr-2">
                                <div className="font-semibold text-slate-900 truncate">
                                  {s.productName}{' '}
                                  <span className="text-slate-500 font-normal">({s.variantName})</span>
                                  {s.aliasName && (
                                    <span className="ml-1.5 text-[9px] font-semibold text-indigo-700 bg-indigo-50 border border-indigo-200 px-1 py-0.5 rounded">
                                      {s.aliasName}
                                    </span>
                                  )}
                                </div>
                                <div className="text-[10px] text-slate-500 flex flex-wrap items-center gap-x-1.5 gap-y-0.5 mt-0.5">
                                  {s.categoryName && (
                                    <span className="px-1.5 py-0.2 rounded bg-amber-50 border border-amber-200 text-amber-800 font-bold">
                                      {s.categoryName}
                                    </span>
                                  )}
                                  <span className="font-mono">{s.sku}</span>
                                  {s.brandName && (
                                    <>
                                      <span>•</span>
                                      <span>{s.brandName}</span>
                                    </>
                                  )}
                                  <span>•</span>
                                  <span>Sell ₹{s.sellingPrice}</span>
                                </div>
                              </div>
                              <div className="text-right shrink-0">
                                <span
                                  className={`inline-block px-2 py-0.5 rounded font-bold text-[10px] ${
                                    branchAvail <= 0
                                      ? 'bg-rose-50 text-rose-700 border border-rose-200'
                                      : 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                                  }`}
                                >
                                  {branchAvail} {s.unitName}
                                </span>
                              </div>
                            </button>
                          );
                        })
                      )}
                    </div>
                  </div>
                )}
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Adjustment Type *</label>
                  <select
                    value={adjType}
                    onChange={(e) => setAdjType(Number(e.target.value))}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  >
                    <option value={1}>Increase (+ In)</option>
                    <option value={2}>Decrease (- Out)</option>
                  </select>
                </div>

                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Reason *</label>
                  <select
                    value={adjReason}
                    onChange={(e) => setAdjReason(Number(e.target.value))}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  >
                    <option value={7}>New Stock</option>
                    <option value={1}>Stock Count Correction</option>
                    <option value={2}>Damaged Products</option>
                    <option value={3}>Expired Products</option>
                    <option value={4}>Internal Use</option>
                    <option value={5}>Other Reason</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Quantity *</label>
                  <QuantityStepper
                    value={adjQty}
                    min={1}
                    step={1}
                    size="md"
                    required
                    ariaLabel="Adjustment quantity"
                    onChange={setAdjQty}
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Unit Cost / Purchase (₹)</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    value={adjCost}
                    onChange={(e) => setAdjCost(Number(e.target.value))}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              {/* Selling Price & Include / Non-Include GST Toggle */}
              <div className="bg-slate-50 border border-slate-200 rounded-lg p-3 space-y-2">
                <div className="flex items-center justify-between gap-2">
                  <label className="block text-slate-700 font-semibold">
                    Supplier List / Selling Price (₹)
                  </label>
                  <div
                    className="inline-flex rounded-lg border border-slate-300 bg-white p-0.5 text-[11px] font-semibold"
                    role="group"
                    aria-label="Selling Price GST Mode"
                  >
                    <button
                      type="button"
                      onClick={() => setAdjSellingGstInclusive(true)}
                      className={`px-2.5 py-1 rounded-md transition cursor-pointer ${
                        adjSellingGstInclusive
                          ? 'bg-indigo-600 text-white shadow-2xs'
                          : 'text-slate-600 hover:text-slate-900'
                      }`}
                    >
                      Include GST
                    </button>
                    <button
                      type="button"
                      onClick={() => setAdjSellingGstInclusive(false)}
                      className={`px-2.5 py-1 rounded-md transition cursor-pointer ${
                        !adjSellingGstInclusive
                          ? 'bg-emerald-600 text-white shadow-2xs'
                          : 'text-slate-600 hover:text-slate-900'
                      }`}
                    >
                      Non-Include GST
                    </button>
                  </div>
                </div>

                <input
                  type="number"
                  step="0.01"
                  min="0"
                  value={adjSellingPrice}
                  onChange={(e) => setAdjSellingPrice(Number(e.target.value))}
                  placeholder="Enter supplier selling price"
                  className="w-full border border-slate-300 bg-white rounded-lg p-2 font-mono font-semibold text-slate-900 focus:ring-1 focus:ring-indigo-500"
                />

                {adjSellingPrice > 0 && (
                  <div className="flex flex-wrap items-center justify-between gap-1 text-[11px] text-slate-600 pt-0.5">
                    <span>
                      GST {selectedAdjGstRate}% ({adjSellingGstInclusive ? 'Already included' : 'Added on save'}):
                    </span>
                    <span className="font-mono font-bold text-indigo-700">
                      Catalog Selling Price (Incl. GST): ₹{computedAdjCatalogSellingPrice.toFixed(2)}
                    </span>
                  </div>
                )}
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">
                  Notes / Audit Justification {adjReason === 5 ? '*' : ''}
                </label>
                <textarea
                  rows={2}
                  value={adjNotes}
                  onChange={(e) => setAdjNotes(e.target.value)}
                  placeholder="e.g. Paint tin damaged during unloading or physical count adjustment"
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="bg-amber-50 p-2.5 rounded-lg border border-amber-200 text-[11px] text-amber-800">
                ⚠️ This adjustment will be permanently recorded in the append-only stock ledger with your user credentials and timestamp.
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowAdjModal(false)}
                  disabled={adjSubmitting}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={adjSubmitting}
                  className="px-4 py-2 bg-amber-600 text-white font-semibold rounded-lg hover:bg-amber-700 disabled:opacity-50"
                >
                  {adjSubmitting ? 'Posting...' : 'Post Adjustment'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: BRANCH TRANSFER */}
      {showTransferModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <ArrowRightLeft className="w-5 h-5 text-indigo-600" />
              <span>Create Draft Stock Transfer</span>
            </h3>

            <form onSubmit={handleCreateTransfer} className="space-y-4 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Destination Branch *</label>
                <select
                  value={destBranchId}
                  onChange={(e) => setDestBranchId(e.target.value)}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2 focus:ring-1 focus:ring-indigo-500"
                >
                  <option value="">-- Choose destination --</option>
                  {user?.branches
                    ?.filter((b) => b.branchId !== effectiveBranchId)
                    .map((b) => (
                      <option key={b.branchId} value={b.branchId}>
                        {b.branchCode} - {b.branchName}
                      </option>
                    ))}
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Product Variant *</label>
                <select
                  value={selectedVariantId}
                  onChange={(e) => setSelectedVariantId(e.target.value)}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Choose product --</option>
                  {consolidatedStock.map((s) => (
                    <option key={s.productVariantId} value={s.productVariantId}>
                      {s.productName} ({s.variantName}) [Avail: {s.totalAvailableStock}]
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Transfer Quantity *</label>
                <QuantityStepper
                  value={transferQty}
                  min={1}
                  step={1}
                  size="md"
                  required
                  ariaLabel="Transfer quantity"
                  onChange={setTransferQty}
                />
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Transfer Notes</label>
                <input
                  type="text"
                  value={transferNotes}
                  onChange={(e) => setTransferNotes(e.target.value)}
                  placeholder="e.g. Stock replenishment for project order"
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowTransferModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 text-white font-semibold rounded-lg hover:bg-indigo-700"
                >
                  Create Transfer
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL: PHYSICAL STOCK COUNT */}
      {showCountModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <ClipboardCheck className="w-5 h-5 text-slate-800" />
              <span>Record Physical Stock Count</span>
            </h3>

            <form onSubmit={handleCreateStockCount} className="space-y-4 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Product Variant *</label>
                <select
                  value={selectedVariantId}
                  onChange={(e) => handleSelectAdjVariant(e.target.value)}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2 focus:ring-1 focus:ring-indigo-500"
                >
                  <option value="">-- Choose product --</option>
                  {consolidatedStock.map((s) => (
                    <option key={s.productVariantId} value={s.productVariantId}>
                      {s.productName} ({s.variantName}) [System Stock: {s.totalCurrentStock}]
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Physical Verified Quantity *</label>
                <QuantityStepper
                  value={countPhysicalQty}
                  min={0}
                  step={1}
                  size="md"
                  required
                  ariaLabel="Physical verified quantity"
                  onChange={setCountPhysicalQty}
                />
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Remarks</label>
                <input
                  type="text"
                  value={countNotes}
                  onChange={(e) => setCountNotes(e.target.value)}
                  placeholder="e.g. End of month physical audit count"
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowCountModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-slate-800 text-white font-semibold rounded-lg hover:bg-slate-900"
                >
                  Save Count
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
      {showBulkModal && (
        <BulkStockPriceModal
          onClose={() => setShowBulkModal(false)}
          onSuccess={() => {
            loadSummary();
            loadTabData();
          }}
          initialBranchId={effectiveBranchId}
        />
      )}
    </div>
  );
};

export default InventoryPage;

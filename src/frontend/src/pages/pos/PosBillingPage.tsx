import React, { useState, useEffect, useRef, useMemo } from 'react';
import { useAuth } from '../../context/AuthContext';
import { useFeatures } from '../../context/FeatureConfigContext';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import api from '../../api/client';
import { A4InvoiceModal } from '../../components/A4InvoiceModal';
import { ReturnExchangeModal } from '../../components/ReturnExchangeModal';
import { ReturnExchangeBillModal } from '../../components/ReturnExchangeBillModal';
import { SalesReturnDto } from '../../utils/returns';
import BrandLogo from '../../components/BrandLogo';
import CustomerFormModal from '../../components/CustomerFormModal';
import { WhatsAppShareModal } from '../../components/WhatsAppShareModal';
import { formatInvoiceWhatsAppMessage } from '../../utils/whatsapp';
import {
  CustomerRecord,
  getVerificationBadgeStyle,
  getGstinBillingWarning
} from '../../utils/gstin';
import { getCategoryDepartment } from '../catalogue/ProductsPage';
import {
  ScanBarcode,
  Search,
  ShoppingCart,
  Trash2,
  Plus,
  Minus,
  PauseCircle,
  PlayCircle,
  CreditCard,
  Printer,
  History,
  X,
  Percent,
  CheckCircle2,
  RefreshCw,
  UserPlus,
  MapPin,
  Phone,
  Building2,
  User,
  Check,
  AlertTriangle,
  ShieldCheck,
  Pencil,
  RotateCcw,
  MessageCircle
} from 'lucide-react';

interface ProductLookupItem {
  id?: string;
  productId: string;
  name?: string;
  productName?: string;
  code?: string;
  hsnCode?: string;
  categoryName: string;
  brandName?: string;
  variantId: string;
  variantName: string;
  sku: string;
  barcode?: string;
  sellingPrice: number;
  mrp: number;
  unitName?: string;
  unitSymbol?: string;
  allowDecimals: boolean;
  taxRatePercentage: number;
  currentStock?: number;
}

interface CartItem {
  variantId: string;
  productId: string;
  productName: string;
  variantName: string;
  sku: string;
  barcode?: string;
  hsnCode?: string;
  unitName: string;
  quantity: number;
  unitPrice: number;
  increasePercentage: number;
  discountMode: 'PCT' | 'AMT';
  discountPercentage: number;
  discountAmount: number;
  taxRatePercentage: number;
  lineTotal: number;
}

const DEFAULT_INCREASE_PERCENTAGE = 0;

function getEffectiveUnitPrice(item: Pick<CartItem, 'unitPrice' | 'increasePercentage'>): number {
  const base = Math.max(0, Number(item.unitPrice) || 0);
  const inc = Number(item.increasePercentage) || 0;
  return Math.round(base * (1 + inc / 100) * 100) / 100;
}

function formatCartQty(qty: number): string {
  const n = Number(qty || 0);
  return Number.isInteger(n) ? String(n) : Number(n.toFixed(2)).toString();
}

function recalculateCartLine(
  item: CartItem,
  overrides: Partial<
    Pick<CartItem, 'quantity' | 'unitPrice' | 'increasePercentage' | 'discountMode' | 'discountPercentage' | 'discountAmount'>
  > = {}
): CartItem {
  const rawQty = overrides.quantity ?? item.quantity;
  const quantity = Math.max(1, Math.round(Number.isFinite(rawQty) ? rawQty : 1));
  const unitPrice = Math.max(0, overrides.unitPrice ?? item.unitPrice);
  const increasePercentage = overrides.increasePercentage ?? item.increasePercentage;
  const discountMode = overrides.discountMode ?? item.discountMode ?? 'PCT';

  const effectiveRate = getEffectiveUnitPrice({ unitPrice, increasePercentage });
  const grossLine = Math.round(quantity * effectiveRate * 100) / 100;

  let discountPercentage = overrides.discountPercentage ?? item.discountPercentage;
  let discountAmount = overrides.discountAmount ?? item.discountAmount;

  if (discountMode === 'AMT') {
    discountAmount = Math.round(Math.max(0, Math.min(grossLine, discountAmount || 0)) * 100) / 100;
    discountPercentage = grossLine > 0 ? Math.round((discountAmount / grossLine) * 10000) / 100 : 0;
  } else {
    discountPercentage = Math.max(0, Math.min(100, discountPercentage || 0));
    discountAmount =
      discountPercentage > 0 ? Math.round(grossLine * (discountPercentage / 100) * 100) / 100 : 0;
  }

  const lineTotal = Math.round(Math.max(0, grossLine - discountAmount) * 100) / 100;

  return {
    ...item,
    quantity,
    unitPrice,
    increasePercentage,
    discountMode,
    discountPercentage,
    discountAmount,
    lineTotal,
  };
}

type Customer = CustomerRecord;

interface HeldSale {
  id: string;
  invoiceNumber: string;
  invoiceDate: string;
  customerName: string;
  grandTotal: number;
  items: any[];
}

export const PosBillingPage: React.FC = () => {
  const { selectedBranchId, setSelectedBranchId, selectedBranch, user } = useAuth();
  const { hasFeature } = useFeatures();
  const canEditBill = hasFeature('bill.edit');

  const branchesByCompany = useMemo(() => {
    const map: { [header: string]: NonNullable<typeof user>['branches'] } = {};
    if (!user?.branches) return map;

    user.branches.forEach((b) => {
      const header = b.companyName && b.companyGstin
        ? `${b.companyName} [${b.companyGstin}]`
        : (b.companyName || 'Branches');
      if (!map[header]) map[header] = [];
      map[header].push(b);
    });
    return map;
  }, [user?.branches]);

  // Search & Barcode
  const [barcodeInput, setBarcodeInput] = useState<string>('');
  const [searchQuery, setSearchQuery] = useState<string>('');
  const [searchResults, setSearchResults] = useState<ProductLookupItem[]>([]);
  const [isSearching, setIsSearching] = useState<boolean>(false);
  const [selectedDeptFilter, setSelectedDeptFilter] = useState<'ALL' | 'PAINT' | 'ELECTRICAL' | 'PLUMBING' | 'CHEMICALS'>('ALL');
  const barcodeInputRef = useRef<HTMLInputElement>(null);

  // Cart & Document settings
  const [cart, setCart] = useState<CartItem[]>([]);
  const [documentType, setDocumentType] = useState<number>(1); // 1 = GstTaxInvoice, 2 = NonGstRetailBill
  const [defaultIncreasePct, setDefaultIncreasePct] = useState<number>(DEFAULT_INCREASE_PERCENTAGE);
  const [billDiscountMode, setBillDiscountMode] = useState<'PCT' | 'AMT'>('PCT');
  const [billDiscountPercentage, setBillDiscountPercentage] = useState<number>(0);
  const [billDiscountAmount, setBillDiscountAmount] = useState<number>(0);
  const [eWayBillNumber, setEWayBillNumber] = useState<string>('');
  const [vehicleDetails, setVehicleDetails] = useState<string>('');

  // Customer & Add/Edit Customer Modal
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [selectedCustomerId, setSelectedCustomerId] = useState<string>('');
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customerName, setCustomerName] = useState<string>('Walk-in Customer');
  const [customerLegalName, setCustomerLegalName] = useState<string>('');
  const [customerTradeName, setCustomerTradeName] = useState<string>('');
  const [customerPhone, setCustomerPhone] = useState<string>('');
  const [customerGstin, setCustomerGstin] = useState<string>('');
  const [customerBillingAddress, setCustomerBillingAddress] = useState<string>('');
  const [customerDeliveryAddress, setCustomerDeliveryAddress] = useState<string>('');
  const [customerSearchQuery, setCustomerSearchQuery] = useState<string>('');
  const [isCustomerDropdownOpen, setIsCustomerDropdownOpen] = useState<boolean>(false);
  const customerDropdownRef = useRef<HTMLDivElement>(null);
  const [showAddCustomerModal, setShowAddCustomerModal] = useState<boolean>(false);
  const [editingCustomerInPos, setEditingCustomerInPos] = useState<Customer | null>(null);
  const [customerModalDefaultName, setCustomerModalDefaultName] = useState<string>('');

  // Held Bills
  const [heldSales, setHeldSales] = useState<HeldSale[]>([]);
  const [showHeldDrawer, setShowHeldDrawer] = useState<boolean>(false);

  // Payment Modal
  const [showPaymentModal, setShowPaymentModal] = useState<boolean>(false);
  const [paymentMethod, setPaymentMethod] = useState<number>(1); // 1=Cash, 2=UPI, 3=Card, 4=Credit, 5=Split
  const [cashTendered, setCashTendered] = useState<number>(0);
  const [upiRef, setUpiRef] = useState<string>('');
  const [splitCash, setSplitCash] = useState<number>(0);
  const [splitUpi, setSplitUpi] = useState<number>(0);
  const [isCreditLimitOverride, setIsCreditLimitOverride] = useState<boolean>(false);
  const [creditLimitOverrideReason, setCreditLimitOverrideReason] = useState<string>('');
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);

  // Completed Invoice & Print Modal
  const [lastInvoice, setLastInvoice] = useState<any | null>(null);
  const [showInvoiceModal, setShowInvoiceModal] = useState<boolean>(false);
  const [autoPrintInvoice, setAutoPrintInvoice] = useState<boolean>(false);

  // Sales History Modal
  const [showHistoryModal, setShowHistoryModal] = useState<boolean>(false);
  const [salesHistory, setSalesHistory] = useState<any[]>([]);
  const [historySearch, setHistorySearch] = useState<string>('');
  const historyTable = useTableSort(salesHistory);

  // Post-Checkout Return & Exchange Modals
  const [showReturnModal, setShowReturnModal] = useState<boolean>(false);
  const [returnTargetSale, setReturnTargetSale] = useState<any | null>(null);
  const [activeReturnBill, setActiveReturnBill] = useState<SalesReturnDto | null>(null);

  // Edit Completed Bill & Quick WhatsApp Share State
  const [editingSaleId, setEditingSaleId] = useState<string | null>(null);
  const [editingInvoiceNumber, setEditingInvoiceNumber] = useState<string>('');
  const [whatsAppTargetSale, setWhatsAppTargetSale] = useState<any | null>(null);

  useEffect(() => {
    if (!selectedBranchId && user?.branches && user.branches.length > 0) {
      const defaultBr = user.branches.find((b) => b.isDefault) || user.branches[0];
      if (defaultBr) {
        setSelectedBranchId(defaultBr.branchId);
      }
    }
  }, [selectedBranchId, user?.branches, setSelectedBranchId]);

  useEffect(() => {
    loadCustomers();
    loadHeldSales();
    barcodeInputRef.current?.focus();
  }, [selectedBranchId]);

  useEffect(() => {
    if (searchQuery.trim().length >= 2) {
      const controller = new AbortController();
      const delayDebounce = setTimeout(async () => {
        setIsSearching(true);
        try {
          const res = await api.get('/products/lookup', {
            params: { search: searchQuery.trim(), branchId: selectedBranchId },
            signal: controller.signal,
          });
          setSearchResults(res.data);
        } catch (err: any) {
          if (err.name !== 'CanceledError' && err.code !== 'ERR_CANCELED') {
            console.error('Lookup failed', err);
          }
        } finally {
          setIsSearching(false);
        }
      }, 200);
      return () => {
        clearTimeout(delayDebounce);
        controller.abort();
      };
    } else {
      setSearchResults([]);
    }
  }, [searchQuery, selectedBranchId]);

  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (customerDropdownRef.current && !customerDropdownRef.current.contains(event.target as Node)) {
        setIsCustomerDropdownOpen(false);
      }
    };
    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, []);

  const handleSelectCustomer = (c: Customer) => {
    setSelectedCustomerId(c.id);
    setSelectedCustomer(c);
    setCustomerName(c.name);
    setCustomerLegalName(c.legalName || '');
    setCustomerTradeName(c.tradeName || '');
    setCustomerPhone(c.phone || '');
    setCustomerGstin(c.gstin || '');
    const billingAddr = c.billingAddress || c.address || c.registeredAddress || '';
    setCustomerBillingAddress(billingAddr);
    setCustomerDeliveryAddress(c.deliveryAddress?.trim() ? c.deliveryAddress : billingAddr);
    setCustomerSearchQuery('');
    setIsCustomerDropdownOpen(false);
  };

  const handleResetToWalkIn = () => {
    setSelectedCustomerId('');
    setSelectedCustomer(null);
    setCustomerName('Walk-in Customer');
    setCustomerLegalName('');
    setCustomerTradeName('');
    setCustomerPhone('');
    setCustomerGstin('');
    setCustomerBillingAddress('');
    setCustomerDeliveryAddress('');
    setCustomerSearchQuery('');
    setIsCustomerDropdownOpen(false);
  };

  const handleOpenAddCustomerWithQuery = () => {
    const query = customerSearchQuery.trim();
    setEditingCustomerInPos(null);
    setCustomerModalDefaultName(/^\+?\d[\d\s-]{6,}$/.test(query) ? '' : query);
    setIsCustomerDropdownOpen(false);
    setShowAddCustomerModal(true);
  };

  const handleCustomerModalSaved = (saved: Customer) => {
    setCustomers((prev) => {
      const idx = prev.findIndex((p) => p.id === saved.id);
      if (idx >= 0) {
        const clone = [...prev];
        clone[idx] = saved;
        return clone;
      }
      return [saved, ...prev];
    });
    handleSelectCustomer(saved);
  };

  const loadCustomers = async () => {
    try {
      const res = await api.get('/customers');
      setCustomers(res.data);
    } catch (err) {
      console.error('Failed to load customers', err);
    }
  };

  const loadHeldSales = async () => {
    if (!selectedBranchId) return;
    try {
      const res = await api.get('/sales/held', { params: { branchId: selectedBranchId } });
      setHeldSales(res.data);
    } catch (err) {
      console.error('Failed to load held sales', err);
    }
  };

  const loadSalesHistory = async (searchStr?: string) => {
    if (!selectedBranchId) return;
    try {
      const params: Record<string, any> = { branchId: selectedBranchId };
      if (searchStr && searchStr.trim()) params.search = searchStr.trim();
      const res = await api.get('/sales', { params });
      setSalesHistory(res.data);
      setShowHistoryModal(true);
    } catch (err) {
      console.error('Failed to load sales history', err);
    }
  };

  // Barcode Instant Scan
  const handleBarcodeSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!barcodeInput.trim()) return;

    try {
      const res = await api.get('/products/lookup', {
        params: { barcode: barcodeInput.trim(), branchId: selectedBranchId },
      });

      if (res.data && res.data.length > 0) {
        addItemToCart(res.data[0]);
        setBarcodeInput('');
      } else {
        alert(`No product found with barcode: ${barcodeInput}`);
      }
    } catch (err) {
      console.error('Barcode lookup failed', err);
    }
  };

  const addItemToCart = (item: ProductLookupItem) => {
    setCart((prev) => {
      const existingIndex = prev.findIndex((c) => c.variantId === item.variantId);
      if (existingIndex >= 0) {
        const updated = [...prev];
        updated[existingIndex] = recalculateCartLine(updated[existingIndex], {
          quantity: updated[existingIndex].quantity + 1,
        });
        return updated;
      } else {
        const newItem: CartItem = {
          variantId: item.variantId,
          productId: item.productId,
          productName: item.productName || item.name || 'Product',
          variantName: item.variantName,
          sku: item.sku,
          barcode: item.barcode,
          hsnCode: item.hsnCode,
          unitName: item.unitSymbol || item.unitName || 'pc',
          quantity: 1,
          unitPrice: item.sellingPrice,
          increasePercentage: defaultIncreasePct,
          discountMode: 'PCT',
          discountPercentage: 0,
          discountAmount: 0,
          taxRatePercentage: Number(item.taxRatePercentage ?? 0),
          lineTotal: 0,
        };
        return [...prev, recalculateCartLine(newItem)];
      }
    });
    setSearchQuery('');
    setSearchResults([]);
    barcodeInputRef.current?.focus();
  };

  const updateQuantity = (index: number, newQty: number) => {
    const safeQty = Math.max(1, Math.round(Number.isFinite(newQty) ? newQty : 1));
    setCart((prev) => {
      const updated = [...prev];
      updated[index] = recalculateCartLine(updated[index], { quantity: safeQty });
      return updated;
    });
  };

  const updateUnitPrice = (index: number, price: number) => {
    setCart((prev) => {
      const updated = [...prev];
      updated[index] = recalculateCartLine(updated[index], { unitPrice: Math.max(0, price) });
      return updated;
    });
  };

  const updateIncreasePercentage = (index: number, incPct: number) => {
    setCart((prev) => {
      const updated = [...prev];
      updated[index] = recalculateCartLine(updated[index], { increasePercentage: incPct });
      return updated;
    });
  };

  const applyDefaultIncreaseToAll = (incPct: number) => {
    setDefaultIncreasePct(incPct);
    setCart((prev) => prev.map((item) => recalculateCartLine(item, { increasePercentage: incPct })));
  };

  const updateDiscount = (index: number, val: number) => {
    setCart((prev) => {
      const updated = [...prev];
      const current = updated[index];
      const safeVal = Number.isFinite(val) ? Math.max(0, val) : 0;
      if (current.discountMode === 'AMT') {
        updated[index] = recalculateCartLine(current, { discountAmount: safeVal });
      } else {
        updated[index] = recalculateCartLine(current, { discountPercentage: Math.min(100, safeVal) });
      }
      return updated;
    });
  };

  const updateLineDiscountMode = (index: number, mode: 'PCT' | 'AMT') => {
    setCart((prev) => {
      const updated = [...prev];
      const current = updated[index];
      if (current.discountMode === mode) return prev;
      updated[index] = recalculateCartLine(current, {
        discountMode: mode,
        discountPercentage: mode === 'PCT' ? current.discountPercentage : 0,
        discountAmount: mode === 'AMT' ? current.discountAmount : 0,
      });
      return updated;
    });
  };

  const removeItem = (index: number) => {
    setCart((prev) => prev.filter((_, i) => i !== index));
  };

  // Memoized Cart Financial Calculations
  const { grossSubTotal, totalItemDiscounts, calculatedBillDiscount, estimatedTaxable, estimatedGst, grandTotal, roundOff } = useMemo(() => {
    const gross = Math.round(cart.reduce((sum, item) => sum + item.quantity * getEffectiveUnitPrice(item), 0) * 100) / 100;
    const itemDisc = Math.round(cart.reduce((sum, item) => sum + item.discountAmount, 0) * 100) / 100;
    const afterItemDisc = Math.max(0, gross - itemDisc);
    const billDisc =
      billDiscountMode === 'AMT'
        ? Math.round(Math.max(0, Math.min(afterItemDisc, billDiscountAmount || 0)) * 100) / 100
        : billDiscountPercentage > 0
        ? Math.round(afterItemDisc * (Math.min(100, Math.max(0, billDiscountPercentage)) / 100) * 100) / 100
        : 0;

    const net = Math.round(Math.max(0, gross - itemDisc - billDisc) * 100) / 100;
    const total = Math.round(net);
    const round = Math.round((total - net) * 100) / 100;

    // Tax-inclusive breakdown preview when GST Tax Invoice is active
    let taxableSum = 0;
    let taxSum = 0;
    if (documentType === 1 && net > 0) {
      const discountRatio = gross - itemDisc > 0 ? net / (gross - itemDisc) : 1;
      cart.forEach((item) => {
        const effectiveLine = item.lineTotal * discountRatio;
        const rate = item.taxRatePercentage || 0;
        if (rate > 0) {
          const lineTaxable = effectiveLine / (1 + rate / 100);
          taxableSum += lineTaxable;
          taxSum += effectiveLine - lineTaxable;
        } else {
          taxableSum += effectiveLine;
        }
      });
    } else {
      taxableSum = net;
    }

    return {
      grossSubTotal: gross,
      totalItemDiscounts: itemDisc,
      calculatedBillDiscount: billDisc,
      estimatedTaxable: Math.round(taxableSum * 100) / 100,
      estimatedGst: Math.round(taxSum * 100) / 100,
      grandTotal: total,
      roundOff: round
    };
  }, [cart, billDiscountMode, billDiscountAmount, billDiscountPercentage, documentType]);

  // Open Checkout
  const handleOpenPayment = () => {
    if (cart.length === 0) {
      alert('Cart is empty. Please add items before checking out.');
      return;
    }
    if (!editingSaleId) {
      setCashTendered(grandTotal);
      setSplitCash(Math.floor(grandTotal / 2));
      setSplitUpi(grandTotal - Math.floor(grandTotal / 2));
    }
    setShowPaymentModal(true);
  };

  // Execute Checkout
  const handleCompleteSale = async () => {
    if (!selectedBranchId) {
      alert('Please select a branch before completing the sale.');
      return;
    }
    if (cart.length === 0) {
      alert('Cart is empty. Please add items before completing the sale.');
      return;
    }
    if (paymentMethod === 4 && !selectedCustomerId) {
      alert('Credit billing (Khata) requires selecting an existing registered customer. Walk-in customers cannot take credit.');
      return;
    }
    setIsSubmitting(true);

    try {
      const safeCashTendered = Number.isFinite(Number(cashTendered)) ? Math.max(0, Number(cashTendered)) : 0;
      const paymentsList = [];
      if (paymentMethod === 5) {
        // Split
        paymentsList.push({ paymentMethod: 1, amount: Number(splitCash) });
        paymentsList.push({ paymentMethod: 2, amount: Number(splitUpi), referenceNumber: upiRef });
      } else if (paymentMethod === 1) {
        // Cash
        paymentsList.push({ paymentMethod: 1, amount: safeCashTendered });
      } else if (paymentMethod === 4) {
        // Credit (Pay later / Khata)
        paymentsList.push({ paymentMethod: 4, amount: 0 });
      } else {
        paymentsList.push({ paymentMethod, amount: grandTotal, referenceNumber: upiRef });
      }

      const effectiveDeliveryAddress = customerDeliveryAddress.trim() || customerBillingAddress.trim() || null;

      const payload = {
        branchId: selectedBranchId,
        customerId: selectedCustomerId || null,
        documentType,
        customerName: customerName || 'Walk-in Customer',
        customerLegalName: customerLegalName || null,
        customerTradeName: customerTradeName || null,
        customerPhone: customerPhone || null,
        customerGstin: customerGstin || null,
        customerAddress: customerBillingAddress || null,
        customerBillingAddress: customerBillingAddress || null,
        customerDeliveryAddress: effectiveDeliveryAddress,
        customerVerificationStatusSnapshot: selectedCustomer?.verificationStatusLabel || null,
        billDiscountPercentage: billDiscountMode === 'PCT' ? billDiscountPercentage : 0,
        billDiscountAmount: billDiscountMode === 'AMT' ? calculatedBillDiscount : 0,
        eWayBillNumber: eWayBillNumber.trim() || null,
        vehicleDetails: vehicleDetails.trim() || null,
        primaryPaymentMethod: paymentMethod,
        paidAmount: paymentMethod === 4 ? 0 : (paymentMethod === 1 ? safeCashTendered : paymentMethod === 5 ? Number(splitCash) + Number(splitUpi) : grandTotal),
        isCreditLimitOverride,
        creditLimitOverrideReason: isCreditLimitOverride ? creditLimitOverrideReason : null,
        items: cart.map((i) => ({
          productVariantId: i.variantId,
          quantity: i.quantity,
          unitPrice: getEffectiveUnitPrice(i),
          increasePercentage: i.increasePercentage,
          discountPercentage: i.discountMode === 'PCT' ? i.discountPercentage : 0,
          discountAmount: i.discountMode === 'AMT' ? i.discountAmount : 0,
        })),
        payments: paymentsList,
      };

      const res = editingSaleId
        ? await api.put(`/sales/${editingSaleId}`, payload)
        : await api.post('/sales', payload);

      setLastInvoice(res.data);
      setAutoPrintInvoice(true);
      setShowPaymentModal(false);
      setShowInvoiceModal(true);
      setEditingSaleId(null);
      setEditingInvoiceNumber('');
      setIsCreditLimitOverride(false);
      setCreditLimitOverrideReason('');
      setCart([]);
      setBillDiscountMode('PCT');
      setBillDiscountPercentage(0);
      setBillDiscountAmount(0);
      setEWayBillNumber('');
      setVehicleDetails('');
      setCustomerName('Walk-in Customer');
      setCustomerLegalName('');
      setCustomerTradeName('');
      setCustomerPhone('');
      setCustomerGstin('');
      setCustomerBillingAddress('');
      setCustomerDeliveryAddress('');
      setSelectedCustomerId('');
      setSelectedCustomer(null);
      loadHeldSales();
      if (showHistoryModal) {
        loadSalesHistory(historySearch);
      }
    } catch (err: any) {
      alert(err.response?.data?.message || 'Checkout failed');
    } finally {
      setIsSubmitting(false);
    }
  };

  // Load Completed Bill into POS for Editing
  const handleStartEditBill = async (saleSummary: any) => {
    if (!saleSummary?.id) return;
    if (
      saleSummary.statusName === 'Cancelled' ||
      saleSummary.statusName === 'Refunded' ||
      saleSummary.statusName === 'PartiallyRefunded' ||
      Number(saleSummary.returnedAmount || 0) > 0
    ) {
      alert('Cancelled bills or bills with processed return/exchange items cannot be edited.');
      return;
    }
    try {
      const fullRes = await api.get(`/sales/${saleSummary.id}`);
      const sale = fullRes.data;
      if (sale.branchId && sale.branchId !== selectedBranchId) {
        setSelectedBranchId(sale.branchId);
      }
      setEditingSaleId(sale.id);
      setEditingInvoiceNumber(sale.invoiceNumber || '');
      setDocumentType(sale.documentType || 1);

      if (sale.customerId) {
        setSelectedCustomerId(sale.customerId);
        const matched = customers.find((c) => c.id === sale.customerId) || null;
        setSelectedCustomer(matched);
      } else {
        setSelectedCustomerId('');
        setSelectedCustomer(null);
      }

      const billingAddr = sale.customerBillingAddress || sale.customerAddress || '';
      setCustomerName(sale.customerName || 'Walk-in Customer');
      setCustomerSearchQuery(sale.customerId ? (sale.customerName || '') : '');
      setCustomerLegalName(sale.customerLegalName || '');
      setCustomerTradeName(sale.customerTradeName || '');
      setCustomerPhone(sale.customerPhone || '');
      setCustomerGstin(sale.customerGstin || '');
      setCustomerBillingAddress(billingAddr);
      setCustomerDeliveryAddress(sale.customerDeliveryAddress?.trim() ? sale.customerDeliveryAddress : billingAddr);

      const existingBillDiscPct = Number(sale.billDiscountPercentage) || 0;
      const existingBillDiscAmt = Number(sale.billDiscountAmount) || 0;
      const isAmtBillDisc = existingBillDiscAmt > 0 && existingBillDiscPct === 0;
      setBillDiscountMode(isAmtBillDisc ? 'AMT' : 'PCT');
      setBillDiscountPercentage(existingBillDiscPct);
      setBillDiscountAmount(isAmtBillDisc ? existingBillDiscAmt : 0);
      setEWayBillNumber(sale.eWayBillNumber || '');
      setVehicleDetails(sale.vehicleDetails || '');

      const loadedItems: CartItem[] = (sale.items || []).map((i: any) => {
        const pct = Number(i.discountPercentage) || 0;
        const amt = Number(i.discountAmount) || 0;
        const mode: 'PCT' | 'AMT' = amt > 0 && pct === 0 ? 'AMT' : 'PCT';
        return {
          variantId: i.productVariantId,
          productId: '',
          productName: i.productName,
          variantName: i.variantName || '',
          sku: i.sku || '',
          barcode: i.barcode,
          hsnCode: i.hsnCode,
          unitName: i.unitName || 'pc',
          quantity: Math.max(1, Math.round(Number(i.quantity) || 1)),
          unitPrice: Number(i.unitPrice) || 0,
          increasePercentage: 0,
          discountMode: mode,
          discountPercentage: pct,
          discountAmount: amt,
          taxRatePercentage: Number(i.taxRatePercentage) || 0,
          lineTotal: Number(i.lineTotal) || 0,
        };
      });
      setCart(loadedItems);

      const primaryPm = Number(sale.primaryPaymentMethod) || 1;
      setPaymentMethod(primaryPm);
      if (primaryPm === 1) {
        setCashTendered(sale.paidAmount != null ? Number(sale.paidAmount) : (Number(sale.grandTotal) || 0));
      } else if (primaryPm === 5 && Array.isArray(sale.payments)) {
        const cashPay = sale.payments.find((p: any) => Number(p.paymentMethod) === 1);
        const upiPay = sale.payments.find((p: any) => Number(p.paymentMethod) === 2);
        setSplitCash(Number(cashPay?.amount) || 0);
        setSplitUpi(Number(upiPay?.amount) || 0);
        setUpiRef(upiPay?.referenceNumber || '');
      } else if (primaryPm === 2 && Array.isArray(sale.payments)) {
        const upiPay = sale.payments.find((p: any) => Number(p.paymentMethod) === 2);
        setUpiRef(upiPay?.referenceNumber || '');
      }

      setShowHistoryModal(false);
      setShowInvoiceModal(false);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to load bill for editing');
    }
  };

  const handleCancelEditBill = () => {
    setEditingSaleId(null);
    setEditingInvoiceNumber('');
    setCart([]);
    setBillDiscountMode('PCT');
    setBillDiscountPercentage(0);
    setBillDiscountAmount(0);
    setEWayBillNumber('');
    setVehicleDetails('');
    handleResetToWalkIn();
  };

  // Hold Bill
  const handleHoldBill = async () => {
    if (cart.length === 0 || !selectedBranchId) return;
    try {
      await api.post('/sales/hold', {
        branchId: selectedBranchId,
        customerId: selectedCustomerId || null,
        documentType,
        customerName,
        customerPhone,
        customerBillingAddress: customerBillingAddress || null,
        customerDeliveryAddress: customerDeliveryAddress || null,
        eWayBillNumber: eWayBillNumber.trim() || null,
        vehicleDetails: vehicleDetails.trim() || null,
        items: cart.map((i) => ({
          productVariantId: i.variantId,
          quantity: i.quantity,
          unitPrice: getEffectiveUnitPrice(i),
          discountPercentage: i.discountMode === 'PCT' ? i.discountPercentage : 0,
          discountAmount: i.discountMode === 'AMT' ? i.discountAmount : 0,
        })),
      });
      setCart([]);
      setEWayBillNumber('');
      setVehicleDetails('');
      loadHeldSales();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to hold bill');
    }
  };

  // Resume Held Bill
  const handleResumeBill = async (held: HeldSale) => {
    try {
      const full = await api.get(`/sales/${held.id}`);
      const saleData = full.data;
      setCustomerName(saleData.customerName);
      setCustomerPhone(saleData.customerPhone || '');
      setCustomerBillingAddress(saleData.customerBillingAddress || saleData.customerAddress || '');
      setCustomerDeliveryAddress(saleData.customerDeliveryAddress || '');
      setEWayBillNumber(saleData.eWayBillNumber || '');
      setVehicleDetails(saleData.vehicleDetails || '');
      setDocumentType(saleData.documentType);

      const restoredCart: CartItem[] = saleData.items.map((i: any) => {
        const pct = Number(i.discountPercentage) || 0;
        const amt = Number(i.discountAmount) || 0;
        return {
          variantId: i.productVariantId,
          productId: '',
          productName: i.productName,
          variantName: i.variantName,
          sku: i.sku,
          barcode: i.barcode,
          hsnCode: i.hsnCode,
          unitName: i.unitName,
          quantity: Math.max(1, Math.round(Number(i.quantity) || 1)),
          unitPrice: i.unitPrice,
          increasePercentage: 0,
          discountMode: amt > 0 && pct === 0 ? 'AMT' : 'PCT',
          discountPercentage: pct,
          discountAmount: amt,
          taxRatePercentage: i.taxRatePercentage,
          lineTotal: i.lineTotal,
        };
      });

      setCart(restoredCart);
      await api.delete(`/sales/held/${held.id}`);
      loadHeldSales();
      setShowHeldDrawer(false);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to resume bill');
    }
  };

  return (
    <div className="h-[calc(100vh-4rem)] flex flex-col bg-slate-100 overflow-hidden min-w-0">
      {/* Top POS Action Toolbar (2-Row Responsive Layout - Zero Horizontal Overflow) */}
      <div className="bg-white border-b border-slate-200 px-4 py-2 flex flex-col gap-2 shadow-sm shrink-0">
        {/* Row 1: Billing Branch, Document Mode & Utilities */}
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center space-x-2 min-w-0">
            {user?.branches && user.branches.length > 0 && (
              <div className="flex items-center space-x-2 min-w-0">
                <BrandLogo
                  companyName={selectedBranch?.companyName}
                  branchCode={selectedBranch?.branchCode}
                  gstin={selectedBranch?.companyGstin}
                  size="xs"
                />
                <div className="flex items-center bg-slate-100 border border-slate-200 rounded-lg px-2.5 py-1 text-xs">
                  <MapPin className="w-3.5 h-3.5 text-indigo-600 mr-1.5 shrink-0" />
                  <select
                    value={selectedBranchId || ''}
                    onChange={(e) => setSelectedBranchId(e.target.value)}
                    className="bg-transparent border-none text-xs font-bold text-slate-800 focus:outline-none cursor-pointer max-w-[230px] truncate"
                  >
                    {Object.entries(branchesByCompany).map(([companyHeader, branches]) => (
                      <optgroup key={companyHeader} label={companyHeader}>
                        {branches.map((b) => (
                          <option key={b.branchId} value={b.branchId}>
                            📍 {b.branchName} ({b.branchCode})
                          </option>
                        ))}
                      </optgroup>
                    ))}
                  </select>
                </div>

                {selectedBranch?.companyName && (
                  <span className="hidden lg:inline-flex items-center px-2 py-0.5 rounded text-[10px] font-bold bg-indigo-50 text-indigo-700 border border-indigo-200 whitespace-nowrap">
                    {selectedBranch.companyName} • {selectedBranch.companyGstin || 'No GSTIN'}
                  </span>
                )}
              </div>
            )}
          </div>

          <div className="flex items-center space-x-2 shrink-0">
            {/* Document Mode Toggle */}
            <div className="flex items-center bg-slate-100 p-0.5 rounded-lg border border-slate-200 text-xs whitespace-nowrap">
              <button
                onClick={() => setDocumentType(1)}
                className={`px-2.5 py-1 rounded-md font-semibold transition cursor-pointer ${
                  documentType === 1 ? 'bg-indigo-600 text-white shadow-sm' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                GST Tax Invoice
              </button>
              <button
                onClick={() => setDocumentType(2)}
                className={`px-2.5 py-1 rounded-md font-semibold transition cursor-pointer ${
                  documentType === 2 ? 'bg-indigo-600 text-white shadow-sm' : 'text-slate-600 hover:text-slate-900'
                }`}
              >
                Retail Cash Memo
              </button>
            </div>

            {/* Held Bills Badge */}
            <button
              onClick={() => setShowHeldDrawer(true)}
              className="px-2.5 py-1.5 bg-amber-50 border border-amber-200 text-amber-800 text-xs font-semibold rounded-lg flex items-center space-x-1.5 hover:bg-amber-100 transition whitespace-nowrap cursor-pointer"
            >
              <PauseCircle className="w-3.5 h-3.5 text-amber-600 shrink-0" />
              <span>Held ({heldSales.length})</span>
            </button>

            {/* Sales History */}
            <button
              onClick={() => {
                setHistorySearch('');
                loadSalesHistory('');
              }}
              className="px-2.5 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition whitespace-nowrap cursor-pointer"
            >
              <History className="w-3.5 h-3.5 shrink-0" />
              <span>Recent Sales</span>
            </button>

            {/* Quick Return / Exchange */}
            <button
              onClick={() => {
                setReturnTargetSale(null);
                setShowReturnModal(true);
              }}
              className="px-2.5 py-1.5 bg-rose-50 hover:bg-rose-100 border border-rose-200 text-rose-700 text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition whitespace-nowrap cursor-pointer"
            >
              <RotateCcw className="w-3.5 h-3.5 shrink-0" />
              <span>Return / Exchange</span>
            </button>
          </div>
        </div>

        {/* Row 2: Barcode Scan, Live Product Search & Department Filters */}
        <div className="flex flex-wrap items-center gap-2.5">
          {/* Barcode Fast Scan */}
          <form onSubmit={handleBarcodeSubmit} className="relative flex items-center shrink-0">
            <ScanBarcode className="w-4 h-4 text-slate-400 absolute left-3 pointer-events-none" />
            <input
              ref={barcodeInputRef}
              type="text"
              value={barcodeInput}
              onChange={(e) => setBarcodeInput(e.target.value)}
              placeholder="Scan Barcode (Enter)..."
              className="pl-9 pr-3 py-1.5 bg-slate-50 border border-slate-300 rounded-lg text-xs w-48 sm:w-52 font-mono focus:ring-2 focus:ring-indigo-500 focus:bg-white focus:outline-none"
            />
          </form>

          {/* Product Live Search */}
          <div className="relative flex-1 min-w-[240px] max-w-md">
            {isSearching ? (
              <RefreshCw className="w-4 h-4 text-indigo-500 absolute left-3 top-2 animate-spin" />
            ) : (
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2 pointer-events-none" />
            )}
            <input
              type="text"
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              placeholder="Search product, variant, SKU..."
              className="pl-9 pr-3 py-1.5 bg-slate-50 border border-slate-300 rounded-lg text-xs w-full focus:ring-2 focus:ring-indigo-500 focus:bg-white focus:outline-none"
            />

            {/* Dropdown search results */}
            {searchResults.length > 0 && (
              <div className="absolute top-9 left-0 right-0 bg-white rounded-xl shadow-2xl border border-slate-200 z-50 max-h-80 overflow-y-auto divide-y divide-slate-100">
                {searchResults
                  .filter((item) => {
                    if (selectedDeptFilter === 'ALL') return true;
                    return getCategoryDepartment(item.categoryName) === selectedDeptFilter;
                  })
                  .map((item) => {
                    const qty = item.currentStock ?? 0;
                    const unit = item.unitSymbol || item.unitName || 'pc';
                    return (
                      <div
                        key={item.variantId}
                        onClick={() => addItemToCart(item)}
                        className="p-2.5 hover:bg-indigo-50 cursor-pointer flex items-center justify-between gap-2 text-xs transition"
                      >
                        <div className="min-w-0">
                          <div className="font-bold text-slate-900 truncate">{item.productName || item.name}</div>
                          <div className="text-[11px] text-slate-500 truncate">
                            {item.variantName} • <span className="font-mono text-slate-400">{item.sku}</span>
                          </div>
                        </div>
                        <div className="text-right shrink-0">
                          <div className="font-bold text-slate-900">₹{item.sellingPrice.toFixed(2)}</div>
                          <div className="text-[10px] font-semibold mt-0.5">
                            {qty <= 0 ? (
                              <span className="px-1.5 py-0.5 bg-rose-100 text-rose-700 rounded font-bold">
                                ⛔ OUT OF STOCK
                              </span>
                            ) : qty <= 5 ? (
                              <span className="px-1.5 py-0.5 bg-amber-100 text-amber-700 rounded font-bold">
                                ⚠️ LOW: {qty} {unit}
                              </span>
                            ) : (
                              <span className="text-emerald-600">Stock: {qty} {unit}</span>
                            )}
                          </div>
                        </div>
                      </div>
                    );
                  })}
              </div>
            )}
          </div>

          {/* Custom Markup % Control (applies to all added products; individual rows can override in INC %) */}
          <div className="flex items-center space-x-1.5 bg-indigo-50/70 border border-indigo-200 rounded-lg px-2.5 py-1 shrink-0">
            <label
              htmlFor="pos-custom-inc-pct"
              className="text-[11px] font-bold text-indigo-800 whitespace-nowrap"
            >
              Custom %
            </label>
            <input
              id="pos-custom-inc-pct"
              type="number"
              step="1"
              value={defaultIncreasePct}
              onChange={(e) => {
                const parsed = Number(e.target.value);
                applyDefaultIncreaseToAll(Number.isFinite(parsed) ? parsed : 0);
              }}
              aria-label="Custom increase percentage for all products"
              className="w-14 text-right font-bold text-indigo-700 bg-white border border-indigo-300 rounded px-1.5 py-0.5 text-xs focus:ring-2 focus:ring-indigo-500 focus:outline-none"
            />
          </div>

          {/* Quick Department Category Filter Pills */}
          <div className="hidden lg:flex items-center space-x-1 ml-auto shrink-0">
            {[
              { id: 'ALL' as const, label: 'All', icon: '🌐' },
              { id: 'PAINT' as const, label: 'Paint', icon: '🎨' },
              { id: 'CHEMICALS' as const, label: 'Chemicals', icon: '🧪' },
              { id: 'ELECTRICAL' as const, label: 'Electrical', icon: '⚡' },
              { id: 'PLUMBING' as const, label: 'Plumbing', icon: '🚰' },
            ].map((d) => (
              <button
                key={d.id}
                type="button"
                onClick={() => setSelectedDeptFilter(d.id)}
                className={`px-2 py-1 rounded-lg text-[10px] font-bold flex items-center space-x-1 transition cursor-pointer whitespace-nowrap ${
                  selectedDeptFilter === d.id
                    ? 'bg-slate-900 text-white shadow-xs'
                    : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
                }`}
                title={`Filter by ${d.label}`}
              >
                <span>{d.icon}</span>
                <span>{d.label}</span>
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Edit Existing Bill Banner */}
      {editingSaleId && (
        <div className="bg-amber-50 border-b border-amber-300 px-4 py-1.5 flex items-center justify-between text-xs shrink-0">
          <div className="flex items-center space-x-2 text-amber-900 font-bold">
            <Pencil className="w-4 h-4 text-amber-700 shrink-0" />
            <span>
              Editing Completed Bill: <span className="font-mono underline">{editingInvoiceNumber}</span> — Saving will atomically adjust stock &amp; ledger under the same invoice number.
            </span>
          </div>
          <button
            type="button"
            onClick={handleCancelEditBill}
            className="px-2.5 py-1 bg-white border border-amber-300 hover:bg-amber-100 text-amber-900 font-bold rounded-lg transition cursor-pointer"
          >
            Cancel Edit
          </button>
        </div>
      )}

      {/* Main Billing Grid */}
      <div className="flex-1 flex overflow-hidden min-w-0">
        {/* Left: Cart Items Table */}
        <div className="flex-1 min-w-0 flex flex-col bg-white border-r border-slate-200 overflow-hidden">
          {/* Customer Autocomplete & Details Bar */}
          <div className="bg-slate-50 border-b border-slate-200 px-4 py-2 flex flex-wrap items-center justify-between gap-2 text-xs">
            {/* Customer Search & Pick */}
            <div className="flex items-center space-x-2 flex-1 min-w-[280px] max-w-xl">
              <div className="relative flex-1" ref={customerDropdownRef}>
                <div className="relative flex items-center">
                  <Search className="w-3.5 h-3.5 text-slate-400 absolute left-2.5 pointer-events-none" />
                  <input
                    type="text"
                    value={customerSearchQuery}
                    onChange={(e) => {
                      setCustomerSearchQuery(e.target.value);
                      setIsCustomerDropdownOpen(true);
                    }}
                    onFocus={() => setIsCustomerDropdownOpen(true)}
                    placeholder="Search customer by Name or Mobile #..."
                    className="w-full pl-8 pr-7 py-1.5 bg-white border border-slate-300 rounded-lg text-xs font-medium focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                  />
                  {customerSearchQuery && (
                    <button
                      type="button"
                      onClick={() => {
                        setCustomerSearchQuery('');
                        setIsCustomerDropdownOpen(false);
                      }}
                      className="absolute right-2 text-slate-400 hover:text-slate-600"
                    >
                      <X className="w-3.5 h-3.5" />
                    </button>
                  )}
                </div>

                {/* Autocomplete Results Dropdown */}
                {isCustomerDropdownOpen && (
                  <div className="absolute left-0 top-full mt-1 w-full sm:w-[420px] bg-white border border-slate-200 rounded-xl shadow-2xl max-h-80 overflow-y-auto z-50 divide-y divide-slate-100 animate-in fade-in zoom-in-95 duration-100">
                    {/* Fast Walk-in Customer Option */}
                    <div
                      onClick={handleResetToWalkIn}
                      className="px-3 py-2 hover:bg-slate-50 cursor-pointer flex items-center justify-between transition text-xs"
                    >
                      <div className="flex items-center space-x-2">
                        <User className="w-4 h-4 text-slate-500" />
                        <div>
                          <div className="font-semibold text-slate-800">Walk-in Cash Customer</div>
                          <div className="text-[10px] text-slate-400">Standard counter retail customer (No saved profile)</div>
                        </div>
                      </div>
                      {!selectedCustomerId && (
                        <span className="text-[10px] font-bold text-emerald-600 bg-emerald-50 px-2 py-0.5 rounded-full border border-emerald-200">
                          Active
                        </span>
                      )}
                    </div>

                    {/* Filtered Saved Customers */}
                    {customers
                      .filter((c) => {
                        if (!customerSearchQuery.trim()) return true;
                        const q = customerSearchQuery.toLowerCase();
                        const matchName = c.name?.toLowerCase().includes(q);
                        const matchPhone = c.phone?.toLowerCase().includes(q);
                        const matchGstin = c.gstin?.toLowerCase().includes(q);
                        return matchName || matchPhone || matchGstin;
                      })
                      .map((c) => (
                        <div
                          key={c.id}
                          onClick={() => handleSelectCustomer(c)}
                          className={`px-3 py-2.5 hover:bg-indigo-50/60 cursor-pointer transition flex items-center justify-between text-xs ${
                            selectedCustomerId === c.id ? 'bg-indigo-50/80 border-l-4 border-indigo-600' : ''
                          }`}
                        >
                          <div className="flex-1 min-w-0 pr-2">
                            <div className="flex items-center space-x-1.5">
                              <span className="font-bold text-slate-900 truncate">{c.name}</span>
                              {c.id === selectedCustomerId && (
                                <Check className="w-3.5 h-3.5 text-indigo-600 shrink-0" />
                              )}
                            </div>
                            <div className="flex items-center space-x-3 text-[11px] text-slate-500 mt-0.5 font-mono">
                              <span className="flex items-center space-x-1">
                                <Phone className="w-3 h-3 text-slate-400" />
                                <span>{c.phone || 'No Phone'}</span>
                              </span>
                              {c.gstin && (
                                <span className="flex items-center space-x-1 uppercase text-slate-600 font-bold">
                                  <Building2 className="w-3 h-3 text-slate-400" />
                                  <span>GST: {c.gstin}</span>
                                </span>
                              )}
                            </div>
                          </div>
                          {c.outstandingBalance > 0 && (
                            <div className="text-right shrink-0">
                              <span className="text-[10px] font-bold text-amber-700 bg-amber-50 px-2 py-0.5 rounded border border-amber-200">
                                Due: ₹{c.outstandingBalance.toLocaleString('en-IN')}
                              </span>
                            </div>
                          )}
                        </div>
                      ))}

                    {/* No Match & Quick Register Prompt */}
                    {customerSearchQuery.trim() &&
                      customers.filter((c) => {
                        const q = customerSearchQuery.toLowerCase();
                        return (
                          c.name?.toLowerCase().includes(q) ||
                          c.phone?.toLowerCase().includes(q) ||
                          c.gstin?.toLowerCase().includes(q)
                        );
                      }).length === 0 && (
                        <div className="p-4 text-center">
                          <div className="text-xs text-slate-500">
                            No registered customer matches "<strong>{customerSearchQuery}</strong>"
                          </div>
                          <button
                            type="button"
                            onClick={handleOpenAddCustomerWithQuery}
                            className="mt-2.5 px-3 py-1.5 bg-indigo-600 hover:bg-indigo-500 text-white rounded-lg text-xs font-bold inline-flex items-center space-x-1.5 transition"
                          >
                            <UserPlus className="w-3.5 h-3.5" />
                            <span>+ Register "{customerSearchQuery}" as New Customer</span>
                          </button>
                        </div>
                      )}
                  </div>
                )}
              </div>

              {/* + Register Customer Modal Trigger */}
              <button
                type="button"
                onClick={() => {
                  setEditingCustomerInPos(null);
                  setCustomerModalDefaultName('');
                  setShowAddCustomerModal(true);
                }}
                className="px-2.5 py-1.5 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 rounded-lg text-xs font-bold flex items-center space-x-1 transition shrink-0 cursor-pointer"
                title="Add and save new customer to database"
              >
                <UserPlus className="w-3.5 h-3.5" />
                <span className="hidden sm:inline">+ Add Customer</span>
              </button>
            </div>

            {/* Active Selected Customer Details Badge & Inputs */}
            <div className="flex flex-wrap items-center gap-2 bg-white border border-slate-200 rounded-lg px-2.5 py-1 shadow-2xs">
              <div className="flex items-center space-x-1.5">
                <span className="text-[10px] uppercase font-bold text-slate-400">Bill To:</span>
                {!selectedCustomerId ? (
                  <input
                    type="text"
                    value={customerName}
                    onChange={(e) => setCustomerName(e.target.value)}
                    placeholder="Walk-in Customer"
                    title="Edit customer name for this bill"
                    className="px-1.5 py-0.5 bg-slate-50 border border-slate-200 rounded font-bold text-slate-900 w-32 sm:w-40 text-xs focus:bg-white focus:outline-none focus:ring-1 focus:ring-indigo-500"
                  />
                ) : (
                  <span className="font-bold text-slate-900 truncate max-w-[130px] sm:max-w-[160px]" title={customerName}>
                    {customerName}
                  </span>
                )}
                {selectedCustomer && (
                  <button
                    type="button"
                    onClick={() => {
                      setEditingCustomerInPos(selectedCustomer);
                      setShowAddCustomerModal(true);
                    }}
                    title="Review / Edit Customer & Verify GSTIN"
                    className="p-0.5 text-slate-400 hover:text-indigo-600 rounded transition cursor-pointer"
                  >
                    <Pencil className="w-3 h-3" />
                  </button>
                )}
                {selectedCustomerId && (
                  <button
                    type="button"
                    onClick={handleResetToWalkIn}
                    title="Clear selected customer (Reset to Walk-in)"
                    className="p-0.5 text-slate-400 hover:text-rose-600 rounded transition cursor-pointer"
                  >
                    <X className="w-3 h-3" />
                  </button>
                )}
              </div>

              {/* Mobile Input */}
              <div className="flex items-center space-x-1 border-l border-slate-200 pl-2">
                <Phone className="w-3 h-3 text-slate-400 shrink-0" />
                <input
                  type="text"
                  value={customerPhone}
                  onChange={(e) => setCustomerPhone(e.target.value)}
                  placeholder="Mobile #"
                  className="px-1.5 py-0.5 bg-slate-50 border border-slate-200 rounded text-xs w-24 font-mono focus:bg-white focus:outline-none focus:ring-1 focus:ring-indigo-500"
                />
              </div>

              {/* GSTIN Input & Verification Badge */}
              {documentType === 1 && (
                <div className="flex items-center space-x-1.5 border-l border-slate-200 pl-2">
                  <Building2 className="w-3 h-3 text-slate-400 shrink-0" />
                  <input
                    type="text"
                    value={customerGstin}
                    onChange={(e) => setCustomerGstin(e.target.value.toUpperCase())}
                    placeholder="GSTIN (Optional)"
                    className="px-1.5 py-0.5 bg-slate-50 border border-slate-200 rounded text-xs w-28 font-mono uppercase focus:bg-white focus:outline-none focus:ring-1 focus:ring-indigo-500"
                  />
                  {selectedCustomer?.gstin && (
                    <span
                      className={`px-1.5 py-0.5 rounded-full border text-[9px] font-bold whitespace-nowrap inline-flex items-center gap-1 ${
                        getVerificationBadgeStyle(selectedCustomer.verificationStatus).badgeClass
                      }`}
                    >
                      <ShieldCheck className="w-2.5 h-2.5" />
                      <span>{getVerificationBadgeStyle(selectedCustomer.verificationStatus).label}</span>
                    </span>
                  )}
                </div>
              )}
            </div>
          </div>

          {/* Editable Billing & Separate Delivery Address Strip */}
          <div className="bg-slate-50/90 border-b border-slate-200 px-3 py-1.5 text-[11px] flex flex-col gap-1.5 shrink-0">
            {selectedCustomer && (customerLegalName || customerTradeName || getGstinBillingWarning(selectedCustomer)) && (
              <div className="flex flex-wrap items-center justify-between gap-2 text-slate-700 min-w-0">
                <div className="flex flex-wrap items-center gap-x-4 gap-y-0.5 min-w-0">
                  {customerLegalName && (
                    <span>
                      <strong className="text-slate-500 uppercase text-[9px] mr-1">Legal:</strong>
                      <span className="font-semibold text-slate-900">{customerLegalName}</span>
                    </span>
                  )}
                  {customerTradeName && (
                    <span>
                      <strong className="text-slate-500 uppercase text-[9px] mr-1">Trade:</strong>
                      <span className="font-medium text-slate-800">{customerTradeName}</span>
                    </span>
                  )}
                </div>
                {getGstinBillingWarning(selectedCustomer) && (
                  <div className="flex items-center space-x-1 text-amber-800 bg-amber-100/80 border border-amber-300 px-2 py-0.5 rounded font-semibold text-[10px]">
                    <AlertTriangle className="w-3 h-3 text-amber-600 shrink-0" />
                    <span>{getGstinBillingWarning(selectedCustomer)}</span>
                  </div>
                )}
              </div>
            )}

            <div className="grid grid-cols-1 md:grid-cols-2 gap-2">
              <div className="flex items-center gap-1.5 min-w-0">
                <span className="text-[10px] font-bold uppercase text-slate-500 shrink-0 w-16">Billing Addr</span>
                <input
                  type="text"
                  value={customerBillingAddress}
                  onChange={(e) => setCustomerBillingAddress(e.target.value)}
                  placeholder="Billing / Registered address (optional for walk-in)"
                  className="flex-1 min-w-0 px-2 py-1 bg-white border border-slate-200 rounded text-[11px] text-slate-800 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                />
              </div>
              <div className="flex items-center gap-1.5 min-w-0">
                <span className="text-[10px] font-bold uppercase text-indigo-600 shrink-0 w-20">Delivery Addr</span>
                <input
                  type="text"
                  value={customerDeliveryAddress}
                  onChange={(e) => setCustomerDeliveryAddress(e.target.value)}
                  placeholder="Separate delivery / site address (if different)"
                  className="flex-1 min-w-0 px-2 py-1 bg-white border border-indigo-200 rounded text-[11px] text-slate-800 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                />
                {customerBillingAddress && customerDeliveryAddress !== customerBillingAddress && (
                  <button
                    type="button"
                    onClick={() => setCustomerDeliveryAddress(customerBillingAddress)}
                    className="px-2 py-1 bg-slate-200/80 hover:bg-slate-300 text-slate-700 rounded text-[10px] font-semibold shrink-0 cursor-pointer"
                    title="Copy Billing Address to Delivery Address"
                  >
                    Same
                  </button>
                )}
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-2">
              <div className="flex items-center gap-1.5 min-w-0">
                <label htmlFor="pos-eway-bill" className="text-[10px] font-bold uppercase text-slate-500 shrink-0 w-16">
                  E-Way Bill
                </label>
                <input
                  id="pos-eway-bill"
                  type="text"
                  value={eWayBillNumber}
                  onChange={(e) => setEWayBillNumber(e.target.value)}
                  placeholder="E-Way Bill No. (optional)"
                  className="flex-1 min-w-0 px-2 py-1 bg-white border border-slate-200 rounded text-[11px] font-mono text-slate-800 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                />
              </div>
              <div className="flex items-center gap-1.5 min-w-0">
                <label htmlFor="pos-vehicle-details" className="text-[10px] font-bold uppercase text-slate-500 shrink-0 w-20">
                  Vehicle Info
                </label>
                <input
                  id="pos-vehicle-details"
                  type="text"
                  value={vehicleDetails}
                  onChange={(e) => setVehicleDetails(e.target.value)}
                  placeholder="Vehicle No / Transport details (optional)"
                  className="flex-1 min-w-0 px-2 py-1 bg-white border border-slate-200 rounded text-[11px] text-slate-800 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                />
              </div>
            </div>
          </div>

          {/* Cart Table */}
          <div className="flex-1 overflow-y-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px] sticky top-0 z-10">
                <tr>
                  <th className="py-2.5 px-3">Item Description</th>
                  <th className="py-2.5 px-2 text-center w-28">Qty</th>
                  <th className="py-2.5 px-2 text-right w-24">Price (₹)</th>
                  <th className="py-2.5 px-2 text-right w-32">Disc (% / ₹)</th>
                  {documentType === 1 && <th className="py-2.5 px-2 text-center w-14">GST</th>}
                  <th className="py-2.5 px-2 text-right w-20 text-indigo-700">Inc %</th>
                  <th className="py-2.5 px-3 text-right w-28">Total (₹)</th>
                  <th className="py-2.5 px-2 text-center w-10"></th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {cart.length === 0 ? (
                  <tr>
                    <td colSpan={documentType === 1 ? 8 : 7} className="py-20 text-center text-slate-400">
                      <ShoppingCart className="w-10 h-10 mx-auto mb-2 text-slate-300" />
                      <div className="font-semibold text-slate-500">Cart is empty</div>
                      <div className="text-[11px] text-slate-400">
                        Scan a barcode or use the search box above to add products
                      </div>
                    </td>
                  </tr>
                ) : (
                  cart.map((item, idx) => (
                    <tr key={`${item.variantId}-${idx}`} className="hover:bg-slate-50 transition">
                      <td className="py-2.5 px-3">
                        <div className="font-bold text-slate-900">{item.productName}</div>
                        <div className="text-[11px] text-slate-500">
                          {item.variantName} • <span className="font-mono text-slate-400">{item.sku}</span>
                        </div>
                      </td>
                      <td className="py-2.5 px-2 text-center">
                        <div className="flex items-center justify-center space-x-1">
                          <button
                            type="button"
                            disabled={item.quantity <= 1}
                            onClick={() => updateQuantity(idx, item.quantity - 1)}
                            aria-label={`Decrease quantity for ${item.productName}`}
                            className="p-1 bg-slate-100 hover:bg-slate-200 disabled:opacity-40 disabled:cursor-not-allowed rounded text-slate-700 cursor-pointer"
                          >
                            <Minus className="w-3 h-3" />
                          </button>
                          <input
                            type="number"
                            min="1"
                            step="1"
                            value={item.quantity}
                            onChange={(e) => {
                              const parsed = Number(e.target.value);
                              updateQuantity(idx, Number.isFinite(parsed) && parsed > 0 ? Math.round(parsed) : 1);
                            }}
                            aria-label={`Quantity for ${item.productName}`}
                            className="w-12 text-center font-bold text-slate-900 border border-slate-200 rounded py-0.5 text-xs"
                          />
                          <button
                            type="button"
                            onClick={() => updateQuantity(idx, item.quantity + 1)}
                            aria-label={`Increase quantity for ${item.productName}`}
                            className="p-1 bg-slate-100 hover:bg-slate-200 rounded text-slate-700 cursor-pointer"
                          >
                            <Plus className="w-3 h-3" />
                          </button>
                        </div>
                      </td>
                      <td className="py-2.5 px-2 text-right">
                        <input
                          type="number"
                          step="0.01"
                          min="0"
                          value={item.unitPrice}
                          onChange={(e) => updateUnitPrice(idx, Number(e.target.value))}
                          className="w-20 text-right font-medium text-slate-800 border border-slate-200 rounded py-0.5 px-1 text-xs"
                        />
                      </td>
                      <td className="py-2.5 px-2 text-right">
                        <div className="flex items-center justify-end gap-1">
                          <div className="inline-flex rounded border border-slate-200 bg-slate-100 p-0.5 text-[9px] font-bold shrink-0">
                            <button
                              type="button"
                              onClick={() => updateLineDiscountMode(idx, 'PCT')}
                              className={`px-1 py-0.5 rounded cursor-pointer ${
                                item.discountMode === 'PCT' ? 'bg-indigo-600 text-white' : 'text-slate-600 hover:text-slate-900'
                              }`}
                              title="Percentage discount (%)"
                            >
                              %
                            </button>
                            <button
                              type="button"
                              onClick={() => updateLineDiscountMode(idx, 'AMT')}
                              className={`px-1 py-0.5 rounded cursor-pointer ${
                                item.discountMode === 'AMT' ? 'bg-indigo-600 text-white' : 'text-slate-600 hover:text-slate-900'
                              }`}
                              title="Amount discount (₹)"
                            >
                              ₹
                            </button>
                          </div>
                          <input
                            type="number"
                            step={item.discountMode === 'PCT' ? '0.5' : '1'}
                            min="0"
                            max={item.discountMode === 'PCT' ? 100 : undefined}
                            value={item.discountMode === 'AMT' ? item.discountAmount : item.discountPercentage}
                            onChange={(e) => updateDiscount(idx, Number(e.target.value))}
                            aria-label={`Discount for ${item.productName}`}
                            className="w-16 text-right border border-slate-200 rounded py-0.5 px-1 text-xs"
                          />
                        </div>
                      </td>
                      {documentType === 1 && (
                        <td className="py-2.5 px-2 text-center">
                          <span
                            title={
                              (item.taxRatePercentage || 0) <= 0
                                ? 'This product is set to Exempt (0%) GST in the Product Catalogue. Update its Tax Rate if GST applies.'
                                : `GST ${item.taxRatePercentage}%`
                            }
                            className={`font-mono text-[11px] px-1 py-0.5 rounded font-semibold ${
                              (item.taxRatePercentage || 0) <= 0
                                ? 'bg-amber-100 text-amber-800 border border-amber-300'
                                : 'bg-slate-100 text-slate-600'
                            }`}
                          >
                            {item.taxRatePercentage}%
                          </span>
                        </td>
                      )}
                      <td className="py-2.5 px-2 text-right">
                        <input
                          type="number"
                          step="1"
                          value={item.increasePercentage}
                          onChange={(e) => updateIncreasePercentage(idx, Number(e.target.value))}
                          aria-label={`Increase percentage for ${item.productName}`}
                          className="w-16 text-right font-bold text-indigo-700 bg-indigo-50/40 border border-indigo-200 rounded py-0.5 px-1 text-xs focus:ring-1 focus:ring-indigo-500"
                        />
                      </td>
                      <td className="py-2.5 px-3 text-right font-black text-slate-900">
                        <div>₹{item.lineTotal.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</div>
                        {item.increasePercentage !== 0 && (
                          <div className="text-[9.5px] font-mono font-semibold text-indigo-600">
                            @ ₹{getEffectiveUnitPrice(item).toFixed(2)}
                          </div>
                        )}
                      </td>
                      <td className="py-2.5 px-2 text-center">
                        <button
                          onClick={() => removeItem(idx)}
                          className="text-slate-400 hover:text-rose-600 transition p-1"
                        >
                          <Trash2 className="w-3.5 h-3.5" />
                        </button>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>

          {/* Cart Bottom Bar */}
          <div className="bg-slate-50 border-t border-slate-200 px-4 py-2 flex items-center justify-between text-xs">
            <span className="text-slate-500 font-medium">
              Items: {cart.length} | Total Units: {formatCartQty(cart.reduce((s, i) => s + i.quantity, 0))}
            </span>
            {cart.length > 0 && (
              <button
                onClick={() => setCart([])}
                className="text-rose-600 hover:text-rose-700 font-semibold flex items-center space-x-1"
              >
                <Trash2 className="w-3.5 h-3.5" />
                <span>Clear Cart</span>
              </button>
            )}
          </div>
        </div>

        {/* Right: Order Summary & Checkout Panel */}
        <div className="w-80 xl:w-96 shrink-0 bg-white flex flex-col justify-between shadow-lg border-l border-slate-200">
          <div className="p-4 space-y-4">
            <h2 className="text-sm font-bold text-slate-800 uppercase tracking-wider flex items-center justify-between">
              <span>Bill Summary</span>
              <span className="text-[11px] font-normal text-indigo-600 font-mono">
                {documentType === 1 ? 'GST TAX INVOICE' : 'CASH MEMO'}
              </span>
            </h2>

            {/* Calculations Breakdown */}
            <div className="space-y-2 text-xs border-y border-slate-100 py-3">
              <div className="flex justify-between text-slate-600">
                <span>Gross Subtotal</span>
                <span className="font-semibold text-slate-800">
                  ₹{grossSubTotal.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                </span>
              </div>

              {totalItemDiscounts > 0 && (
                <div className="flex justify-between text-emerald-600">
                  <span>Item Discounts</span>
                  <span className="font-semibold">
                    -₹{totalItemDiscounts.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </span>
                </div>
              )}

              {/* Bill Level Discount (% or ₹) */}
              <div className="flex items-center justify-between text-slate-600 gap-2">
                <span className="flex items-center space-x-1">
                  <Percent className="w-3 h-3 text-indigo-500" />
                  <span>Bill Discount</span>
                </span>
                <div className="flex items-center gap-1.5">
                  <div className="inline-flex rounded border border-slate-200 bg-slate-100 p-0.5 text-[10px] font-bold">
                    <button
                      type="button"
                      onClick={() => {
                        setBillDiscountMode('PCT');
                        setBillDiscountAmount(0);
                      }}
                      className={`px-1.5 py-0.5 rounded cursor-pointer ${
                        billDiscountMode === 'PCT' ? 'bg-indigo-600 text-white' : 'text-slate-600 hover:text-slate-900'
                      }`}
                    >
                      %
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        setBillDiscountMode('AMT');
                        setBillDiscountPercentage(0);
                      }}
                      className={`px-1.5 py-0.5 rounded cursor-pointer ${
                        billDiscountMode === 'AMT' ? 'bg-indigo-600 text-white' : 'text-slate-600 hover:text-slate-900'
                      }`}
                    >
                      ₹
                    </button>
                  </div>
                  <input
                    type="number"
                    min="0"
                    max={billDiscountMode === 'PCT' ? 100 : undefined}
                    step={billDiscountMode === 'PCT' ? '0.5' : '1'}
                    value={billDiscountMode === 'AMT' ? billDiscountAmount : billDiscountPercentage}
                    onChange={(e) => {
                      const val = Math.max(0, Number(e.target.value) || 0);
                      if (billDiscountMode === 'AMT') {
                        setBillDiscountAmount(val);
                        setBillDiscountPercentage(0);
                      } else {
                        setBillDiscountPercentage(Math.min(100, val));
                        setBillDiscountAmount(0);
                      }
                    }}
                    aria-label="Bill discount value"
                    className="w-20 text-right border border-slate-300 rounded px-1.5 py-0.5 text-xs font-semibold"
                  />
                </div>
              </div>

              {calculatedBillDiscount > 0 && (
                <div className="flex justify-between text-emerald-600">
                  <span>Bill Discount Amount</span>
                  <span className="font-semibold">
                    -₹{calculatedBillDiscount.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                  </span>
                </div>
              )}

              {documentType === 1 && cart.length > 0 && (
                <div className="pt-1.5 mt-1.5 border-t border-slate-100 space-y-1 text-[11px] text-slate-500">
                  <div className="flex justify-between">
                    <span>Taxable Value (Excl. GST)</span>
                    <span className="font-mono font-medium text-slate-700">
                      ₹{estimatedTaxable.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span>CGST + SGST (Included)</span>
                    <span className="font-mono font-medium text-slate-700">
                      ₹{estimatedGst.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
                    </span>
                  </div>
                  {cart.some((i) => (i.taxRatePercentage || 0) <= 0) && (
                    <div className="text-[10px] text-amber-800 bg-amber-50 border border-amber-200 rounded px-2 py-1 font-medium">
                      ⚠ One or more items are set to <strong>Exempt (0% GST)</strong> in Product Catalogue.
                    </div>
                  )}
                </div>
              )}

              {roundOff !== 0 && (
                <div className="flex justify-between text-slate-400 text-[11px]">
                  <span>Round Off</span>
                  <span>{roundOff > 0 ? `+₹${roundOff.toFixed(2)}` : `-₹${Math.abs(roundOff).toFixed(2)}`}</span>
                </div>
              )}
            </div>

            {/* Big Payable Grand Total */}
            <div className="bg-slate-900 text-white p-4 rounded-xl shadow-md text-center">
              <div className="text-[11px] text-slate-400 uppercase tracking-widest font-semibold">Grand Total Payable</div>
              <div className="text-3xl font-black text-emerald-400 mt-1">
                ₹{grandTotal.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
              </div>
            </div>

            {/* Quick Action Shortcuts */}
            <div className="grid grid-cols-2 gap-2 text-xs">
              <button
                onClick={handleHoldBill}
                disabled={cart.length === 0}
                className="py-2.5 px-3 bg-amber-50 text-amber-800 border border-amber-300 rounded-lg font-bold flex items-center justify-center space-x-1 hover:bg-amber-100 disabled:opacity-50 transition"
              >
                <PauseCircle className="w-4 h-4" />
                <span>Hold Bill</span>
              </button>

              <button
                onClick={() => {
                  if (!editingSaleId) {
                    setPaymentMethod(1);
                  }
                  handleOpenPayment();
                }}
                disabled={cart.length === 0}
                className="py-2.5 px-3 bg-emerald-600 text-white rounded-lg font-bold flex items-center justify-center space-x-1 hover:bg-emerald-700 disabled:opacity-50 transition shadow"
              >
                <CreditCard className="w-4 h-4" />
                <span>{editingSaleId ? 'Update Bill' : 'Pay / Checkout'}</span>
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* Payment Drawer Modal */}
      {showPaymentModal && (
        <div className="fixed inset-0 bg-black/60 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl shadow-2xl max-w-lg w-full p-6 border border-slate-200 space-y-4">
            <div className="flex items-center justify-between border-b border-slate-100 pb-3">
              <div>
                <h3 className="text-base font-bold text-slate-900">
                  {editingSaleId ? `Update Bill Payment (${editingInvoiceNumber})` : 'Process Bill Payment'}
                </h3>
                <p className="text-xs text-slate-500">Payable Amount: ₹{grandTotal.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</p>
              </div>
              <button onClick={() => setShowPaymentModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Payment Method Selector */}
            <div className="grid grid-cols-5 gap-2 text-xs font-semibold text-center">
              {[
                { id: 1, name: 'Cash' },
                { id: 2, name: 'UPI' },
                { id: 3, name: 'Card' },
                { id: 4, name: 'Credit' },
                { id: 5, name: 'Split' },
              ].map((m) => (
                <button
                  key={m.id}
                  onClick={() => setPaymentMethod(m.id)}
                  className={`py-2 px-1 rounded-lg border transition ${
                    paymentMethod === m.id
                      ? 'bg-indigo-600 border-indigo-600 text-white shadow'
                      : 'border-slate-200 text-slate-700 hover:bg-slate-50'
                  }`}
                >
                  {m.name}
                </button>
              ))}
            </div>

            {/* Mode: Cash */}
            {paymentMethod === 1 && (
              <div className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200 text-xs">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Cash Tendered by Customer (₹)</label>
                  <input
                    type="number"
                    min="0"
                    step="0.01"
                    value={cashTendered}
                    onChange={(e) => setCashTendered(e.target.value === '' ? 0 : Math.max(0, Number(e.target.value)))}
                    className="w-full text-xl font-black text-slate-900 p-2.5 border border-slate-300 rounded-lg text-center"
                  />
                </div>

                {/* Quick Denominations */}
                <div className="flex flex-wrap gap-1.5">
                  <button
                    type="button"
                    onClick={() => setCashTendered(0)}
                    className="flex-1 min-w-[82px] py-1 bg-rose-50 border border-rose-300 rounded text-rose-800 font-bold hover:bg-rose-100"
                    title="Goods dispatched now, delivery boy collects later (tracked in Khata)"
                  >
                    ₹0 (Due)
                  </button>
                  {[100, 200, 500, 2000].map((d) => (
                    <button
                      type="button"
                      key={d}
                      onClick={() => setCashTendered(d)}
                      className="flex-1 py-1 bg-white border border-slate-300 rounded text-slate-700 font-bold hover:bg-indigo-50"
                    >
                      ₹{d}
                    </button>
                  ))}
                  <button
                    type="button"
                    onClick={() => setCashTendered(grandTotal)}
                    className="flex-1 py-1 bg-indigo-50 text-indigo-700 font-bold border border-indigo-200 rounded"
                  >
                    Exact
                  </button>
                </div>

                {(() => {
                  const given = Number(cashTendered) || 0;
                  const diff = Math.round((given - grandTotal) * 100) / 100;
                  if (diff < 0) {
                    return (
                      <div className="p-3 bg-amber-50 border border-amber-200 rounded-lg text-amber-900 font-bold flex justify-between items-center text-sm">
                        <span>Remaining Balance Due:</span>
                        <span className="text-xl text-rose-700 font-mono">₹{Math.abs(diff).toFixed(2)}</span>
                      </div>
                    );
                  }
                  if (diff > 0) {
                    return (
                      <div className="p-3 bg-emerald-100 border border-emerald-200 rounded-lg text-emerald-900 font-bold flex justify-between items-center text-sm">
                        <span>Change to Return:</span>
                        <span className="text-xl font-mono">₹{diff.toFixed(2)}</span>
                      </div>
                    );
                  }
                  return (
                    <div className="p-3 bg-emerald-50 border border-emerald-200 rounded-lg text-emerald-800 font-bold flex justify-between items-center text-sm">
                      <span>Remaining / Change:</span>
                      <span className="text-base font-mono">₹0.00 (Exact Paid)</span>
                    </div>
                  );
                })()}
              </div>
            )}

            {/* Mode: UPI */}
            {paymentMethod === 2 && (
              <div className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200 text-xs text-center">
                <div className="w-32 h-32 mx-auto bg-white border-2 border-dashed border-indigo-400 rounded-xl flex items-center justify-center p-2">
                  <div className="text-[11px] text-indigo-600 font-mono font-bold">
                    Scan Shop UPI QR for ₹{grandTotal}
                  </div>
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1 text-left">
                    UPI UTR / Reference # (Optional)
                  </label>
                  <input
                    type="text"
                    value={upiRef}
                    onChange={(e) => setUpiRef(e.target.value)}
                    placeholder="e.g. 123456789012"
                    className="w-full p-2 border border-slate-300 rounded-lg font-mono"
                  />
                </div>
              </div>
            )}

            {/* Mode: Split Payments */}
            {paymentMethod === 5 && (
              <div className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200 text-xs">
                <div className="grid grid-cols-2 gap-3">
                  <div>
                    <label className="block text-slate-700 font-semibold mb-1">Cash Part (₹)</label>
                    <input
                      type="number"
                      value={splitCash}
                      onChange={(e) => setSplitCash(Number(e.target.value))}
                      className="w-full p-2 border border-slate-300 rounded-lg font-bold"
                    />
                  </div>
                  <div>
                    <label className="block text-slate-700 font-semibold mb-1">UPI Part (₹)</label>
                    <input
                      type="number"
                      value={splitUpi}
                      onChange={(e) => setSplitUpi(Number(e.target.value))}
                      className="w-full p-2 border border-slate-300 rounded-lg font-bold"
                    />
                  </div>
                </div>
                {(() => {
                  const totalSplit = Math.round(((Number(splitCash) || 0) + (Number(splitUpi) || 0)) * 100) / 100;
                  const splitDiff = Math.round((totalSplit - grandTotal) * 100) / 100;
                  return (
                    <div className="space-y-2">
                      <div className="flex justify-between items-center text-[11px] font-semibold text-slate-600 px-1">
                        <span>Total Given: ₹{totalSplit.toFixed(2)}</span>
                        <span>Payable: ₹{grandTotal.toFixed(2)}</span>
                      </div>
                      {splitDiff < 0 ? (
                        <div className="p-2.5 bg-amber-50 border border-amber-200 rounded-lg text-amber-900 font-bold flex justify-between items-center text-xs">
                          <span>Remaining Balance Due:</span>
                          <span className="text-base text-rose-700 font-mono">₹{Math.abs(splitDiff).toFixed(2)}</span>
                        </div>
                      ) : splitDiff > 0 ? (
                        <div className="p-2.5 bg-emerald-100 border border-emerald-200 rounded-lg text-emerald-900 font-bold flex justify-between items-center text-xs">
                          <span>Change to Return:</span>
                          <span className="text-base font-mono">₹{splitDiff.toFixed(2)}</span>
                        </div>
                      ) : (
                        <div className="p-2 bg-emerald-50 border border-emerald-200 rounded-lg text-emerald-800 font-bold flex justify-between items-center text-xs">
                          <span>Remaining Balance:</span>
                          <span className="font-mono">₹0.00 (Exact)</span>
                        </div>
                      )}
                    </div>
                  );
                })()}
              </div>
            )}

            {/* Mode: Credit (Pay Later / Khata) */}
            {paymentMethod === 4 && (
              <div className="space-y-3 bg-slate-50 p-4 rounded-xl border border-slate-200 text-xs">
                {selectedCustomerId ? (
                  <>
                    <div className="flex items-center justify-between p-3 bg-white border border-slate-200 rounded-lg">
                      <div>
                        <div className="font-bold text-slate-900 text-sm">{customerName}</div>
                        <div className="text-slate-500 font-mono text-[11px]">{customerPhone}</div>
                      </div>
                      <div className="text-right">
                        <span className="text-[10px] text-slate-400 uppercase font-semibold">Current Khata</span>
                        <p className="text-sm font-bold text-rose-600 font-mono">
                          ₹{(customers.find((c) => c.id === selectedCustomerId)?.outstandingBalance || 0).toFixed(2)}
                        </p>
                      </div>
                    </div>

                    {(() => {
                      const cust = customers.find((c) => c.id === selectedCustomerId);
                      const currentBal = cust?.outstandingBalance || 0;
                      const limit = cust?.creditLimit || 0;
                      const projectedBal = currentBal + grandTotal;
                      const isOver = limit > 0 && projectedBal > limit;

                      return (
                        <div className="space-y-2">
                          <div className="grid grid-cols-2 gap-2 text-center">
                            <div className="p-2 bg-white border border-slate-200 rounded">
                              <span className="text-[10px] text-slate-400 uppercase font-medium">Approved Limit</span>
                              <p className="font-bold font-mono text-slate-800">
                                {limit > 0 ? `₹${limit.toFixed(2)}` : 'No Limit'}
                              </p>
                            </div>
                            <div className="p-2 bg-white border border-slate-200 rounded">
                              <span className="text-[10px] text-slate-400 uppercase font-medium">Projected Balance</span>
                              <p className={`font-bold font-mono ${isOver ? 'text-rose-600' : 'text-slate-900'}`}>
                                ₹{projectedBal.toFixed(2)}
                              </p>
                            </div>
                          </div>

                          {isOver && (
                            <div className="p-3 bg-rose-50 border border-rose-200 rounded-lg space-y-2 text-rose-800">
                              <div className="flex items-center gap-1.5 font-bold">
                                <AlertTriangle className="w-4 h-4 text-rose-600" />
                                <span>Credit Limit Warning: ₹{projectedBal.toFixed(2)} exceeds limit of ₹{limit.toFixed(2)}</span>
                              </div>
                              <label className="flex items-center gap-2 cursor-pointer font-semibold">
                                <input
                                  type="checkbox"
                                  checked={isCreditLimitOverride}
                                  onChange={(e) => setIsCreditLimitOverride(e.target.checked)}
                                  className="w-4 h-4 text-rose-600 rounded"
                                />
                                <span>Request / Apply Manager Override</span>
                              </label>
                              {isCreditLimitOverride && (
                                <input
                                  type="text"
                                  value={creditLimitOverrideReason}
                                  onChange={(e) => setCreditLimitOverrideReason(e.target.value)}
                                  placeholder="Reason for override (e.g. Approved by proprietor)"
                                  className="w-full p-2 border border-rose-300 rounded text-xs bg-white text-slate-900"
                                />
                              )}
                            </div>
                          )}
                        </div>
                      );
                    })()}
                  </>
                ) : (
                  <div className="p-4 bg-amber-50 border border-amber-200 rounded-lg text-amber-800 text-center space-y-1">
                    <p className="font-bold">Registered Customer Required</p>
                    <p className="text-[11px]">
                      Credit sales cannot be issued to walk-in customers. Please search or add a customer account on the billing screen first.
                    </p>
                  </div>
                )}
              </div>
            )}

            {/* Complete Sale Button */}
            <div className="pt-2 flex justify-end space-x-2">
              <button
                onClick={() => setShowPaymentModal(false)}
                className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg text-xs"
              >
                Cancel
              </button>
              <button
                onClick={handleCompleteSale}
                disabled={isSubmitting}
                className="px-6 py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white font-bold rounded-lg text-xs flex items-center space-x-2 shadow-lg disabled:opacity-50"
              >
                {isSubmitting ? <RefreshCw className="w-4 h-4 animate-spin" /> : <CheckCircle2 className="w-4 h-4" />}
                <span>{editingSaleId ? 'Update & Print Bill' : 'Confirm & Print Bill'}</span>
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Held Bills Drawer Modal */}
      {showHeldDrawer && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-end p-0">
          <div className="bg-white h-full w-full max-w-md p-6 shadow-2xl flex flex-col justify-between">
            <div>
              <div className="flex items-center justify-between border-b border-slate-200 pb-3 mb-4">
                <h3 className="text-base font-bold text-slate-900 flex items-center space-x-2">
                  <PauseCircle className="w-5 h-5 text-amber-600" />
                  <span>Held Bills ({heldSales.length})</span>
                </h3>
                <button onClick={() => setShowHeldDrawer(false)} className="text-slate-400 hover:text-slate-600">
                  <X className="w-5 h-5" />
                </button>
              </div>

              <div className="space-y-3 overflow-y-auto max-h-[75vh]">
                {heldSales.length === 0 ? (
                  <div className="text-center py-12 text-slate-400 text-xs">No held bills on this counter.</div>
                ) : (
                  heldSales.map((h) => (
                    <div
                      key={h.id}
                      className="p-3 border border-slate-200 rounded-xl bg-slate-50 hover:bg-amber-50/50 transition flex items-center justify-between text-xs"
                    >
                      <div>
                        <div className="font-bold text-slate-900">{h.customerName}</div>
                        <div className="text-[11px] text-slate-500 font-mono">{h.invoiceNumber}</div>
                        <div className="text-[10px] text-slate-400">
                          {new Date(h.invoiceDate).toLocaleTimeString('en-IN', { timeStyle: 'short' })} •{' '}
                          {h.items.length} items
                        </div>
                      </div>
                      <div className="flex items-center space-x-2">
                        <span className="font-bold text-slate-900">₹{h.grandTotal}</span>
                        <button
                          onClick={() => handleResumeBill(h)}
                          className="px-2.5 py-1.5 bg-indigo-600 text-white rounded-lg font-semibold flex items-center space-x-1 hover:bg-indigo-700"
                        >
                          <PlayCircle className="w-3.5 h-3.5" />
                          <span>Resume</span>
                        </button>
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>

            <button
              onClick={() => setShowHeldDrawer(false)}
              className="w-full py-2 bg-slate-100 text-slate-700 font-semibold rounded-lg text-xs"
            >
              Close
            </button>
          </div>
        </div>
      )}

      {/* Invoice Print & Receipt Preview Modal (A4 Standard Format) */}
      {showInvoiceModal && lastInvoice && (
        <A4InvoiceModal
          invoice={lastInvoice}
          autoPrint={autoPrintInvoice}
          onEditBill={canEditBill ? (inv) => handleStartEditBill(inv) : undefined}
          onReturnOrExchange={(inv) => {
            setShowInvoiceModal(false);
            setAutoPrintInvoice(false);
            setReturnTargetSale(inv);
            setShowReturnModal(true);
          }}
          onClose={() => {
            setShowInvoiceModal(false);
            setAutoPrintInvoice(false);
          }}
        />
      )}

      {/* Sales History Modal */}
      {showHistoryModal && (
        <div className="fixed inset-0 bg-black/60 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl shadow-2xl max-w-5xl w-full p-6 border border-slate-200 space-y-4 max-h-[85vh] overflow-y-auto">
            <div className="flex items-center justify-between border-b border-slate-200 pb-3">
              <h3 className="text-base font-bold text-slate-900 flex items-center space-x-2">
                <History className="w-5 h-5 text-indigo-600" />
                <span>Recent Sales History</span>
              </h3>
              <button onClick={() => setShowHistoryModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="flex items-center gap-2">
              <div className="relative flex-1">
                <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                <input
                  type="text"
                  value={historySearch}
                  onChange={(e) => {
                    const q = e.target.value;
                    setHistorySearch(q);
                    loadSalesHistory(q);
                  }}
                  placeholder="Search completed bills by Invoice #, Customer Phone, or Customer Name..."
                  className="w-full pl-9 pr-3 py-2 bg-slate-50 border border-slate-300 rounded-xl text-xs focus:ring-2 focus:ring-indigo-500 focus:bg-white focus:outline-none"
                />
              </div>
            </div>

            <TableToolbar
              sort={historyTable.sort}
              filterText={historyTable.filterText}
              onFilterTextChange={historyTable.setFilterText}
              placeholder="Quick filter loaded bills..."
              totalCount={salesHistory.length}
              filteredCount={historyTable.processedRows.length}
              hasExtraFilters={Boolean(historySearch.trim())}
              extraClear={() => {
                setHistorySearch('');
                loadSalesHistory('');
              }}
              onClear={historyTable.clearSortAndFilter}
            />

            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider text-[10px]">
                <tr>
                  <SortableTh label="Invoice #" sortKey="invoiceNumber" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                  <SortableTh label="Date" sortKey="invoiceDate" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                  <SortableTh label="Customer" sortKey="customerName" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                  <SortableTh label="Mode" sortKey="documentTypeName" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                  <SortableTh label="Grand Total" sortKey="grandTotal" sort={historyTable.sort} onSort={historyTable.toggleSort} align="right" className="py-2.5 px-3" />
                  <SortableTh label="Status" sortKey="statusName" sort={historyTable.sort} onSort={historyTable.toggleSort} align="center" className="py-2.5 px-3" />
                  <th className="py-2.5 px-3 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {historyTable.processedRows.map((s) => (
                  <tr key={s.id} className="hover:bg-slate-50">
                    <td className="py-2.5 px-3 font-mono font-bold text-indigo-600">{s.invoiceNumber}</td>
                    <td className="py-2.5 px-3 text-slate-500">
                      {new Date(s.invoiceDate).toLocaleDateString('en-IN')}
                    </td>
                    <td className="py-2.5 px-3">
                      <div className="font-semibold text-slate-900">{s.customerName}</div>
                      {s.customerPhone && (
                        <div className="text-[10.5px] text-slate-400 font-mono">{s.customerPhone}</div>
                      )}
                    </td>
                    <td className="py-2.5 px-3">{s.documentTypeName}</td>
                    <td className="py-2.5 px-3 text-right font-black text-slate-900">
                      ₹{s.grandTotal}
                      {Number(s.returnedAmount || 0) > 0 && (
                        <div className="text-[10px] text-rose-600 font-bold">
                          Ret: -₹{Number(s.returnedAmount).toFixed(2)}
                        </div>
                      )}
                    </td>
                    <td className="py-2.5 px-3 text-center">
                      <span
                        className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                          s.statusName === 'Completed'
                            ? 'bg-emerald-100 text-emerald-800'
                            : s.statusName === 'PartiallyRefunded'
                              ? 'bg-amber-100 text-amber-800'
                              : 'bg-rose-100 text-rose-800'
                        }`}
                      >
                        {s.statusName}
                      </span>
                    </td>
                    <td className="py-2.5 px-3 text-right space-x-1 whitespace-nowrap">
                      {canEditBill && s.statusName !== 'Cancelled' && s.statusName !== 'Refunded' && s.statusName !== 'PartiallyRefunded' && Number(s.returnedAmount || 0) <= 0 && (
                        <button
                          onClick={() => handleStartEditBill(s)}
                          className="px-2 py-1 bg-amber-50 hover:bg-amber-100 text-amber-800 border border-amber-200 rounded font-bold text-[11px] inline-flex items-center space-x-1 cursor-pointer"
                          title="Edit Bill"
                        >
                          <Pencil className="w-3.5 h-3.5" />
                          <span>Edit</span>
                        </button>
                      )}
                      {s.statusName !== 'Cancelled' && s.statusName !== 'Refunded' && (
                        <button
                          onClick={() => {
                            setShowHistoryModal(false);
                            setReturnTargetSale(s);
                            setShowReturnModal(true);
                          }}
                          className="px-2 py-1 bg-rose-50 hover:bg-rose-100 text-rose-700 border border-rose-200 rounded font-bold text-[11px] inline-flex items-center space-x-1 cursor-pointer"
                          title="Return or Exchange Items"
                        >
                          <RotateCcw className="w-3.5 h-3.5" />
                          <span>Return</span>
                        </button>
                      )}
                      <button
                        onClick={() => setWhatsAppTargetSale(s)}
                        className="p-1.5 text-emerald-600 hover:bg-emerald-50 rounded cursor-pointer"
                        title="Share via WhatsApp"
                      >
                        <MessageCircle className="w-4 h-4" />
                      </button>
                      <button
                        onClick={() => {
                          setLastInvoice(s);
                          setAutoPrintInvoice(true);
                          setShowInvoiceModal(true);
                        }}
                        className="p-1.5 text-indigo-600 hover:bg-indigo-50 rounded cursor-pointer"
                        title="Reprint Invoice"
                      >
                        <Printer className="w-4 h-4" />
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Return & Exchange Modal */}
      <ReturnExchangeModal
        isOpen={showReturnModal}
        initialSale={returnTargetSale}
        onClose={() => {
          setShowReturnModal(false);
          setReturnTargetSale(null);
        }}
        onCompleted={(createdReturn) => {
          setShowReturnModal(false);
          setReturnTargetSale(null);
          setActiveReturnBill(createdReturn);
        }}
      />

      {/* A4 Return / Exchange Bill Modal */}
      {activeReturnBill && (
        <ReturnExchangeBillModal
          salesReturn={activeReturnBill}
          onClose={() => setActiveReturnBill(null)}
          onViewOriginalBill={(orig) => {
            setActiveReturnBill(null);
            setLastInvoice(orig);
            setAutoPrintInvoice(false);
            setShowInvoiceModal(true);
          }}
          onViewExchangeBill={(ex) => {
            setActiveReturnBill(null);
            setLastInvoice(ex);
            setAutoPrintInvoice(false);
            setShowInvoiceModal(true);
          }}
        />
      )}

      {/* Add / Edit Customer Modal with GSTIN Verification */}
      <CustomerFormModal
        isOpen={showAddCustomerModal}
        onClose={() => {
          setShowAddCustomerModal(false);
          setEditingCustomerInPos(null);
        }}
        onSaved={handleCustomerModalSaved}
        initialCustomer={editingCustomerInPos}
        defaultSearchName={customerModalDefaultName}
        companyId={selectedBranch?.companyId || null}
        branchId={selectedBranchId || null}
        companyName={selectedBranch?.companyName || null}
      />

      {whatsAppTargetSale && (
        <WhatsAppShareModal
          isOpen={!!whatsAppTargetSale}
          onClose={() => setWhatsAppTargetSale(null)}
          title={`Share ${whatsAppTargetSale.invoiceNumber} via WhatsApp`}
          customerLabel={`${whatsAppTargetSale.customerName || 'Walk-in Customer'} • ₹${Number(whatsAppTargetSale.grandTotal || 0).toFixed(2)}`}
          defaultPhone={whatsAppTargetSale.customerPhone || ''}
          initialMessage={formatInvoiceWhatsAppMessage(whatsAppTargetSale)}
        />
      )}
    </div>
  );
};
export default PosBillingPage;

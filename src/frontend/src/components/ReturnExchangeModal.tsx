import React, { useState, useEffect, useMemo } from 'react';
import {
  Search,
  RotateCcw,
  ArrowLeftRight,
  CheckCircle2,
  X,
  RefreshCw,
  ScanBarcode,
  Trash2,
  AlertTriangle,
  Receipt,
  CreditCard,
  Banknote,
  Smartphone,
  Building2,
  Wallet,
} from 'lucide-react';
import api from '../api/client';
import { useAuth } from '../context/AuthContext';
import QuantityStepper from './QuantityStepper';
import {
  SalesReturnDto,
  SalesReturnSettlementType,
  PAYMENT_METHOD_OPTIONS,
} from '../utils/returns';

interface ReturnExchangeModalProps {
  isOpen: boolean;
  initialSale?: any | null;
  onClose: () => void;
  onCompleted: (salesReturn: SalesReturnDto) => void;
}

interface ExchangeCartItem {
  variantId: string;
  productName: string;
  variantName: string;
  sku: string;
  hsnCode?: string;
  unitName: string;
  quantity: number;
  unitPrice: number;
  discountPercentage: number;
  taxRatePercentage: number;
  currentStock: number;
}

export const ReturnExchangeModal: React.FC<ReturnExchangeModalProps> = ({
  isOpen,
  initialSale,
  onClose,
  onCompleted,
}) => {
  const { selectedBranchId } = useAuth();

  // Step 1: Bill search & selection
  const [billSearchQuery, setBillSearchQuery] = useState<string>('');
  const [billSearchResults, setBillSearchResults] = useState<any[]>([]);
  const [isSearchingBills, setIsSearchingBills] = useState<boolean>(false);
  const [selectedSale, setSelectedSale] = useState<any | null>(null);
  const [isLoadingSale, setIsLoadingSale] = useState<boolean>(false);

  // Step 2: Checked return items & quantities (keyed by saleItemId || productVariantId)
  const [checkedMap, setCheckedMap] = useState<Record<string, boolean>>({});
  const [returnQtyMap, setReturnQtyMap] = useState<Record<string, number>>({});
  const [reason, setReason] = useState<string>('Customer return / exchange');

  // Step 3: Settlement choice (1 = Refund, 2 = Exchange)
  const [settlementType, setSettlementType] = useState<SalesReturnSettlementType>(1);

  // Exchange catalog search & cart
  const [exBarcode, setExBarcode] = useState<string>('');
  const [exQuery, setExQuery] = useState<string>('');
  const [exSearchResults, setExSearchResults] = useState<any[]>([]);
  const [isSearchingProducts, setIsSearchingProducts] = useState<boolean>(false);
  const [exchangeCart, setExchangeCart] = useState<ExchangeCartItem[]>([]);
  const [exchangeDocType, setExchangeDocType] = useState<number>(1);

  // Step 4: Payment Type & Details
  const [paymentMethod, setPaymentMethod] = useState<number>(1);
  const [paymentReference, setPaymentReference] = useState<string>('');
  const [paymentDetails, setPaymentDetails] = useState<string>('');
  const [splitCash, setSplitCash] = useState<number>(0);
  const [splitUpi, setSplitUpi] = useState<number>(0);

  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);

  const getItemKey = (item: any) => item.id || item.productVariantId;

  const hydrateSaleSelection = (sale: any) => {
    setSelectedSale(sale);
    setExchangeDocType(sale?.documentType || 1);
    const nextChecked: Record<string, boolean> = {};
    const nextQty: Record<string, number> = {};
    (sale?.items || []).forEach((it: any) => {
      const key = getItemKey(it);
      const remaining = Number(it.remainingReturnableQuantity ?? (it.quantity - (it.returnedQuantity || 0)));
      nextChecked[key] = false;
      nextQty[key] = remaining > 0 ? Math.min(1, remaining) : 0;
    });
    setCheckedMap(nextChecked);
    setReturnQtyMap(nextQty);
    setExchangeCart([]);
    setSettlementType(1);
    setPaymentMethod(1);
    setPaymentReference('');
    setPaymentDetails('');
    setErrorMsg(null);
  };

  useEffect(() => {
    if (!isOpen) return;
    setErrorMsg(null);
    if (initialSale?.id) {
      setIsLoadingSale(true);
      api
        .get(`/sales/${initialSale.id}`)
        .then((res) => hydrateSaleSelection(res.data))
        .catch(() => hydrateSaleSelection(initialSale))
        .finally(() => setIsLoadingSale(false));
    } else {
      setSelectedSale(null);
      loadEligibleBills('');
    }
  }, [isOpen, initialSale?.id]);

  const loadEligibleBills = async (search: string) => {
    setIsSearchingBills(true);
    try {
      const params: Record<string, any> = {};
      if (selectedBranchId) params.branchId = selectedBranchId;
      if (search.trim()) params.search = search.trim();
      const res = await api.get('/sales', { params });
      const rows = (res.data || []).filter(
        (s: any) => s.statusName !== 'Cancelled' && s.statusName !== 'Held'
      );
      setBillSearchResults(rows);
    } catch (err) {
      console.error('Failed to search bills', err);
    } finally {
      setIsSearchingBills(false);
    }
  };

  useEffect(() => {
    if (!isOpen || selectedSale) return;
    const timer = setTimeout(() => {
      loadEligibleBills(billSearchQuery);
    }, 220);
    return () => clearTimeout(timer);
  }, [billSearchQuery, isOpen, selectedSale, selectedBranchId]);

  useEffect(() => {
    if (!isOpen || settlementType !== 2 || !selectedSale) return;
    if (exQuery.trim().length < 2) {
      setExSearchResults([]);
      return;
    }
    const controller = new AbortController();
    const timer = setTimeout(async () => {
      setIsSearchingProducts(true);
      try {
        const res = await api.get('/products/lookup', {
          params: {
            search: exQuery.trim(),
            branchId: selectedSale.branchId || selectedBranchId,
          },
          signal: controller.signal,
        });
        setExSearchResults(res.data || []);
      } catch (err: any) {
        if (err.name !== 'CanceledError' && err.code !== 'ERR_CANCELED') {
          console.error('Product lookup error', err);
        }
      } finally {
        setIsSearchingProducts(false);
      }
    }, 200);
    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [exQuery, isOpen, settlementType, selectedSale?.branchId, selectedBranchId]);

  const handleSelectBill = async (saleSummary: any) => {
    setIsLoadingSale(true);
    setErrorMsg(null);
    try {
      const res = await api.get(`/sales/${saleSummary.id}`);
      hydrateSaleSelection(res.data);
    } catch (err: any) {
      setErrorMsg(err?.response?.data?.message || 'Unable to load full invoice details.');
    } finally {
      setIsLoadingSale(false);
    }
  };

  const handleToggleItem = (item: any) => {
    const key = getItemKey(item);
    const remaining = Number(item.remainingReturnableQuantity ?? (item.quantity - (item.returnedQuantity || 0)));
    if (remaining <= 0) return;

    setCheckedMap((prev) => {
      const next = !prev[key];
      if (next && (!returnQtyMap[key] || returnQtyMap[key] <= 0)) {
        setReturnQtyMap((q) => ({ ...q, [key]: Math.min(1, remaining) }));
      }
      return { ...prev, [key]: next };
    });
  };

  const handleSelectAllReturnable = () => {
    if (!selectedSale?.items) return;
    const nextChecked: Record<string, boolean> = {};
    const nextQty: Record<string, number> = { ...returnQtyMap };
    selectedSale.items.forEach((it: any) => {
      const key = getItemKey(it);
      const remaining = Number(it.remainingReturnableQuantity ?? (it.quantity - (it.returnedQuantity || 0)));
      if (remaining > 0) {
        nextChecked[key] = true;
        nextQty[key] = remaining;
      }
    });
    setCheckedMap(nextChecked);
    setReturnQtyMap(nextQty);
  };

  const handleAddExchangeProduct = (p: any) => {
    setExchangeCart((prev) => {
      const idx = prev.findIndex((x) => x.variantId === p.variantId);
      if (idx >= 0) {
        const clone = [...prev];
        clone[idx] = { ...clone[idx], quantity: clone[idx].quantity + 1 };
        return clone;
      }
      return [
        ...prev,
        {
          variantId: p.variantId,
          productName: p.productName || p.name || 'Product',
          variantName: p.variantName || '',
          sku: p.sku || '',
          hsnCode: p.hsnCode,
          unitName: p.unitSymbol || p.unitName || 'Pcs',
          quantity: 1,
          unitPrice: Number(p.sellingPrice || 0),
          discountPercentage: 0,
          taxRatePercentage: Number(p.taxRatePercentage || 18),
          currentStock: Number(p.currentStock || 0),
        },
      ];
    });
    setExQuery('');
    setExSearchResults([]);
  };

  const handleBarcodeExchange = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!exBarcode.trim() || !selectedSale) return;
    try {
      const res = await api.get('/products/lookup', {
        params: {
          barcode: exBarcode.trim(),
          branchId: selectedSale.branchId || selectedBranchId,
        },
      });
      if (res.data && res.data.length > 0) {
        handleAddExchangeProduct(res.data[0]);
        setExBarcode('');
      } else {
        setErrorMsg(`No product found for barcode '${exBarcode}'.`);
      }
    } catch (err) {
      console.error('Barcode lookup failed', err);
    }
  };

  // Calculations
  const selectedReturnLines = useMemo(() => {
    if (!selectedSale?.items) return [];
    return selectedSale.items
      .filter((it: any) => {
        const key = getItemKey(it);
        const qty = Number(returnQtyMap[key] || 0);
        return checkedMap[key] && qty > 0;
      })
      .map((it: any) => {
        const key = getItemKey(it);
        const qty = Number(returnQtyMap[key] || 0);
        const unitRefund = Number(it.netUnitRefundPrice ?? it.unitPrice ?? 0);
        const refundValue = Math.round(qty * unitRefund * 100) / 100;
        return {
          item: it,
          key,
          qty,
          unitRefund,
          refundValue,
        };
      });
  }, [selectedSale, checkedMap, returnQtyMap]);

  const totalReturnValue = useMemo(
    () => Math.round(selectedReturnLines.reduce((sum: number, l: { refundValue: number }) => sum + l.refundValue, 0) * 100) / 100,
    [selectedReturnLines]
  );

  const exchangeTotal = useMemo(() => {
    const raw = exchangeCart.reduce((sum, item) => {
      const gross = item.quantity * item.unitPrice;
      const disc = item.discountPercentage > 0 ? Math.round(gross * (item.discountPercentage / 100) * 100) / 100 : 0;
      return sum + (gross - disc);
    }, 0);
    return Math.round(raw);
  }, [exchangeCart]);

  const netDiff = useMemo(() => {
    if (settlementType === 1) return totalReturnValue;
    return Math.round((exchangeTotal - totalReturnValue) * 100) / 100;
  }, [settlementType, exchangeTotal, totalReturnValue]);

  useEffect(() => {
    if (settlementType === 2 && netDiff > 0) {
      setSplitCash(Math.floor(netDiff / 2));
      setSplitUpi(Math.round((netDiff - Math.floor(netDiff / 2)) * 100) / 100);
    }
  }, [settlementType, netDiff]);

  const canUseCustomerCredit = Boolean(selectedSale?.customerId);
  const availablePaymentOptions = useMemo(() => {
    return PAYMENT_METHOD_OPTIONS.filter((opt) => {
      if (opt.value === 4 && !canUseCustomerCredit) return false;
      if (opt.value === 5 && !(settlementType === 2 && netDiff > 0)) return false;
      return true;
    });
  }, [canUseCustomerCredit, settlementType, netDiff]);

  if (!isOpen) return null;

  const handleSubmit = async () => {
    setErrorMsg(null);
    if (!selectedSale) {
      setErrorMsg('Please select a completed bill first.');
      return;
    }
    if (selectedReturnLines.length === 0) {
      setErrorMsg('Please check at least one product to return.');
      return;
    }
    if (settlementType === 2 && exchangeCart.length === 0) {
      setErrorMsg('Please add at least one replacement item for exchange.');
      return;
    }
    if (paymentMethod === 4 && !canUseCustomerCredit) {
      setErrorMsg('Customer Khata credit requires a registered customer on the bill.');
      return;
    }

    const differencePayable = settlementType === 2 && netDiff > 0 ? netDiff : 0;
    let exchangeBalancePayments: any[] | undefined = undefined;
    let computedDetails = paymentDetails.trim();

    if (settlementType === 2 && differencePayable > 0 && paymentMethod === 5) {
      const splitSum = Math.round((Number(splitCash || 0) + Number(splitUpi || 0)) * 100) / 100;
      if (Math.abs(splitSum - differencePayable) > 0.5) {
        setErrorMsg(`Split payment total (₹${splitSum.toFixed(2)}) must equal balance payable (₹${differencePayable.toFixed(2)}).`);
        return;
      }
      exchangeBalancePayments = [
        { paymentMethod: 1, amount: Number(splitCash || 0), notes: 'Split Cash part' },
        { paymentMethod: 2, amount: Number(splitUpi || 0), referenceNumber: paymentReference.trim() || undefined, notes: 'Split UPI part' },
      ];
      if (!computedDetails) {
        computedDetails = `Split: Cash ₹${Number(splitCash).toFixed(2)} + UPI ₹${Number(splitUpi).toFixed(2)}${paymentReference ? ` (Ref: ${paymentReference})` : ''}`;
      }
    }

    setIsSubmitting(true);
    try {
      const payload = {
        branchId: selectedSale.branchId,
        originalSaleId: selectedSale.id,
        reason: reason.trim() || (settlementType === 2 ? 'Customer Product Exchange' : 'Customer Sales Return'),
        refundPaymentMethod: settlementType === 2 && netDiff === 0 ? 6 : paymentMethod,
        settlementType,
        paymentReference: paymentReference.trim() || null,
        paymentDetails: computedDetails || null,
        items: selectedReturnLines.map((l: any) => ({
          saleItemId: l.item.id,
          productVariantId: l.item.productVariantId,
          quantity: l.qty,
          unitPrice: l.unitRefund,
        })),
        exchangeDocumentType: settlementType === 2 ? exchangeDocType : undefined,
        exchangeItems:
          settlementType === 2
            ? exchangeCart.map((ex) => ({
                productVariantId: ex.variantId,
                quantity: ex.quantity,
                unitPrice: ex.unitPrice,
                discountPercentage: ex.discountPercentage,
                discountAmount: 0,
              }))
            : undefined,
        exchangeBalancePayments,
      };

      const res = await api.post('/sales/returns/process', payload);
      onCompleted(res.data);
    } catch (err: any) {
      setErrorMsg(err?.response?.data?.message || 'Failed to process return / exchange.');
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="fixed inset-0 bg-slate-900/70 backdrop-blur-sm z-50 flex items-center justify-center p-2 sm:p-4 overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl max-w-6xl w-full max-h-[94vh] flex flex-col overflow-hidden border border-slate-200">
        {/* Modal Header */}
        <div className="bg-slate-900 text-white px-6 py-4 flex items-center justify-between shrink-0">
          <div className="flex items-center space-x-3">
            <div className="p-2 bg-rose-500/20 rounded-xl border border-rose-400/30">
              <RotateCcw className="w-5 h-5 text-rose-300" />
            </div>
            <div>
              <h2 className="text-base font-extrabold tracking-tight">
                Customer Sales Return &amp; Product Exchange
              </h2>
              <p className="text-xs text-slate-400">
                Lookup completed bill, strike out returned items, auto-update branch inventory &amp; settle Refund or Product Exchange
              </p>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-1.5 text-slate-400 hover:text-white hover:bg-slate-800 rounded-lg cursor-pointer"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Scrollable Body */}
        <div className="flex-1 overflow-y-auto p-5 space-y-5 bg-slate-50">
          {errorMsg && (
            <div className="p-3 bg-rose-50 border border-rose-300 rounded-xl text-rose-800 text-xs flex items-center space-x-2 font-semibold">
              <AlertTriangle className="w-4 h-4 shrink-0 text-rose-600" />
              <span>{errorMsg}</span>
            </div>
          )}

          {/* STEP 1: Search Bill by Invoice No / Phone / Name */}
          {!selectedSale ? (
            <div className="bg-white rounded-2xl border border-slate-200 p-5 shadow-sm space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <h3 className="text-sm font-bold text-slate-900">
                    1. Find Completed Customer Bill
                  </h3>
                  <p className="text-xs text-slate-500">
                    Enter Customer <strong>Bill / Invoice Number</strong>, <strong>Mobile Phone</strong>, or <strong>Customer Name</strong>
                  </p>
                </div>
              </div>

              <div className="relative">
                {isSearchingBills ? (
                  <RefreshCw className="w-4 h-4 text-indigo-500 absolute left-3.5 top-3 animate-spin" />
                ) : (
                  <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
                )}
                <input
                  type="text"
                  autoFocus
                  value={billSearchQuery}
                  onChange={(e) => setBillSearchQuery(e.target.value)}
                  placeholder="Type Invoice # (e.g. TSTP/SKL/2026-27/0001), Phone Number, or Customer Name..."
                  className="w-full pl-10 pr-4 py-2.5 bg-slate-50 border border-slate-300 rounded-xl text-sm focus:ring-2 focus:ring-indigo-500 focus:bg-white focus:outline-none"
                />
              </div>

              <div className="border border-slate-200 rounded-xl overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-100 text-slate-700 font-bold uppercase text-[10px]">
                    <tr>
                      <th className="py-2.5 px-3">Bill / Invoice #</th>
                      <th className="py-2.5 px-3">Date</th>
                      <th className="py-2.5 px-3">Customer</th>
                      <th className="py-2.5 px-3">Branch</th>
                      <th className="py-2.5 px-3 text-right">Bill Total</th>
                      <th className="py-2.5 px-3 text-center">Status</th>
                      <th className="py-2.5 px-3 text-right">Action</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 bg-white">
                    {billSearchResults.length === 0 ? (
                      <tr>
                        <td colSpan={7} className="py-8 text-center text-slate-400">
                          {isSearchingBills ? 'Searching completed bills...' : 'No matching completed bills found.'}
                        </td>
                      </tr>
                    ) : (
                      billSearchResults.map((s) => (
                        <tr key={s.id} className="hover:bg-indigo-50/50 transition">
                          <td className="py-2.5 px-3 font-mono font-bold text-indigo-700">
                            {s.invoiceNumber}
                          </td>
                          <td className="py-2.5 px-3 text-slate-500">
                            {new Date(s.invoiceDate).toLocaleDateString('en-IN')}
                          </td>
                          <td className="py-2.5 px-3">
                            <div className="font-bold text-slate-900">{s.customerName}</div>
                            {s.customerPhone && (
                              <div className="text-[11px] text-slate-500">{s.customerPhone}</div>
                            )}
                          </td>
                          <td className="py-2.5 px-3 text-slate-600">{s.branchName}</td>
                          <td className="py-2.5 px-3 text-right font-mono font-bold text-slate-900">
                            ₹{Number(s.grandTotal).toFixed(2)}
                            {Number(s.returnedAmount || 0) > 0 && (
                              <div className="text-[10px] text-rose-600 font-semibold">
                                Returned: ₹{Number(s.returnedAmount).toFixed(2)}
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
                          <td className="py-2.5 px-3 text-right">
                            <button
                              onClick={() => handleSelectBill(s)}
                              disabled={s.statusName === 'Refunded'}
                              className="px-3 py-1.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-bold text-xs disabled:opacity-40 cursor-pointer"
                            >
                              {s.statusName === 'Refunded' ? 'Fully Returned' : 'Select Bill'}
                            </button>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          ) : isLoadingSale ? (
            <div className="py-16 text-center text-slate-500 text-sm flex flex-col items-center space-y-2">
              <RefreshCw className="w-6 h-6 animate-spin text-indigo-600" />
              <span>Loading bill line items...</span>
            </div>
          ) : (
            <>
              {/* Selected Original Bill Banner */}
              <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm flex flex-wrap items-center justify-between gap-3">
                <div className="flex flex-wrap items-center gap-4 text-xs">
                  <div>
                    <div className="text-[10px] uppercase font-bold text-slate-400">Original Bill #</div>
                    <div className="font-mono font-black text-sm text-indigo-700">{selectedSale.invoiceNumber}</div>
                  </div>
                  <div className="h-8 w-px bg-slate-200" />
                  <div>
                    <div className="text-[10px] uppercase font-bold text-slate-400">Customer</div>
                    <div className="font-bold text-slate-900">
                      {selectedSale.customerName}
                      {selectedSale.customerPhone ? ` · ${selectedSale.customerPhone}` : ''}
                    </div>
                  </div>
                  <div className="h-8 w-px bg-slate-200" />
                  <div>
                    <div className="text-[10px] uppercase font-bold text-slate-400">Branch &amp; Paid</div>
                    <div className="font-semibold text-slate-700">
                      {selectedSale.branchName} · ₹{Number(selectedSale.grandTotal).toFixed(2)} ({selectedSale.primaryPaymentMethodName})
                    </div>
                  </div>
                  {Number(selectedSale.returnedAmount || 0) > 0 && (
                    <span className="px-2.5 py-1 bg-amber-100 text-amber-800 rounded-lg font-bold text-[11px]">
                      Previously Returned: ₹{Number(selectedSale.returnedAmount).toFixed(2)}
                    </span>
                  )}
                </div>
                {!initialSale && (
                  <button
                    onClick={() => setSelectedSale(null)}
                    className="px-3 py-1.5 border border-slate-300 text-slate-700 rounded-lg text-xs font-semibold hover:bg-slate-100 cursor-pointer"
                  >
                    Change Bill
                  </button>
                )}
              </div>

              {/* STEP 2: Check Products to Return (with live Strike-Out visual preview) */}
              <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm space-y-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h3 className="text-sm font-bold text-slate-900">
                      1. Check Return Products (Struck Out on Return Bill &amp; Restocked to Inventory)
                    </h3>
                    <p className="text-[11px] text-slate-500">
                      Checked items are struck out from the bill and added back into {selectedSale.branchName} stock automatically.
                    </p>
                  </div>
                  <button
                    type="button"
                    onClick={handleSelectAllReturnable}
                    className="px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-bold cursor-pointer"
                  >
                    Check All Returnable
                  </button>
                </div>

                <div className="border border-slate-200 rounded-xl overflow-x-auto">
                  <table className="w-full text-left text-xs">
                    <thead className="bg-slate-100 text-slate-700 uppercase text-[10px] font-bold">
                      <tr>
                        <th className="py-2.5 px-3 w-10 text-center">Return</th>
                        <th className="py-2.5 px-3">Product / Item</th>
                        <th className="py-2.5 px-3 text-right">Billed Qty</th>
                        <th className="py-2.5 px-3 text-right">Avail. Qty</th>
                        <th className="py-2.5 px-3 text-center w-36">Return Qty</th>
                        <th className="py-2.5 px-3 text-right">Unit Refund (₹)</th>
                        <th className="py-2.5 px-3 text-right">Return Value</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {(selectedSale.items || []).map((item: any) => {
                        const key = getItemKey(item);
                        const remaining = Number(
                          item.remainingReturnableQuantity ?? (item.quantity - (item.returnedQuantity || 0))
                        );
                        const isChecked = Boolean(checkedMap[key]);
                        const retQty = Number(returnQtyMap[key] || 0);
                        const unitRefund = Number(item.netUnitRefundPrice ?? item.unitPrice ?? 0);
                        const rowRefund = isChecked ? Math.round(retQty * unitRefund * 100) / 100 : 0;

                        return (
                          <tr
                            key={key}
                            className={`transition ${
                              remaining <= 0
                                ? 'bg-slate-50 opacity-60'
                                : isChecked
                                  ? 'bg-rose-50/70'
                                  : 'hover:bg-slate-50'
                            }`}
                          >
                            <td className="py-2.5 px-3 text-center">
                              <input
                                type="checkbox"
                                checked={isChecked}
                                disabled={remaining <= 0}
                                onChange={() => handleToggleItem(item)}
                                className="w-4 h-4 accent-rose-600 rounded cursor-pointer"
                              />
                            </td>
                            <td className="py-2.5 px-3">
                              <div className={isChecked ? 'line-through text-rose-800 font-bold' : 'font-bold text-slate-900'}>
                                {item.productName}
                                {item.variantName && item.variantName !== item.productName ? ` — ${item.variantName}` : ''}
                              </div>
                              <div className="text-[10.5px] text-slate-500 flex items-center gap-2 mt-0.5">
                                <span className="font-mono">{item.sku}</span>
                                {isChecked && (
                                  <span className="px-1.5 py-0.5 bg-rose-100 text-rose-800 rounded font-bold text-[10px]">
                                    STRUCK OUT · +INVENTORY
                                  </span>
                                )}
                                {remaining <= 0 && (
                                  <span className="px-1.5 py-0.5 bg-slate-200 text-slate-700 rounded font-bold text-[10px]">
                                    Already Returned
                                  </span>
                                )}
                              </div>
                            </td>
                            <td className="py-2.5 px-3 text-right font-mono">{item.quantity}</td>
                            <td className="py-2.5 px-3 text-right font-mono font-bold text-slate-700">
                              {remaining}
                            </td>
                            <td className="py-2.5 px-3">
                              {remaining > 0 ? (
                                <div className="flex justify-center">
                                  <QuantityStepper
                                    value={retQty}
                                    min={1}
                                    max={remaining}
                                    step={1}
                                    size="sm"
                                    ariaLabel={`Return quantity for ${item.productName}`}
                                    onChange={(val) => {
                                      setReturnQtyMap((prev) => ({ ...prev, [key]: val }));
                                      if (!checkedMap[key] && val > 0) {
                                        setCheckedMap((prev) => ({ ...prev, [key]: true }));
                                      }
                                    }}
                                  />
                                </div>
                              ) : (
                                <span className="text-slate-400 block text-center">—</span>
                              )}
                            </td>
                            <td className="py-2.5 px-3 text-right font-mono">₹{unitRefund.toFixed(2)}</td>
                            <td className="py-2.5 px-3 text-right font-mono font-black">
                              {isChecked ? (
                                <span className="text-rose-700">-₹{rowRefund.toFixed(2)}</span>
                              ) : (
                                <span className="text-slate-400">₹0.00</span>
                              )}
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-12 gap-3 items-center pt-1">
                  <div className="md:col-span-8">
                    <label className="block text-[11px] font-bold text-slate-600 mb-1">Return / Exchange Reason</label>
                    <input
                      type="text"
                      value={reason}
                      onChange={(e) => setReason(e.target.value)}
                      placeholder="e.g. Wrong shade / Size change / Defective seal / Customer exchange"
                      className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                    />
                  </div>
                  <div className="md:col-span-4 bg-rose-50 border border-rose-200 rounded-xl px-4 py-2.5 text-right">
                    <div className="text-[10px] uppercase font-bold text-rose-700">Total Return Credit Value</div>
                    <div className="text-xl font-black font-mono text-rose-800">₹{totalReturnValue.toFixed(2)}</div>
                  </div>
                </div>
              </div>

              {/* STEP 3: Choice — Direct Refund OR Product Exchange */}
              <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm space-y-4">
                <h3 className="text-sm font-bold text-slate-900">
                  2. Choose Settlement Mode: Refund Amount OR Exchange for Another Product
                </h3>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  <button
                    type="button"
                    onClick={() => setSettlementType(1)}
                    className={`p-3.5 rounded-xl border-2 text-left transition flex items-start space-x-3 cursor-pointer ${
                      settlementType === 1
                        ? 'border-rose-600 bg-rose-50 shadow-sm'
                        : 'border-slate-200 hover:border-slate-300 bg-white'
                    }`}
                  >
                    <div className={`p-2 rounded-lg ${settlementType === 1 ? 'bg-rose-600 text-white' : 'bg-slate-100 text-slate-600'}`}>
                      <Banknote className="w-5 h-5" />
                    </div>
                    <div>
                      <div className="font-extrabold text-sm text-slate-900">Refund Return Value</div>
                      <div className="text-[11px] text-slate-600">
                        Return money via Cash / UPI / Card / Bank Transfer or credit to Customer Khata.
                      </div>
                    </div>
                  </button>

                  <button
                    type="button"
                    onClick={() => setSettlementType(2)}
                    className={`p-3.5 rounded-xl border-2 text-left transition flex items-start space-x-3 cursor-pointer ${
                      settlementType === 2
                        ? 'border-indigo-600 bg-indigo-50 shadow-sm'
                        : 'border-slate-200 hover:border-slate-300 bg-white'
                    }`}
                  >
                    <div className={`p-2 rounded-lg ${settlementType === 2 ? 'bg-indigo-600 text-white' : 'bg-slate-100 text-slate-600'}`}>
                      <ArrowLeftRight className="w-5 h-5" />
                    </div>
                    <div>
                      <div className="font-extrabold text-sm text-slate-900">Exchange with Another Product(s)</div>
                      <div className="text-[11px] text-slate-600">
                        Customer selects replacement item(s) against return credit and settles any difference.
                      </div>
                    </div>
                  </button>
                </div>

                {/* Exchange Product Cart Builder */}
                {settlementType === 2 && (
                  <div className="border border-indigo-200 rounded-xl p-4 bg-indigo-50/30 space-y-3">
                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div className="text-xs font-extrabold text-indigo-900">
                        Select Replacement Products (Deducted from {selectedSale.branchName} Inventory)
                      </div>
                      <div className="flex items-center bg-white border border-slate-200 rounded-lg p-0.5 text-[11px]">
                        <button
                          type="button"
                          onClick={() => setExchangeDocType(1)}
                          className={`px-2.5 py-1 rounded font-bold cursor-pointer ${
                            exchangeDocType === 1 ? 'bg-indigo-600 text-white' : 'text-slate-600'
                          }`}
                        >
                          GST Tax Invoice
                        </button>
                        <button
                          type="button"
                          onClick={() => setExchangeDocType(2)}
                          className={`px-2.5 py-1 rounded font-bold cursor-pointer ${
                            exchangeDocType === 2 ? 'bg-indigo-600 text-white' : 'text-slate-600'
                          }`}
                        >
                          Retail Memo
                        </button>
                      </div>
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-12 gap-2.5">
                      <form onSubmit={handleBarcodeExchange} className="md:col-span-4 relative">
                        <ScanBarcode className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                        <input
                          type="text"
                          value={exBarcode}
                          onChange={(e) => setExBarcode(e.target.value)}
                          placeholder="Scan Barcode (Enter)..."
                          className="w-full pl-9 pr-3 py-2 bg-white border border-slate-300 rounded-lg text-xs font-mono focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                        />
                      </form>

                      <div className="md:col-span-8 relative">
                        {isSearchingProducts ? (
                          <RefreshCw className="w-4 h-4 text-indigo-500 absolute left-3 top-2.5 animate-spin" />
                        ) : (
                          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                        )}
                        <input
                          type="text"
                          value={exQuery}
                          onChange={(e) => setExQuery(e.target.value)}
                          placeholder="Search replacement product by name, SKU, or shade..."
                          className="w-full pl-9 pr-3 py-2 bg-white border border-slate-300 rounded-lg text-xs focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                        />

                        {exSearchResults.length > 0 && (
                          <div className="absolute top-10 left-0 right-0 bg-white rounded-xl shadow-xl border border-slate-200 z-40 max-h-60 overflow-y-auto divide-y divide-slate-100">
                            {exSearchResults.map((p) => (
                              <div
                                key={p.variantId}
                                onClick={() => handleAddExchangeProduct(p)}
                                className="p-2.5 hover:bg-indigo-50 cursor-pointer flex items-center justify-between text-xs"
                              >
                                <div>
                                  <div className="font-bold text-slate-900">
                                    {p.productName || p.name} {p.variantName ? `— ${p.variantName}` : ''}
                                  </div>
                                  <div className="text-[10.5px] text-slate-500 font-mono">
                                    {p.sku} · Stock: {p.currentStock ?? 0} {p.unitSymbol || p.unitName}
                                  </div>
                                </div>
                                <div className="font-mono font-bold text-indigo-700">
                                  ₹{Number(p.sellingPrice).toFixed(2)}
                                </div>
                              </div>
                            ))}
                          </div>
                        )}
                      </div>
                    </div>

                    {exchangeCart.length > 0 ? (
                      <div className="border border-slate-200 rounded-xl overflow-x-auto bg-white">
                        <table className="w-full text-left text-xs">
                          <thead className="bg-slate-100 text-slate-700 text-[10px] font-bold uppercase">
                            <tr>
                              <th className="py-2 px-3">Replacement Item</th>
                              <th className="py-2 px-3 text-center w-32">Qty</th>
                              <th className="py-2 px-3 text-right w-28">Rate (₹)</th>
                              <th className="py-2 px-3 text-right w-24">Disc %</th>
                              <th className="py-2 px-3 text-right">Line Total</th>
                              <th className="py-2 px-2 w-8"></th>
                            </tr>
                          </thead>
                          <tbody className="divide-y divide-slate-100">
                            {exchangeCart.map((ex, idx) => {
                              const gross = ex.quantity * ex.unitPrice;
                              const lineTotal = gross - (ex.discountPercentage > 0 ? Math.round(gross * (ex.discountPercentage / 100) * 100) / 100 : 0);
                              return (
                                <tr key={ex.variantId}>
                                  <td className="py-2 px-3">
                                    <div className="font-bold text-slate-900">
                                      {ex.productName} {ex.variantName && ex.variantName !== ex.productName ? `— ${ex.variantName}` : ''}
                                    </div>
                                    <div className="text-[10px] text-slate-500 font-mono">{ex.sku} · GST {ex.taxRatePercentage}%</div>
                                  </td>
                                  <td className="py-2 px-3">
                                    <div className="flex justify-center">
                                      <QuantityStepper
                                        value={ex.quantity}
                                        min={1}
                                        step={1}
                                        size="sm"
                                        ariaLabel={`Exchange quantity for ${ex.productName}`}
                                        onChange={(val) => {
                                          setExchangeCart((prev) =>
                                            prev.map((item, i) => (i === idx ? { ...item, quantity: val } : item))
                                          );
                                        }}
                                      />
                                    </div>
                                  </td>
                                  <td className="py-2 px-3 text-right">
                                    <input
                                      type="number"
                                      min="0"
                                      step="0.01"
                                      value={ex.unitPrice}
                                      onChange={(e) => {
                                        const price = Number(e.target.value) || 0;
                                        setExchangeCart((prev) =>
                                          prev.map((item, i) => (i === idx ? { ...item, unitPrice: price } : item))
                                        );
                                      }}
                                      className="w-24 px-2 py-1 border border-slate-300 rounded text-right font-mono text-xs"
                                    />
                                  </td>
                                  <td className="py-2 px-3 text-right">
                                    <input
                                      type="number"
                                      min="0"
                                      max="100"
                                      step="0.5"
                                      value={ex.discountPercentage}
                                      onChange={(e) => {
                                        const pct = Math.min(100, Math.max(0, Number(e.target.value) || 0));
                                        setExchangeCart((prev) =>
                                          prev.map((item, i) => (i === idx ? { ...item, discountPercentage: pct } : item))
                                        );
                                      }}
                                      className="w-16 px-2 py-1 border border-slate-300 rounded text-right font-mono text-xs"
                                    />
                                  </td>
                                  <td className="py-2 px-3 text-right font-mono font-bold text-slate-900">
                                    ₹{lineTotal.toFixed(2)}
                                  </td>
                                  <td className="py-2 px-2 text-center">
                                    <button
                                      type="button"
                                      onClick={() => setExchangeCart((prev) => prev.filter((_, i) => i !== idx))}
                                      className="p-1 text-rose-500 hover:bg-rose-50 rounded cursor-pointer"
                                    >
                                      <Trash2 className="w-3.5 h-3.5" />
                                    </button>
                                  </td>
                                </tr>
                              );
                            })}
                          </tbody>
                        </table>
                      </div>
                    ) : (
                      <div className="text-center py-4 bg-white border border-dashed border-indigo-200 rounded-xl text-xs text-slate-400">
                        Search or scan replacement items above to exchange against ₹{totalReturnValue.toFixed(2)} return credit.
                      </div>
                    )}

                    {/* Exchange Difference Summary */}
                    <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-1 text-xs">
                      <div className="bg-white border border-slate-200 rounded-xl p-2.5">
                        <div className="text-[10px] font-bold text-slate-400 uppercase">Returned Credit</div>
                        <div className="font-mono font-black text-rose-700 text-base">-₹{totalReturnValue.toFixed(2)}</div>
                      </div>
                      <div className="bg-white border border-slate-200 rounded-xl p-2.5">
                        <div className="text-[10px] font-bold text-slate-400 uppercase">Exchange Items Total</div>
                        <div className="font-mono font-black text-indigo-700 text-base">+₹{exchangeTotal.toFixed(2)}</div>
                      </div>
                      <div
                        className={`rounded-xl p-2.5 border ${
                          netDiff > 0
                            ? 'bg-emerald-50 border-emerald-300 text-emerald-900'
                            : netDiff < 0
                              ? 'bg-amber-50 border-amber-300 text-amber-900'
                              : 'bg-slate-100 border-slate-300 text-slate-800'
                        }`}
                      >
                        <div className="text-[10px] font-bold uppercase">
                          {netDiff > 0
                            ? 'Customer Pays Balance'
                            : netDiff < 0
                              ? 'Shop Refunds Excess'
                              : 'Even Exchange'}
                        </div>
                        <div className="font-mono font-black text-base">
                          ₹{Math.abs(netDiff).toFixed(2)}
                        </div>
                      </div>
                    </div>
                  </div>
                )}
              </div>

              {/* STEP 4: Payment Type & Details */}
              <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm space-y-3">
                <div className="flex items-center justify-between">
                  <h3 className="text-sm font-bold text-slate-900">
                    3. Settlement Payment Type &amp; Details
                  </h3>
                  <span className="text-xs font-mono font-bold text-slate-700">
                    {settlementType === 1
                      ? `Refund Payout: ₹${totalReturnValue.toFixed(2)}`
                      : netDiff > 0
                        ? `Collect Extra: ₹${netDiff.toFixed(2)}`
                        : netDiff < 0
                          ? `Refund Balance: ₹${Math.abs(netDiff).toFixed(2)}`
                          : '₹0.00 (Even Exchange)'}
                  </span>
                </div>

                {!(settlementType === 2 && netDiff === 0) && (
                  <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-6 gap-2">
                    {availablePaymentOptions.map((opt) => (
                      <button
                        key={opt.value}
                        type="button"
                        onClick={() => setPaymentMethod(opt.value)}
                        className={`p-2 rounded-xl border text-xs font-bold flex items-center justify-center space-x-1.5 cursor-pointer transition ${
                          paymentMethod === opt.value
                            ? 'bg-slate-900 text-white border-slate-900 shadow'
                            : 'bg-slate-50 text-slate-700 border-slate-200 hover:bg-slate-100'
                        }`}
                      >
                        {opt.value === 1 && <Banknote className="w-3.5 h-3.5" />}
                        {opt.value === 2 && <Smartphone className="w-3.5 h-3.5" />}
                        {opt.value === 3 && <CreditCard className="w-3.5 h-3.5" />}
                        {opt.value === 6 && <Building2 className="w-3.5 h-3.5" />}
                        {opt.value === 4 && <Wallet className="w-3.5 h-3.5" />}
                        {opt.value === 5 && <Receipt className="w-3.5 h-3.5" />}
                        <span>{opt.label}</span>
                      </button>
                    ))}
                  </div>
                )}

                {settlementType === 2 && netDiff > 0 && paymentMethod === 5 && (
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 p-3 bg-indigo-50 border border-indigo-200 rounded-xl">
                    <div>
                      <label className="block text-[11px] font-bold text-indigo-900 mb-1">Split Cash Portion (₹)</label>
                      <input
                        type="number"
                        min="0"
                        step="0.01"
                        value={splitCash}
                        onChange={(e) => {
                          const c = Number(e.target.value) || 0;
                          setSplitCash(c);
                          setSplitUpi(Math.max(0, Math.round((netDiff - c) * 100) / 100));
                        }}
                        className="w-full px-3 py-1.5 bg-white border border-indigo-300 rounded-lg font-mono text-xs"
                      />
                    </div>
                    <div>
                      <label className="block text-[11px] font-bold text-indigo-900 mb-1">Split UPI Portion (₹)</label>
                      <input
                        type="number"
                        min="0"
                        step="0.01"
                        value={splitUpi}
                        onChange={(e) => setSplitUpi(Number(e.target.value) || 0)}
                        className="w-full px-3 py-1.5 bg-white border border-indigo-300 rounded-lg font-mono text-xs"
                      />
                    </div>
                  </div>
                )}

                <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                  <div>
                    <label className="block text-[11px] font-bold text-slate-600 mb-1">
                      Payment Reference / UTR / Transaction ID (Optional)
                    </label>
                    <input
                      type="text"
                      value={paymentReference}
                      onChange={(e) => setPaymentReference(e.target.value)}
                      placeholder={
                        paymentMethod === 2 || paymentMethod === 5
                          ? 'UPI Ref / UTR Number'
                          : paymentMethod === 3
                            ? 'Card Auth Code / RRN'
                            : paymentMethod === 6
                              ? 'NEFT / IMPS Bank Reference'
                              : 'Voucher / Counter Slip Reference'
                      }
                      className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                    />
                  </div>
                  <div>
                    <label className="block text-[11px] font-bold text-slate-600 mb-1">
                      Payment &amp; Return Settlement Details (Saved on Bill)
                    </label>
                    <input
                      type="text"
                      value={paymentDetails}
                      onChange={(e) => setPaymentDetails(e.target.value)}
                      placeholder="e.g. Refunded via GPay to customer mobile / Balance collected in Cash"
                      className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                    />
                  </div>
                </div>
              </div>
            </>
          )}
        </div>

        {/* Footer Actions */}
        <div className="px-6 py-4 bg-white border-t border-slate-200 flex flex-wrap items-center justify-between gap-3 shrink-0">
          <div className="text-xs text-slate-600">
            {selectedSale && selectedReturnLines.length > 0 ? (
              <span>
                <strong>{selectedReturnLines.length}</strong> item(s) checked for return (
                <strong className="text-rose-700">₹{totalReturnValue.toFixed(2)}</strong>)
                {settlementType === 2 && exchangeCart.length > 0 && (
                  <>
                    {' '}
                    · Exchange with <strong>{exchangeCart.length}</strong> new item(s) (
                    <strong className="text-indigo-700">₹{exchangeTotal.toFixed(2)}</strong>)
                  </>
                )}
              </span>
            ) : (
              <span>Select a completed bill and check item(s) to process return or exchange.</span>
            )}
          </div>

          <div className="flex items-center space-x-2">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-xl text-xs hover:bg-slate-50 cursor-pointer"
            >
              Cancel
            </button>
            {selectedSale && (
              <button
                type="button"
                onClick={handleSubmit}
                disabled={isSubmitting || selectedReturnLines.length === 0}
                className="px-5 py-2.5 bg-indigo-600 hover:bg-indigo-700 text-white font-bold rounded-xl text-xs flex items-center space-x-2 shadow-lg disabled:opacity-50 cursor-pointer"
              >
                {isSubmitting ? (
                  <RefreshCw className="w-4 h-4 animate-spin" />
                ) : (
                  <CheckCircle2 className="w-4 h-4" />
                )}
                <span>
                  {settlementType === 2
                    ? 'Confirm Return & Exchange + Print Bill'
                    : 'Confirm Return & Restock + Print Bill'}
                </span>
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};

export default ReturnExchangeModal;

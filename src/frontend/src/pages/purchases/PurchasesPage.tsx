import React, { useState, useEffect } from 'react';
import { useAuth } from '../../context/AuthContext';
import api from '../../api/client';
import QuantityStepper from '../../components/QuantityStepper';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  Truck,
  FileText,
  Users,
  RotateCcw,
  CreditCard,
  Plus,
  Search,
  Check
} from 'lucide-react';

interface Supplier {
  id: string;
  code: string;
  name: string;
  gstin?: string;
  phone: string;
  email?: string;
  address?: string;
  city?: string;
  state?: string;
  pincode?: string;
  creditPeriodDays: number;
  creditLimit: number;
  outstandingBalance: number;
  isActive: boolean;
  contacts: Array<{
    id: string;
    contactPerson: string;
    designation?: string;
    phone: string;
    email?: string;
  }>;
}

interface PurchaseOrder {
  id: string;
  orderNumber: string;
  supplierName: string;
  orderDate: string;
  expectedDeliveryDate?: string;
  statusName: string;
  subTotal: number;
  taxAmount: number;
  totalAmount: number;
  items: Array<{
    id: string;
    productName: string;
    sku: string;
    orderedQuantity: number;
    receivedQuantity: number;
    unitCost: number;
    lineTotal: number;
  }>;
}

interface PurchaseReceipt {
  id: string;
  receiptNumber: string;
  supplierName: string;
  supplierInvoiceNumber?: string;
  receiptDate: string;
  status: number;
  subTotal: number;
  taxAmount: number;
  totalAmount: number;
  items: Array<{
    id: string;
    productName: string;
    sku: string;
    batchNumber?: string;
    expiryDate?: string;
    receivedQuantity: number;
    unitCost: number;
    lineTotal: number;
  }>;
}

interface SupplierReturn {
  id: string;
  returnNumber: string;
  supplierName: string;
  returnDate: string;
  reason: string;
  totalAmount: number;
  status: number;
  items: Array<{
    id: string;
    productName: string;
    sku: string;
    returnQuantity: number;
    unitCost: number;
    lineTotal: number;
  }>;
}

interface SupplierPayment {
  id: string;
  supplierName: string;
  paymentNumber: string;
  paymentDate: string;
  amount: number;
  paymentMethodName: string;
  referenceNumber?: string;
  notes?: string;
}

export const PurchasesPage: React.FC = () => {
  const { selectedBranchId } = useAuth();
  const [activeTab, setActiveTab] = useState<'receipts' | 'orders' | 'suppliers' | 'returns' | 'payments'>('receipts');
  const [loading, setLoading] = useState<boolean>(false);
  const [search, setSearch] = useState<string>('');

  // Data states
  const [receipts, setReceipts] = useState<PurchaseReceipt[]>([]);
  const receiptsTable = useTableSort(receipts);
  const [orders, setOrders] = useState<PurchaseOrder[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [returns, setReturns] = useState<SupplierReturn[]>([]);
  const [payments, setPayments] = useState<SupplierPayment[]>([]);

  // Variants list for selection
  const [variants, setVariants] = useState<Array<{ id: string; name: string; sku: string; price: number }>>([]);

  // Modals
  const [showSupplierModal, setShowSupplierModal] = useState<boolean>(false);
  const [showPoModal, setShowPoModal] = useState<boolean>(false);
  const [showReceiptModal, setShowReceiptModal] = useState<boolean>(false);
  const [showReturnModal, setShowReturnModal] = useState<boolean>(false);
  const [showPaymentModal, setShowPaymentModal] = useState<boolean>(false);

  // Forms
  const [supCode, setSupCode] = useState<string>('');
  const [supName, setSupName] = useState<string>('');
  const [supGstin, setSupGstin] = useState<string>('');
  const [supPhone, setSupPhone] = useState<string>('');
  const [supEmail, setSupEmail] = useState<string>('');
  const [supAddress, setSupAddress] = useState<string>('');
  const [supCreditDays, setSupCreditDays] = useState<number>(30);

  const [selectedSupplierId, setSelectedSupplierId] = useState<string>('');
  const [selectedVariantId, setSelectedVariantId] = useState<string>('');
  const [itemQty, setItemQty] = useState<number>(1);
  const [itemCost, setItemCost] = useState<number>(0);
  const [invoiceNo, setInvoiceNo] = useState<string>('');
  const [batchNo, setBatchNo] = useState<string>('');

  const [returnReason, setReturnReason] = useState<string>('');
  const [payAmount, setPayAmount] = useState<number>(0);
  const [payMethod, setPayMethod] = useState<number>(4); // UPI
  const [payRef, setPayRef] = useState<string>('');

  useEffect(() => {
    loadVariants();
  }, []);

  useEffect(() => {
    loadTabData();
  }, [activeTab, selectedBranchId]);

  const loadVariants = async () => {
    try {
      const res = await api.get('/products');
      const vars: Array<{ id: string; name: string; sku: string; price: number }> = [];
      res.data.forEach((p: any) => {
        p.variants?.forEach((v: any) => {
          vars.push({
            id: v.id,
            name: `${p.name} (${v.variantName})`,
            sku: v.sku,
            price: v.purchasePrice || 0,
          });
        });
      });
      setVariants(vars);
    } catch (err) {
      console.error('Failed to load variants', err);
    }
  };

  const loadTabData = async () => {
    setLoading(true);
    try {
      if (activeTab === 'receipts') {
        const res = await api.get('/purchases/receipts', { params: { branchId: selectedBranchId } });
        setReceipts(res.data);
      } else if (activeTab === 'orders') {
        const res = await api.get('/purchases/orders', { params: { branchId: selectedBranchId } });
        setOrders(res.data);
      } else if (activeTab === 'suppliers') {
        const res = await api.get('/suppliers', { params: { search } });
        setSuppliers(res.data);
      } else if (activeTab === 'returns') {
        const res = await api.get('/purchases/returns', { params: { branchId: selectedBranchId } });
        setReturns(res.data);
      } else if (activeTab === 'payments') {
        const res = await api.get('/suppliers/payments');
        setPayments(res.data);
      }
    } catch (err) {
      console.error('Failed to load purchases tab data', err);
    } finally {
      setLoading(false);
    }
  };

  const handleCreateSupplier = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await api.post('/suppliers', {
        code: supCode,
        name: supName,
        gstin: supGstin,
        phone: supPhone,
        email: supEmail,
        address: supAddress,
        creditPeriodDays: Number(supCreditDays),
      });
      setShowSupplierModal(false);
      setSupCode('');
      setSupName('');
      setSupGstin('');
      setSupPhone('');
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to create supplier');
    }
  };

  const handleCreatePurchaseReceipt = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedBranchId || !selectedSupplierId || !selectedVariantId) return;
    try {
      await api.post('/purchases/receipts', {
        branchId: selectedBranchId,
        supplierId: selectedSupplierId,
        supplierInvoiceNumber: invoiceNo,
        items: [
          {
            productVariantId: selectedVariantId,
            batchNumber: batchNo,
            receivedQuantity: Number(itemQty),
            unitCost: Number(itemCost),
          },
        ],
      });
      setShowReceiptModal(false);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to record purchase receipt');
    }
  };

  const handleCreatePurchaseOrder = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedBranchId || !selectedSupplierId || !selectedVariantId) return;
    try {
      await api.post('/purchases/orders', {
        branchId: selectedBranchId,
        supplierId: selectedSupplierId,
        items: [
          {
            productVariantId: selectedVariantId,
            orderedQuantity: Number(itemQty),
            unitCost: Number(itemCost),
          },
        ],
      });
      setShowPoModal(false);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to create purchase order');
    }
  };

  const handleApprovePo = async (id: string) => {
    try {
      await api.post(`/purchases/orders/${id}/approve`);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to approve order');
    }
  };

  const handleCreateSupplierReturn = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedBranchId || !selectedSupplierId || !selectedVariantId) return;
    try {
      await api.post('/purchases/returns', {
        branchId: selectedBranchId,
        supplierId: selectedSupplierId,
        reason: returnReason,
        items: [
          {
            productVariantId: selectedVariantId,
            returnQuantity: Number(itemQty),
            unitCost: Number(itemCost),
          },
        ],
      });
      setShowReturnModal(false);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to record supplier return');
    }
  };

  const handleRecordPayment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedSupplierId) return;
    try {
      await api.post(`/suppliers/${selectedSupplierId}/payments`, {
        supplierId: selectedSupplierId,
        branchId: selectedBranchId,
        amount: Number(payAmount),
        paymentMethod: Number(payMethod),
        referenceNumber: payRef,
      });
      setShowPaymentModal(false);
      loadTabData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to record payment');
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-6 space-y-6">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 bg-white p-6 rounded-xl shadow-sm border border-slate-200">
        <div>
          <div className="flex items-center space-x-2">
            <span className="p-2 bg-emerald-50 text-emerald-600 rounded-lg">
              <Truck className="w-5 h-5" />
            </span>
            <h1 className="text-xl font-bold text-slate-900 tracking-tight">Purchases & Supplier Management</h1>
          </div>
          <p className="text-xs text-slate-500 mt-1">
            Goods inward receipts with automatic stock ledger updates, PO lifecycles, supplier balances & returns.
          </p>
        </div>

        {/* Global Action Buttons */}
        <div className="flex items-center space-x-2">
          <button
            onClick={() => {
              if (suppliers.length === 0) api.get('/suppliers').then((r) => setSuppliers(r.data));
              setShowReceiptModal(true);
            }}
            className="px-3 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition shadow-sm"
          >
            <Plus className="w-4 h-4" />
            <span>Goods Inward Receipt</span>
          </button>
          <button
            onClick={() => {
              if (suppliers.length === 0) api.get('/suppliers').then((r) => setSuppliers(r.data));
              setShowPoModal(true);
            }}
            className="px-3 py-2 bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition shadow-sm"
          >
            <FileText className="w-4 h-4" />
            <span>New Purchase Order</span>
          </button>
          <button
            onClick={() => setShowSupplierModal(true)}
            className="px-3 py-2 bg-slate-800 hover:bg-slate-900 text-white text-xs font-semibold rounded-lg flex items-center space-x-1.5 transition shadow-sm"
          >
            <Users className="w-4 h-4" />
            <span>Add Supplier</span>
          </button>
        </div>
      </div>

      {/* Tabs */}
      <div className="flex border-b border-slate-200 space-x-4 text-xs font-medium">
        <button
          onClick={() => setActiveTab('receipts')}
          className={`pb-3 px-2 border-b-2 flex items-center space-x-2 ${
            activeTab === 'receipts'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Truck className="w-4 h-4" />
          <span>Goods Inward Receipts</span>
        </button>

        <button
          onClick={() => setActiveTab('orders')}
          className={`pb-3 px-2 border-b-2 flex items-center space-x-2 ${
            activeTab === 'orders'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <FileText className="w-4 h-4" />
          <span>Purchase Orders</span>
        </button>

        <button
          onClick={() => setActiveTab('suppliers')}
          className={`pb-3 px-2 border-b-2 flex items-center space-x-2 ${
            activeTab === 'suppliers'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Users className="w-4 h-4" />
          <span>Suppliers Directory</span>
        </button>

        <button
          onClick={() => setActiveTab('returns')}
          className={`pb-3 px-2 border-b-2 flex items-center space-x-2 ${
            activeTab === 'returns'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <RotateCcw className="w-4 h-4" />
          <span>Supplier Returns</span>
        </button>

        <button
          onClick={() => setActiveTab('payments')}
          className={`pb-3 px-2 border-b-2 flex items-center space-x-2 ${
            activeTab === 'payments'
              ? 'border-indigo-600 text-indigo-600 font-bold'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <CreditCard className="w-4 h-4" />
          <span>Payment History</span>
        </button>
      </div>

      {/* Tab 1: Goods Inward Receipts */}
      {activeTab === 'receipts' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-4 border-b border-slate-100 flex items-center justify-between">
            <h2 className="text-sm font-bold text-slate-800">Inward Goods Receipts (Stock-In Recorded)</h2>
            <span className="text-xs text-slate-500">Every inward receipt automatically increments branch stock</span>
          </div>

          <TableToolbar
            sort={receiptsTable.sort}
            filterText={receiptsTable.filterText}
            onFilterTextChange={receiptsTable.setFilterText}
            placeholder="Quick filter receipts..."
            totalCount={receipts.length}
            filteredCount={receiptsTable.processedRows.length}
            onClear={receiptsTable.clearSortAndFilter}
          />
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <SortableTh label="Receipt #" sortKey="receiptNumber" sort={receiptsTable.sort} onSort={receiptsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Date" sortKey="receiptDate" sort={receiptsTable.sort} onSort={receiptsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Supplier" sortKey="supplierName" sort={receiptsTable.sort} onSort={receiptsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Supplier Invoice #" sortKey="supplierInvoiceNumber" sort={receiptsTable.sort} onSort={receiptsTable.toggleSort} className="py-3 px-4" />
                  <th className="py-3 px-4">Items Received</th>
                  <SortableTh label="Total Inward (₹)" sortKey="grandTotal" sort={receiptsTable.sort} onSort={receiptsTable.toggleSort} align="right" className="py-3 px-4" />
                  <SortableTh label="Status" sortKey="statusName" sort={receiptsTable.sort} onSort={receiptsTable.toggleSort} align="center" className="py-3 px-4" />
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {loading ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-slate-400">
                      Loading inward receipts...
                    </td>
                  </tr>
                ) : receiptsTable.processedRows.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-slate-400">
                      No purchase receipts recorded yet. Click "Goods Inward Receipt" to record your first stock inward.
                    </td>
                  </tr>
                ) : (
                  receiptsTable.processedRows.map((r) => (
                    <tr key={r.id} className="hover:bg-slate-50 transition">
                      <td className="py-3 px-4 font-mono font-bold text-indigo-600">{r.receiptNumber}</td>
                      <td className="py-3 px-4 text-slate-500">
                        {new Date(r.receiptDate).toLocaleDateString('en-IN')}
                      </td>
                      <td className="py-3 px-4 font-semibold text-slate-900">{r.supplierName}</td>
                      <td className="py-3 px-4 font-mono text-slate-600">{r.supplierInvoiceNumber || '-'}</td>
                      <td className="py-3 px-4">
                        {r.items.length > 0 ? (
                          r.items.map((i) => (
                            <div key={i.id} className="text-[11px]">
                              {i.productName} ({i.receivedQuantity} units @ ₹{i.unitCost})
                              {i.batchNumber && <span className="text-slate-400 ml-1 font-mono">[{i.batchNumber}]</span>}
                            </div>
                          ))
                        ) : (
                          <span className="text-[11px] text-slate-500 italic">
                            {(r as any).notes || 'Consolidated inward receipt'}
                          </span>
                        )}
                      </td>
                      <td className="py-3 px-4 text-right font-black text-slate-900">
                        ₹{r.totalAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-center">
                        <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-100 text-emerald-800">
                          Stock In Posted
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

      {/* Tab 2: Purchase Orders */}
      {activeTab === 'orders' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-4 border-b border-slate-100 flex items-center justify-between">
            <h2 className="text-sm font-bold text-slate-800">Purchase Orders</h2>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <th className="py-3 px-4">PO #</th>
                  <th className="py-3 px-4">Order Date</th>
                  <th className="py-3 px-4">Supplier</th>
                  <th className="py-3 px-4">Ordered vs Received</th>
                  <th className="py-3 px-4 text-right">Total Amount (₹)</th>
                  <th className="py-3 px-4 text-center">Status</th>
                  <th className="py-3 px-4 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {orders.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-slate-400">
                      No purchase orders found.
                    </td>
                  </tr>
                ) : (
                  orders.map((po) => (
                    <tr key={po.id} className="hover:bg-slate-50 transition">
                      <td className="py-3 px-4 font-mono font-bold text-indigo-600">{po.orderNumber}</td>
                      <td className="py-3 px-4 text-slate-500">{new Date(po.orderDate).toLocaleDateString('en-IN')}</td>
                      <td className="py-3 px-4 font-semibold text-slate-900">{po.supplierName}</td>
                      <td className="py-3 px-4">
                        {po.items.map((i) => (
                          <div key={i.id} className="text-[11px]">
                            {i.productName}: {i.receivedQuantity} / {i.orderedQuantity} recvd
                          </div>
                        ))}
                      </td>
                      <td className="py-3 px-4 text-right font-black text-slate-900">
                        ₹{po.totalAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-center">
                        <span
                          className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                            po.statusName === 'Received'
                              ? 'bg-emerald-100 text-emerald-800'
                              : po.statusName === 'Approved'
                              ? 'bg-indigo-100 text-indigo-800'
                              : 'bg-amber-100 text-amber-800'
                          }`}
                        >
                          {po.statusName}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-right">
                        {po.statusName === 'Draft' && (
                          <button
                            onClick={() => handleApprovePo(po.id)}
                            className="px-2.5 py-1 bg-indigo-600 hover:bg-indigo-700 text-white rounded text-[11px] font-semibold flex items-center space-x-1 ml-auto"
                          >
                            <Check className="w-3 h-3" />
                            <span>Approve PO</span>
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

      {/* Tab 3: Suppliers Directory */}
      {activeTab === 'suppliers' && (
        <div className="space-y-4">
          <div className="flex items-center justify-between bg-white p-4 rounded-xl border border-slate-200">
            <div className="relative w-80">
              <Search className="w-4 h-4 absolute left-3 top-2.5 text-slate-400" />
              <input
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                onKeyDown={(e) => e.key === 'Enter' && loadTabData()}
                placeholder="Search Supplier Name, Code or GSTIN..."
                className="w-full pl-9 pr-3 py-1.5 border border-slate-300 rounded-lg text-xs"
              />
            </div>
            <button
              onClick={() => setShowSupplierModal(true)}
              className="px-3 py-1.5 bg-slate-800 hover:bg-slate-900 text-white text-xs font-semibold rounded-lg flex items-center space-x-1"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>Add Supplier</span>
            </button>
          </div>

          <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs text-slate-600">
                <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                  <tr>
                    <th className="py-3 px-4">Supplier Code & Name</th>
                    <th className="py-3 px-4">GSTIN</th>
                    <th className="py-3 px-4">Contact & Phone</th>
                    <th className="py-3 px-4">Credit Period</th>
                    <th className="py-3 px-4 text-right">Outstanding Balance (₹)</th>
                    <th className="py-3 px-4 text-center">Status</th>
                    <th className="py-3 px-4 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {suppliers.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="py-8 text-center text-slate-400">
                        No suppliers registered yet.
                      </td>
                    </tr>
                  ) : (
                    suppliers.map((s) => (
                      <tr key={s.id} className="hover:bg-slate-50 transition">
                        <td className="py-3 px-4">
                          <div className="font-bold text-slate-900">{s.name}</div>
                          <div className="font-mono text-slate-400 text-[10px]">{s.code}</div>
                        </td>
                        <td className="py-3 px-4 font-mono text-[11px] text-slate-700">{s.gstin || 'Unregistered'}</td>
                        <td className="py-3 px-4">
                          <div>{s.phone}</div>
                          {s.email && <div className="text-slate-400 text-[10px]">{s.email}</div>}
                        </td>
                        <td className="py-3 px-4 text-slate-700">{s.creditPeriodDays} Days</td>
                        <td className="py-3 px-4 text-right font-black text-rose-600">
                          ₹{s.outstandingBalance.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="py-3 px-4 text-center">
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                              s.isActive ? 'bg-emerald-100 text-emerald-800' : 'bg-slate-100 text-slate-600'
                            }`}
                          >
                            {s.isActive ? 'Active' : 'Inactive'}
                          </span>
                        </td>
                        <td className="py-3 px-4 text-right">
                          <button
                            onClick={() => {
                              setSelectedSupplierId(s.id);
                              setPayAmount(s.outstandingBalance > 0 ? s.outstandingBalance : 0);
                              setShowPaymentModal(true);
                            }}
                            className="px-2.5 py-1 bg-emerald-600 hover:bg-emerald-700 text-white rounded text-[11px] font-semibold flex items-center space-x-1 ml-auto"
                          >
                            <CreditCard className="w-3 h-3" />
                            <span>Record Payment</span>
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

      {/* Tab 4: Supplier Returns */}
      {activeTab === 'returns' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-4 border-b border-slate-100 flex items-center justify-between">
            <h2 className="text-sm font-bold text-slate-800">Supplier Returns (Defective Goods Dispatched)</h2>
            <button
              onClick={() => {
                if (suppliers.length === 0) api.get('/suppliers').then((r) => setSuppliers(r.data));
                setShowReturnModal(true);
              }}
              className="px-3 py-1.5 bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold rounded-lg flex items-center space-x-1"
            >
              <Plus className="w-3.5 h-3.5" />
              <span>Record Supplier Return</span>
            </button>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <th className="py-3 px-4">Return #</th>
                  <th className="py-3 px-4">Date</th>
                  <th className="py-3 px-4">Supplier</th>
                  <th className="py-3 px-4">Reason</th>
                  <th className="py-3 px-4">Items Returned</th>
                  <th className="py-3 px-4 text-right">Total Debit (₹)</th>
                  <th className="py-3 px-4 text-center">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {returns.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-8 text-center text-slate-400">
                      No supplier returns recorded.
                    </td>
                  </tr>
                ) : (
                  returns.map((r) => (
                    <tr key={r.id} className="hover:bg-slate-50 transition">
                      <td className="py-3 px-4 font-mono font-bold text-rose-600">{r.returnNumber}</td>
                      <td className="py-3 px-4 text-slate-500">{new Date(r.returnDate).toLocaleDateString('en-IN')}</td>
                      <td className="py-3 px-4 font-semibold text-slate-900">{r.supplierName}</td>
                      <td className="py-3 px-4 text-slate-600">{r.reason}</td>
                      <td className="py-3 px-4">
                        {r.items.map((i) => (
                          <div key={i.id} className="text-[11px]">
                            {i.productName} ({i.returnQuantity} units @ ₹{i.unitCost})
                          </div>
                        ))}
                      </td>
                      <td className="py-3 px-4 text-right font-black text-slate-900">
                        ₹{r.totalAmount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-4 text-center">
                        <span className="px-2 py-0.5 rounded-full text-[10px] font-bold bg-emerald-100 text-emerald-800">
                          Dispatched & Debited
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

      {/* Tab 5: Supplier Payment History */}
      {activeTab === 'payments' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-4 border-b border-slate-100 flex items-center justify-between">
            <h2 className="text-sm font-bold text-slate-800">Supplier Payment Records</h2>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <th className="py-3 px-4">Payment #</th>
                  <th className="py-3 px-4">Date</th>
                  <th className="py-3 px-4">Supplier</th>
                  <th className="py-3 px-4">Method</th>
                  <th className="py-3 px-4">Reference #</th>
                  <th className="py-3 px-4 text-right">Amount Paid (₹)</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {payments.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="py-8 text-center text-slate-400">
                      No payments recorded yet.
                    </td>
                  </tr>
                ) : (
                  payments.map((p) => (
                    <tr key={p.id} className="hover:bg-slate-50 transition">
                      <td className="py-3 px-4 font-mono font-bold text-emerald-600">{p.paymentNumber}</td>
                      <td className="py-3 px-4 text-slate-500">{new Date(p.paymentDate).toLocaleDateString('en-IN')}</td>
                      <td className="py-3 px-4 font-semibold text-slate-900">{p.supplierName}</td>
                      <td className="py-3 px-4">{p.paymentMethodName}</td>
                      <td className="py-3 px-4 font-mono text-slate-500">{p.referenceNumber || '-'}</td>
                      <td className="py-3 px-4 text-right font-black text-emerald-600">
                        ₹{p.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}
      {showSupplierModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <Users className="w-5 h-5 text-indigo-600" />
              <span>Register New Supplier</span>
            </h3>

            <form onSubmit={handleCreateSupplier} className="space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Supplier Code *</label>
                  <input
                    type="text"
                    required
                    placeholder="e.g. SUP-AP"
                    value={supCode}
                    onChange={(e) => setSupCode(e.target.value.toUpperCase())}
                    className="w-full border border-slate-300 rounded-lg p-2 font-mono uppercase"
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Company / Name *</label>
                  <input
                    type="text"
                    required
                    placeholder="e.g. Asian Paints Depot"
                    value={supName}
                    onChange={(e) => setSupName(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">GSTIN (Optional)</label>
                  <input
                    type="text"
                    placeholder="33AAACA1234A1Z5"
                    value={supGstin}
                    onChange={(e) => setSupGstin(e.target.value.toUpperCase())}
                    className="w-full border border-slate-300 rounded-lg p-2 font-mono uppercase"
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Phone Number *</label>
                  <input
                    type="text"
                    required
                    placeholder="9876543210"
                    value={supPhone}
                    onChange={(e) => setSupPhone(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Email</label>
                  <input
                    type="email"
                    placeholder="orders@supplier.com"
                    value={supEmail}
                    onChange={(e) => setSupEmail(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Credit Period (Days)</label>
                  <input
                    type="number"
                    value={supCreditDays}
                    onChange={(e) => setSupCreditDays(Number(e.target.value))}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Address</label>
                <input
                  type="text"
                  placeholder="Street address, City, Pincode"
                  value={supAddress}
                  onChange={(e) => setSupAddress(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-3">
                <button
                  type="button"
                  onClick={() => setShowSupplierModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 text-white font-semibold rounded-lg hover:bg-indigo-700"
                >
                  Save Supplier
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: Inward Goods Receipt */}
      {showReceiptModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <Truck className="w-5 h-5 text-emerald-600" />
              <span>Record Inward Goods Receipt</span>
            </h3>

            <form onSubmit={handleCreatePurchaseReceipt} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Supplier *</label>
                <select
                  value={selectedSupplierId}
                  onChange={(e) => setSelectedSupplierId(e.target.value)}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Select Supplier --</option>
                  {suppliers.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.name} ({s.code})
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Product Variant *</label>
                <select
                  value={selectedVariantId}
                  onChange={(e) => {
                    setSelectedVariantId(e.target.value);
                    const v = variants.find((x) => x.id === e.target.value);
                    if (v) setItemCost(v.price);
                  }}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Select Product Variant --</option>
                  {variants.map((v) => (
                    <option key={v.id} value={v.id}>
                      {v.name} - SKU: {v.sku}
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Supplier Invoice #</label>
                  <input
                    type="text"
                    placeholder="INV-9988"
                    value={invoiceNo}
                    onChange={(e) => setInvoiceNo(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Batch Number</label>
                  <input
                    type="text"
                    placeholder="BATCH-2026-A"
                    value={batchNo}
                    onChange={(e) => setBatchNo(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Received Quantity *</label>
                  <QuantityStepper
                    value={itemQty}
                    min={1}
                    step={1}
                    size="md"
                    required
                    ariaLabel="Received quantity"
                    onChange={setItemQty}
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Purchase Unit Cost (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    value={itemCost}
                    onChange={(e) => setItemCost(Number(e.target.value))}
                    required
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div className="bg-emerald-50 border border-emerald-200 p-2.5 rounded-lg text-emerald-800 text-[11px] font-medium">
                Line Total: ₹{(itemQty * itemCost).toLocaleString('en-IN', { minimumFractionDigits: 2 })} (Will be
                added to branch stock and supplier balance)
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowReceiptModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-emerald-600 text-white font-semibold rounded-lg hover:bg-emerald-700"
                >
                  Post Inward Receipt
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: New Purchase Order */}
      {showPoModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <FileText className="w-5 h-5 text-indigo-600" />
              <span>Generate Purchase Order</span>
            </h3>

            <form onSubmit={handleCreatePurchaseOrder} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Supplier *</label>
                <select
                  value={selectedSupplierId}
                  onChange={(e) => setSelectedSupplierId(e.target.value)}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Select Supplier --</option>
                  {suppliers.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.name} ({s.code})
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Product Variant *</label>
                <select
                  value={selectedVariantId}
                  onChange={(e) => {
                    setSelectedVariantId(e.target.value);
                    const v = variants.find((x) => x.id === e.target.value);
                    if (v) setItemCost(v.price);
                  }}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Select Product Variant --</option>
                  {variants.map((v) => (
                    <option key={v.id} value={v.id}>
                      {v.name} - SKU: {v.sku}
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Order Quantity *</label>
                  <QuantityStepper
                    value={itemQty}
                    min={1}
                    step={1}
                    size="md"
                    required
                    ariaLabel="Order quantity"
                    onChange={setItemQty}
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Agreed Cost (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    value={itemCost}
                    onChange={(e) => setItemCost(Number(e.target.value))}
                    required
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowPoModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 text-white font-semibold rounded-lg hover:bg-indigo-700"
                >
                  Create Purchase Order
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: Supplier Return */}
      {showReturnModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <RotateCcw className="w-5 h-5 text-rose-600" />
              <span>Record Supplier Return (Stock Out)</span>
            </h3>

            <form onSubmit={handleCreateSupplierReturn} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Supplier *</label>
                <select
                  value={selectedSupplierId}
                  onChange={(e) => setSelectedSupplierId(e.target.value)}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Select Supplier --</option>
                  {suppliers.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.name} ({s.code})
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Product Variant *</label>
                <select
                  value={selectedVariantId}
                  onChange={(e) => {
                    setSelectedVariantId(e.target.value);
                    const v = variants.find((x) => x.id === e.target.value);
                    if (v) setItemCost(v.price);
                  }}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value="">-- Select Product Variant --</option>
                  {variants.map((v) => (
                    <option key={v.id} value={v.id}>
                      {v.name} - SKU: {v.sku}
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Return Quantity *</label>
                  <QuantityStepper
                    value={itemQty}
                    min={1}
                    step={1}
                    size="md"
                    required
                    ariaLabel="Return quantity"
                    onChange={setItemQty}
                  />
                </div>
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Unit Cost (₹) *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    value={itemCost}
                    onChange={(e) => setItemCost(Number(e.target.value))}
                    required
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Reason for Return *</label>
                <input
                  type="text"
                  required
                  placeholder="e.g. Expired batch / damaged tins"
                  value={returnReason}
                  onChange={(e) => setReturnReason(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowReturnModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-rose-600 text-white font-semibold rounded-lg hover:bg-rose-700"
                >
                  Dispatch Return
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: Supplier Payment */}
      {showPaymentModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-4 flex items-center space-x-2">
              <CreditCard className="w-5 h-5 text-emerald-600" />
              <span>Record Supplier Payment</span>
            </h3>

            <form onSubmit={handleRecordPayment} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Payment Amount (₹) *</label>
                <input
                  type="number"
                  step="0.01"
                  min="0.01"
                  value={payAmount}
                  onChange={(e) => setPayAmount(Number(e.target.value))}
                  required
                  className="w-full border border-slate-300 rounded-lg p-2 font-bold text-slate-900"
                />
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Payment Method *</label>
                <select
                  value={payMethod}
                  onChange={(e) => setPayMethod(Number(e.target.value))}
                  className="w-full border border-slate-300 rounded-lg p-2"
                >
                  <option value={4}>UPI (GooglePay / PhonePe / Paytm)</option>
                  <option value={2}>Bank Transfer (NEFT / RTGS)</option>
                  <option value={1}>Cash</option>
                  <option value={3}>Cheque</option>
                  <option value={5}>Other</option>
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Reference / UTR / Cheque #</label>
                <input
                  type="text"
                  placeholder="e.g. UTR1234567890"
                  value={payRef}
                  onChange={(e) => setPayRef(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 font-mono"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowPaymentModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-emerald-600 text-white font-semibold rounded-lg hover:bg-emerald-700"
                >
                  Save Payment
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};
export default PurchasesPage;

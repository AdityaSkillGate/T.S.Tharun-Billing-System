import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import QuantityStepper from '../../components/QuantityStepper';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  ArrowRightLeft,
  Truck,
  CheckCircle,
  AlertTriangle,
  XCircle,
  Plus,
  Printer,
  Search,
  FileText,
  RefreshCw,
  X,
  AlertCircle
} from 'lucide-react';

interface BranchItem {
  branchId: string;
  branchName: string;
  branchCode: string;
  companyId?: string;
  companyName?: string;
  companyGstin?: string;
}

interface ProductVariantItem {
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  totalAvailableStock: number;
}

interface StockTransferItemDto {
  id: string;
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  barcode?: string;
  unitName: string;
  availableSourceStock: number;
  quantityRequested: number;
  quantityDispatched: number;
  quantityReceived: number;
  quantityInTransit: number;
  quantityDamaged: number;
  quantityMissing: number;
  unitCost: number;
  lineValue: number;
  discrepancyReason: number;
  discrepancyReasonName: string;
  discrepancyNotes?: string;
  isDiscrepancyResolved: boolean;
}

interface StockTransferDto {
  id: string;
  sourceBranchId: string;
  sourceBranchName: string;
  sourceBranchCode: string;
  sourceCompanyId?: string;
  sourceCompanyName: string;
  sourceCompanyGstin: string;
  destinationBranchId: string;
  destinationBranchName: string;
  destinationBranchCode: string;
  destinationCompanyId?: string;
  destinationCompanyName: string;
  destinationCompanyGstin: string;
  transferType: number; // 1 = SameCompany, 2 = InterCompany
  transferTypeName: string;
  transferNumber: string;
  deliveryChallanNumber?: string;
  transferDate: string;
  status: number;
  statusName: string;
  requestedAt?: string;
  approvedAt?: string;
  rejectedAt?: string;
  rejectionReason?: string;
  dispatchedAt?: string;
  vehicleNumber?: string;
  transportMode?: string;
  driverName?: string;
  driverPhone?: string;
  receivedAt?: string;
  hasDiscrepancy: boolean;
  discrepancyStatus: number;
  discrepancyStatusName: string;
  discrepancyResolutionNotes?: string;
  cancelledAt?: string;
  cancellationReason?: string;
  isInterCompanyStatutoryPosted: boolean;
  interCompanyBlockReason?: string;
  notes?: string;
  totalQuantityRequested: number;
  totalQuantityDispatched: number;
  totalQuantityReceived: number;
  totalQuantityInTransit: number;
  totalQuantityDiscrepancy: number;
  totalTransferValue: number;
  items: StockTransferItemDto[];
}

interface DeliveryChallanDoc {
  transferId: string;
  transferNumber: string;
  deliveryChallanNumber: string;
  documentDate: string;
  transferType: number;
  documentTitle: string;
  ruleReference: string;
  statutoryWarning?: string;
  senderCompanyName: string;
  senderGSTIN: string;
  senderBranchName: string;
  senderBranchCode: string;
  senderAddress: string;
  senderPhone?: string;
  recipientCompanyName: string;
  recipientGSTIN: string;
  recipientBranchName: string;
  recipientBranchCode: string;
  recipientAddress: string;
  recipientPhone?: string;
  vehicleNumber?: string;
  transportMode?: string;
  driverName?: string;
  driverPhone?: string;
  dispatchedAt?: string;
  receivedAt?: string;
  status: string;
  notes?: string;
  declarationText: string;
  lines: Array<{
    sNo: number;
    productName: string;
    variantName: string;
    sku: string;
    hsnCode?: string;
    unitName: string;
    quantity: number;
    rate: number;
    amount: number;
  }>;
  totalQuantity: number;
  totalValue: number;
}

interface InTransitItem {
  transferId: string;
  transferNumber: string;
  deliveryChallanNumber: string;
  dispatchedAt: string;
  sourceBranchName: string;
  destinationBranchName: string;
  companyName: string;
  transferType: number;
  productName: string;
  sku: string;
  unitName: string;
  quantityDispatched: number;
  quantityInTransit: number;
  estimatedValue: number;
  daysInTransit: number;
}

interface DiscrepancyItem {
  transferId: string;
  transferNumber: string;
  transferDate: string;
  sourceBranchName: string;
  destinationBranchName: string;
  productName: string;
  sku: string;
  quantityDispatched: number;
  quantityReceived: number;
  quantityDamaged: number;
  quantityMissing: number;
  discrepancyReasonName: string;
  discrepancyNotes?: string;
  discrepancyStatusName: string;
  discrepancyLossValue: number;
}

interface StockTransfersViewProps {
  user: any;
  effectiveBranchId: string;
  availableBranches: BranchItem[];
  availableVariants: ProductVariantItem[];
  onStockUpdated: () => void;
}

export const StockTransfersView: React.FC<StockTransfersViewProps> = ({
  effectiveBranchId,
  availableBranches,
  availableVariants,
  onStockUpdated
}) => {
  const [subView, setSubView] = useState<'transfers' | 'inTransit' | 'discrepancies'>('transfers');
  const [loading, setLoading] = useState(false);
  const [transfers, setTransfers] = useState<StockTransferDto[]>([]);
  const [inTransitList, setInTransitList] = useState<InTransitItem[]>([]);
  const [discrepancyList, setDiscrepancyList] = useState<DiscrepancyItem[]>([]);

  // Filters
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [typeFilter, setTypeFilter] = useState<string>('');
  const [searchQuery, setSearchQuery] = useState('');

  // Modals state
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showDispatchModal, setShowDispatchModal] = useState(false);
  const [showReceiveModal, setShowReceiveModal] = useState(false);
  const [showCancelModal, setShowCancelModal] = useState(false);
  const [showRejectModal, setShowRejectModal] = useState(false);
  const [showResolveModal, setShowResolveModal] = useState(false);
  const [showChallanModal, setShowChallanModal] = useState(false);
  const [selectedTransfer, setSelectedTransfer] = useState<StockTransferDto | null>(null);
  const [challanDoc, setChallanDoc] = useState<DeliveryChallanDoc | null>(null);

  // Create Transfer Form state
  const [srcBranchId, setSrcBranchId] = useState(effectiveBranchId || '');
  const [dstBranchId, setDstBranchId] = useState('');
  const [transferNotes, setTransferNotes] = useState('');
  const [lineItems, setLineItems] = useState<Array<{ productVariantId: string; quantity: number }>>([
    { productVariantId: '', quantity: 1 }
  ]);
  const [formError, setFormError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  // Dispatch Form state
  const [dispatchVehicle, setDispatchVehicle] = useState('');
  const [dispatchMode, setDispatchMode] = useState('Road');
  const [dispatchDriverName, setDispatchDriverName] = useState('');
  const [dispatchDriverPhone, setDispatchDriverPhone] = useState('');
  const [dispatchNotes, setDispatchNotes] = useState('');

  // Receive Form state
  const [receiveLines, setReceiveLines] = useState<
    Array<{
      productVariantId: string;
      productName: string;
      sku: string;
      inTransitQty: number;
      receivedGood: number;
      damaged: number;
      missing: number;
      reason: number;
      notes: string;
    }>
  >([]);
  const [receiveNotes, setReceiveNotes] = useState('');

  // Cancel & Reject state
  const [cancelReason, setCancelReason] = useState('');
  const [rejectReason, setRejectReason] = useState('');

  // Resolve Discrepancy state
  const [resolveAction, setResolveAction] = useState<number>(1); // 1 = WriteOff, 3 = RecoverGoods
  const [resolveNotes, setResolveNotes] = useState('');

  useEffect(() => {
    loadData();
  }, [subView, statusFilter, typeFilter, effectiveBranchId]);

  const loadData = async () => {
    setLoading(true);
    try {
      if (subView === 'transfers') {
        const res = await api.get('/inventory/transfers', {
          params: {
            branchId: effectiveBranchId || undefined,
            status: statusFilter ? Number(statusFilter) : undefined,
            transferType: typeFilter ? Number(typeFilter) : undefined
          }
        });
        setTransfers(res.data);
      } else if (subView === 'inTransit') {
        const res = await api.get('/inventory/transfers/reports/in-transit', {
          params: { branchId: effectiveBranchId || undefined }
        });
        setInTransitList(res.data);
      } else if (subView === 'discrepancies') {
        const res = await api.get('/inventory/transfers/reports/discrepancies', {
          params: { branchId: effectiveBranchId || undefined }
        });
        setDiscrepancyList(res.data);
      }
    } catch (err) {
      console.error('Failed to load transfers', err);
    } finally {
      setLoading(false);
    }
  };

  // Source & Destination Branch details for Create Modal
  const selectedSourceBranch = availableBranches.find((b) => b.branchId === srcBranchId);
  const selectedDestBranch = availableBranches.find((b) => b.branchId === dstBranchId);
  const isInterCompanyTransfer =
    selectedSourceBranch &&
    selectedDestBranch &&
    selectedSourceBranch.companyId !== selectedDestBranch.companyId;

  // Handlers
  const handleOpenCreateModal = () => {
    setSrcBranchId(effectiveBranchId || availableBranches[0]?.branchId || '');
    setDstBranchId('');
    setTransferNotes('');
    setLineItems([{ productVariantId: '', quantity: 1 }]);
    setFormError('');
    setShowCreateModal(true);
  };

  const handleAddLineItem = () => {
    setLineItems([...lineItems, { productVariantId: '', quantity: 1 }]);
  };

  const handleRemoveLineItem = (index: number) => {
    if (lineItems.length > 1) {
      setLineItems(lineItems.filter((_, i) => i !== index));
    }
  };

  const handleLineItemChange = (index: number, field: 'productVariantId' | 'quantity', val: any) => {
    const updated = [...lineItems];
    updated[index] = { ...updated[index], [field]: val };
    setLineItems(updated);
  };

  const handleCreateTransferSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFormError('');

    if (!srcBranchId || !dstBranchId) {
      setFormError('Please select both source and destination branches.');
      return;
    }
    if (srcBranchId === dstBranchId) {
      setFormError('Source and Destination branches cannot be the same.');
      return;
    }
    const validItems = lineItems.filter((item) => item.productVariantId && item.quantity > 0);
    if (validItems.length === 0) {
      setFormError('Please add at least one item with quantity greater than zero.');
      return;
    }

    setSubmitting(true);
    try {
      await api.post('/inventory/transfers', {
        sourceBranchId: srcBranchId,
        destinationBranchId: dstBranchId,
        notes: transferNotes,
        items: validItems.map((i) => ({ productVariantId: i.productVariantId, quantity: Number(i.quantity) }))
      });
      setShowCreateModal(false);
      loadData();
      onStockUpdated();
    } catch (err: any) {
      setFormError(err.response?.data?.message || 'Failed to create transfer.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleRequestApproval = async (id: string) => {
    try {
      await api.post(`/inventory/transfers/${id}/request`);
      loadData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to submit transfer request.');
    }
  };

  const handleApprove = async (id: string) => {
    try {
      await api.post(`/inventory/transfers/${id}/approve`);
      loadData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to approve transfer.');
    }
  };

  const handleOpenDispatchModal = (t: StockTransferDto) => {
    setSelectedTransfer(t);
    setDispatchVehicle(t.vehicleNumber || '');
    setDispatchMode(t.transportMode || 'Road');
    setDispatchDriverName(t.driverName || '');
    setDispatchDriverPhone(t.driverPhone || '');
    setDispatchNotes('');
    setShowDispatchModal(true);
  };

  const handleDispatchSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedTransfer) return;
    setSubmitting(true);
    try {
      await api.post(`/inventory/transfers/${selectedTransfer.id}/dispatch`, {
        vehicleNumber: dispatchVehicle,
        transportMode: dispatchMode,
        driverName: dispatchDriverName,
        driverPhone: dispatchDriverPhone,
        notes: dispatchNotes
      });
      setShowDispatchModal(false);
      loadData();
      onStockUpdated();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Dispatch failed.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleOpenReceiveModal = (t: StockTransferDto) => {
    setSelectedTransfer(t);
    setReceiveLines(
      t.items.map((i) => ({
        productVariantId: i.productVariantId,
        productName: i.productName,
        sku: i.sku,
        inTransitQty: i.quantityInTransit,
        receivedGood: i.quantityInTransit,
        damaged: 0,
        missing: 0,
        reason: 0,
        notes: ''
      }))
    );
    setReceiveNotes('');
    setShowReceiveModal(true);
  };

  const handleReceiveSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedTransfer) return;

    // Validate no negatives and sum <= inTransit
    for (const line of receiveLines) {
      if (line.receivedGood < 0 || line.damaged < 0 || line.missing < 0) {
        alert(`Quantities for ${line.productName} cannot be negative.`);
        return;
      }
      const total = line.receivedGood + line.damaged + line.missing;
      if (total > line.inTransitQty) {
        alert(`Total reported quantity (${total}) for ${line.productName} exceeds in-transit quantity (${line.inTransitQty}).`);
        return;
      }
    }

    setSubmitting(true);
    try {
      await api.post(`/inventory/transfers/${selectedTransfer.id}/receive`, {
        notes: receiveNotes,
        items: receiveLines.map((l) => ({
          productVariantId: l.productVariantId,
          receivedQuantity: Number(l.receivedGood),
          damagedQuantity: Number(l.damaged),
          missingQuantity: Number(l.missing),
          discrepancyReason: Number(l.reason),
          discrepancyNotes: l.notes
        }))
      });
      setShowReceiveModal(false);
      loadData();
      onStockUpdated();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to receive stock.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleOpenCancelModal = (t: StockTransferDto) => {
    setSelectedTransfer(t);
    setCancelReason('');
    setShowCancelModal(true);
  };

  const handleCancelSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedTransfer || !cancelReason.trim()) return;
    setSubmitting(true);
    try {
      await api.post(`/inventory/transfers/${selectedTransfer.id}/cancel`, {
        reason: cancelReason
      });
      setShowCancelModal(false);
      loadData();
      onStockUpdated();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to cancel transfer.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleOpenRejectModal = (t: StockTransferDto) => {
    setSelectedTransfer(t);
    setRejectReason('');
    setShowRejectModal(true);
  };

  const handleRejectSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedTransfer || !rejectReason.trim()) return;
    setSubmitting(true);
    try {
      await api.post(`/inventory/transfers/${selectedTransfer.id}/reject`, {
        reason: rejectReason
      });
      setShowRejectModal(false);
      loadData();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to reject transfer.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleOpenResolveModal = (t: StockTransferDto) => {
    setSelectedTransfer(t);
    setResolveAction(1);
    setResolveNotes('');
    setShowResolveModal(true);
  };

  const handleResolveSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedTransfer || !resolveNotes.trim()) return;
    setSubmitting(true);
    try {
      await api.post(`/inventory/transfers/${selectedTransfer.id}/resolve-discrepancy`, {
        action: resolveAction,
        resolutionNotes: resolveNotes
      });
      setShowResolveModal(false);
      loadData();
      onStockUpdated();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to resolve discrepancy.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleViewChallan = async (id: string) => {
    try {
      const res = await api.get(`/inventory/transfers/${id}/document`);
      setChallanDoc(res.data);
      setShowChallanModal(true);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to load delivery challan.');
    }
  };

  // KPI Calculations
  const totalTransfersCount = transfers.length;
  const draftOrRequestedCount = transfers.filter((t) => t.status === 1 || t.status === 2).length;
  const approvedCount = transfers.filter((t) => t.status === 3).length;
  const inTransitCount = transfers.filter((t) => t.status === 4 || t.status === 5).length;
  const discrepancyCount = transfers.filter((t) => t.hasDiscrepancy && t.discrepancyStatus !== 2).length;
  const completedCount = transfers.filter((t) => t.status === 6).length;

  const filteredTransfers = transfers.filter((t) => {
    if (!searchQuery) return true;
    const q = searchQuery.toLowerCase();
    return (
      t.transferNumber.toLowerCase().includes(q) ||
      (t.deliveryChallanNumber && t.deliveryChallanNumber.toLowerCase().includes(q)) ||
      t.sourceBranchName.toLowerCase().includes(q) ||
      t.destinationBranchName.toLowerCase().includes(q) ||
      t.items.some((i) => i.productName.toLowerCase().includes(q) || i.sku.toLowerCase().includes(q))
    );
  });

  const transfersTable = useTableSort(filteredTransfers);

  return (
    <div className="space-y-4">
      {/* KPI STATS CARDS */}
      <div className="grid grid-cols-2 md:grid-cols-6 gap-3">
        <div
          onClick={() => { setSubView('transfers'); setStatusFilter(''); }}
          className={`p-3 rounded-xl border cursor-pointer transition ${
            subView === 'transfers' && !statusFilter
              ? 'bg-indigo-50 border-indigo-300 ring-2 ring-indigo-500'
              : 'bg-white border-slate-200 hover:border-slate-300'
          }`}
        >
          <div className="text-[10px] uppercase font-bold text-slate-500 tracking-wider">All Transfers</div>
          <div className="text-xl font-black text-slate-900 mt-1">{totalTransfersCount}</div>
        </div>

        <div
          onClick={() => { setSubView('transfers'); setStatusFilter('2'); }}
          className={`p-3 rounded-xl border cursor-pointer transition ${
            subView === 'transfers' && statusFilter === '2'
              ? 'bg-amber-50 border-amber-300 ring-2 ring-amber-500'
              : 'bg-white border-slate-200 hover:border-slate-300'
          }`}
        >
          <div className="text-[10px] uppercase font-bold text-amber-700 tracking-wider">Pending Approval</div>
          <div className="text-xl font-black text-amber-800 mt-1">{draftOrRequestedCount}</div>
        </div>

        <div
          onClick={() => { setSubView('transfers'); setStatusFilter('3'); }}
          className={`p-3 rounded-xl border cursor-pointer transition ${
            subView === 'transfers' && statusFilter === '3'
              ? 'bg-blue-50 border-blue-300 ring-2 ring-blue-500'
              : 'bg-white border-slate-200 hover:border-slate-300'
          }`}
        >
          <div className="text-[10px] uppercase font-bold text-blue-700 tracking-wider">Approved (Ready)</div>
          <div className="text-xl font-black text-blue-800 mt-1">{approvedCount}</div>
        </div>

        <div
          onClick={() => { setSubView('inTransit'); }}
          className={`p-3 rounded-xl border cursor-pointer transition ${
            subView === 'inTransit'
              ? 'bg-sky-50 border-sky-300 ring-2 ring-sky-500'
              : 'bg-white border-slate-200 hover:border-slate-300'
          }`}
        >
          <div className="text-[10px] uppercase font-bold text-sky-700 tracking-wider flex items-center justify-between">
            <span>In-Transit</span>
            <Truck className="w-3.5 h-3.5 text-sky-600" />
          </div>
          <div className="text-xl font-black text-sky-800 mt-1">{inTransitCount}</div>
        </div>

        <div
          onClick={() => { setSubView('discrepancies'); }}
          className={`p-3 rounded-xl border cursor-pointer transition ${
            subView === 'discrepancies'
              ? 'bg-rose-50 border-rose-300 ring-2 ring-rose-500'
              : 'bg-white border-slate-200 hover:border-slate-300'
          }`}
        >
          <div className="text-[10px] uppercase font-bold text-rose-700 tracking-wider flex items-center justify-between">
            <span>Discrepancies</span>
            <AlertTriangle className="w-3.5 h-3.5 text-rose-600" />
          </div>
          <div className="text-xl font-black text-rose-800 mt-1">{discrepancyCount}</div>
        </div>

        <div
          onClick={() => { setSubView('transfers'); setStatusFilter('6'); }}
          className={`p-3 rounded-xl border cursor-pointer transition ${
            subView === 'transfers' && statusFilter === '6'
              ? 'bg-emerald-50 border-emerald-300 ring-2 ring-emerald-500'
              : 'bg-white border-slate-200 hover:border-slate-300'
          }`}
        >
          <div className="text-[10px] uppercase font-bold text-emerald-700 tracking-wider">Completed</div>
          <div className="text-xl font-black text-emerald-800 mt-1">{completedCount}</div>
        </div>
      </div>

      {/* VIEW SELECTOR & ACTIONS BAR */}
      <div className="bg-white rounded-xl shadow-sm border border-slate-200 p-3 flex flex-wrap items-center justify-between gap-3">
        {/* Sub-view buttons */}
        <div className="flex items-center space-x-1 bg-slate-100 p-1 rounded-lg text-xs font-semibold">
          <button
            onClick={() => setSubView('transfers')}
            className={`px-3 py-1.5 rounded-md flex items-center space-x-1.5 transition ${
              subView === 'transfers' ? 'bg-white text-indigo-700 shadow-sm font-bold' : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            <ArrowRightLeft className="w-3.5 h-3.5" />
            <span>Transfer Workflows</span>
          </button>
          <button
            onClick={() => setSubView('inTransit')}
            className={`px-3 py-1.5 rounded-md flex items-center space-x-1.5 transition ${
              subView === 'inTransit' ? 'bg-white text-sky-700 shadow-sm font-bold' : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            <Truck className="w-3.5 h-3.5" />
            <span>In-Transit Shipments</span>
          </button>
          <button
            onClick={() => setSubView('discrepancies')}
            className={`px-3 py-1.5 rounded-md flex items-center space-x-1.5 transition ${
              subView === 'discrepancies' ? 'bg-white text-rose-700 shadow-sm font-bold' : 'text-slate-600 hover:text-slate-900'
            }`}
          >
            <AlertTriangle className="w-3.5 h-3.5" />
            <span>Discrepancy Audits</span>
          </button>
        </div>

        {/* Filter controls & Search */}
        <div className="flex items-center space-x-2 text-xs flex-1 max-w-xl justify-end">
          {subView === 'transfers' && (
            <>
              <select
                value={typeFilter}
                onChange={(e) => setTypeFilter(e.target.value)}
                className="border border-slate-300 rounded-lg px-2.5 py-1.5 bg-white text-slate-700 focus:ring-1 focus:ring-indigo-500"
              >
                <option value="">All Types</option>
                <option value="1">Same Company (Rule 55)</option>
                <option value="2">Inter-Company</option>
              </select>

              <select
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                className="border border-slate-300 rounded-lg px-2.5 py-1.5 bg-white text-slate-700 focus:ring-1 focus:ring-indigo-500"
              >
                <option value="">All Statuses</option>
                <option value="1">Draft</option>
                <option value="2">Requested</option>
                <option value="3">Approved</option>
                <option value="4">Dispatched</option>
                <option value="5">Partially Received</option>
                <option value="6">Received</option>
                <option value="7">Rejected</option>
                <option value="8">Cancelled</option>
                <option value="9">Closed with Discrepancy</option>
              </select>
            </>
          )}

          <div className="relative flex-1 min-w-[150px]">
            <Search className="w-3.5 h-3.5 text-slate-400 absolute left-2.5 top-2.5" />
            <input
              type="text"
              placeholder="Search transfer #, Challan #, item..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              className="w-full pl-8 pr-3 py-1.5 border border-slate-300 rounded-lg text-xs focus:ring-1 focus:ring-indigo-500"
            />
          </div>

          <button
            onClick={loadData}
            title="Refresh"
            className="p-1.5 text-slate-500 hover:text-slate-800 border border-slate-300 rounded-lg hover:bg-slate-50"
          >
            <RefreshCw className="w-4 h-4" />
          </button>

          <button
            onClick={handleOpenCreateModal}
            className="px-3 py-1.5 bg-indigo-600 hover:bg-indigo-700 text-white font-semibold rounded-lg flex items-center space-x-1.5 shadow-sm whitespace-nowrap"
          >
            <Plus className="w-3.5 h-3.5" />
            <span>New Transfer</span>
          </button>
        </div>
      </div>

      {/* VIEW 1: TRANSFERS WORKFLOW TABLE */}
      {subView === 'transfers' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <TableToolbar
            sort={transfersTable.sort}
            filterText={transfersTable.filterText}
            onFilterTextChange={transfersTable.setFilterText}
            placeholder="Quick filter transfers..."
            totalCount={filteredTransfers.length}
            filteredCount={transfersTable.processedRows.length}
            hasExtraFilters={Boolean(searchQuery || statusFilter || typeFilter)}
            extraClear={() => {
              setSearchQuery('');
              setStatusFilter('');
              setTypeFilter('');
            }}
            onClear={transfersTable.clearSortAndFilter}
          />
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <SortableTh label="Transfer / Challan #" sortKey="transferNumber" sort={transfersTable.sort} onSort={transfersTable.toggleSort} className="py-3 px-3" />
                  <SortableTh label="Date" sortKey="transferDate" sort={transfersTable.sort} onSort={transfersTable.toggleSort} className="py-3 px-3" />
                  <SortableTh label="Source & Destination" sortKey="sourceBranchName" sort={transfersTable.sort} onSort={transfersTable.toggleSort} className="py-3 px-3" />
                  <SortableTh label="Transfer Type" sortKey="transferTypeName" sort={transfersTable.sort} onSort={transfersTable.toggleSort} className="py-3 px-3" />
                  <th className="py-3 px-3 text-right">Items & Qty</th>
                  <SortableTh label="Status" sortKey="statusName" sort={transfersTable.sort} onSort={transfersTable.toggleSort} align="center" className="py-3 px-3" />
                  <th className="py-3 px-3 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {loading ? (
                  <tr>
                    <td colSpan={7} className="py-12 text-center text-slate-400">
                      Loading transfers...
                    </td>
                  </tr>
                ) : transfersTable.processedRows.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-12 text-center text-slate-400">
                      No stock transfers found matching filters.
                    </td>
                  </tr>
                ) : (
                  transfersTable.processedRows.map((t) => (
                    <tr key={t.id} className="hover:bg-slate-50/80 transition">
                      <td className="py-3 px-3">
                        <div className="font-mono font-bold text-indigo-600">{t.transferNumber}</div>
                        {t.deliveryChallanNumber && (
                          <div className="text-[10px] font-mono text-slate-500 flex items-center space-x-1">
                            <FileText className="w-3 h-3 text-slate-400" />
                            <span>{t.deliveryChallanNumber}</span>
                          </div>
                        )}
                      </td>
                      <td className="py-3 px-3 text-slate-500 whitespace-nowrap">
                        {new Date(t.transferDate).toLocaleDateString('en-IN')}
                      </td>
                      <td className="py-3 px-3">
                        <div className="flex items-center space-x-1.5 font-medium text-slate-900">
                          <span className="text-emerald-700 font-semibold">{t.sourceBranchCode}</span>
                          <span className="text-slate-400">➔</span>
                          <span className="text-indigo-700 font-semibold">{t.destinationBranchCode}</span>
                        </div>
                        <div className="text-[10px] text-slate-400 truncate max-w-xs">
                          {t.sourceBranchName} to {t.destinationBranchName}
                        </div>
                      </td>
                      <td className="py-3 px-3">
                        {t.transferType === 1 ? (
                          <span className="inline-flex items-center px-2 py-0.5 rounded text-[10px] font-semibold bg-emerald-50 text-emerald-700 border border-emerald-200">
                            Same Company (Rule 55)
                          </span>
                        ) : (
                          <span
                            title={t.interCompanyBlockReason || 'Cross-GSTIN Transfer'}
                            className="inline-flex items-center px-2 py-0.5 rounded text-[10px] font-semibold bg-amber-50 text-amber-800 border border-amber-300"
                          >
                            ⚠️ Inter-Company (Blocked)
                          </span>
                        )}
                      </td>
                      <td className="py-3 px-3 text-right">
                        <div className="font-semibold text-slate-800">
                          {t.items.length} item(s) / {t.totalQuantityDispatched > 0 ? t.totalQuantityDispatched : t.totalQuantityRequested} units
                        </div>
                        {t.totalQuantityInTransit > 0 && (
                          <div className="text-[10px] text-sky-600 font-bold">
                            In-Transit: {t.totalQuantityInTransit}
                          </div>
                        )}
                        {t.totalQuantityDiscrepancy > 0 && (
                          <div className="text-[10px] text-rose-600 font-bold">
                            Discrepancy: {t.totalQuantityDiscrepancy}
                          </div>
                        )}
                      </td>
                      <td className="py-3 px-3 text-center">
                        <span
                          className={`inline-block px-2.5 py-0.5 rounded-full text-[10px] font-bold ${
                            t.status === 6
                              ? 'bg-emerald-100 text-emerald-800'
                              : t.status === 4 || t.status === 5
                              ? 'bg-sky-100 text-sky-800'
                              : t.status === 3
                              ? 'bg-blue-100 text-blue-800'
                              : t.status === 2
                              ? 'bg-amber-100 text-amber-800'
                              : t.status === 8
                              ? 'bg-rose-100 text-rose-800'
                              : t.status === 9
                              ? 'bg-purple-100 text-purple-800'
                              : 'bg-slate-100 text-slate-700'
                          }`}
                        >
                          {t.statusName}
                        </span>
                      </td>
                      <td className="py-3 px-3 text-right">
                        <div className="flex items-center justify-end space-x-1">
                          {/* Challan View */}
                          <button
                            onClick={() => handleViewChallan(t.id)}
                            title="View Rule 55 Delivery Challan"
                            className="p-1 text-slate-500 hover:text-indigo-600 hover:bg-slate-100 rounded"
                          >
                            <FileText className="w-4 h-4" />
                          </button>

                          {/* Action Buttons based on lifecycle */}
                          {t.status === 1 && (
                            <button
                              onClick={() => handleRequestApproval(t.id)}
                              className="px-2 py-1 bg-amber-600 hover:bg-amber-700 text-white rounded text-[10px] font-semibold flex items-center space-x-1"
                            >
                              <span>Request</span>
                            </button>
                          )}

                          {(t.status === 1 || t.status === 2) && (
                            <>
                              <button
                                onClick={() => handleApprove(t.id)}
                                className="px-2 py-1 bg-blue-600 hover:bg-blue-700 text-white rounded text-[10px] font-semibold"
                              >
                                Approve
                              </button>
                              <button
                                onClick={() => handleOpenRejectModal(t)}
                                className="px-2 py-1 bg-rose-600 hover:bg-rose-700 text-white rounded text-[10px] font-semibold"
                              >
                                Reject
                              </button>
                            </>
                          )}

                          {(t.status === 3 || t.status === 1 || t.status === 2) && (
                            <button
                              onClick={() => handleOpenDispatchModal(t)}
                              className="px-2 py-1 bg-sky-600 hover:bg-sky-700 text-white rounded text-[10px] font-semibold flex items-center space-x-1"
                            >
                              <Truck className="w-3 h-3" />
                              <span>Dispatch</span>
                            </button>
                          )}

                          {(t.status === 4 || t.status === 5) && (
                            <button
                              onClick={() => handleOpenReceiveModal(t)}
                              className="px-2 py-1 bg-emerald-600 hover:bg-emerald-700 text-white rounded text-[10px] font-semibold flex items-center space-x-1"
                            >
                              <CheckCircle className="w-3 h-3" />
                              <span>Receive</span>
                            </button>
                          )}

                          {t.hasDiscrepancy && t.discrepancyStatus === 1 && (
                            <button
                              onClick={() => handleOpenResolveModal(t)}
                              className="px-2 py-1 bg-purple-600 hover:bg-purple-700 text-white rounded text-[10px] font-semibold flex items-center space-x-1"
                            >
                              <AlertTriangle className="w-3 h-3" />
                              <span>Resolve</span>
                            </button>
                          )}

                          {t.status !== 6 && t.status !== 8 && t.status !== 7 && t.status !== 9 && (
                            <button
                              onClick={() => handleOpenCancelModal(t)}
                              title="Cancel / Return to Source"
                              className="p-1 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded"
                            >
                              <XCircle className="w-4 h-4" />
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* VIEW 2: IN-TRANSIT LIVE SHIPMENTS */}
      {subView === 'inTransit' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-3 bg-sky-50 border-b border-sky-100 flex items-center justify-between text-xs text-sky-900">
            <div className="flex items-center space-x-2">
              <Truck className="w-4 h-4 text-sky-600" />
              <span className="font-bold">Active Goods In-Transit Between Branches</span>
            </div>
            <span className="text-[11px] text-sky-700 font-medium">
              Invariant: Dispatched stock is deducted from source and held in transit until acknowledged at destination.
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <th className="py-3 px-3">Transfer / Challan #</th>
                  <th className="py-3 px-3">Dispatched Date</th>
                  <th className="py-3 px-3">Route</th>
                  <th className="py-3 px-3">Item Details</th>
                  <th className="py-3 px-3 text-right">In-Transit Qty</th>
                  <th className="py-3 px-3 text-right">Est. Valuation</th>
                  <th className="py-3 px-3 text-center">Days on Road</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {inTransitList.length === 0 ? (
                  <tr>
                    <td colSpan={7} className="py-12 text-center text-slate-400">
                      No active in-transit shipments currently on the road.
                    </td>
                  </tr>
                ) : (
                  inTransitList.map((item, idx) => (
                    <tr key={idx} className="hover:bg-slate-50/80 transition">
                      <td className="py-3 px-3">
                        <div className="font-mono font-bold text-sky-700">{item.transferNumber}</div>
                        <div className="text-[10px] font-mono text-slate-500">{item.deliveryChallanNumber}</div>
                      </td>
                      <td className="py-3 px-3 text-slate-500 whitespace-nowrap">
                        {new Date(item.dispatchedAt).toLocaleDateString('en-IN')}
                      </td>
                      <td className="py-3 px-3">
                        <div className="font-semibold text-slate-900">{item.sourceBranchName}</div>
                        <div className="text-[10px] text-slate-400">➔ {item.destinationBranchName}</div>
                      </td>
                      <td className="py-3 px-3">
                        <div className="font-semibold text-slate-900">{item.productName}</div>
                        <div className="text-[10px] font-mono text-slate-400">{item.sku}</div>
                      </td>
                      <td className="py-3 px-3 text-right font-bold text-sky-800">
                        {item.quantityInTransit} {item.unitName}
                      </td>
                      <td className="py-3 px-3 text-right font-semibold text-slate-800">
                        ₹{item.estimatedValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-3 text-center">
                        <span
                          className={`px-2 py-0.5 rounded text-[10px] font-bold ${
                            item.daysInTransit > 3
                              ? 'bg-rose-100 text-rose-800'
                              : 'bg-slate-100 text-slate-700'
                          }`}
                        >
                          {item.daysInTransit} day(s)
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

      {/* VIEW 3: DISCREPANCY AUDITS */}
      {subView === 'discrepancies' && (
        <div className="bg-white rounded-xl shadow-sm border border-slate-200 overflow-hidden">
          <div className="p-3 bg-rose-50 border-b border-rose-100 flex items-center justify-between text-xs text-rose-900">
            <div className="flex items-center space-x-2">
              <AlertTriangle className="w-4 h-4 text-rose-600" />
              <span className="font-bold">Damaged & Missing Inventory Discrepancy Audits</span>
            </div>
            <span className="text-[11px] text-rose-700 font-medium">
              Damaged/missing goods are quarantined from sellable inventory and require management resolution.
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs text-slate-600">
              <thead className="bg-slate-50 text-slate-700 font-semibold uppercase tracking-wider border-b border-slate-200 text-[10px]">
                <tr>
                  <th className="py-3 px-3">Transfer #</th>
                  <th className="py-3 px-3">Route</th>
                  <th className="py-3 px-3">Item Details</th>
                  <th className="py-3 px-3 text-right">Dispatched / Received</th>
                  <th className="py-3 px-3 text-right">Damaged</th>
                  <th className="py-3 px-3 text-right">Missing</th>
                  <th className="py-3 px-3">Reason & Notes</th>
                  <th className="py-3 px-3 text-right">Loss Valuation</th>
                  <th className="py-3 px-3 text-center">Audit Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {discrepancyList.length === 0 ? (
                  <tr>
                    <td colSpan={9} className="py-12 text-center text-slate-400">
                      No inventory discrepancies recorded across branch transfers.
                    </td>
                  </tr>
                ) : (
                  discrepancyList.map((d, idx) => (
                    <tr key={idx} className="hover:bg-slate-50/80 transition">
                      <td className="py-3 px-3 font-mono font-bold text-slate-800">{d.transferNumber}</td>
                      <td className="py-3 px-3">
                        <div className="font-semibold text-slate-800">{d.sourceBranchName}</div>
                        <div className="text-[10px] text-slate-400">➔ {d.destinationBranchName}</div>
                      </td>
                      <td className="py-3 px-3">
                        <div className="font-semibold text-slate-900">{d.productName}</div>
                        <div className="text-[10px] font-mono text-slate-400">{d.sku}</div>
                      </td>
                      <td className="py-3 px-3 text-right font-medium">
                        {d.quantityDispatched} / {d.quantityReceived}
                      </td>
                      <td className="py-3 px-3 text-right font-bold text-rose-700">
                        {d.quantityDamaged > 0 ? d.quantityDamaged : '-'}
                      </td>
                      <td className="py-3 px-3 text-right font-bold text-amber-700">
                        {d.quantityMissing > 0 ? d.quantityMissing : '-'}
                      </td>
                      <td className="py-3 px-3">
                        <span className="font-semibold text-slate-800">{d.discrepancyReasonName}</span>
                        {d.discrepancyNotes && (
                          <div className="text-[10px] text-slate-500 italic truncate max-w-xs">{d.discrepancyNotes}</div>
                        )}
                      </td>
                      <td className="py-3 px-3 text-right font-bold text-rose-800">
                        ₹{d.discrepancyLossValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                      <td className="py-3 px-3 text-center">
                        <span
                          className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                            d.discrepancyStatusName === 'Resolved'
                              ? 'bg-emerald-100 text-emerald-800'
                              : d.discrepancyStatusName === 'WrittenOff'
                              ? 'bg-slate-200 text-slate-800'
                              : 'bg-rose-100 text-rose-800'
                          }`}
                        >
                          {d.discrepancyStatusName}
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

      {/* MODAL 1: CREATE TRANSFER MODAL */}
      {showCreateModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-xl w-full p-6 border border-slate-200 max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100">
              <div className="flex items-center space-x-2">
                <ArrowRightLeft className="w-5 h-5 text-indigo-600" />
                <h3 className="text-base font-bold text-slate-900">Initiate Inter-Branch Stock Transfer</h3>
              </div>
              <button onClick={() => setShowCreateModal(false)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            {formError && (
              <div className="mt-3 p-3 bg-rose-50 border border-rose-200 rounded-lg text-xs text-rose-800 flex items-start space-x-2">
                <AlertCircle className="w-4 h-4 text-rose-600 flex-shrink-0 mt-0.5" />
                <span>{formError}</span>
              </div>
            )}

            <form onSubmit={handleCreateTransferSubmit} className="space-y-4 mt-4 text-xs">
              {/* Route Selection */}
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Source Branch (Dispatching) *</label>
                  <select
                    value={srcBranchId}
                    onChange={(e) => setSrcBranchId(e.target.value)}
                    required
                    className="w-full border border-slate-300 rounded-lg p-2 focus:ring-1 focus:ring-indigo-500 bg-white"
                  >
                    <option value="">-- Choose source --</option>
                    {availableBranches.map((b) => (
                      <option key={b.branchId} value={b.branchId}>
                        {b.branchCode} - {b.branchName}
                      </option>
                    ))}
                  </select>
                  {selectedSourceBranch && (
                    <div className="mt-1 text-[10px] text-slate-500 font-mono">
                      GSTIN: {selectedSourceBranch.companyGstin || '33EXLPS0720R2ZV'}
                    </div>
                  )}
                </div>

                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Destination Branch (Receiving) *</label>
                  <select
                    value={dstBranchId}
                    onChange={(e) => setDstBranchId(e.target.value)}
                    required
                    className="w-full border border-slate-300 rounded-lg p-2 focus:ring-1 focus:ring-indigo-500 bg-white"
                  >
                    <option value="">-- Choose destination --</option>
                    {availableBranches
                      .filter((b) => b.branchId !== srcBranchId)
                      .map((b) => (
                        <option key={b.branchId} value={b.branchId}>
                          {b.branchCode} - {b.branchName}
                        </option>
                      ))}
                  </select>
                  {selectedDestBranch && (
                    <div className="mt-1 text-[10px] text-slate-500 font-mono">
                      GSTIN: {selectedDestBranch.companyGstin || '33EXLPS0720R1ZW'}
                    </div>
                  )}
                </div>
              </div>

              {/* Dynamic Company / GSTIN Banner */}
              {selectedSourceBranch && selectedDestBranch && (
                <div>
                  {isInterCompanyTransfer ? (
                    <div className="p-3 bg-amber-50 border border-amber-300 rounded-lg text-amber-900 space-y-1">
                      <div className="font-bold flex items-center space-x-1.5 text-amber-950">
                        <AlertTriangle className="w-4 h-4 text-amber-600" />
                        <span>INTER-COMPANY CROSS-GSTIN MOVEMENT</span>
                      </div>
                      <p className="text-[11px] leading-relaxed">
                        Source ({selectedSourceBranch.companyName || 'T.S. Tharun Paints'}) and Destination (
                        {selectedDestBranch.companyName || 'UniTech'}) possess different GSTINs. An internal Rule 55 Delivery
                        Challan will be generated for physical transport. Statutory cross-charge tax invoices remain blocked
                        pending approved statutory configuration from the proprietor's GST accountant.
                      </p>
                    </div>
                  ) : (
                    <div className="p-2.5 bg-emerald-50 border border-emerald-200 rounded-lg text-emerald-900 flex items-center space-x-2 text-[11px]">
                      <CheckCircle className="w-4 h-4 text-emerald-600 flex-shrink-0" />
                      <span>
                        Same-Company Transfer: Valid internal stock movement under Rule 55 of CGST Rules, 2017. No GST
                        liability.
                      </span>
                    </div>
                  )}
                </div>
              )}

              {/* Items Line Builder */}
              <div>
                <div className="flex items-center justify-between mb-2">
                  <label className="text-slate-700 font-bold">Transfer Line Items *</label>
                  <button
                    type="button"
                    onClick={handleAddLineItem}
                    className="text-indigo-600 hover:text-indigo-800 text-[11px] font-semibold flex items-center space-x-1"
                  >
                    <Plus className="w-3 h-3" />
                    <span>Add Item</span>
                  </button>
                </div>

                <div className="space-y-2">
                  {lineItems.map((line, idx) => (
                    <div key={idx} className="flex items-center space-x-2 bg-slate-50 p-2 rounded-lg border border-slate-200">
                      <div className="flex-1">
                        <select
                          value={line.productVariantId}
                          onChange={(e) => handleLineItemChange(idx, 'productVariantId', e.target.value)}
                          required
                          className="w-full border border-slate-300 rounded p-1.5 bg-white text-xs"
                        >
                          <option value="">-- Select Product Variant --</option>
                          {availableVariants.map((v) => (
                            <option key={v.productVariantId} value={v.productVariantId}>
                              {v.productName} ({v.variantName}) [Avail: {v.totalAvailableStock}]
                            </option>
                          ))}
                        </select>
                      </div>

                      <div>
                        <QuantityStepper
                          value={line.quantity}
                          min={1}
                          step={1}
                          size="sm"
                          required
                          ariaLabel="Transfer line quantity"
                          onChange={(nextQty) => handleLineItemChange(idx, 'quantity', nextQty)}
                        />
                      </div>

                      {lineItems.length > 1 && (
                        <button
                          type="button"
                          onClick={() => handleRemoveLineItem(idx)}
                          className="text-slate-400 hover:text-rose-600 p-1"
                        >
                          <X className="w-4 h-4" />
                        </button>
                      )}
                    </div>
                  ))}
                </div>
              </div>

              {/* Notes */}
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Transfer Purpose / Notes</label>
                <input
                  type="text"
                  value={transferNotes}
                  onChange={(e) => setTransferNotes(e.target.value)}
                  placeholder="e.g. Stock replenishment for high-demand paint batch"
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-3 border-t border-slate-100">
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  disabled={submitting}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white font-semibold rounded-lg disabled:opacity-50"
                >
                  {submitting ? 'Creating...' : 'Create Draft Transfer'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 2: DISPATCH MODAL */}
      {showDispatchModal && selectedTransfer && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-2 flex items-center space-x-2">
              <Truck className="w-5 h-5 text-sky-600" />
              <span>Confirm Dispatch & Stock Out</span>
            </h3>
            <p className="text-xs text-slate-500 mb-4">
              Dispatching will deduct {selectedTransfer.totalQuantityRequested} units from {selectedTransfer.sourceBranchName} and move them into In-Transit status under Delivery Challan {selectedTransfer.deliveryChallanNumber}.
            </p>

            <form onSubmit={handleDispatchSubmit} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Vehicle Number</label>
                <input
                  type="text"
                  placeholder="e.g. TN 76 AB 1234"
                  value={dispatchVehicle}
                  onChange={(e) => setDispatchVehicle(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="grid grid-cols-2 gap-2">
                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Transport Mode</label>
                  <select
                    value={dispatchMode}
                    onChange={(e) => setDispatchMode(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 bg-white"
                  >
                    <option value="Road">Road (Truck/Van)</option>
                    <option value="Two-Wheeler">Two-Wheeler (Express)</option>
                    <option value="Hand Delivery">Hand Delivery / Walk-in</option>
                  </select>
                </div>

                <div>
                  <label className="block text-slate-700 font-semibold mb-1">Driver Name</label>
                  <input
                    type="text"
                    placeholder="e.g. Muthu"
                    value={dispatchDriverName}
                    onChange={(e) => setDispatchDriverName(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Driver Phone Number</label>
                <input
                  type="text"
                  placeholder="e.g. 9876543210"
                  value={dispatchDriverPhone}
                  onChange={(e) => setDispatchDriverPhone(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Dispatch Notes</label>
                <input
                  type="text"
                  placeholder="e.g. Dispatched in sealed cartons"
                  value={dispatchNotes}
                  onChange={(e) => setDispatchNotes(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-3">
                <button
                  type="button"
                  onClick={() => setShowDispatchModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-sky-600 hover:bg-sky-700 text-white font-semibold rounded-lg"
                >
                  {submitting ? 'Dispatching...' : 'Confirm Dispatch'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 3: RECEIVE STOCK MODAL (DISCREPANCY CONTROLS) */}
      {showReceiveModal && selectedTransfer && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-3xl w-full p-6 border border-slate-200 max-h-[90vh] overflow-y-auto">
            <h3 className="text-base font-bold text-slate-900 mb-1 flex items-center space-x-2">
              <CheckCircle className="w-5 h-5 text-emerald-600" />
              <span>Acknowledge Destination Receipt — {selectedTransfer.transferNumber}</span>
            </h3>
            <p className="text-xs text-slate-500 mb-4">
              Enter accepted good condition units to credit into {selectedTransfer.destinationBranchName} inventory. Any damaged or missing items will be quarantined and flagged for discrepancy review.
            </p>

            <form onSubmit={handleReceiveSubmit} className="space-y-4 text-xs">
              <div className="border border-slate-200 rounded-lg overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-50 text-slate-700 font-semibold text-[10px] uppercase border-b border-slate-200">
                    <tr>
                      <th className="p-2.5">Item</th>
                      <th className="p-2.5 text-right">In-Transit</th>
                      <th className="p-2.5 text-right w-24">Good (Accepted)</th>
                      <th className="p-2.5 text-right w-20">Damaged</th>
                      <th className="p-2.5 text-right w-20">Missing</th>
                      <th className="p-2.5 w-32">Reason</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {receiveLines.map((line, idx) => (
                      <tr key={idx} className="hover:bg-slate-50">
                        <td className="p-2.5">
                          <div className="font-semibold text-slate-900">{line.productName}</div>
                          <div className="text-[10px] font-mono text-slate-400">{line.sku}</div>
                        </td>
                        <td className="p-2.5 text-right font-bold text-sky-700">{line.inTransitQty}</td>
                        <td className="p-2.5 text-right">
                          <QuantityStepper
                            value={line.receivedGood}
                            min={0}
                            max={line.inTransitQty}
                            step={1}
                            size="sm"
                            ariaLabel={`${line.productName} received quantity`}
                            onChange={(val) => {
                              const updated = [...receiveLines];
                              updated[idx].receivedGood = val;
                              setReceiveLines(updated);
                            }}
                          />
                        </td>
                        <td className="p-2.5 text-right">
                          <QuantityStepper
                            value={line.damaged}
                            min={0}
                            step={1}
                            size="sm"
                            ariaLabel={`${line.productName} damaged quantity`}
                            onChange={(val) => {
                              const updated = [...receiveLines];
                              updated[idx].damaged = val;
                              if (updated[idx].damaged > 0 && updated[idx].reason === 0) {
                                updated[idx].reason = 1; // DamagedInTransit
                              }
                              setReceiveLines(updated);
                            }}
                          />
                        </td>
                        <td className="p-2.5 text-right">
                          <QuantityStepper
                            value={line.missing}
                            min={0}
                            step={1}
                            size="sm"
                            ariaLabel={`${line.productName} missing quantity`}
                            onChange={(val) => {
                              const updated = [...receiveLines];
                              updated[idx].missing = val;
                              if (updated[idx].missing > 0 && updated[idx].reason === 0) {
                                updated[idx].reason = 2; // MissingInTransit
                              }
                              setReceiveLines(updated);
                            }}
                          />
                        </td>
                        <td className="p-2.5">
                          <select
                            value={line.reason}
                            onChange={(e) => {
                              const updated = [...receiveLines];
                              updated[idx].reason = Number(e.target.value);
                              setReceiveLines(updated);
                            }}
                            className="w-full border border-slate-300 rounded p-1 text-[11px] bg-white"
                          >
                            <option value={0}>None</option>
                            <option value={1}>Damaged in Transit</option>
                            <option value={2}>Missing in Transit</option>
                            <option value={3}>Quantity Mismatch</option>
                            <option value={4}>Other</option>
                          </select>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Receipt Remarks</label>
                <input
                  type="text"
                  placeholder="e.g. Unloaded and verified by destination store supervisor"
                  value={receiveNotes}
                  onChange={(e) => setReceiveNotes(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-3 border-t border-slate-100">
                <button
                  type="button"
                  onClick={() => setShowReceiveModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white font-semibold rounded-lg"
                >
                  {submitting ? 'Processing...' : 'Complete Receipt & Update Stock'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 4: CANCEL / REVERSAL MODAL */}
      {showCancelModal && selectedTransfer && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-rose-900 mb-2 flex items-center space-x-2">
              <XCircle className="w-5 h-5 text-rose-600" />
              <span>Cancel Transfer — {selectedTransfer.transferNumber}</span>
            </h3>

            {selectedTransfer.status === 4 || selectedTransfer.status === 5 ? (
              <div className="p-3 bg-amber-50 border border-amber-300 rounded-lg text-amber-900 text-xs mb-3 space-y-1">
                <div className="font-bold">⚠️ Return-to-Source Reversal Warning:</div>
                <p>
                  This transfer has already been dispatched. Cancelling will return all {selectedTransfer.totalQuantityInTransit} units currently in-transit back to source branch {selectedTransfer.sourceBranchName}.
                </p>
              </div>
            ) : (
              <p className="text-xs text-slate-600 mb-3">
                This transfer has not left the source branch. It will be cancelled cleanly without moving any stock.
              </p>
            )}

            <form onSubmit={handleCancelSubmit} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Reason for Cancellation *</label>
                <textarea
                  rows={2}
                  required
                  placeholder="e.g. Order altered by client, vehicle breakdown, goods returned"
                  value={cancelReason}
                  onChange={(e) => setCancelReason(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowCancelModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Close
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-rose-600 hover:bg-rose-700 text-white font-semibold rounded-lg"
                >
                  {submitting ? 'Cancelling...' : 'Confirm Cancellation'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 5: REJECT MODAL */}
      {showRejectModal && selectedTransfer && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-2 flex items-center space-x-2">
              <XCircle className="w-5 h-5 text-rose-600" />
              <span>Reject Transfer Request</span>
            </h3>
            <p className="text-xs text-slate-500 mb-3">
              Rejecting transfer {selectedTransfer.transferNumber} will notify the requesting branch.
            </p>

            <form onSubmit={handleRejectSubmit} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Rejection Reason *</label>
                <textarea
                  rows={2}
                  required
                  placeholder="e.g. Stock reserved for local customer order, insufficient lorry capacity"
                  value={rejectReason}
                  onChange={(e) => setRejectReason(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowRejectModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Close
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-rose-600 hover:bg-rose-700 text-white font-semibold rounded-lg"
                >
                  {submitting ? 'Rejecting...' : 'Confirm Rejection'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 6: RESOLVE DISCREPANCY MODAL */}
      {showResolveModal && selectedTransfer && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-md w-full p-6 border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-2 flex items-center space-x-2">
              <AlertTriangle className="w-5 h-5 text-purple-600" />
              <span>Resolve Transfer Discrepancy</span>
            </h3>
            <p className="text-xs text-slate-500 mb-3">
              Transfer {selectedTransfer.transferNumber} has {selectedTransfer.totalQuantityDiscrepancy} discrepant unit(s) reported.
            </p>

            <form onSubmit={handleResolveSubmit} className="space-y-3 text-xs">
              <div>
                <label className="block text-slate-700 font-semibold mb-1">Resolution Action *</label>
                <select
                  value={resolveAction}
                  onChange={(e) => setResolveAction(Number(e.target.value))}
                  className="w-full border border-slate-300 rounded-lg p-2 bg-white"
                >
                  <option value={1}>Write-Off Discrepancy as Loss</option>
                  <option value={3}>Recover Discrepant Goods into Destination Stock</option>
                  <option value={2}>Accept & Close Audit</option>
                </select>
              </div>

              <div>
                <label className="block text-slate-700 font-semibold mb-1">Resolution Audit Notes *</label>
                <textarea
                  rows={2}
                  required
                  placeholder="e.g. Investigation completed with transport team; loss authorized by proprietor."
                  value={resolveNotes}
                  onChange={(e) => setResolveNotes(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-2">
                <button
                  type="button"
                  onClick={() => setShowResolveModal(false)}
                  className="px-4 py-2 border border-slate-300 text-slate-700 font-semibold rounded-lg hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-purple-600 hover:bg-purple-700 text-white font-semibold rounded-lg"
                >
                  {submitting ? 'Resolving...' : 'Submit Resolution'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* MODAL 7: DELIVERY CHALLAN DOCUMENT PREVIEW / PRINT */}
      {showChallanModal && challanDoc && (
        <div className="fixed inset-0 bg-black/60 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-xl shadow-2xl max-w-3xl w-full p-8 border border-slate-300 max-h-[92vh] overflow-y-auto print:p-0 print:border-none print:shadow-none">
            {/* Header / Actions */}
            <div className="flex items-center justify-between pb-4 border-b border-slate-200 print:hidden">
              <div className="flex items-center space-x-2">
                <FileText className="w-5 h-5 text-indigo-600" />
                <span className="font-bold text-slate-900">Rule 55 Delivery Challan Document</span>
              </div>
              <div className="flex items-center space-x-2">
                <button
                  onClick={() => window.print()}
                  className="px-3 py-1.5 bg-slate-800 hover:bg-slate-900 text-white font-semibold rounded-lg flex items-center space-x-1.5 text-xs shadow-sm"
                >
                  <Printer className="w-3.5 h-3.5" />
                  <span>Print Challan</span>
                </button>
                <button onClick={() => setShowChallanModal(false)} className="text-slate-400 hover:text-slate-600">
                  <X className="w-5 h-5" />
                </button>
              </div>
            </div>

            {/* PRINTABLE DELIVERY CHALLAN CONTENT */}
            <div className="mt-4 text-slate-900 font-sans text-xs space-y-4">
              {/* Document Header */}
              <div className="text-center border-b pb-3 border-slate-300">
                <div className="text-lg font-black tracking-wide text-slate-900 uppercase">
                  {challanDoc.senderCompanyName}
                </div>
                <div className="text-[11px] font-bold text-indigo-900 mt-0.5">{challanDoc.documentTitle}</div>
                <div className="text-[10px] text-slate-500 font-medium">{challanDoc.ruleReference}</div>
              </div>

              {/* Statutory Warning for Inter-Company */}
              {challanDoc.statutoryWarning && (
                <div className="p-2 border-2 border-amber-500 bg-amber-50 rounded text-amber-900 text-[11px] font-bold text-center">
                  {challanDoc.statutoryWarning}
                </div>
              )}

              {/* Document Meta & Route Details */}
              <div className="grid grid-cols-2 gap-4 border border-slate-300 p-3 rounded-lg text-[11px]">
                <div>
                  <div className="font-bold text-slate-900 mb-1">CONSIGNOR (DISPATCHING BRANCH):</div>
                  <div className="font-bold text-slate-800">{challanDoc.senderBranchName}</div>
                  <div className="text-slate-600">{challanDoc.senderAddress}</div>
                  <div className="font-mono text-slate-700 mt-1">
                    GSTIN: <span className="font-bold">{challanDoc.senderGSTIN}</span>
                  </div>
                  {challanDoc.senderPhone && <div className="text-slate-600">Phone: {challanDoc.senderPhone}</div>}
                </div>

                <div>
                  <div className="font-bold text-slate-900 mb-1">CONSIGNEE (RECEIVING BRANCH):</div>
                  <div className="font-bold text-slate-800">{challanDoc.recipientBranchName}</div>
                  <div className="text-slate-600">{challanDoc.recipientAddress}</div>
                  <div className="font-mono text-slate-700 mt-1">
                    GSTIN: <span className="font-bold">{challanDoc.recipientGSTIN}</span>
                  </div>
                  {challanDoc.recipientPhone && <div className="text-slate-600">Phone: {challanDoc.recipientPhone}</div>}
                </div>
              </div>

              {/* Transport Metadata */}
              <div className="grid grid-cols-4 gap-2 bg-slate-50 p-2.5 rounded border border-slate-200 text-[10px]">
                <div>
                  <span className="text-slate-500 block">Challan Number:</span>
                  <span className="font-mono font-bold text-slate-800">{challanDoc.deliveryChallanNumber}</span>
                </div>
                <div>
                  <span className="text-slate-500 block">Challan Date:</span>
                  <span className="font-semibold text-slate-800">
                    {new Date(challanDoc.documentDate).toLocaleDateString('en-IN')}
                  </span>
                </div>
                <div>
                  <span className="text-slate-500 block">Vehicle Number:</span>
                  <span className="font-mono font-bold text-slate-800">{challanDoc.vehicleNumber || 'Pending'}</span>
                </div>
                <div>
                  <span className="text-slate-500 block">Transport Mode / Driver:</span>
                  <span className="font-semibold text-slate-800">
                    {challanDoc.transportMode || 'Road'} {challanDoc.driverName ? `(${challanDoc.driverName})` : ''}
                  </span>
                </div>
              </div>

              {/* Goods Itemized Table */}
              <div className="border border-slate-300 rounded overflow-hidden">
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-100 text-slate-800 font-bold uppercase text-[10px] border-b border-slate-300">
                    <tr>
                      <th className="p-2 w-10">S.No</th>
                      <th className="p-2">Description of Goods</th>
                      <th className="p-2">SKU</th>
                      <th className="p-2">HSN</th>
                      <th className="p-2 text-right">Quantity</th>
                      <th className="p-2 text-right">Unit Rate (₹)</th>
                      <th className="p-2 text-right">Amount (₹)</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200">
                    {challanDoc.lines.map((line) => (
                      <tr key={line.sNo}>
                        <td className="p-2 text-slate-500 text-center">{line.sNo}</td>
                        <td className="p-2">
                          <span className="font-semibold text-slate-900">{line.productName}</span>
                          {line.variantName && <span className="text-slate-500 text-[10px]"> ({line.variantName})</span>}
                        </td>
                        <td className="p-2 font-mono text-[10px] text-slate-600">{line.sku}</td>
                        <td className="p-2 font-mono text-[10px] text-slate-600">{line.hsnCode || '3209'}</td>
                        <td className="p-2 text-right font-bold text-slate-900">
                          {line.quantity} {line.unitName}
                        </td>
                        <td className="p-2 text-right text-slate-700">
                          {line.rate.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                        <td className="p-2 text-right font-semibold text-slate-900">
                          {line.amount.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                  <tfoot className="bg-slate-50 font-bold border-t border-slate-300">
                    <tr>
                      <td colSpan={4} className="p-2 text-right uppercase text-[10px]">
                        Total Quantity & Value:
                      </td>
                      <td className="p-2 text-right font-black">{challanDoc.totalQuantity} Units</td>
                      <td className="p-2"></td>
                      <td className="p-2 text-right font-black">
                        ₹{challanDoc.totalValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                      </td>
                    </tr>
                  </tfoot>
                </table>
              </div>

              {/* Statutory Declaration */}
              <div className="p-2.5 bg-slate-50 border border-slate-200 rounded text-[10px] text-slate-700 italic leading-relaxed">
                {challanDoc.declarationText}
              </div>

              {/* Signatures */}
              <div className="grid grid-cols-4 gap-4 pt-8 text-center text-[10px] text-slate-600">
                <div className="border-t border-slate-400 pt-1">Prepared By</div>
                <div className="border-t border-slate-400 pt-1">Authorized Signatory</div>
                <div className="border-t border-slate-400 pt-1">Driver Signature</div>
                <div className="border-t border-slate-400 pt-1">Receiver Signature</div>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

import React, { useEffect, useState } from 'react';
import api from '../api/client';
import {
  X,
  ArrowRightCircle,
  AlertTriangle,
  CheckCircle2,
  Loader2,
  Package,
  RefreshCw,
} from 'lucide-react';
import {
  ConvertEstimateToInvoiceRequest,
  EstimateConversionPreviewDto,
  EstimateDto,
  formatInr,
} from '../utils/estimates';

interface EstimateConversionModalProps {
  estimate: EstimateDto;
  onClose: () => void;
  onConverted: (convertedEstimate: EstimateDto) => void;
}

export const EstimateConversionModal: React.FC<EstimateConversionModalProps> = ({
  estimate,
  onClose,
  onConverted,
}) => {
  const [preview, setPreview] = useState<EstimateConversionPreviewDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [converting, setConverting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [paymentMethod, setPaymentMethod] = useState<number>(1); // 1=Cash, 2=UPI, 3=Card, 4=Credit
  const [paidAmount, setPaidAmount] = useState<number>(estimate.grandTotal);
  const [useCurrentCatalogPrices, setUseCurrentCatalogPrices] = useState<boolean>(false);
  const [confirmWithWarnings, setConfirmWithWarnings] = useState<boolean>(false);
  const [dueDate, setDueDate] = useState<string>('');
  const [notes, setNotes] = useState<string>(`Converted from Estimate ${estimate.estimateNumber}`);
  const [idempotencyKey] = useState<string>(() => `est-conv-${estimate.id}-${Date.now()}`);

  useEffect(() => {
    let active = true;
    const loadPreview = async () => {
      setLoading(true);
      setError(null);
      try {
        const res = await api.get<EstimateConversionPreviewDto>(`/estimates/${estimate.id}/convert-preview`);
        if (active) {
          setPreview(res.data);
          setPaidAmount(res.data.estimateGrandTotal);
        }
      } catch (err: any) {
        if (active) {
          setError(err?.response?.data?.message || 'Failed to load conversion preview.');
        }
      } finally {
        if (active) setLoading(false);
      }
    };
    loadPreview();
    return () => {
      active = false;
    };
  }, [estimate.id]);

  useEffect(() => {
    if (!preview) return;
    const targetTotal = useCurrentCatalogPrices ? preview.currentPricesGrandTotal : preview.estimateGrandTotal;
    setPaidAmount(paymentMethod === 4 ? 0 : targetTotal);
  }, [paymentMethod, useCurrentCatalogPrices, preview]);

  const handleConvert = async () => {
    if (!preview) return;
    setConverting(true);
    setError(null);
    try {
      const payload: ConvertEstimateToInvoiceRequest = {
        primaryPaymentMethod: paymentMethod,
        paidAmount: Number(paidAmount || 0),
        confirmWithWarnings,
        useCurrentCatalogPrices,
        dueDate: paymentMethod === 4 && dueDate ? new Date(dueDate).toISOString() : null,
        notes: notes.trim() || null,
        idempotencyKey,
      };
      const res = await api.post<EstimateDto>(`/estimates/${estimate.id}/convert`, payload);
      onConverted(res.data);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Conversion failed.');
    } finally {
      setConverting(false);
    }
  };

  const hasWarnings = (preview?.warnings?.length ?? 0) > 0;
  const requiresConfirmation = Boolean(preview && (preview.isExpired || preview.hasTaxChanges || preview.hasPriceChanges) && hasWarnings);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/70 backdrop-blur-sm p-4 overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 w-full max-w-4xl max-h-[92vh] flex flex-col overflow-hidden">
        {/* Header */}
        <div className="px-6 py-4 bg-slate-900 text-white flex items-center justify-between shrink-0">
          <div className="flex items-center space-x-3">
            <ArrowRightCircle className="w-5 h-5 text-emerald-400" />
            <div>
              <h3 className="text-base font-bold">Convert Estimate to Final Tax Invoice</h3>
              <p className="text-xs text-slate-300">
                {estimate.estimateNumber} · {estimate.customerName} · {estimate.branchName}
              </p>
            </div>
          </div>
          <button onClick={onClose} className="p-1.5 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800">
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Body */}
        <div className="flex-1 overflow-y-auto p-6 space-y-5">
          {error && (
            <div className="p-3.5 rounded-xl bg-rose-50 border border-rose-200 text-rose-800 text-xs font-medium flex items-start space-x-2">
              <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5 text-rose-600" />
              <span>{error}</span>
            </div>
          )}

          {loading ? (
            <div className="py-12 flex flex-col items-center justify-center text-slate-500">
              <Loader2 className="w-7 h-7 animate-spin text-indigo-600 mb-2" />
              <span className="text-sm font-medium">Checking branch stock, catalog prices & GST rules...</span>
            </div>
          ) : preview ? (
            <>
              {/* Warnings Banner */}
              {hasWarnings ? (
                <div className="p-4 rounded-xl bg-amber-50 border border-amber-300 space-y-2">
                  <div className="flex items-center space-x-2 text-amber-900 font-bold text-xs uppercase tracking-wide">
                    <AlertTriangle className="w-4 h-4 text-amber-600" />
                    <span>Pre-Conversion Checks & Warnings</span>
                  </div>
                  <ul className="list-disc pl-5 text-xs text-amber-800 space-y-1">
                    {preview.warnings.map((w, idx) => (
                      <li key={idx}>{w}</li>
                    ))}
                  </ul>
                  {requiresConfirmation && !preview.hasInsufficientStock && (
                    <label className="flex items-center space-x-2 pt-2 border-t border-amber-200 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={confirmWithWarnings}
                        onChange={(e) => setConfirmWithWarnings(e.target.checked)}
                        className="rounded border-amber-400 text-indigo-600 focus:ring-indigo-500"
                      />
                      <span className="text-xs font-semibold text-amber-950">
                        I acknowledge the warnings above and confirm conversion to a posted Tax Invoice.
                      </span>
                    </label>
                  )}
                </div>
              ) : (
                <div className="p-3.5 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs font-semibold flex items-center space-x-2">
                  <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                  <span>All stock quantities, prices, and GST tax rates match current branch data. Ready to convert.</span>
                </div>
              )}

              {/* Stock & Price Table */}
              <div className="border border-slate-200 rounded-xl overflow-hidden">
                <div className="bg-slate-50 px-4 py-2.5 border-b border-slate-200 flex items-center justify-between">
                  <div className="flex items-center space-x-2 text-xs font-bold text-slate-700">
                    <Package className="w-4 h-4 text-slate-500" />
                    <span>Live Branch Stock & Price Verification</span>
                  </div>
                  {preview.hasPriceChanges && (
                    <label className="flex items-center space-x-2 text-xs font-semibold text-indigo-700 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={useCurrentCatalogPrices}
                        onChange={(e) => setUseCurrentCatalogPrices(e.target.checked)}
                        className="rounded border-indigo-300 text-indigo-600"
                      />
                      <span className="flex items-center space-x-1">
                        <RefreshCw className="w-3.5 h-3.5" />
                        <span>Use Current Catalog Prices ({formatInr(preview.currentPricesGrandTotal)})</span>
                      </span>
                    </label>
                  )}
                </div>
                <table className="w-full text-xs">
                  <thead className="bg-slate-50/70 text-slate-500 uppercase text-[10px]">
                    <tr>
                      <th className="py-2 px-3 text-left">Item</th>
                      <th className="py-2 px-3 text-right">Qty</th>
                      <th className="py-2 px-3 text-right">Avail Stock</th>
                      <th className="py-2 px-3 text-right">Est Rate</th>
                      <th className="py-2 px-3 text-right">Current Rate</th>
                      <th className="py-2 px-3 text-center">Status</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {preview.lineChecks.map((line) => (
                      <tr key={line.productVariantId}>
                        <td className="py-2 px-3">
                          <div className="font-semibold text-slate-900">{line.productName}</div>
                          <div className="text-[10px] text-slate-500">{line.variantName} · {line.sku}</div>
                        </td>
                        <td className="py-2 px-3 text-right font-semibold">{line.requestedQuantity}</td>
                        <td className={`py-2 px-3 text-right font-bold ${line.isStockSufficient ? 'text-emerald-700' : 'text-rose-600'}`}>
                          {line.availableBranchStock}
                        </td>
                        <td className="py-2 px-3 text-right">{formatInr(line.estimateUnitPrice)}</td>
                        <td className={`py-2 px-3 text-right font-semibold ${line.hasPriceChanged ? 'text-amber-700' : 'text-slate-700'}`}>
                          {formatInr(line.currentUnitPrice)}
                        </td>
                        <td className="py-2 px-3 text-center">
                          {!line.isStockSufficient ? (
                            <span className="px-2 py-0.5 rounded bg-rose-100 text-rose-800 text-[10px] font-bold">
                              Low Stock
                            </span>
                          ) : line.hasPriceChanged || line.hasTaxChanged ? (
                            <span className="px-2 py-0.5 rounded bg-amber-100 text-amber-800 text-[10px] font-bold">
                              Changed
                            </span>
                          ) : (
                            <span className="px-2 py-0.5 rounded bg-emerald-100 text-emerald-800 text-[10px] font-bold">
                              OK
                            </span>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {/* Settlement / Payment Options */}
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4 bg-slate-50 p-4 rounded-xl border border-slate-200">
                <div>
                  <label className="block text-[11px] font-bold text-slate-700 mb-1">Payment Mode</label>
                  <select
                    value={paymentMethod}
                    onChange={(e) => setPaymentMethod(Number(e.target.value))}
                    className="w-full px-3 py-2 bg-white border border-slate-300 rounded-lg text-xs font-semibold"
                  >
                    <option value={1}>Cash</option>
                    <option value={2}>UPI / QR</option>
                    <option value={3}>Card</option>
                    <option value={4}>Credit (Customer AR)</option>
                  </select>
                </div>

                <div>
                  <label className="block text-[11px] font-bold text-slate-700 mb-1">
                    Amount Paid Now (Invoice Total:{' '}
                    {formatInr(useCurrentCatalogPrices ? preview.currentPricesGrandTotal : preview.estimateGrandTotal)})
                  </label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    value={paidAmount}
                    onChange={(e) => setPaidAmount(Number(e.target.value))}
                    className="w-full px-3 py-2 bg-white border border-slate-300 rounded-lg text-xs font-bold"
                  />
                </div>

                {paymentMethod === 4 ? (
                  <div>
                    <label className="block text-[11px] font-bold text-slate-700 mb-1">Credit Due Date</label>
                    <input
                      type="date"
                      value={dueDate}
                      onChange={(e) => setDueDate(e.target.value)}
                      className="w-full px-3 py-2 bg-white border border-slate-300 rounded-lg text-xs"
                    />
                  </div>
                ) : (
                  <div>
                    <label className="block text-[11px] font-bold text-slate-700 mb-1">Invoice Remark</label>
                    <input
                      type="text"
                      value={notes}
                      onChange={(e) => setNotes(e.target.value)}
                      className="w-full px-3 py-2 bg-white border border-slate-300 rounded-lg text-xs"
                    />
                  </div>
                )}
              </div>
            </>
          ) : null}
        </div>

        {/* Footer */}
        <div className="px-6 py-4 bg-slate-50 border-t border-slate-200 flex items-center justify-between shrink-0">
          <div className="text-xs text-slate-500">
            Converting posts stock deduction, Tax Invoice number, AR & GL entries atomically.
          </div>
          <div className="flex items-center space-x-3">
            <button
              onClick={onClose}
              className="px-4 py-2 rounded-lg border border-slate-300 text-xs font-semibold text-slate-700 hover:bg-slate-100"
            >
              Cancel
            </button>
            <button
              onClick={handleConvert}
              disabled={
                loading ||
                converting ||
                !preview ||
                !preview.canConvert ||
                preview.hasInsufficientStock ||
                (requiresConfirmation && !confirmWithWarnings)
              }
              className="px-5 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white text-xs font-bold flex items-center space-x-2 shadow-sm transition"
            >
              {converting ? <Loader2 className="w-4 h-4 animate-spin" /> : <ArrowRightCircle className="w-4 h-4" />}
              <span>{converting ? 'Converting...' : 'Confirm & Issue Tax Invoice'}</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};

export default EstimateConversionModal;

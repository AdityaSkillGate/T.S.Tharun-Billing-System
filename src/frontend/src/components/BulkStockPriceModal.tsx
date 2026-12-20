import React, { useState } from 'react';
import api from '../api/client';
import { useAuth } from '../context/AuthContext';
import {
  Download,
  Upload,
  FileSpreadsheet,
  CheckCircle2,
  AlertTriangle,
  X,
  Info,
} from 'lucide-react';

interface BulkImportResult {
  totalRows: number;
  createdProductsCount?: number;
  updatedPricesCount: number;
  updatedQtyCount: number;
  skippedRowsCount: number;
  errorCount: number;
  errors: string[];
  warnings: string[];
  summaryMessage: string;
}

interface BulkStockPriceModalProps {
  onClose: () => void;
  onSuccess?: () => void;
  initialBranchId?: string;
}

export const BulkStockPriceModal: React.FC<BulkStockPriceModalProps> = ({
  onClose,
  onSuccess,
  initialBranchId = '',
}) => {
  const { user, selectedBranchId } = useAuth();
  const [branchId, setBranchId] = useState<string>(initialBranchId || selectedBranchId || '');
  const [defaultGstMode, setDefaultGstMode] = useState<'Inclusive' | 'Exclusive'>('Inclusive');
  const [file, setFile] = useState<File | null>(null);
  const [downloading, setDownloading] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<BulkImportResult | null>(null);

  const handleDownload = async (format: 'xlsx' | 'csv') => {
    setDownloading(true);
    setError(null);
    try {
      const params: Record<string, string> = { format };
      if (branchId) params.branchId = branchId;
      const res = await api.get('/inventory/bulk-update/export', {
        params,
        responseType: 'blob',
      });
      const blob = new Blob([res.data], {
        type:
          format === 'csv'
            ? 'text/csv;charset=utf-8'
            : 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
      });
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      const branchLabel =
        user?.branches?.find((b) => b.branchId === branchId)?.branchCode || 'ALL-BRANCHES';
      a.download = `products-bulk-qty-price-${branchLabel}-${new Date().toISOString().slice(0, 10)}.${format}`;
      document.body.appendChild(a);
      a.click();
      a.remove();
      window.URL.revokeObjectURL(url);
    } catch (err: any) {
      setError(err.response?.data?.message || 'Failed to export Excel sheet.');
    } finally {
      setDownloading(false);
    }
  };

  const handleUpload = async () => {
    if (!file) {
      setError('Please choose an Excel (.xlsx / .xls) or CSV file first.');
      return;
    }
    setUploading(true);
    setError(null);
    setResult(null);
    try {
      const formData = new FormData();
      formData.append('file', file);
      if (branchId) formData.append('defaultBranchId', branchId);
      formData.append('defaultGstMode', defaultGstMode);
      const res = await api.post('/inventory/bulk-update/import', formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
      setResult(res.data);
      if (onSuccess && ((res.data.createdProductsCount || 0) > 0 || res.data.updatedQtyCount > 0 || res.data.updatedPricesCount > 0)) {
        onSuccess();
      }
    } catch (err: any) {
      setError(err.response?.data?.message || 'Failed to upload Excel file.');
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
      <div className="bg-white rounded-2xl max-w-2xl w-full p-6 shadow-2xl border border-slate-200 max-h-[92vh] overflow-y-auto space-y-5">
        {/* Header */}
        <div className="flex items-start justify-between pb-3 border-b border-slate-200">
          <div className="flex items-center gap-2.5">
            <div className="p-2 rounded-xl bg-emerald-600 text-white shadow-sm">
              <FileSpreadsheet className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-slate-900">
                Bulk Export &amp; Update: Qty &amp; Selling Price (Excel)
              </h3>
              <p className="text-xs text-slate-500">
                Export all products in one Excel sheet (with Category, Variant, Qty, Purchase, Selling, MRP &amp; GST Mode), then re-upload only updated Qty / Selling Prices.
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="text-slate-400 hover:text-slate-700 p-1 cursor-pointer"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Step 1: Download All Products Excel */}
        <div className="p-4 rounded-xl bg-indigo-50/60 border border-indigo-200 space-y-3">
          <div className="text-xs font-extrabold uppercase tracking-wider text-indigo-800">
            Step 1 — Download All Products Sheet
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
            <div>
              <label className="block font-semibold text-slate-700 mb-1">Select Branch</label>
              <select
                value={branchId}
                onChange={(e) => setBranchId(e.target.value)}
                className="w-full border border-slate-300 rounded-lg px-2.5 py-2 bg-white font-medium"
              >
                <option value="">All Branches (Combined Excel)</option>
                {(user?.branches || []).map((b) => (
                  <option key={b.branchId} value={b.branchId}>
                    {b.branchCode ? `${b.branchCode} — ` : ''}{b.branchName} ({b.companyName})
                  </option>
                ))}
              </select>
            </div>
            <div className="flex items-end gap-2">
              <button
                type="button"
                onClick={() => handleDownload('xlsx')}
                disabled={downloading}
                className="flex-1 inline-flex items-center justify-center gap-1.5 px-3 py-2 bg-indigo-600 hover:bg-indigo-700 disabled:opacity-60 text-white rounded-lg font-bold shadow-sm transition cursor-pointer"
              >
                <Download className="w-4 h-4" />
                <span>{downloading ? 'Exporting...' : 'Download Excel (.xlsx)'}</span>
              </button>
              <button
                type="button"
                onClick={() => handleDownload('csv')}
                disabled={downloading}
                className="inline-flex items-center justify-center gap-1 px-2.5 py-2 bg-white hover:bg-slate-50 text-slate-700 border border-slate-300 rounded-lg font-semibold cursor-pointer"
                title="Download as CSV"
              >
                CSV
              </button>
            </div>
          </div>
          <div className="flex items-start gap-2 text-[11px] text-indigo-900 bg-white/80 rounded-lg p-2.5 border border-indigo-100">
            <Info className="w-4 h-4 text-indigo-600 shrink-0 mt-0.5" />
            <span>
              <strong>Products are centralized</strong> across all branches — only <strong>Qty</strong> differs per branch. Download for any branch, fill <strong>New Qty</strong> and/or <strong>New Selling Price</strong> to update existing items, OR <strong>add new rows</strong> (with Product Name, Category, Brand, Variant, Unit, GST %, Qty &amp; Selling Price) to automatically create brand-new products right inside the Products table and set their branch stock!
            </span>
          </div>
        </div>

        {/* Step 2: Upload Filled Excel */}
        <div className="p-4 rounded-xl bg-emerald-50/60 border border-emerald-200 space-y-3 text-xs">
          <div className="text-xs font-extrabold uppercase tracking-wider text-emerald-800">
            Step 2 — Upload Updated Qty &amp; Selling Price Excel
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block font-semibold text-slate-700 mb-1">
                Default GST Mode (if column blank)
              </label>
              <select
                value={defaultGstMode}
                onChange={(e) => setDefaultGstMode(e.target.value as 'Inclusive' | 'Exclusive')}
                className="w-full border border-slate-300 rounded-lg px-2.5 py-2 bg-white font-medium"
              >
                <option value="Inclusive">Including GST (Prices include tax)</option>
                <option value="Exclusive">Excluding GST (Auto-add GST %)</option>
              </select>
            </div>
            <div>
              <label className="block font-semibold text-slate-700 mb-1">
                Select Filled Excel / CSV File
              </label>
              <input
                type="file"
                accept=".xlsx,.xls,.csv"
                onChange={(e) => {
                  setFile(e.target.files?.[0] || null);
                  setError(null);
                  setResult(null);
                }}
                className="w-full border border-slate-300 rounded-lg px-2 py-1.5 bg-white text-xs file:mr-2 file:py-1 file:px-2.5 file:rounded file:border-0 file:text-xs file:font-semibold file:bg-emerald-100 file:text-emerald-800"
              />
            </div>
          </div>

          <div className="flex justify-end">
            <button
              type="button"
              onClick={handleUpload}
              disabled={uploading || !file}
              className="inline-flex items-center gap-1.5 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white rounded-lg font-bold shadow transition cursor-pointer"
            >
              <Upload className="w-4 h-4" />
              <span>{uploading ? 'Updating Stock & Prices...' : 'Upload & Apply Updates'}</span>
            </button>
          </div>
        </div>

        {/* Error */}
        {error && (
          <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-semibold flex items-start gap-2">
            <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
            <span>{error}</span>
          </div>
        )}

        {/* Result Summary */}
        {result && (
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-2.5 text-xs">
            <div className="flex items-center gap-2 font-bold text-emerald-700">
              <CheckCircle2 className="w-4 h-4" />
              <span>{result.summaryMessage}</span>
            </div>
            <div className="grid grid-cols-5 gap-2 text-center">
              <div className="bg-white border border-slate-200 rounded-lg p-2">
                <div className="text-[10px] text-slate-500 uppercase font-bold">Rows</div>
                <div className="text-sm font-black text-slate-900">{result.totalRows}</div>
              </div>
              <div className="bg-white border border-amber-200 rounded-lg p-2">
                <div className="text-[10px] text-amber-700 uppercase font-bold">New Added</div>
                <div className="text-sm font-black text-amber-700">{result.createdProductsCount ?? 0}</div>
              </div>
              <div className="bg-white border border-emerald-200 rounded-lg p-2">
                <div className="text-[10px] text-emerald-600 uppercase font-bold">Qty Updated</div>
                <div className="text-sm font-black text-emerald-700">{result.updatedQtyCount}</div>
              </div>
              <div className="bg-white border border-indigo-200 rounded-lg p-2">
                <div className="text-[10px] text-indigo-600 uppercase font-bold">Prices Updated</div>
                <div className="text-sm font-black text-indigo-700">{result.updatedPricesCount}</div>
              </div>
              <div className="bg-white border border-slate-200 rounded-lg p-2">
                <div className="text-[10px] text-slate-500 uppercase font-bold">Skipped</div>
                <div className="text-sm font-black text-slate-600">{result.skippedRowsCount}</div>
              </div>
            </div>
            {result.errors.length > 0 && (
              <div className="max-h-32 overflow-y-auto bg-rose-50 border border-rose-200 rounded-lg p-2.5 space-y-1 text-[11px] text-rose-700">
                {result.errors.slice(0, 30).map((e, i) => (
                  <div key={i}>• {e}</div>
                ))}
                {result.errors.length > 30 && (
                  <div className="font-bold">...and {result.errors.length - 30} more errors.</div>
                )}
              </div>
            )}
          </div>
        )}

        <div className="flex justify-end pt-2 border-t border-slate-200">
          <button
            type="button"
            onClick={onClose}
            className="px-4 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-semibold cursor-pointer"
          >
            Close
          </button>
        </div>
      </div>
    </div>
  );
};

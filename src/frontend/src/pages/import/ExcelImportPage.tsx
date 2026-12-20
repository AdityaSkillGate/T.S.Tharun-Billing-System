import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import { BulkStockPriceModal } from '../../components/BulkStockPriceModal';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  FileSpreadsheet,
  Upload,
  Download,
  AlertCircle,
  CheckCircle2,
  AlertTriangle,
  History,
  FileCheck,
  ArrowRight,
  RefreshCw,
  Boxes
} from 'lucide-react';

interface ImportSummary {
  id: string;
  type: number;
  fileName: string;
  status: number;
  totalRows: number;
  validRows: number;
  errorRows: number;
  updateExistingRecords: boolean;
  createdAt: string;
  completedAt?: string;
  summaryNotes?: string;
}

interface PreviewRow {
  rowIndex: number;
  status: string;
  errorMessage?: string;
  productName?: string;
  category?: string;
  brand?: string;
  variantName?: string;
  sku?: string;
  barcode?: string;
  unit?: string;
  purchasePrice?: number;
  sellingPrice?: number;
  mrp?: number;
  openingStock?: number;
}

interface Branch {
  id: string;
  name: string;
  branchCode: string;
}

export const ExcelImportPage: React.FC = () => {
  const [branches, setBranches] = useState<Branch[]>([]);
  const [selectedBranchId, setSelectedBranchId] = useState<string>('');
  const [importType, setImportType] = useState<number>(1); // 1 = ProductMaster
  const [file, setFile] = useState<File | null>(null);
  const [isUploading, setIsUploading] = useState(false);
  const [uploadError, setUploadError] = useState<string | null>(null);

  // Staged Preview Data
  const [jobId, setJobId] = useState<string | null>(null);
  const [previewRows, setPreviewRows] = useState<PreviewRow[]>([]);
  const [totalRows, setTotalRows] = useState(0);
  const [validCount, setValidCount] = useState(0);
  const [errorCount, setErrorCount] = useState(0);
  const [updateExisting, setUpdateExisting] = useState(false);

  // Execution State
  const [isExecuting, setIsExecuting] = useState(false);
  const [executionResult, setExecutionResult] = useState<any>(null);

  // History
  const [history, setHistory] = useState<ImportSummary[]>([]);
  const [isLoadingHistory, setIsLoadingHistory] = useState(true);
  const [showBulkQtyPriceModal, setShowBulkQtyPriceModal] = useState(false);
  const historyTable = useTableSort(history);

  const loadInitialData = async () => {
    try {
      const [branchRes, histRes] = await Promise.all([
        api.get('/branches'),
        api.get('/imports/history'),
      ]);
      setBranches(branchRes.data);
      if (branchRes.data?.length > 0) {
        setSelectedBranchId(branchRes.data[0].id);
      }
      setHistory(histRes.data);
    } catch (err) {
      console.error(err);
    } finally {
      setIsLoadingHistory(false);
    }
  };

  useEffect(() => {
    loadInitialData();
  }, []);

  const handleDownloadTemplate = (format: 'xlsx' | 'csv' = 'xlsx') => {
    const typeName = importType === 1 ? 'ProductMaster' : importType === 2 ? 'OpeningStock' : 'PriceUpdate';
    window.open(`/api/v1/imports/templates?type=${typeName}&format=${format}`, '_blank');
  };

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (e.target.files && e.target.files.length > 0) {
      setFile(e.target.files[0]);
      setUploadError(null);
    }
  };

  const handleUploadAndStage = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!file) {
      setUploadError('Please select a file to upload.');
      return;
    }

    setIsUploading(true);
    setUploadError(null);
    setExecutionResult(null);

    const formData = new FormData();
    formData.append('file', file);
    formData.append('importType', importType.toString());
    if (selectedBranchId) {
      formData.append('branchId', selectedBranchId);
    }

    try {
      const res = await api.post('/imports/upload', formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });

      setJobId(res.data.jobId);
      setPreviewRows(res.data.rows || []);
      setTotalRows(res.data.totalRows || 0);
      setValidCount(res.data.validCount || 0);
      setErrorCount(res.data.errorCount || 0);
    } catch (err: any) {
      setUploadError(err.response?.data?.message || 'File upload and staging failed.');
    } finally {
      setIsUploading(false);
    }
  };

  const handleExecuteImport = async () => {
    if (!jobId) return;
    setIsExecuting(true);

    try {
      const res = await api.post('/imports/execute', {
        jobId,
        updateExistingRecords: updateExisting,
        branchId: selectedBranchId || null,
      });

      setExecutionResult(res.data);
      setJobId(null);
      setPreviewRows([]);
      setFile(null);

      // Refresh history
      const histRes = await api.get('/imports/history');
      setHistory(histRes.data);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to complete import.');
    } finally {
      setIsExecuting(false);
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">
      {/* Top Banner */}
      <div className="bg-gradient-to-r from-slate-900 via-indigo-950 to-slate-900 rounded-2xl p-6 text-white shadow-lg flex flex-col md:flex-row md:items-center justify-between">
        <div>
          <div className="inline-flex items-center space-x-2 text-xs font-semibold uppercase tracking-wider text-indigo-300 bg-indigo-950/60 px-3 py-1 rounded-full border border-indigo-700/50 mb-2">
            <FileSpreadsheet className="w-3.5 h-3.5" />
            <span>Data Onboarding & Migration</span>
          </div>
          <h1 className="text-2xl font-bold tracking-tight">Excel Product & Stock Migration</h1>
          <p className="text-sm text-slate-300 mt-1">
            Safe batch staging, duplicate SKU detection, and auditable opening stock transactions.
          </p>
        </div>

        <div className="mt-4 md:mt-0 flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            onClick={() => setShowBulkQtyPriceModal(true)}
            className="inline-flex items-center space-x-2 bg-indigo-500 hover:bg-indigo-600 text-white px-4 py-2.5 rounded-xl font-bold text-xs transition shadow cursor-pointer"
          >
            <FileSpreadsheet className="w-4 h-4" />
            <span>Bulk Qty &amp; Price Excel</span>
          </button>
          <button
            type="button"
            onClick={() => handleDownloadTemplate('xlsx')}
            className="inline-flex items-center space-x-2 bg-emerald-500 hover:bg-emerald-600 text-white px-4 py-2.5 rounded-xl font-bold text-xs transition shadow cursor-pointer"
          >
            <Download className="w-4 h-4" />
            <span>Download Excel (.xlsx) Template</span>
          </button>
          <button
            type="button"
            onClick={() => handleDownloadTemplate('csv')}
            className="inline-flex items-center space-x-2 bg-white/10 hover:bg-white/20 text-white px-3.5 py-2.5 rounded-xl font-medium text-xs backdrop-blur border border-white/20 transition shadow cursor-pointer"
          >
            <Download className="w-3.5 h-3.5" />
            <span>CSV Format</span>
          </button>
        </div>
      </div>

      {/* Required Excel Columns Reference Card */}
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm space-y-3">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
          <div>
            <h2 className="text-sm font-bold text-slate-900">Input Items Excel Format (.xlsx / .csv)</h2>
            <p className="text-xs text-slate-500">
              Prepare your sheet using the exact headers below (Row 1 = Headers, Row 2+ = Items). Download the `.xlsx` template above for pre-filled Paints, Chemicals, Electricals &amp; Plumbing examples.
            </p>
          </div>
          <span className="text-[10px] font-bold uppercase tracking-wider px-2.5 py-1 rounded-full bg-indigo-50 text-indigo-700 border border-indigo-200 self-start">
            Required: Product Name · Selling Price
          </span>
        </div>
        <div className="overflow-x-auto border border-slate-200 rounded-xl">
          <table className="w-full text-left text-[11px]">
            <thead className="bg-slate-50 text-slate-600 uppercase text-[10px] border-b border-slate-200">
              <tr>
                <th className="py-2 px-2.5">Product Name *</th>
                <th className="py-2 px-2.5">Category</th>
                <th className="py-2 px-2.5">Brand</th>
                <th className="py-2 px-2.5">Variant Name</th>
                <th className="py-2 px-2.5">SKU</th>
                <th className="py-2 px-2.5">Barcode</th>
                <th className="py-2 px-2.5">Unit</th>
                <th className="py-2 px-2.5 text-right">Purchase Price</th>
                <th className="py-2 px-2.5 text-right">Selling Price *</th>
                <th className="py-2 px-2.5 text-right">MRP</th>
                <th className="py-2 px-2.5 text-right">Opening Stock</th>
                <th className="py-2 px-2.5">HSN Code</th>
                <th className="py-2 px-2.5 text-right">GST Rate</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 font-mono text-[10px] text-slate-700">
              <tr className="bg-white">
                <td className="py-1.5 px-2.5 font-sans font-semibold text-slate-900">Asian Paints Royale Emulsion</td>
                <td className="py-1.5 px-2.5 font-sans">Interior Emulsion</td>
                <td className="py-1.5 px-2.5 font-sans">Asian Paints</td>
                <td className="py-1.5 px-2.5 font-sans">1 Litre</td>
                <td className="py-1.5 px-2.5">ROY-WHT-1L</td>
                <td className="py-1.5 px-2.5">8901234001015</td>
                <td className="py-1.5 px-2.5">L</td>
                <td className="py-1.5 px-2.5 text-right">520</td>
                <td className="py-1.5 px-2.5 text-right font-bold text-emerald-700">650</td>
                <td className="py-1.5 px-2.5 text-right">690</td>
                <td className="py-1.5 px-2.5 text-right">25</td>
                <td className="py-1.5 px-2.5">3209</td>
                <td className="py-1.5 px-2.5 text-right">18</td>
              </tr>
              <tr className="bg-slate-50/60">
                <td className="py-1.5 px-2.5 font-sans font-semibold text-slate-900">MYK Laticrete 315 Tile Adhesive</td>
                <td className="py-1.5 px-2.5 font-sans">Construction Chemicals &amp; Adhesives</td>
                <td className="py-1.5 px-2.5 font-sans">MYK Arment</td>
                <td className="py-1.5 px-2.5 font-sans">20 kg Bag</td>
                <td className="py-1.5 px-2.5">MYK-ADH-20KG</td>
                <td className="py-1.5 px-2.5">8906001315201</td>
                <td className="py-1.5 px-2.5">KGS</td>
                <td className="py-1.5 px-2.5 text-right">440</td>
                <td className="py-1.5 px-2.5 text-right font-bold text-emerald-700">540</td>
                <td className="py-1.5 px-2.5 text-right">620</td>
                <td className="py-1.5 px-2.5 text-right">40</td>
                <td className="py-1.5 px-2.5">3824</td>
                <td className="py-1.5 px-2.5 text-right">18</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      {/* Execution Result Alert */}
      {executionResult && (
        <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-2xl flex items-start space-x-3 text-emerald-900 shadow-sm">
          <CheckCircle2 className="w-5 h-5 text-emerald-600 mt-0.5 flex-shrink-0" />
          <div className="text-xs space-y-1">
            <span className="font-bold block text-sm">Batch Import Completed Successfully!</span>
            <p>{executionResult.message}</p>
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4 pt-2 font-medium">
              <span>Products Created: <strong>{executionResult.productsCreated}</strong></span>
              <span>Variants Created: <strong>{executionResult.variantsCreated}</strong></span>
              <span>Variants Updated: <strong>{executionResult.variantsUpdated}</strong></span>
              <span>Stock Ledger Entries: <strong>{executionResult.openingStockLedgerEntriesPosted}</strong></span>
            </div>
          </div>
        </div>
      )}

      {/* Two Column Section: Upload Box & History */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Left Column: Upload Form */}
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-5 lg:col-span-1">
          <div>
            <h2 className="text-base font-bold text-slate-900 flex items-center space-x-2">
              <Upload className="w-4 h-4 text-indigo-600" />
              <span>Upload Excel Sheet</span>
            </h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Select your prepared spreadsheet (.xlsx, .xls, or .csv).
            </p>
          </div>

          {uploadError && (
            <div className="p-3 bg-red-50 border border-red-200 text-red-700 rounded-xl text-xs flex items-center">
              <AlertCircle className="w-4 h-4 mr-2 flex-shrink-0" />
              <span>{uploadError}</span>
            </div>
          )}

          <form onSubmit={handleUploadAndStage} className="space-y-4 text-xs">
            <div>
              <label className="block font-semibold text-slate-700 mb-1">Import Mode</label>
              <select
                value={importType}
                onChange={(e) => setImportType(parseInt(e.target.value))}
                className="w-full border border-slate-300 rounded-lg p-2.5 text-xs bg-white"
              >
                <option value={1}>Product Master + Opening Stock</option>
                <option value={2}>Opening Stock Balance Only</option>
                <option value={3}>Price & MRP Update</option>
              </select>
            </div>

            <div>
              <label className="block font-semibold text-slate-700 mb-1">Destination Branch for Stock</label>
              <select
                value={selectedBranchId}
                onChange={(e) => setSelectedBranchId(e.target.value)}
                className="w-full border border-slate-300 rounded-lg p-2.5 text-xs bg-white"
              >
                {branches.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name} ({b.branchCode})
                  </option>
                ))}
              </select>
              <span className="text-[10px] text-slate-400 mt-1 block">
                Opening stock rows will be posted directly to this branch's stock ledger.
              </span>
            </div>

            <div>
              <label className="block font-semibold text-slate-700 mb-1">Spreadsheet File</label>
              <div className="border-2 border-dashed border-slate-200 rounded-xl p-4 text-center hover:border-indigo-400 transition bg-slate-50/50">
                <input
                  type="file"
                  accept=".xlsx,.xls,.csv"
                  onChange={handleFileChange}
                  className="hidden"
                  id="excelFileInput"
                />
                <label htmlFor="excelFileInput" className="cursor-pointer block">
                  <FileSpreadsheet className="w-8 h-8 text-indigo-500 mx-auto mb-2" />
                  <span className="font-semibold text-indigo-600 block text-xs">
                    {file ? file.name : 'Click to select Excel / CSV file'}
                  </span>
                  <span className="text-[10px] text-slate-400 mt-1 block">
                    Supported: .xlsx, .xls, .csv (Max 15MB)
                  </span>
                </label>
              </div>
            </div>

            <button
              type="submit"
              disabled={isUploading || !file}
              className="w-full py-2.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-semibold shadow flex items-center justify-center space-x-2 transition disabled:opacity-60"
            >
              <span>{isUploading ? 'Validating & Staging...' : 'Upload & Validate Preview'}</span>
              {!isUploading && <ArrowRight className="w-4 h-4" />}
            </button>
          </form>
        </div>

        {/* Right Column: Migration History */}
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-4 lg:col-span-2">
          <div className="flex justify-between items-center pb-2 border-b border-slate-100">
            <h2 className="text-base font-bold text-slate-900 flex items-center space-x-2">
              <History className="w-4 h-4 text-indigo-600" />
              <span>Recent Import Jobs</span>
            </h2>
            <button
              onClick={loadInitialData}
              className="p-1.5 border border-slate-200 rounded-lg hover:bg-slate-50 text-slate-600"
              title="Refresh"
            >
              <RefreshCw className="w-3.5 h-3.5" />
            </button>
          </div>

          {isLoadingHistory ? (
            <div className="text-center py-8 text-slate-400 text-xs">Loading import history...</div>
          ) : history.length === 0 ? (
            <div className="text-center py-12 text-slate-400 text-xs">
              <Boxes className="w-8 h-8 mx-auto mb-2 text-slate-300" />
              No previous imports recorded for this store.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <TableToolbar
                sort={historyTable.sort}
                filterText={historyTable.filterText}
                onFilterTextChange={historyTable.setFilterText}
                placeholder="Quick filter import history..."
                totalCount={history.length}
                filteredCount={historyTable.processedRows.length}
                onClear={historyTable.clearSortAndFilter}
              />
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 text-slate-500 uppercase tracking-wider text-[10px] border-b border-slate-200">
                  <tr>
                    <SortableTh label="File Name" sortKey="fileName" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                    <SortableTh label="Total" sortKey="totalRows" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                    <SortableTh label="Valid" sortKey="validRows" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                    <SortableTh label="Errors" sortKey="errorRows" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                    <SortableTh label="Status" sortKey="status" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                    <SortableTh label="Date" sortKey="createdAt" sort={historyTable.sort} onSort={historyTable.toggleSort} className="py-2.5 px-3" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {historyTable.processedRows.map((h) => (
                    <tr key={h.id} className="hover:bg-slate-50/70 transition">
                      <td className="py-2.5 px-3 font-semibold text-slate-900 font-mono text-[11px]">
                        {h.fileName}
                      </td>
                      <td className="py-2.5 px-3 font-medium text-slate-700">{h.totalRows}</td>
                      <td className="py-2.5 px-3 font-semibold text-emerald-700">{h.validRows}</td>
                      <td className="py-2.5 px-3 font-semibold text-red-600">{h.errorRows}</td>
                      <td className="py-2.5 px-3">
                        <span
                          className={`inline-flex items-center px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                            h.status === 6
                              ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                              : h.status === 3
                              ? 'bg-amber-50 text-amber-700 border border-amber-200'
                              : 'bg-indigo-50 text-indigo-700 border border-indigo-200'
                          }`}
                        >
                          {h.status === 6 ? 'Completed' : h.status === 3 ? 'Has Errors' : 'Ready'}
                        </span>
                      </td>
                      <td className="py-2.5 px-3 text-slate-400 text-[10px]">
                        {new Date(h.createdAt).toLocaleDateString()}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      {/* Staged Data Preview & Action Bar */}
      {jobId && previewRows.length > 0 && (
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-5">
          <div className="flex flex-col md:flex-row md:items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <h2 className="text-base font-bold text-slate-900 flex items-center space-x-2">
                <FileCheck className="w-5 h-5 text-indigo-600" />
                <span>Staging & Validation Preview</span>
              </h2>
              <p className="text-xs text-slate-500 mt-0.5">
                Review uncommitted records before executing the atomic database transaction.
              </p>
            </div>

            {/* Counters */}
            <div className="mt-3 md:mt-0 flex space-x-3 text-xs">
              <span className="px-3 py-1 bg-slate-100 text-slate-700 rounded-lg font-semibold">
                Total: {totalRows}
              </span>
              <span className="px-3 py-1 bg-emerald-50 text-emerald-700 border border-emerald-200 rounded-lg font-semibold">
                Valid: {validCount}
              </span>
              {errorCount > 0 && (
                <span className="px-3 py-1 bg-red-50 text-red-700 border border-red-200 rounded-lg font-semibold">
                  Errors: {errorCount}
                </span>
              )}
            </div>
          </div>

          {/* Validation Notice Banner */}
          {errorCount > 0 ? (
            <div className="p-3.5 bg-amber-50 border border-amber-200 text-amber-900 rounded-xl text-xs flex items-center space-x-2">
              <AlertTriangle className="w-4 h-4 text-amber-600 flex-shrink-0" />
              <span>
                {errorCount} rows have validation issues (e.g. duplicate SKU or missing fields). Valid rows ({validCount}) can still be imported.
              </span>
            </div>
          ) : (
            <div className="p-3.5 bg-emerald-50 border border-emerald-200 text-emerald-900 rounded-xl text-xs flex items-center space-x-2">
              <CheckCircle2 className="w-4 h-4 text-emerald-600 flex-shrink-0" />
              <span>All {totalRows} rows passed validation and are ready to be imported.</span>
            </div>
          )}

          {/* Staged Rows Table */}
          <div className="overflow-x-auto border border-slate-200 rounded-xl max-h-96">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 text-slate-500 uppercase tracking-wider text-[10px] sticky top-0 border-b border-slate-200">
                <tr>
                  <th className="py-2.5 px-3">Row</th>
                  <th className="py-2.5 px-3">Status</th>
                  <th className="py-2.5 px-3">Product Name</th>
                  <th className="py-2.5 px-3">Category</th>
                  <th className="py-2.5 px-3">Brand</th>
                  <th className="py-2.5 px-3">Variant / SKU</th>
                  <th className="py-2.5 px-3">Barcode</th>
                  <th className="py-2.5 px-3">Selling Price</th>
                  <th className="py-2.5 px-3">Opening Stock</th>
                  <th className="py-2.5 px-3">Notes / Error</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {previewRows.map((r) => (
                  <tr
                    key={r.rowIndex}
                    className={`hover:bg-slate-50/70 transition ${
                      r.status === 'ERROR' ? 'bg-red-50/30' : ''
                    }`}
                  >
                    <td className="py-2.5 px-3 font-mono text-slate-400 text-[10px]">#{r.rowIndex}</td>
                    <td className="py-2.5 px-3">
                      <span
                        className={`inline-flex px-1.5 py-0.5 rounded text-[10px] font-bold ${
                          r.status === 'VALID'
                            ? 'bg-emerald-100 text-emerald-800'
                            : 'bg-red-100 text-red-800'
                        }`}
                      >
                        {r.status}
                      </span>
                    </td>
                    <td className="py-2.5 px-3 font-semibold text-slate-900">{r.productName || '—'}</td>
                    <td className="py-2.5 px-3 text-slate-600">{r.category || 'General'}</td>
                    <td className="py-2.5 px-3 text-slate-600">{r.brand || '—'}</td>
                    <td className="py-2.5 px-3">
                      <div className="font-medium text-slate-800">{r.variantName}</div>
                      <div className="font-mono text-[10px] text-slate-400">{r.sku}</div>
                    </td>
                    <td className="py-2.5 px-3 font-mono text-slate-500">{r.barcode || '—'}</td>
                    <td className="py-2.5 px-3 font-semibold text-emerald-700">₹{r.sellingPrice ?? '—'}</td>
                    <td className="py-2.5 px-3 font-bold text-indigo-700">{r.openingStock ?? 0}</td>
                    <td className="py-2.5 px-3 text-red-600 text-[11px] max-w-xs truncate">
                      {r.errorMessage || '—'}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {/* Execution Bar */}
          <div className="pt-4 border-t border-slate-200 flex flex-col md:flex-row md:items-center justify-between gap-4">
            <label className="flex items-center space-x-2 text-xs font-semibold text-slate-700 cursor-pointer">
              <input
                type="checkbox"
                checked={updateExisting}
                onChange={(e) => setUpdateExisting(e.target.checked)}
                className="rounded text-indigo-600 focus:ring-indigo-500 h-4 w-4"
              />
              <span>Update prices and barcodes if matching SKU already exists in database</span>
            </label>

            <div className="flex space-x-3">
              <button
                type="button"
                onClick={() => {
                  setJobId(null);
                  setPreviewRows([]);
                }}
                className="px-4 py-2 border border-slate-300 rounded-xl text-xs font-semibold text-slate-600 hover:bg-slate-50 transition"
              >
                Discard Staging
              </button>
              <button
                type="button"
                onClick={handleExecuteImport}
                disabled={isExecuting || validCount === 0}
                className="px-5 py-2.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl text-xs font-bold shadow flex items-center space-x-2 transition disabled:opacity-60"
              >
                <span>{isExecuting ? 'Processing Database Transaction...' : `Confirm & Import ${validCount} Valid Records`}</span>
              </button>
            </div>
          </div>
        </div>
      )}
      {showBulkQtyPriceModal && (
        <BulkStockPriceModal
          onClose={() => setShowBulkQtyPriceModal(false)}
          onSuccess={loadInitialData}
          initialBranchId={selectedBranchId}
        />
      )}
    </div>
  );
};

import React, { useEffect, useState } from 'react';
import api from '../api/client';
import {
  Database,
  RefreshCw,
  Trash2,
  ShieldCheck,
  AlertTriangle,
  HardDrive,
  CheckCircle2,
  ArrowRight,
} from 'lucide-react';

export interface TableStorageMetric {
  tableName: string;
  rowCount: number;
  dataKb: number;
  indexKb: number;
  totalKb: number;
}

export interface DatabaseStorageStatus {
  provider: string;
  isSupabase: boolean;
  host: string;
  databaseName: string;
  postgresVersion: string;
  sslEnabled: boolean;
  usedBytes: number;
  usedMb: number;
  limitMb: number;
  remainingMb: number;
  usagePercentage: number;
  statusLevel: 'Healthy' | 'Warning' | 'Critical' | string;
  estimatedRemainingBills: number;
  counts: {
    sales: number;
    saleItems: number;
    salesReturns: number;
    estimates: number;
    products: number;
    productVariants: number;
    customers: number;
    stockTransactions: number;
    refreshTokens: number;
    expiredRefreshTokens: number;
    auditLogs: number;
  };
  topTables: TableStorageMetric[];
  measuredAtUtc: string;
}

interface DatabaseStorageCardProps {
  compact?: boolean;
  onOpenDetails?: () => void;
}

export const DatabaseStorageCard: React.FC<DatabaseStorageCardProps> = ({
  compact = false,
  onOpenDetails,
}) => {
  const [status, setStatus] = useState<DatabaseStorageStatus | null>(null);
  const [loading, setLoading] = useState<boolean>(true);
  const [optimizing, setOptimizing] = useState<boolean>(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadStorage = async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await api.get('/tenant-configurations/database-storage');
      setStatus(res.data);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Unable to inspect database storage telemetry.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadStorage();
  }, []);

  const handleOptimize = async () => {
    setOptimizing(true);
    setMessage(null);
    setError(null);
    try {
      const res = await api.post('/tenant-configurations/database-storage/cleanup');
      const data = res.data;
      setStatus(data.storage);
      setMessage(
        `Cleaned ${data.deletedExpiredTokens} stale auth token(s) and updated PostgreSQL statistics.`
      );
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Storage optimization failed.');
    } finally {
      setOptimizing(false);
    }
  };

  if (loading && !status) {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-4 flex items-center space-x-2 text-xs text-slate-500">
        <RefreshCw className="w-4 h-4 animate-spin text-indigo-600" />
        <span>Measuring PostgreSQL storage level against 500 MB Free-Plan limit...</span>
      </div>
    );
  }

  if (error && !status) {
    return null;
  }

  if (!status) return null;

  const pct = Math.min(100, Math.max(0, Number(status.usagePercentage || 0)));
  const barColor =
    status.statusLevel === 'Critical'
      ? 'bg-rose-600'
      : status.statusLevel === 'Warning'
        ? 'bg-amber-500'
        : 'bg-emerald-500';
  const badgeStyle =
    status.statusLevel === 'Critical'
      ? 'bg-rose-100 text-rose-800 border-rose-200'
      : status.statusLevel === 'Warning'
        ? 'bg-amber-100 text-amber-800 border-amber-200'
        : 'bg-emerald-100 text-emerald-800 border-emerald-200';

  if (compact) {
    return (
      <div className="bg-white rounded-2xl border border-slate-200 p-4 shadow-sm space-y-2.5">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center space-x-2.5">
            <div className={`p-2 rounded-xl ${status.isSupabase ? 'bg-emerald-50 text-emerald-600' : 'bg-indigo-50 text-indigo-600'}`}>
              <Database className="w-4 h-4" />
            </div>
            <div>
              <div className="flex items-center space-x-2">
                <h3 className="text-sm font-bold text-slate-900">
                  Database Storage Level ({status.limitMb} MB Free-Tier Monitor)
                </h3>
                <span
                  className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${
                    status.isSupabase
                      ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                      : 'bg-slate-100 text-slate-700 border-slate-200'
                  }`}
                >
                  {status.provider}
                </span>
              </div>
              <p className="text-[11px] text-slate-500">
                Using <strong>{status.usedMb.toFixed(2)} MB</strong> of <strong>{status.limitMb} MB</strong> ({pct.toFixed(1)}%) ·{' '}
                <strong>{status.remainingMb.toFixed(2)} MB</strong> free (~{status.estimatedRemainingBills.toLocaleString('en-IN')} more 5-item bills)
              </p>
            </div>
          </div>

          <div className="flex items-center space-x-2">
            <span className={`px-2.5 py-1 rounded-full text-[11px] font-bold border ${badgeStyle}`}>
              {status.statusLevel} ({pct.toFixed(1)}%)
            </span>
            {onOpenDetails && (
              <button
                onClick={onOpenDetails}
                className="px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-bold inline-flex items-center space-x-1 cursor-pointer"
              >
                <span>Storage Details</span>
                <ArrowRight className="w-3.5 h-3.5" />
              </button>
            )}
          </div>
        </div>

        <div className="w-full h-2.5 bg-slate-100 rounded-full overflow-hidden border border-slate-200">
          <div
            className={`h-full ${barColor} transition-all duration-500`}
            style={{ width: `${Math.max(2, pct)}%` }}
          />
        </div>
      </div>
    );
  }

  return (
    <div className="bg-white rounded-2xl border border-slate-200 p-6 shadow-sm space-y-5 mb-6">
      <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-100 pb-4">
        <div className="flex items-start space-x-3">
          <div className={`p-2.5 rounded-xl ${status.isSupabase ? 'bg-emerald-100 text-emerald-700' : 'bg-indigo-100 text-indigo-700'}`}>
            <HardDrive className="w-5 h-5" />
          </div>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h3 className="text-base font-extrabold text-slate-900">
                Database Storage Monitor (500 MB Free-Plan Guard)
              </h3>
              <span
                className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${
                  status.isSupabase
                    ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                    : 'bg-amber-50 text-amber-800 border-amber-200'
                }`}
              >
                {status.provider}
              </span>
              {status.sslEnabled && (
                <span className="inline-flex items-center space-x-1 px-2 py-0.5 rounded-full text-[10px] font-bold bg-indigo-50 text-indigo-700 border border-indigo-200">
                  <ShieldCheck className="w-3 h-3" />
                  <span>SSL Required</span>
                </span>
              )}
            </div>
            <p className="text-xs text-slate-500 mt-0.5 font-mono">
              Host: {status.host} · DB: {status.databaseName} · {status.postgresVersion}
            </p>
          </div>
        </div>

        <div className="flex items-center space-x-2">
          <button
            onClick={loadStorage}
            disabled={loading}
            className="px-3 py-1.5 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-bold inline-flex items-center space-x-1.5 cursor-pointer"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
            <span>Refresh</span>
          </button>
          <button
            onClick={handleOptimize}
            disabled={optimizing}
            className="px-3.5 py-1.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg text-xs font-bold inline-flex items-center space-x-1.5 shadow cursor-pointer disabled:opacity-50"
          >
            <Trash2 className="w-3.5 h-3.5" />
            <span>
              {optimizing
                ? 'Cleaning...'
                : `Prune Stale Tokens (${status.counts.expiredRefreshTokens})`}
            </span>
          </button>
        </div>
      </div>

      {message && (
        <div className="p-3 bg-emerald-50 border border-emerald-200 rounded-xl text-emerald-800 text-xs flex items-center space-x-2 font-semibold">
          <CheckCircle2 className="w-4 h-4 shrink-0 text-emerald-600" />
          <span>{message}</span>
        </div>
      )}

      {error && (
        <div className="p-3 bg-rose-50 border border-rose-200 rounded-xl text-rose-800 text-xs flex items-center space-x-2 font-semibold">
          <AlertTriangle className="w-4 h-4 shrink-0 text-rose-600" />
          <span>{error}</span>
        </div>
      )}

      {/* Main 500 MB Usage Gauge */}
      <div className="bg-slate-50 border border-slate-200 rounded-2xl p-4 space-y-3">
        <div className="flex flex-wrap items-baseline justify-between gap-2">
          <div>
            <span className="text-2xl font-black font-mono text-slate-900">
              {status.usedMb.toFixed(2)} MB
            </span>
            <span className="text-xs font-semibold text-slate-500 ml-1.5">
              used of {status.limitMb.toFixed(0)} MB limit ({pct.toFixed(2)}%)
            </span>
          </div>
          <div className="flex items-center space-x-2">
            <span className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${badgeStyle}`}>
              {status.statusLevel}
            </span>
            <span className="text-xs font-bold text-slate-700">
              {status.remainingMb.toFixed(2)} MB remaining
            </span>
          </div>
        </div>

        <div className="w-full h-3.5 bg-white rounded-full overflow-hidden border border-slate-300">
          <div
            className={`h-full ${barColor} transition-all duration-500`}
            style={{ width: `${Math.max(2, pct)}%` }}
          />
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-slate-600">
          <span>
            Estimated Remaining Capacity:{' '}
            <strong className="text-slate-900">
              ~{status.estimatedRemainingBills.toLocaleString('en-IN')}
            </strong>{' '}
            average 5-item bills (~8 KB/bill indexed)
          </span>
          <span>
            No binary images/PDFs stored in DB (keeps free-tier usage ultra-low)
          </span>
        </div>
      </div>

      {/* Record Counts Grid */}
      <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-6 gap-2.5 text-xs">
        <div className="p-3 bg-slate-50 rounded-xl border border-slate-200">
          <div className="text-[10px] font-bold uppercase text-slate-400">Invoices</div>
          <div className="text-base font-black text-slate-900 mt-0.5">{status.counts.sales}</div>
        </div>
        <div className="p-3 bg-slate-50 rounded-xl border border-slate-200">
          <div className="text-[10px] font-bold uppercase text-slate-400">Returns / Exch</div>
          <div className="text-base font-black text-rose-700 mt-0.5">{status.counts.salesReturns}</div>
        </div>
        <div className="p-3 bg-slate-50 rounded-xl border border-slate-200">
          <div className="text-[10px] font-bold uppercase text-slate-400">Products / SKUs</div>
          <div className="text-base font-black text-slate-900 mt-0.5">
            {status.counts.products} <span className="text-xs font-medium text-slate-500">({status.counts.productVariants})</span>
          </div>
        </div>
        <div className="p-3 bg-slate-50 rounded-xl border border-slate-200">
          <div className="text-[10px] font-bold uppercase text-slate-400">Stock Movements</div>
          <div className="text-base font-black text-indigo-700 mt-0.5">{status.counts.stockTransactions}</div>
        </div>
        <div className="p-3 bg-slate-50 rounded-xl border border-slate-200">
          <div className="text-[10px] font-bold uppercase text-slate-400">Customers</div>
          <div className="text-base font-black text-slate-900 mt-0.5">{status.counts.customers}</div>
        </div>
        <div className="p-3 bg-slate-50 rounded-xl border border-slate-200">
          <div className="text-[10px] font-bold uppercase text-slate-400">Auth Tokens / Logs</div>
          <div className="text-base font-black text-slate-900 mt-0.5">
            {status.counts.refreshTokens}{' '}
            <span className="text-xs font-medium text-slate-500">/ {status.counts.auditLogs}</span>
          </div>
        </div>
      </div>

      {/* Largest Tables Breakdown */}
      {status.topTables.length > 0 && (
        <div className="border border-slate-200 rounded-xl overflow-hidden">
          <div className="bg-slate-100 px-3 py-2 text-[10.5px] font-extrabold uppercase tracking-wider text-slate-700">
            Largest Tables &amp; Indexes (Live PostgreSQL Usage)
          </div>
          <table className="w-full text-left text-xs">
            <thead className="bg-slate-50 text-slate-600 text-[10px] uppercase font-bold border-b border-slate-200">
              <tr>
                <th className="py-2 px-3">Table</th>
                <th className="py-2 px-3 text-right">Rows</th>
                <th className="py-2 px-3 text-right">Data (KB)</th>
                <th className="py-2 px-3 text-right">Indexes (KB)</th>
                <th className="py-2 px-3 text-right">Total (KB)</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {status.topTables.map((t) => (
                <tr key={t.tableName} className="hover:bg-slate-50">
                  <td className="py-1.5 px-3 font-mono font-semibold text-slate-800">{t.tableName}</td>
                  <td className="py-1.5 px-3 text-right font-mono">{t.rowCount.toLocaleString('en-IN')}</td>
                  <td className="py-1.5 px-3 text-right font-mono text-slate-600">{t.dataKb.toFixed(1)}</td>
                  <td className="py-1.5 px-3 text-right font-mono text-slate-600">{t.indexKb.toFixed(1)}</td>
                  <td className="py-1.5 px-3 text-right font-mono font-bold text-slate-900">{t.totalKb.toFixed(1)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};

export default DatabaseStorageCard;

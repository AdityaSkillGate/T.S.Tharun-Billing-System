import React, { useEffect, useState } from 'react';
import api from '../api/client';
import {
  GstinIntegrationDiagnostics,
  GstinVerificationHistoryItem,
  getVerificationBadgeStyle
} from '../utils/gstin';
import {
  ShieldCheck,
  AlertTriangle,
  RefreshCw,
  Save,
  KeyRound,
  Activity,
  Clock,
  CheckCircle2,
  XCircle
} from 'lucide-react';

export const GstinIntegrationDashboardPanel: React.FC = () => {
  const [diagnostics, setDiagnostics] = useState<GstinIntegrationDiagnostics | null>(null);
  const [history, setHistory] = useState<GstinVerificationHistoryItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [lowThreshold, setLowThreshold] = useState<number>(20);
  const [criticalThreshold, setCriticalThreshold] = useState<number>(5);
  const [savingSettings, setSavingSettings] = useState(false);
  const [feedback, setFeedback] = useState<string | null>(null);

  const fetchDiagnostics = async (includeUsageStats = false) => {
    setLoading(true);
    setError(null);
    try {
      const [diagRes, histRes] = await Promise.all([
        api.get('/customers/gstin/credits', { params: { includeUsageStats } }),
        api.get('/customers/gstin/history', { params: { limit: 30 } })
      ]);
      const diag = diagRes.data as GstinIntegrationDiagnostics;
      setDiagnostics(diag);
      setLowThreshold(diag.lowCreditThreshold ?? 20);
      setCriticalThreshold(diag.criticalCreditThreshold ?? 5);
      setHistory(histRes.data || []);
    } catch (err: any) {
      setError(
        err.response?.status === 403
          ? 'Administrator authorization is required to inspect GSTIN API diagnostics.'
          : err.response?.data?.message || 'Unable to load GSTIN integration diagnostics.'
      );
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchDiagnostics(false);
  }, []);

  const handleSaveThresholds = async (e: React.FormEvent) => {
    e.preventDefault();
    setSavingSettings(true);
    setFeedback(null);
    setError(null);
    try {
      const res = await api.put('/customers/gstin/settings', {
        lowCreditThreshold: Number(lowThreshold),
        criticalCreditThreshold: Number(criticalThreshold),
      });
      setDiagnostics(res.data);
      setFeedback('Low-credit alert thresholds updated.');
    } catch (err: any) {
      setError(err.response?.data?.message || 'Failed to update threshold settings.');
    } finally {
      setSavingSettings(false);
    }
  };

  if (loading && !diagnostics) {
    return (
      <div className="bg-white border border-slate-200 rounded-2xl p-8 text-center text-xs text-slate-500">
        Loading GSTINAPI integration diagnostics...
      </div>
    );
  }

  if (error && !diagnostics) {
    return (
      <div className="bg-rose-50 border border-rose-200 text-rose-800 rounded-2xl p-5 text-xs flex items-center space-x-2">
        <XCircle className="w-5 h-5 text-rose-600 shrink-0" />
        <span>{error}</span>
      </div>
    );
  }

  if (!diagnostics) return null;

  return (
    <div className="space-y-6 text-xs">
      {/* Alerts: Out of Credits / Critical / Low Credit */}
      {diagnostics.isOutOfCredits && (
        <div className="p-4 bg-rose-50 border border-rose-300 text-rose-900 rounded-2xl flex items-start space-x-3 shadow-xs">
          <XCircle className="w-5 h-5 text-rose-600 shrink-0 mt-0.5" />
          <div>
            <div className="font-bold text-sm">GSTIN API Credits Exhausted (HTTP 402)</div>
            <p className="text-xs mt-0.5">
              The last verification attempt failed due to insufficient wallet credits on GSTINAPI.in. Recharge your API wallet before verifying more GSTINs.
            </p>
          </div>
        </div>
      )}

      {!diagnostics.isOutOfCredits && diagnostics.isCriticalCreditWarning && (
        <div className="p-4 bg-rose-50 border border-rose-300 text-rose-900 rounded-2xl flex items-start space-x-3">
          <AlertTriangle className="w-5 h-5 text-rose-600 shrink-0 mt-0.5" />
          <div>
            <div className="font-bold text-sm">
              Critical Low Balance Alert ({diagnostics.lastKnownCreditsRemaining} credits remaining)
            </div>
            <p className="text-xs mt-0.5">
              Last reported credit balance is at or below critical threshold ({diagnostics.criticalCreditThreshold} credits). Immediate recharge recommended.
            </p>
          </div>
        </div>
      )}

      {!diagnostics.isOutOfCredits && !diagnostics.isCriticalCreditWarning && diagnostics.isLowCreditWarning && (
        <div className="p-4 bg-amber-50 border border-amber-300 text-amber-900 rounded-2xl flex items-start space-x-3">
          <AlertTriangle className="w-5 h-5 text-amber-600 shrink-0 mt-0.5" />
          <div>
            <div className="font-bold text-sm">
              Low GSTIN API Credit Warning ({diagnostics.lastKnownCreditsRemaining} credits remaining)
            </div>
            <p className="text-xs mt-0.5">
              Last reported balance is at or below threshold ({diagnostics.lowCreditThreshold} credits).
            </p>
          </div>
        </div>
      )}

      {feedback && (
        <div className="p-3 bg-emerald-50 border border-emerald-200 text-emerald-800 rounded-xl flex items-center space-x-2">
          <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
          <span>{feedback}</span>
        </div>
      )}

      {error && (
        <div className="p-3 bg-rose-50 border border-rose-200 text-rose-800 rounded-xl">
          {error}
        </div>
      )}

      {/* Diagnostics KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {/* Configuration & Connection Status */}
        <div className="bg-white border border-slate-200 rounded-2xl p-4 shadow-2xs space-y-2">
          <div className="flex items-center justify-between text-slate-500">
            <span className="font-bold uppercase tracking-wider text-[10px]">Integration Status</span>
            <KeyRound className="w-4 h-4 text-indigo-600" />
          </div>
          <div className="flex items-center space-x-2">
            <span
              className={`px-2.5 py-1 rounded-full text-xs font-bold border ${
                diagnostics.isConfigured
                  ? 'bg-emerald-50 text-emerald-800 border-emerald-200'
                  : 'bg-amber-50 text-amber-800 border-amber-200'
              }`}
            >
              {diagnostics.configurationStatus}
            </span>
          </div>
          <div className="text-[11px] text-slate-600">
            Connection: <strong className="text-slate-900">{diagnostics.connectionStatus}</strong>
          </div>
        </div>

        {/* Last Known Credits */}
        <div className="bg-white border border-slate-200 rounded-2xl p-4 shadow-2xs space-y-1.5">
          <div className="flex items-center justify-between text-slate-500">
            <span className="font-bold uppercase tracking-wider text-[10px]">
              {diagnostics.balanceLabel || 'Last reported balance'}
            </span>
            <ShieldCheck className="w-4 h-4 text-emerald-600" />
          </div>
          <div className="text-2xl font-black font-mono text-slate-900">
            {diagnostics.lastKnownCreditsRemaining !== null && diagnostics.lastKnownCreditsRemaining !== undefined
              ? diagnostics.lastKnownCreditsRemaining
              : '—'}
          </div>
          <div className="text-[10px] text-slate-500">
            {diagnostics.lastCreditsReportedAt
              ? `Updated: ${new Date(diagnostics.lastCreditsReportedAt).toLocaleString('en-IN')}`
              : 'Updated automatically on verified lookups'}
          </div>
        </div>

        {/* Lookups Count */}
        <div className="bg-white border border-slate-200 rounded-2xl p-4 shadow-2xs space-y-1.5">
          <div className="flex items-center justify-between text-slate-500">
            <span className="font-bold uppercase tracking-wider text-[10px]">Lookup Telemetry</span>
            <Activity className="w-4 h-4 text-indigo-600" />
          </div>
          <div className="flex items-baseline space-x-3">
            <div>
              <span className="text-2xl font-black font-mono text-emerald-700">{diagnostics.totalSuccessfulLookups}</span>
              <span className="text-[10px] text-slate-500 ml-1">success</span>
            </div>
            <div>
              <span className="text-lg font-bold font-mono text-rose-600">{diagnostics.totalFailedLookups}</span>
              <span className="text-[10px] text-slate-500 ml-1">failed</span>
            </div>
          </div>
          <div className="text-[10px] text-slate-500 truncate">
            {diagnostics.lastErrorCode
              ? `Last error: ${diagnostics.lastErrorCode}`
              : 'No active API errors'}
          </div>
        </div>

        {/* Last Successful Timestamp */}
        <div className="bg-white border border-slate-200 rounded-2xl p-4 shadow-2xs space-y-1.5">
          <div className="flex items-center justify-between text-slate-500">
            <span className="font-bold uppercase tracking-wider text-[10px]">Last Successful Lookup</span>
            <Clock className="w-4 h-4 text-slate-500" />
          </div>
          <div className="text-sm font-bold text-slate-900">
            {diagnostics.lastSuccessfulLookupAt
              ? new Date(diagnostics.lastSuccessfulLookupAt).toLocaleString('en-IN')
              : 'None recorded yet'}
          </div>
          <div className="pt-1 flex items-center gap-2">
            <button
              type="button"
              onClick={() => fetchDiagnostics(false)}
              className="text-[11px] font-semibold text-indigo-600 hover:underline inline-flex items-center space-x-1 cursor-pointer"
            >
              <RefreshCw className={`w-3 h-3 ${loading ? 'animate-spin' : ''}`} />
              <span>Refresh Diagnostics</span>
            </button>
            {diagnostics.isConfigured && (
              <button
                type="button"
                onClick={() => fetchDiagnostics(true)}
                className="text-[11px] font-semibold text-slate-600 hover:underline cursor-pointer"
                title="Fetch /v1/stats usage counts (does not refresh credit balance)"
              >
                · Stats
              </button>
            )}
          </div>
        </div>
      </div>

      {/* Optional Usage Stats Readout */}
      {diagnostics.usageStats && (
        <div className="bg-slate-50 border border-slate-200 rounded-2xl p-4 flex flex-wrap items-center justify-between gap-3">
          <div>
            <div className="font-bold text-slate-800">Provider Usage Statistics (/v1/stats)</div>
            <div className="text-[11px] text-slate-500">
              {diagnostics.usageStats.note || 'Provider usage statistics do not return live wallet credit balance.'}
            </div>
          </div>
          {diagnostics.usageStats.available && (
            <div className="flex items-center gap-4 font-mono text-xs">
              <span>Calls: <strong>{diagnostics.usageStats.totalCalls ?? '—'}</strong></span>
              <span>Success: <strong className="text-emerald-700">{diagnostics.usageStats.successCalls ?? '—'}</strong></span>
              <span>Credits Used: <strong className="text-indigo-700">{diagnostics.usageStats.creditsUsed ?? '—'}</strong></span>
            </div>
          )}
        </div>
      )}

      {/* Configuration & Security Notice + Threshold Form */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-2xs space-y-3">
          <h3 className="font-bold text-sm text-slate-900">Backend Integration Security &amp; Key Management</h3>
          <p className="text-slate-600 leading-relaxed">
            GSTINAPI (`https://www.gstinapi.in`) authentication is restricted to the ASP.NET Core backend via the environment variable <code className="px-1.5 py-0.5 bg-slate-100 rounded font-mono text-indigo-700">GSTIN_API_KEY</code>. The key is never exposed to React, browser requests, logs, or audit tables.
          </p>
          <ul className="list-disc pl-4 space-y-1 text-slate-600 text-[11px]">
            <li>Maximum 3 retry attempts strictly on HTTP `429` / `502` responses with backoff.</li>
            <li>No credit-consuming health pings; credit balance updates from actual `credits_remaining` lookup headers/responses.</li>
            <li>Short-window response caching avoids duplicate charges on accidental repeated clicks.</li>
          </ul>
        </div>

        <form onSubmit={handleSaveThresholds} className="bg-white border border-slate-200 rounded-2xl p-5 shadow-2xs space-y-4">
          <div>
            <h3 className="font-bold text-sm text-slate-900">Credit Monitoring Thresholds</h3>
            <p className="text-[11px] text-slate-500">
              Configure warning thresholds against the last reported GSTINAPI balance.
            </p>
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block font-bold text-slate-700 mb-1">Low-Credit Warning (&lt;=)</label>
              <input
                type="number"
                min={1}
                max={10000}
                value={lowThreshold}
                onChange={(e) => setLowThreshold(Number(e.target.value))}
                className="w-full px-3 py-2 border border-slate-300 rounded-lg font-mono text-xs"
              />
            </div>
            <div>
              <label className="block font-bold text-slate-700 mb-1">Critical Alert (&lt;=)</label>
              <input
                type="number"
                min={0}
                max={lowThreshold}
                value={criticalThreshold}
                onChange={(e) => setCriticalThreshold(Number(e.target.value))}
                className="w-full px-3 py-2 border border-slate-300 rounded-lg font-mono text-xs"
              />
            </div>
          </div>
          <button
            type="submit"
            disabled={savingSettings}
            className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-2 rounded-xl font-bold shadow-xs cursor-pointer disabled:opacity-50"
          >
            <Save className="w-3.5 h-3.5" />
            <span>{savingSettings ? 'Saving...' : 'Save Credit Thresholds'}</span>
          </button>
        </form>
      </div>

      {/* Recent Company Verification History */}
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-2xs space-y-3">
        <div className="flex items-center justify-between">
          <div>
            <h3 className="font-bold text-sm text-slate-900">Recent Company GSTIN Verification Log</h3>
            <p className="text-[11px] text-slate-500">Scoped by authorized company access</p>
          </div>
        </div>
        {history.length === 0 ? (
          <div className="py-8 text-center text-slate-400">No verification requests recorded yet.</div>
        ) : (
          <div className="overflow-x-auto border border-slate-200 rounded-xl">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 text-slate-500 uppercase text-[10px] border-b border-slate-200">
                <tr>
                  <th className="py-2 px-3">Time</th>
                  <th className="py-2 px-3">Company</th>
                  <th className="py-2 px-3">GSTIN</th>
                  <th className="py-2 px-3">Customer / Legal Name</th>
                  <th className="py-2 px-3">Status</th>
                  <th className="py-2 px-3 text-right">HTTP</th>
                  <th className="py-2 px-3 text-right">Credits Left</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {history.map((item) => {
                  const st = getVerificationBadgeStyle(item.verificationStatus);
                  return (
                    <tr key={item.id} className="hover:bg-slate-50/70">
                      <td className="py-2 px-3 font-mono text-[10px] text-slate-600 whitespace-nowrap">
                        {new Date(item.verifiedAt).toLocaleString('en-IN')}
                      </td>
                      <td className="py-2 px-3 text-slate-800 font-medium">{item.companyName || '—'}</td>
                      <td className="py-2 px-3 font-mono font-bold text-slate-900">{item.gstinQueried}</td>
                      <td className="py-2 px-3 text-slate-700">
                        {item.customerName || item.returnedLegalName || '—'}
                      </td>
                      <td className="py-2 px-3">
                        <span className={`px-2 py-0.5 rounded-full border text-[10px] font-bold ${st.badgeClass}`}>
                          {item.resultStatusLabel}
                        </span>
                      </td>
                      <td className="py-2 px-3 text-right font-mono">{item.apiResponseStatusCode}</td>
                      <td className="py-2 px-3 text-right font-mono font-bold text-indigo-700">
                        {item.creditsRemaining ?? '—'}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
};

export default GstinIntegrationDashboardPanel;

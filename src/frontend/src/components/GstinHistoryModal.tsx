import React, { useEffect, useState } from 'react';
import api from '../api/client';
import {
  GstinVerificationHistoryItem,
  getVerificationBadgeStyle
} from '../utils/gstin';
import { X, ShieldCheck, Loader2, RefreshCw } from 'lucide-react';

interface GstinHistoryModalProps {
  isOpen: boolean;
  onClose: () => void;
  customerId?: string | null;
  customerName?: string | null;
  companyId?: string | null;
}

export const GstinHistoryModal: React.FC<GstinHistoryModalProps> = ({
  isOpen,
  onClose,
  customerId,
  customerName,
  companyId,
}) => {
  const [rows, setRows] = useState<GstinVerificationHistoryItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadHistory = async () => {
    if (!customerId) return;
    setLoading(true);
    setError(null);
    try {
      const params: Record<string, string> = {};
      if (companyId) params.companyId = companyId;
      const res = await api.get(`/customers/${customerId}/gstin/history`, { params });
      setRows(res.data || []);
    } catch (err: any) {
      setError(err.response?.data?.message || 'Unable to load GSTIN verification history.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (isOpen && customerId) {
      loadHistory();
    }
  }, [isOpen, customerId, companyId]);

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 bg-slate-900/65 backdrop-blur-xs flex items-center justify-center p-4 z-50">
      <div className="bg-white rounded-2xl max-w-4xl w-full shadow-2xl border border-slate-200 overflow-hidden flex flex-col max-h-[88vh]">
        <div className="px-6 py-4 bg-slate-900 text-white flex items-center justify-between shrink-0">
          <div className="flex items-center space-x-2.5">
            <ShieldCheck className="w-5 h-5 text-emerald-400" />
            <div>
              <h3 className="text-base font-bold">
                GSTIN Verification History{customerName ? ` · ${customerName}` : ''}
              </h3>
              <p className="text-xs text-slate-300">
                Immutable audit evidence of provider lookups, returned legal identity, and response metadata
              </p>
            </div>
          </div>
          <div className="flex items-center space-x-2">
            <button
              type="button"
              onClick={loadHistory}
              className="p-1.5 text-slate-300 hover:text-white hover:bg-slate-800 rounded-lg transition cursor-pointer"
              title="Refresh history"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
            </button>
            <button
              type="button"
              onClick={onClose}
              className="p-1.5 text-slate-400 hover:text-white hover:bg-slate-800 rounded-lg transition cursor-pointer"
            >
              <X className="w-5 h-5" />
            </button>
          </div>
        </div>

        <div className="p-5 overflow-y-auto flex-1 text-xs space-y-3">
          {error && (
            <div className="p-3 bg-rose-50 border border-rose-200 text-rose-800 rounded-xl">
              {error}
            </div>
          )}

          {loading ? (
            <div className="py-12 text-center text-slate-400 flex flex-col items-center space-y-2">
              <Loader2 className="w-6 h-6 animate-spin text-indigo-600" />
              <span>Loading GSTIN verification audit history...</span>
            </div>
          ) : rows.length === 0 ? (
            <div className="py-12 text-center text-slate-400">
              No GSTIN verification attempts recorded for this customer yet.
            </div>
          ) : (
            <div className="border border-slate-200 rounded-xl overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 text-slate-500 uppercase text-[10px] border-b border-slate-200">
                  <tr>
                    <th className="py-2.5 px-3">Verified At</th>
                    <th className="py-2.5 px-3">Company</th>
                    <th className="py-2.5 px-3">GSTIN Queried</th>
                    <th className="py-2.5 px-3">Status</th>
                    <th className="py-2.5 px-3">Returned Legal / Trade Name</th>
                    <th className="py-2.5 px-3">Returned Address</th>
                    <th className="py-2.5 px-3 text-right">HTTP</th>
                    <th className="py-2.5 px-3 text-right">Credits Left</th>
                    <th className="py-2.5 px-3">Verified By</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {rows.map((h) => {
                    const style = getVerificationBadgeStyle(h.verificationStatus);
                    return (
                      <tr key={h.id} className="hover:bg-slate-50/70">
                        <td className="py-2.5 px-3 whitespace-nowrap text-slate-600 font-mono text-[11px]">
                          {new Date(h.verifiedAt).toLocaleString('en-IN')}
                        </td>
                        <td className="py-2.5 px-3 font-medium text-slate-800">
                          {h.companyName || '—'}
                        </td>
                        <td className="py-2.5 px-3 font-mono font-bold text-slate-900">
                          {h.gstinQueried}
                        </td>
                        <td className="py-2.5 px-3">
                          <span className={`px-2 py-0.5 rounded-full border text-[10px] font-bold whitespace-nowrap ${style.badgeClass}`}>
                            {h.resultStatusLabel || style.label}
                          </span>
                          {h.errorCode && (
                            <div className="text-[10px] text-rose-600 font-mono mt-0.5">{h.errorCode}</div>
                          )}
                        </td>
                        <td className="py-2.5 px-3">
                          <div className="font-semibold text-slate-900">{h.returnedLegalName || '—'}</div>
                          {h.returnedTradeName && h.returnedTradeName !== h.returnedLegalName && (
                            <div className="text-[10px] text-slate-500">Trade: {h.returnedTradeName}</div>
                          )}
                        </td>
                        <td className="py-2.5 px-3 max-w-xs text-slate-600">
                          {h.returnedAddress || h.errorMessage || '—'}
                        </td>
                        <td className="py-2.5 px-3 text-right font-mono text-slate-600">
                          {h.apiResponseStatusCode}
                        </td>
                        <td className="py-2.5 px-3 text-right font-mono font-semibold text-indigo-700">
                          {h.creditsRemaining !== null && h.creditsRemaining !== undefined ? h.creditsRemaining : '—'}
                        </td>
                        <td className="py-2.5 px-3 text-slate-600">
                          {h.performedByUserName || 'Staff'}
                          {h.wasFromCache && (
                            <span className="ml-1 text-[9px] bg-slate-100 text-slate-500 px-1 rounded">cache</span>
                          )}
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
    </div>
  );
};

export default GstinHistoryModal;

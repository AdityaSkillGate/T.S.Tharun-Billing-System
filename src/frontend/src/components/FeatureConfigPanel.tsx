import React, { useState, useEffect, useMemo } from 'react';
import api from '../api/client';
import { useFeatures } from '../context/FeatureConfigContext';
import {
  Check,
  CheckSquare,
  RotateCcw,
  Save,
  Search,
  ShieldCheck,
  Sparkles,
  Square,
  Building2,
} from 'lucide-react';

interface FeatureDefinitionDto {
  key: string;
  category: string;
  label: string;
  description: string;
  defaultEnabled: boolean;
  isSuggested: boolean;
  globalEnabled: boolean;
  effectiveEnabled: boolean;
  hasBranchOverride: boolean;
}

interface BranchOption {
  id: string;
  name: string;
  branchCode?: string;
}

interface FeatureConfigPanelProps {
  tenantId?: string;
  tenantName?: string;
  branches: BranchOption[];
}

export const FeatureConfigPanel: React.FC<FeatureConfigPanelProps> = ({
  tenantId,
  tenantName,
  branches,
}) => {
  const { refreshFeatures } = useFeatures();
  const [selectedBranchId, setSelectedBranchId] = useState<string>(''); // '' = All Branches (Global Default)
  const [features, setFeatures] = useState<FeatureDefinitionDto[]>([]);
  const [draftValues, setDraftValues] = useState<Record<string, boolean | null>>({}); // null = inherit global on branch override
  const [searchTerm, setSearchTerm] = useState('');
  const [onlySuggested, setOnlySuggested] = useState(false);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const isBranchScope = Boolean(selectedBranchId);

  const loadMatrix = async (branchId: string) => {
    setLoading(true);
    setError(null);
    try {
      const params: Record<string, string> = {};
      if (branchId) params.branchId = branchId;
      if (tenantId) params.tenantId = tenantId;
      const res = await api.get('/tenant-configurations/features', { params });
      const items: FeatureDefinitionDto[] = res.data?.features || [];
      setFeatures(items);
      const nextDraft: Record<string, boolean | null> = {};
      items.forEach((f) => {
        if (branchId) {
          nextDraft[f.key] = f.hasBranchOverride ? f.effectiveEnabled : null;
        } else {
          nextDraft[f.key] = f.globalEnabled;
        }
      });
      setDraftValues(nextDraft);
    } catch (err: any) {
      setError(err.response?.data?.message || 'Failed to load feature configuration.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadMatrix(selectedBranchId);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedBranchId, tenantId]);

  const getEffectiveChecked = (f: FeatureDefinitionDto): boolean => {
    const val = draftValues[f.key];
    if (isBranchScope) {
      return val === null || val === undefined ? f.globalEnabled : val;
    }
    return val === undefined ? f.globalEnabled : Boolean(val);
  };

  const handleToggle = (f: FeatureDefinitionDto) => {
    const current = getEffectiveChecked(f);
    setDraftValues((prev) => ({
      ...prev,
      [f.key]: !current,
    }));
  };

  const handleResetBranchOverride = (key: string) => {
    setDraftValues((prev) => ({
      ...prev,
      [key]: null,
    }));
  };

  const handleBulkCategory = (catFeatures: FeatureDefinitionDto[], value: boolean | null) => {
    setDraftValues((prev) => {
      const next = { ...prev };
      catFeatures.forEach((f) => {
        next[f.key] = value;
      });
      return next;
    });
  };

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      const params: Record<string, string> = {};
      if (tenantId) params.tenantId = tenantId;
      await api.put(
        '/tenant-configurations/features',
        {
          branchId: selectedBranchId || null,
          features: features.map((f) => ({
            featureKey: f.key,
            isEnabled: draftValues[f.key] === undefined ? (isBranchScope ? null : f.globalEnabled) : draftValues[f.key],
          })),
        },
        { params }
      );
      await loadMatrix(selectedBranchId);
      await refreshFeatures();
      setMessage(
        isBranchScope
          ? 'Branch-specific feature overrides saved! Changes apply immediately.'
          : 'Global feature configuration saved for all branches! Changes apply immediately.'
      );
      setTimeout(() => setMessage(null), 4000);
    } catch (err: any) {
      setError(err.response?.data?.message || 'Failed to save configuration.');
    } finally {
      setSaving(false);
    }
  };

  const grouped = useMemo(() => {
    const q = searchTerm.trim().toLowerCase();
    const filtered = features.filter((f) => {
      if (onlySuggested && !f.isSuggested) return false;
      if (!q) return true;
      return (
        f.label.toLowerCase().includes(q) ||
        f.description.toLowerCase().includes(q) ||
        f.category.toLowerCase().includes(q) ||
        f.key.toLowerCase().includes(q)
      );
    });

    const map = new Map<string, FeatureDefinitionDto[]>();
    filtered.forEach((f) => {
      const list = map.get(f.category) || [];
      list.push(f);
      map.set(f.category, list);
    });
    return Array.from(map.entries());
  }, [features, searchTerm, onlySuggested]);

  const overrideCount = useMemo(
    () => (isBranchScope ? features.filter((f) => draftValues[f.key] !== null && draftValues[f.key] !== undefined).length : 0),
    [features, draftValues, isBranchScope]
  );

  return (
    <div className="space-y-4">
      {/* Header & Controls */}
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm space-y-4">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-3">
          <div>
            <h2 className="text-base font-bold text-slate-900 flex items-center gap-2">
              <ShieldCheck className="w-5 h-5 text-indigo-600" />
              <span>Centralized Feature &amp; Access Configuration</span>
              {tenantName && (
                <span className="text-xs font-semibold px-2 py-0.5 rounded-full bg-indigo-50 text-indigo-700 border border-indigo-200">
                  {tenantName}
                </span>
              )}
            </h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Enable or disable Add, Edit, Delete, and POS capabilities globally for all branches or customize per branch. All existing features remain enabled by default so live operations never break.
            </p>
          </div>
          <button
            type="button"
            onClick={handleSave}
            disabled={saving || loading}
            className="inline-flex items-center justify-center gap-1.5 px-4 py-2 bg-indigo-600 hover:bg-indigo-700 disabled:opacity-60 text-white rounded-xl text-xs font-bold shadow transition cursor-pointer shrink-0"
          >
            <Save className="w-4 h-4" />
            <span>{saving ? 'Saving...' : 'Save Configuration'}</span>
          </button>
        </div>

        {/* Scope Selector + Search */}
        <div className="grid grid-cols-1 md:grid-cols-12 gap-3 pt-2 border-t border-slate-100">
          <div className="md:col-span-5">
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-1 flex items-center gap-1">
              <Building2 className="w-3.5 h-3.5" />
              <span>Configuration Scope</span>
            </label>
            <select
              value={selectedBranchId}
              onChange={(e) => setSelectedBranchId(e.target.value)}
              className="w-full border border-slate-300 rounded-xl px-3 py-2 text-xs font-semibold bg-white focus:ring-2 focus:ring-indigo-500 outline-none"
            >
              <option value="">All Branches (Global Default)</option>
              {branches.map((b) => (
                <option key={b.id} value={b.id}>
                  Branch Override: {b.branchCode ? `${b.branchCode} — ` : ''}{b.name}
                </option>
              ))}
            </select>
            {isBranchScope && (
              <p className="text-[10px] text-indigo-700 mt-1 font-medium">
                {overrideCount} custom override{overrideCount === 1 ? '' : 's'} active. Unchecked overrides inherit the Global Default.
              </p>
            )}
          </div>

          <div className="md:col-span-4">
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-1">
              Search Permissions
            </label>
            <div className="relative">
              <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5 pointer-events-none" />
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder="Search edit, delete, discount, cost..."
                className="w-full pl-8 pr-3 py-2 border border-slate-300 rounded-xl text-xs bg-white focus:ring-2 focus:ring-indigo-500 outline-none"
              />
            </div>
          </div>

          <div className="md:col-span-3 flex items-end">
            <button
              type="button"
              onClick={() => setOnlySuggested((v) => !v)}
              className={`w-full px-3 py-2 rounded-xl text-xs font-bold border flex items-center justify-center gap-1.5 transition cursor-pointer ${
                onlySuggested
                  ? 'bg-amber-50 border-amber-300 text-amber-800'
                  : 'bg-slate-50 border-slate-200 text-slate-700 hover:bg-slate-100'
              }`}
            >
              <Sparkles className="w-3.5 h-3.5" />
              <span>{onlySuggested ? 'Showing Suggested' : 'Suggested Controls'}</span>
            </button>
          </div>
        </div>

        {message && (
          <div className="p-3 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs font-semibold flex items-center gap-2">
            <Check className="w-4 h-4 text-emerald-600 shrink-0" />
            <span>{message}</span>
          </div>
        )}

        {error && (
          <div className="p-3 rounded-xl bg-rose-50 border border-rose-200 text-rose-700 text-xs font-semibold">
            {error}
          </div>
        )}
      </div>

      {/* Grouped Checkbox Matrix */}
      {loading ? (
        <div className="bg-white border border-slate-200 rounded-2xl p-10 text-center text-xs text-slate-500">
          Loading feature configuration matrix...
        </div>
      ) : grouped.length === 0 ? (
        <div className="bg-white border border-slate-200 rounded-2xl p-10 text-center text-xs text-slate-500">
          No configurable features match your filter.
        </div>
      ) : (
        <div className="space-y-4">
          {grouped.map(([category, items]) => {
            const enabledCount = items.filter((f) => getEffectiveChecked(f)).length;
            return (
              <div key={category} className="bg-white border border-slate-200 rounded-2xl overflow-hidden shadow-sm">
                <div className="px-5 py-3 bg-slate-50 border-b border-slate-200 flex flex-wrap items-center justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <h3 className="text-xs font-extrabold uppercase tracking-wider text-slate-800">{category}</h3>
                    <span className="text-[10px] font-bold px-2 py-0.5 rounded-full bg-indigo-50 text-indigo-700 border border-indigo-200">
                      {enabledCount} / {items.length} Enabled
                    </span>
                  </div>
                  <div className="flex items-center gap-2 text-[11px]">
                    <button
                      type="button"
                      onClick={() => handleBulkCategory(items, true)}
                      className="inline-flex items-center gap-1 px-2 py-1 rounded-lg bg-emerald-50 hover:bg-emerald-100 text-emerald-700 font-semibold border border-emerald-200 cursor-pointer"
                    >
                      <CheckSquare className="w-3 h-3" />
                      <span>Enable All</span>
                    </button>
                    <button
                      type="button"
                      onClick={() => handleBulkCategory(items, false)}
                      className="inline-flex items-center gap-1 px-2 py-1 rounded-lg bg-rose-50 hover:bg-rose-100 text-rose-700 font-semibold border border-rose-200 cursor-pointer"
                    >
                      <Square className="w-3 h-3" />
                      <span>Disable All</span>
                    </button>
                    {isBranchScope && (
                      <button
                        type="button"
                        onClick={() => handleBulkCategory(items, null)}
                        className="inline-flex items-center gap-1 px-2 py-1 rounded-lg bg-white hover:bg-slate-100 text-slate-600 font-semibold border border-slate-200 cursor-pointer"
                      >
                        <RotateCcw className="w-3 h-3" />
                        <span>Inherit All</span>
                      </button>
                    )}
                  </div>
                </div>

                <div className="divide-y divide-slate-100">
                  {items.map((f) => {
                    const checked = getEffectiveChecked(f);
                    const hasDraftOverride = isBranchScope && draftValues[f.key] !== null && draftValues[f.key] !== undefined;
                    return (
                      <label
                        key={f.key}
                        className="px-5 py-3 flex items-start justify-between gap-4 hover:bg-slate-50/80 transition cursor-pointer"
                      >
                        <div className="flex items-start gap-3 min-w-0">
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={() => handleToggle(f)}
                            className="mt-0.5 h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500 cursor-pointer shrink-0"
                          />
                          <div className="min-w-0">
                            <div className="flex flex-wrap items-center gap-1.5">
                              <span className="text-xs font-bold text-slate-900">{f.label}</span>
                              {f.isSuggested && (
                                <span className="inline-flex items-center gap-0.5 px-1.5 py-0.5 rounded bg-amber-50 text-amber-700 border border-amber-200 text-[9px] font-bold uppercase">
                                  <Sparkles className="w-2.5 h-2.5" />
                                  Suggested
                                </span>
                              )}
                              {hasDraftOverride && (
                                <span className="px-1.5 py-0.5 rounded bg-indigo-50 text-indigo-700 border border-indigo-200 text-[9px] font-bold uppercase">
                                  Branch Override
                                </span>
                              )}
                              {isBranchScope && !hasDraftOverride && (
                                <span className="px-1.5 py-0.5 rounded bg-slate-100 text-slate-500 text-[9px] font-semibold">
                                  Global: {f.globalEnabled ? 'On' : 'Off'}
                                </span>
                              )}
                            </div>
                            <p className="text-[11px] text-slate-500 mt-0.5">{f.description}</p>
                            <span className="text-[10px] font-mono text-slate-400">{f.key}</span>
                          </div>
                        </div>

                        <div className="flex items-center gap-2 shrink-0">
                          {hasDraftOverride && (
                            <button
                              type="button"
                              onClick={(e) => {
                                e.preventDefault();
                                handleResetBranchOverride(f.key);
                              }}
                              className="text-[10px] font-semibold text-slate-500 hover:text-indigo-700 underline cursor-pointer"
                            >
                              Reset
                            </button>
                          )}
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-bold border ${
                              checked
                                ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                                : 'bg-slate-100 text-slate-500 border-slate-200'
                            }`}
                          >
                            {checked ? 'Enabled' : 'Disabled'}
                          </span>
                        </div>
                      </label>
                    );
                  })}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
};

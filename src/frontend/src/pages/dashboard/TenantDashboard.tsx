import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import GstinIntegrationDashboardPanel from '../../components/GstinIntegrationDashboardPanel';
import DatabaseStorageCard from '../../components/DatabaseStorageCard';
import { FeatureConfigPanel } from '../../components/FeatureConfigPanel';
import {
  Store,
  Building,
  Building2,
  Plus,
  Laptop2,
  Sliders,
  Receipt,
  Printer,
  Boxes,
  Save,
  Check,
  AlertTriangle,
  Pencil,
  X,
  ShieldCheck
} from 'lucide-react';

interface CompanyDto {
  id: string;
  legalName: string;
  tradeName: string;
  gstin?: string;
  pan?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  pincode?: string;
  phone?: string;
  email?: string;
  currencySymbol: string;
}

interface BranchDto {
  id: string;
  companyId: string;
  branchCode: string;
  name: string;
  isMainBranch: boolean;
  isActive: boolean;
  addressLine1?: string;
  city?: string;
  state?: string;
  stateCode?: string;
  pincode?: string;
  phone?: string;
  email?: string;
  invoicePrefix?: string;
  countersCount: number;
}

interface CounterDto {
  id: string;
  branchId: string;
  branchName: string;
  branchCode?: string;
  companyId?: string;
  companyName?: string;
  counterCode: string;
  name: string;
  counterType: number;
  isActive: boolean;
}

interface ModuleDto {
  moduleCode: string;
  moduleName: string;
  isEnabled: boolean;
}

interface TaxSettingsDto {
  isGstRegistered: boolean;
  gstin?: string;
  legalBusinessName?: string;
  tradeName?: string;
  defaultDocumentMode: string;
  isTaxInclusivePricing: boolean;
  isCompositionScheme: boolean;
  stateCode?: string;
  stateName?: string;
  requireHsnSummary: boolean;
}

interface BrandingDto {
  logoUrl?: string;
  headerTitle: string;
  subHeader?: string;
  addressLine?: string;
  contactInfo?: string;
  gstinLabel?: string;
  footerNote?: string;
  termsAndConditions?: string;
  defaultPrintFormat: string;
  showTaxBreakdownOnReceipt: boolean;
  showBarcodeOnInvoice: boolean;
}

interface InventorySettingsDto {
  allowNegativeStock: boolean;
  defaultLowStockThreshold: number;
  autoGenerateSkuIfEmpty: boolean;
  skuPrefix: string;
  barcodeMandatory: boolean;
  costingMethod: string;
}

export const TenantDashboard: React.FC = () => {
  const { user } = useAuth();
  const isSuperAdmin = Boolean(user?.isSuperAdmin);
  const [activeTab, setActiveTab] = useState<'branches' | 'configure' | 'modules' | 'tax' | 'branding' | 'inventory' | 'integrations'>('branches');
  const [companies, setCompanies] = useState<CompanyDto[]>([]);
  const [branches, setBranches] = useState<BranchDto[]>([]);
  const [counters, setCounters] = useState<CounterDto[]>([]);
  const [modules, setModules] = useState<ModuleDto[]>([]);
  const [taxSettings, setTaxSettings] = useState<TaxSettingsDto>({
    isGstRegistered: true,
    gstin: '',
    defaultDocumentMode: 'GST_INVOICE',
    isTaxInclusivePricing: true,
    isCompositionScheme: false,
    stateCode: '33',
    stateName: 'Tamil Nadu',
    requireHsnSummary: true,
  });
  const [branding, setBranding] = useState<BrandingDto>({
    headerTitle: '',
    defaultPrintFormat: 'THERMAL_80MM',
    showTaxBreakdownOnReceipt: true,
    showBarcodeOnInvoice: true,
    footerNote: 'Thank you for your business! Goods once sold will not be taken back.',
  });
  const [invSettings, setInvSettings] = useState<InventorySettingsDto>({
    allowNegativeStock: false,
    defaultLowStockThreshold: 5,
    autoGenerateSkuIfEmpty: true,
    skuPrefix: 'SKU',
    barcodeMandatory: false,
    costingMethod: 'FIFO',
  });

  const [isLoading, setIsLoading] = useState(true);
  const [saveMessage, setSaveMessage] = useState<string | null>(null);

  // Modals
  const [showAddBranch, setShowAddBranch] = useState(false);
  const [showAddCounter, setShowAddCounter] = useState(false);
  const [editingCompany, setEditingCompany] = useState<CompanyDto | null>(null);
  const [editingBranch, setEditingBranch] = useState<BranchDto | null>(null);

  // New Branch Form
  const [newBranchCompanyId, setNewBranchCompanyId] = useState('');
  const [branchCode, setBranchCode] = useState('');
  const [branchName, setBranchName] = useState('');
  const [branchCity, setBranchCity] = useState('');
  const [branchPhone, setBranchPhone] = useState('');
  const [invoicePrefix, setInvoicePrefix] = useState('');

  // New Counter Form
  const [counterBranchId, setCounterBranchId] = useState('');
  const [counterCode, setCounterCode] = useState('');
  const [counterName, setCounterName] = useState('');

  const loadData = async () => {
    setIsLoading(true);
    try {
      const [compRes, branchRes, countRes, configRes] = await Promise.all([
        api.get('/companies'),
        api.get('/branches'),
        api.get('/counters'),
        api.get('/tenant-configurations'),
      ]);
      setCompanies(compRes.data);
      setBranches(branchRes.data);
      setCounters(countRes.data);
      if (compRes.data?.length > 0) {
        setNewBranchCompanyId(compRes.data[0].id);
      }
      if (branchRes.data?.length > 0) {
        setCounterBranchId(branchRes.data[0].id);
      }

      if (configRes.data) {
        setModules(configRes.data.modules || []);
        if (configRes.data.taxSettings) setTaxSettings(configRes.data.taxSettings);
        if (configRes.data.branding) setBranding(configRes.data.branding);
        if (configRes.data.inventorySettings) setInvSettings(configRes.data.inventorySettings);
      }
    } catch (err) {
      console.error(err);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const showNotification = (msg: string) => {
    setSaveMessage(msg);
    setTimeout(() => setSaveMessage(null), 3000);
  };

  const handleUpdateCompany = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingCompany) return;
    try {
      await api.put(`/companies/${editingCompany.id}`, {
        legalName: editingCompany.legalName,
        tradeName: editingCompany.tradeName,
        gstin: editingCompany.gstin,
        pan: editingCompany.pan,
        addressLine1: editingCompany.addressLine1,
        city: editingCompany.city,
        state: editingCompany.state,
        stateCode: editingCompany.stateCode,
        pincode: editingCompany.pincode,
        phone: editingCompany.phone,
        email: editingCompany.email,
      });
      setEditingCompany(null);
      showNotification('Company identity and GST profile updated successfully.');
      loadData();
    } catch {
      alert('Failed to update company');
    }
  };

  const handleUpdateBranch = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingBranch) return;
    try {
      await api.put(`/branches/${editingBranch.id}`, {
        name: editingBranch.name,
        branchCode: editingBranch.branchCode,
        addressLine1: editingBranch.addressLine1,
        city: editingBranch.city,
        state: editingBranch.state,
        stateCode: editingBranch.stateCode,
        pincode: editingBranch.pincode,
        phone: editingBranch.phone,
        email: editingBranch.email,
        invoicePrefix: editingBranch.invoicePrefix,
        isMainBranch: editingBranch.isMainBranch,
        isActive: editingBranch.isActive,
      });
      setEditingBranch(null);
      showNotification('Branch location and invoice series updated successfully.');
      loadData();
    } catch {
      alert('Failed to update branch');
    }
  };

  const handleToggleModule = async (moduleCode: string, currentStatus: boolean) => {
    try {
      const newStatus = !currentStatus;
      await api.put('/tenant-configurations/modules', {
        moduleCode,
        isEnabled: newStatus,
      });
      setModules((prev) =>
        prev.map((m) => (m.moduleCode === moduleCode ? { ...m, isEnabled: newStatus } : m))
      );
      showNotification(`Module ${moduleCode} updated successfully.`);
    } catch {
      alert('Failed to update module');
    }
  };

  const handleSaveTaxSettings = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await api.put('/tenant-configurations/tax-settings', taxSettings);
      showNotification('Tax and invoicing settings saved successfully.');
    } catch {
      alert('Failed to save tax settings');
    }
  };

  const handleSaveBranding = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await api.put('/tenant-configurations/branding', branding);
      showNotification('Receipt branding & print formats saved.');
    } catch {
      alert('Failed to save branding');
    }
  };

  const handleSaveInventory = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await api.put('/tenant-configurations/inventory-settings', invSettings);
      showNotification('Inventory policies & stock controls updated.');
    } catch {
      alert('Failed to save inventory settings');
    }
  };

  const handleCreateBranch = async (e: React.FormEvent) => {
    e.preventDefault();
    const targetCompId = newBranchCompanyId || (companies.length > 0 ? companies[0].id : '');
    if (!targetCompId) return;
    try {
      await api.post('/branches', {
        companyId: targetCompId,
        branchCode,
        name: branchName,
        city: branchCity,
        phone: branchPhone,
        invoicePrefix,
      });
      setShowAddBranch(false);
      setBranchCode('');
      setBranchName('');
      setBranchCity('');
      setBranchPhone('');
      setInvoicePrefix('');
      loadData();
    } catch {
      alert('Failed to create branch');
    }
  };

  const handleCreateCounter = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await api.post('/counters', {
        branchId: counterBranchId,
        counterCode,
        name: counterName,
        counterType: 1, // RetailPOS
      });
      setShowAddCounter(false);
      setCounterCode('');
      setCounterName('');
      loadData();
    } catch {
      alert('Failed to create counter');
    }
  };

  if (isLoading) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-16 text-center text-slate-500 text-sm">
        <div className="w-8 h-8 border-2 border-indigo-500 border-t-transparent rounded-full animate-spin mx-auto mb-3" />
        Loading organization details and business configuration...
      </div>
    );
  }

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
      {/* Header Banner */}
      <div className="bg-gradient-to-r from-slate-900 via-indigo-950 to-slate-900 rounded-2xl p-6 text-white shadow-lg flex flex-col md:flex-row md:items-center justify-between">
        <div>
          <div className="inline-flex items-center space-x-2 text-xs font-semibold uppercase tracking-wider text-indigo-300 bg-indigo-950/60 px-3 py-1 rounded-full border border-indigo-700/50 mb-2">
            <Store className="w-3.5 h-3.5" />
            <span>Multi-Company ERP · {companies.length || 2} Registered Entities</span>
          </div>
          <h1 className="text-2xl font-bold tracking-tight">Store Operations & Dynamic Settings</h1>
          <p className="text-sm text-slate-300 mt-1">
            Configure branches, counters, business modules, GST/tax rules, and POS receipts.
          </p>
        </div>

        <div className="mt-4 md:mt-0 flex space-x-3">
          <button
            onClick={() => setShowAddBranch(true)}
            className="inline-flex items-center space-x-1.5 bg-indigo-600 hover:bg-indigo-700 text-white px-3.5 py-2 rounded-xl text-xs font-semibold shadow transition"
          >
            <Plus className="w-4 h-4" />
            <span>Add Branch</span>
          </button>
          <button
            onClick={() => setShowAddCounter(true)}
            className="inline-flex items-center space-x-1.5 bg-white/10 hover:bg-white/20 text-white px-3.5 py-2 rounded-xl text-xs font-semibold backdrop-blur border border-white/20 transition"
          >
            <Laptop2 className="w-4 h-4" />
            <span>Add POS Counter</span>
          </button>
        </div>
      </div>

      {/* Save Notification Toast */}
      {saveMessage && (
        <div className="p-3 bg-emerald-50 border border-emerald-200 text-emerald-800 rounded-xl text-xs font-medium flex items-center shadow-sm">
          <Check className="w-4 h-4 mr-2 text-emerald-600" />
          <span>{saveMessage}</span>
        </div>
      )}

      {/* Navigation Tabs */}
      <div className="flex border-b border-slate-200 space-x-8 text-sm">
        <button
          onClick={() => setActiveTab('branches')}
          className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition ${
            activeTab === 'branches'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Building className="w-4 h-4" />
          <span>Branches & Counters</span>
        </button>

        <button
          onClick={() => setActiveTab('configure')}
          className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition cursor-pointer ${
            activeTab === 'configure'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <ShieldCheck className="w-4 h-4" />
          <span>Configure</span>
        </button>

        {isSuperAdmin && (
          <button
            onClick={() => setActiveTab('modules')}
            className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition ${
              activeTab === 'modules'
                ? 'border-indigo-600 text-indigo-600'
                : 'border-transparent text-slate-500 hover:text-slate-800'
            }`}
          >
            <Sliders className="w-4 h-4" />
            <span>Business Modules</span>
          </button>
        )}

        <button
          onClick={() => setActiveTab('tax')}
          className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition ${
            activeTab === 'tax'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Receipt className="w-4 h-4" />
          <span>Tax & Invoicing</span>
        </button>

        <button
          onClick={() => setActiveTab('branding')}
          className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition ${
            activeTab === 'branding'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Printer className="w-4 h-4" />
          <span>Branding & Print</span>
        </button>

        <button
          onClick={() => setActiveTab('inventory')}
          className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition ${
            activeTab === 'inventory'
              ? 'border-indigo-600 text-indigo-600'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          <Boxes className="w-4 h-4" />
          <span>Inventory Policies</span>
        </button>

        {isSuperAdmin && (
          <button
            onClick={() => setActiveTab('integrations')}
            className={`pb-3 font-semibold flex items-center space-x-2 border-b-2 transition ${
              activeTab === 'integrations'
                ? 'border-indigo-600 text-indigo-600'
                : 'border-transparent text-slate-500 hover:text-slate-800'
            }`}
          >
            <ShieldCheck className="w-4 h-4" />
            <span>Integrations &amp; DB Storage</span>
          </button>
        )}
      </div>

      {/* TAB 1: Branches & Counters */}
      {activeTab === 'branches' && (
        <div className="space-y-6">
          <div className="flex items-center justify-between">
            <div>
              <h2 className="text-base font-bold text-slate-900">Registered Business Identities ({companies.length})</h2>
              <p className="text-xs text-slate-500">
                Each business operates under its dedicated GSTIN registration with linked physical branch locations.
              </p>
            </div>
            <button
              onClick={() => setShowAddBranch(true)}
              className="inline-flex items-center space-x-1.5 bg-indigo-600 hover:bg-indigo-700 text-white px-3.5 py-2 rounded-xl text-xs font-semibold shadow transition"
            >
              <Plus className="w-4 h-4" />
              <span>Add Branch</span>
            </button>
          </div>

          {/* Companies Cards */}
          <div className="space-y-6">
            {companies.map((comp) => {
              const compBranches = branches.filter((b) => b.companyId === comp.id);
              return (
                <div key={comp.id} className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-4">
                  {/* Company Header */}
                  <div className="flex flex-col sm:flex-row sm:items-center justify-between pb-4 border-b border-slate-100 gap-3">
                    <div className="flex items-start space-x-3">
                      <div className="p-2.5 bg-indigo-50 text-indigo-700 rounded-xl">
                        <Building2 className="w-5 h-5" />
                      </div>
                      <div>
                        <div className="flex items-center space-x-2">
                          <h3 className="text-base font-extrabold text-slate-900">{comp.tradeName}</h3>
                          <span className="text-[11px] font-mono font-bold text-indigo-700 bg-indigo-50 border border-indigo-200 px-2 py-0.5 rounded-md">
                            GSTIN: {comp.gstin || 'Unregistered'}
                          </span>
                        </div>
                        <div className="text-xs text-slate-500 mt-0.5 font-medium">Legal Name: {comp.legalName}</div>
                      </div>
                    </div>
                    <button
                      onClick={() => setEditingCompany({ ...comp })}
                      className="inline-flex items-center space-x-1 text-xs font-semibold text-indigo-600 hover:text-indigo-800 bg-indigo-50 hover:bg-indigo-100 px-3 py-1.5 rounded-lg transition cursor-pointer"
                    >
                      <Pencil className="w-3.5 h-3.5" />
                      <span>Edit Entity</span>
                    </button>
                  </div>

                  {/* Company Details Grid */}
                  <div className="grid grid-cols-2 md:grid-cols-4 gap-3 text-xs">
                    <div className="p-2.5 bg-slate-50 rounded-xl">
                      <span className="text-slate-400 block mb-0.5 text-[10px] uppercase font-bold">Registered Address</span>
                      <span className="font-medium text-slate-800 truncate block">{comp.addressLine1 || comp.city || '—'}</span>
                    </div>
                    <div className="p-2.5 bg-slate-50 rounded-xl">
                      <span className="text-slate-400 block mb-0.5 text-[10px] uppercase font-bold">State & Code</span>
                      <span className="font-medium text-slate-800">{comp.state || 'Tamil Nadu'} ({comp.stateCode || '33'})</span>
                    </div>
                    <div className="p-2.5 bg-slate-50 rounded-xl">
                      <span className="text-slate-400 block mb-0.5 text-[10px] uppercase font-bold">Official Contact</span>
                      <span className="font-medium text-slate-800">{comp.phone || '97505 07565'}</span>
                    </div>
                    <div className="p-2.5 bg-slate-50 rounded-xl">
                      <span className="text-slate-400 block mb-0.5 text-[10px] uppercase font-bold">Official Email</span>
                      <span className="font-medium text-slate-800 truncate block">{comp.email || '—'}</span>
                    </div>
                  </div>

                  {/* Linked Branches */}
                  <div className="pt-2">
                    <div className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2">
                      Linked Physical Branches ({compBranches.length})
                    </div>
                    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
                      {compBranches.map((b) => (
                        <div
                          key={b.id}
                          className="p-3.5 border border-slate-200 rounded-xl bg-slate-50/60 hover:border-indigo-300 transition flex flex-col justify-between"
                        >
                          <div>
                            <div className="flex items-start justify-between">
                              <div>
                                <div className="font-bold text-slate-900 text-xs flex items-center space-x-1.5">
                                  <span>{b.name}</span>
                                </div>
                                <div className="text-[11px] font-mono text-slate-500 mt-0.5">Code: {b.branchCode}</div>
                              </div>
                              {b.isMainBranch && (
                                <span className="text-[9px] bg-indigo-100 text-indigo-700 font-bold px-1.5 py-0.5 rounded-full uppercase">
                                  HQ
                                </span>
                              )}
                            </div>
                            <div className="text-[11px] text-slate-600 mt-2 line-clamp-2">
                              {b.addressLine1 || b.city || 'Address on file'}
                            </div>
                            <div className="text-[10px] text-slate-400 mt-1">
                              Phone: {b.phone || '—'}
                            </div>
                          </div>
                          <div className="mt-3 pt-2 border-t border-slate-200 flex items-center justify-between text-[11px]">
                            <span className="font-mono text-indigo-700 font-semibold">{b.invoicePrefix || 'Prefix: N/A'}</span>
                            <button
                              onClick={() => setEditingBranch({ ...b })}
                              className="text-indigo-600 hover:text-indigo-800 font-semibold flex items-center space-x-0.5 cursor-pointer"
                            >
                              <Pencil className="w-3 h-3" />
                              <span>Edit</span>
                            </button>
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>
              );
            })}
          </div>

          {/* Billing Stations / Counters Organized by Company & Real Branch */}
          <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-5">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100">
              <div className="flex items-center space-x-2">
                <Laptop2 className="w-5 h-5 text-indigo-600" />
                <h3 className="font-bold text-slate-900 text-sm">
                  Billing Stations & POS Counters ({counters.length})
                </h3>
              </div>
              <button
                onClick={() => setShowAddCounter(true)}
                className="text-xs text-indigo-600 hover:text-indigo-800 font-semibold"
              >
                + Add Counter
              </button>
            </div>

            {companies.map((comp) => {
              const compBranches = branches.filter((b) => b.companyId === comp.id);
              const compCounters = counters.filter(
                (c) => c.companyId === comp.id || compBranches.some((b) => b.id === c.branchId)
              );
              if (compCounters.length === 0) return null;
              return (
                <div key={`ctr-grp-${comp.id}`} className="space-y-2.5">
                  <div className="flex items-center justify-between px-3 py-1.5 rounded-lg bg-slate-100/80 border border-slate-200">
                    <span className="text-xs font-extrabold text-slate-800">{comp.legalName}</span>
                    <span className="text-[11px] font-mono font-bold text-indigo-700">
                      {compCounters.length} Active Counters · {compBranches.length} Branches
                    </span>
                  </div>
                  <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
                    {compCounters.map((c) => {
                      const branch = branches.find((b) => b.id === c.branchId);
                      const branchCode = c.branchCode || branch?.branchCode || '';
                      return (
                        <div
                          key={c.id}
                          className="p-3.5 border border-slate-200 rounded-xl bg-slate-50/50 flex items-center justify-between gap-2"
                        >
                          <div className="min-w-0">
                            <div className="font-semibold text-slate-900 text-xs truncate">{c.name}</div>
                            <div className="flex items-center space-x-2 mt-1">
                              <span className="text-[10px] text-slate-600 font-mono bg-white px-1.5 py-0.5 rounded border border-slate-200">
                                {c.counterCode}
                              </span>
                              {branchCode && (
                                <span className="text-[10px] font-mono font-bold text-indigo-700 bg-indigo-50 px-1.5 py-0.5 rounded border border-indigo-100">
                                  {branchCode}
                                </span>
                              )}
                            </div>
                            <div className="text-[10px] text-slate-500 mt-1 truncate">
                              {c.branchName || branch?.name}
                            </div>
                          </div>
                          <span className="text-[10px] px-2 py-0.5 bg-emerald-50 text-emerald-700 rounded-md font-bold border border-emerald-200 shrink-0">
                            POS Active
                          </span>
                        </div>
                      );
                    })}
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      )}

      {/* TAB 2: Business Feature Modules */}
      {activeTab === 'modules' && (
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-4">
          <div>
            <h2 className="text-base font-bold text-slate-900">Feature Modules & Capabilities</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Enable or disable optional system workflows without changing software code.
            </p>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {modules.map((m) => (
              <div
                key={m.moduleCode}
                className="p-4 border border-slate-200 rounded-xl flex items-center justify-between hover:bg-slate-50/80 transition"
              >
                <div>
                  <div className="font-semibold text-slate-900 text-sm">{m.moduleName}</div>
                  <div className="text-xs text-slate-400 font-mono mt-0.5">{m.moduleCode}</div>
                </div>

                <button
                  type="button"
                  onClick={() => handleToggleModule(m.moduleCode, m.isEnabled)}
                  className={`relative inline-flex h-6 w-11 flex-shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-none ${
                    m.isEnabled ? 'bg-indigo-600' : 'bg-slate-200'
                  }`}
                >
                  <span
                    className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow ring-0 transition duration-200 ease-in-out ${
                      m.isEnabled ? 'translate-x-5' : 'translate-x-0'
                    }`}
                  />
                </button>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* TAB 3: Tax & Invoicing */}
      {activeTab === 'tax' && (
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-5">
          <div>
            <h2 className="text-base font-bold text-slate-900">GST Registration & Invoicing Mode</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Configure Mode A (GST Tax Invoice) or Mode B (Non-GST Cash Memo) according to your legal status.
            </p>
          </div>

          <form onSubmit={handleSaveTaxSettings} className="space-y-4 max-w-2xl text-xs">
            <div className="p-4 bg-slate-50 border border-slate-200 rounded-xl space-y-3">
              <label className="flex items-center space-x-2 font-semibold text-slate-800 cursor-pointer">
                <input
                  type="checkbox"
                  checked={taxSettings.isGstRegistered}
                  onChange={(e) => setTaxSettings({ ...taxSettings, isGstRegistered: e.target.checked })}
                  className="rounded text-indigo-600 focus:ring-indigo-500 h-4 w-4"
                />
                <span>Business is GST Registered</span>
              </label>

              {taxSettings.isGstRegistered && (
                <div className="grid grid-cols-2 gap-3 pt-2">
                  <div>
                    <label className="block font-semibold text-slate-700 mb-1">GSTIN (15 Digits)</label>
                    <input
                      type="text"
                      placeholder="e.g. 33AAAAA0000A1Z5"
                      value={taxSettings.gstin || ''}
                      onChange={(e) => setTaxSettings({ ...taxSettings, gstin: e.target.value.toUpperCase() })}
                      className="w-full border border-slate-300 rounded-lg p-2 font-mono uppercase text-xs"
                    />
                  </div>
                  <div>
                    <label className="block font-semibold text-slate-700 mb-1">State Code</label>
                    <input
                      type="text"
                      placeholder="33"
                      value={taxSettings.stateCode || ''}
                      onChange={(e) => setTaxSettings({ ...taxSettings, stateCode: e.target.value })}
                      className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                    />
                  </div>
                </div>
              )}
            </div>

            <div>
              <label className="block font-semibold text-slate-700 mb-1">Default POS Billing Document Mode</label>
              <select
                value={taxSettings.defaultDocumentMode}
                onChange={(e) => setTaxSettings({ ...taxSettings, defaultDocumentMode: e.target.value })}
                className="w-full border border-slate-300 rounded-lg p-2.5 text-xs bg-white"
              >
                <option value="GST_INVOICE">Mode A: GST Tax Invoice (CGST / SGST / IGST breakdown, HSN)</option>
                <option value="NON_GST_BILL">Mode B: Non-GST Cash Memo / Retail Bill (No GST breakdown)</option>
              </select>
            </div>

            <div className="grid grid-cols-2 gap-4">
              <label className="p-3 border border-slate-200 rounded-xl flex items-center space-x-2 cursor-pointer hover:bg-slate-50">
                <input
                  type="checkbox"
                  checked={taxSettings.isTaxInclusivePricing}
                  onChange={(e) => setTaxSettings({ ...taxSettings, isTaxInclusivePricing: e.target.checked })}
                  className="rounded text-indigo-600 h-4 w-4"
                />
                <span>Tax-Inclusive MRP Pricing</span>
              </label>

              <label className="p-3 border border-slate-200 rounded-xl flex items-center space-x-2 cursor-pointer hover:bg-slate-50">
                <input
                  type="checkbox"
                  checked={taxSettings.requireHsnSummary}
                  onChange={(e) => setTaxSettings({ ...taxSettings, requireHsnSummary: e.target.checked })}
                  className="rounded text-indigo-600 h-4 w-4"
                />
                <span>Print HSN / SAC Summary</span>
              </label>
            </div>

            <div className="pt-3">
              <button
                type="submit"
                className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-2 rounded-xl font-semibold shadow"
              >
                <Save className="w-4 h-4" />
                <span>Save Tax Settings</span>
              </button>
            </div>
          </form>
        </div>
      )}

      {/* TAB 4: Branding & Print */}
      {activeTab === 'branding' && (
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-5">
          <div>
            <h2 className="text-base font-bold text-slate-900">Receipt Branding & Printer Format</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Customize the thermal receipt slip and formal A4 invoices handed to clients.
            </p>
          </div>

          <form onSubmit={handleSaveBranding} className="space-y-4 max-w-2xl text-xs">
            <div>
              <label className="block font-semibold text-slate-700 mb-1">Receipt Header Store Title</label>
              <input
                type="text"
                placeholder="TS Tharun Paints"
                value={branding.headerTitle}
                onChange={(e) => setBranding({ ...branding, headerTitle: e.target.value })}
                className="w-full border border-slate-300 rounded-lg p-2 text-xs"
              />
            </div>

            <div>
              <label className="block font-semibold text-slate-700 mb-1">Sub-Header / Tagline</label>
              <input
                type="text"
                placeholder="Asian Paints Authorised Dealer & Colour Studio"
                value={branding.subHeader || ''}
                onChange={(e) => setBranding({ ...branding, subHeader: e.target.value })}
                className="w-full border border-slate-300 rounded-lg p-2 text-xs"
              />
            </div>

            <div>
              <label className="block font-semibold text-slate-700 mb-1">Default Printing Layout</label>
              <select
                value={branding.defaultPrintFormat}
                onChange={(e) => setBranding({ ...branding, defaultPrintFormat: e.target.value })}
                className="w-full border border-slate-300 rounded-lg p-2.5 text-xs bg-white"
              >
                <option value="THERMAL_80MM">80mm Thermal Receipt (Standard Fast POS Roll)</option>
                <option value="A4_INVOICE">A4 Laser / Inkjet Formal Tax Invoice</option>
                <option value="A5_LANDSCAPE">A5 Compact Invoice Slip</option>
              </select>
            </div>

            <div>
              <label className="block font-semibold text-slate-700 mb-1">Receipt Footer Note</label>
              <textarea
                rows={2}
                value={branding.footerNote || ''}
                onChange={(e) => setBranding({ ...branding, footerNote: e.target.value })}
                className="w-full border border-slate-300 rounded-lg p-2 text-xs"
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <label className="p-3 border border-slate-200 rounded-xl flex items-center space-x-2 cursor-pointer hover:bg-slate-50">
                <input
                  type="checkbox"
                  checked={branding.showTaxBreakdownOnReceipt}
                  onChange={(e) => setBranding({ ...branding, showTaxBreakdownOnReceipt: e.target.checked })}
                  className="rounded text-indigo-600 h-4 w-4"
                />
                <span>Print CGST & SGST Breakdown</span>
              </label>

              <label className="p-3 border border-slate-200 rounded-xl flex items-center space-x-2 cursor-pointer hover:bg-slate-50">
                <input
                  type="checkbox"
                  checked={branding.showBarcodeOnInvoice}
                  onChange={(e) => setBranding({ ...branding, showBarcodeOnInvoice: e.target.checked })}
                  className="rounded text-indigo-600 h-4 w-4"
                />
                <span>Print Barcode on Bill</span>
              </label>
            </div>

            <div className="pt-3">
              <button
                type="submit"
                className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-2 rounded-xl font-semibold shadow"
              >
                <Save className="w-4 h-4" />
                <span>Save Branding & Print Settings</span>
              </button>
            </div>
          </form>
        </div>
      )}

      {/* TAB 5: Inventory Policies */}
      {activeTab === 'inventory' && (
        <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-5">
          <div>
            <h2 className="text-base font-bold text-slate-900">Inventory Engine Rules</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Control stock policies, negative overselling prevention, and SKU automation.
            </p>
          </div>

          <form onSubmit={handleSaveInventory} className="space-y-4 max-w-2xl text-xs">
            <div className="p-4 bg-amber-50 border border-amber-200 rounded-xl flex items-start space-x-3 text-amber-800">
              <AlertTriangle className="w-5 h-5 flex-shrink-0 text-amber-600 mt-0.5" />
              <div>
                <span className="font-semibold block mb-0.5">Unified Inventory Engine</span>
                <span>
                  Both GST Tax Invoices and Non-GST Retail Bills decrement the same unified stock ledger.
                </span>
              </div>
            </div>

            <div className="p-4 border border-slate-200 rounded-xl space-y-3">
              <label className="flex items-center space-x-2 font-semibold text-slate-800 cursor-pointer">
                <input
                  type="checkbox"
                  checked={invSettings.allowNegativeStock}
                  onChange={(e) => setInvSettings({ ...invSettings, allowNegativeStock: e.target.checked })}
                  className="rounded text-indigo-600 h-4 w-4"
                />
                <span>Allow Negative Stock Sales (Overselling)</span>
              </label>
              <p className="text-slate-500 text-[11px] pl-6">
                When unchecked, the POS cashier screen prevents completing sales if branch stock is insufficient.
              </p>
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Low Stock Warning Threshold</label>
                <input
                  type="number"
                  min="0"
                  step="0.5"
                  value={invSettings.defaultLowStockThreshold}
                  onChange={(e) => setInvSettings({ ...invSettings, defaultLowStockThreshold: parseFloat(e.target.value) || 0 })}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">SKU Auto-Generation Prefix</label>
                <input
                  type="text"
                  value={invSettings.skuPrefix}
                  onChange={(e) => setInvSettings({ ...invSettings, skuPrefix: e.target.value.toUpperCase() })}
                  className="w-full border border-slate-300 rounded-lg p-2 font-mono uppercase text-xs"
                />
              </div>
            </div>

            <div className="p-4 border border-slate-200 rounded-xl space-y-2">
              <label className="flex items-center space-x-2 font-semibold text-slate-800 cursor-pointer">
                <input
                  type="checkbox"
                  checked={invSettings.barcodeMandatory}
                  onChange={(e) => setInvSettings({ ...invSettings, barcodeMandatory: e.target.checked })}
                  className="rounded text-indigo-600 h-4 w-4"
                />
                <span>Enforce Barcodes on All Product Variants</span>
              </label>
              <p className="text-slate-500 text-[11px] pl-6">
                Typically enabled for Supermarkets; disabled for Paint, Hardware, and Electrical shops.
              </p>
            </div>

            <div className="pt-3">
              <button
                type="submit"
                className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-2 rounded-xl font-semibold shadow"
              >
                <Save className="w-4 h-4" />
                <span>Save Inventory Policies</span>
              </button>
            </div>
          </form>
        </div>
      )}

      {/* TAB: Centralized Feature & Access Configuration (Admin & Super Admin) */}
      {activeTab === 'configure' && (
        <FeatureConfigPanel branches={branches} />
      )}

      {/* TAB 6: Integrations & Database Storage (Developer Super Admin only) */}
      {isSuperAdmin && activeTab === 'integrations' && (
        <div className="space-y-6">
          <DatabaseStorageCard />
          <GstinIntegrationDashboardPanel />
        </div>
      )}

      {/* Add Branch Modal */}
      {showAddBranch && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl border border-slate-100">
            <h3 className="text-base font-bold text-slate-900 mb-1">Add Branch Location</h3>
            <p className="text-xs text-slate-500 mb-4">Each branch tracks its own independent inventory and billing sequence.</p>

            <form onSubmit={handleCreateBranch} className="space-y-3 text-xs">
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Select Company Entity</label>
                <select
                  value={newBranchCompanyId}
                  onChange={(e) => setNewBranchCompanyId(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                >
                  {companies.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.tradeName} ({c.gstin || 'No GSTIN'})
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Branch Code</label>
                <input
                  type="text"
                  required
                  placeholder="e.g. TSTP-NEW"
                  value={branchCode}
                  onChange={(e) => setBranchCode(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs uppercase"
                />
              </div>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Branch Name</label>
                <input
                  type="text"
                  required
                  placeholder="e.g. Sankarankovil Bus Stand Outlet"
                  value={branchName}
                  onChange={(e) => setBranchName(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">City</label>
                  <input
                    type="text"
                    placeholder="Sankarankovil"
                    value={branchCity}
                    onChange={(e) => setBranchCity(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Invoice Prefix</label>
                  <input
                    type="text"
                    placeholder="TSTP-NEW"
                    value={invoicePrefix}
                    onChange={(e) => setInvoicePrefix(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs uppercase"
                  />
                </div>
              </div>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Phone</label>
                <input
                  type="text"
                  value={branchPhone}
                  onChange={(e) => setBranchPhone(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-4">
                <button
                  type="button"
                  onClick={() => setShowAddBranch(false)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-medium cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-medium shadow cursor-pointer"
                >
                  Save Branch
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Edit Company Modal */}
      {editingCompany && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-lg w-full p-6 shadow-2xl border border-slate-100 max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
              <h3 className="text-base font-bold text-slate-900">Edit Company Identity ({editingCompany.tradeName})</h3>
              <button onClick={() => setEditingCompany(null)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleUpdateCompany} className="space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Trade Name</label>
                  <input
                    type="text"
                    required
                    value={editingCompany.tradeName}
                    onChange={(e) => setEditingCompany({ ...editingCompany, tradeName: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Legal Name</label>
                  <input
                    type="text"
                    required
                    value={editingCompany.legalName}
                    onChange={(e) => setEditingCompany({ ...editingCompany, legalName: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">GSTIN Registration</label>
                  <input
                    type="text"
                    required
                    value={editingCompany.gstin || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, gstin: e.target.value.toUpperCase() })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono uppercase"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">PAN Number</label>
                  <input
                    type="text"
                    value={editingCompany.pan || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, pan: e.target.value.toUpperCase() })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono uppercase"
                  />
                </div>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">Registered Address Line 1</label>
                <input
                  type="text"
                  value={editingCompany.addressLine1 || ''}
                  onChange={(e) => setEditingCompany({ ...editingCompany, addressLine1: e.target.value })}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">City</label>
                  <input
                    type="text"
                    value={editingCompany.city || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, city: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">State</label>
                  <input
                    type="text"
                    value={editingCompany.state || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, state: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">State Code</label>
                  <input
                    type="text"
                    value={editingCompany.stateCode || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, stateCode: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Phone</label>
                  <input
                    type="text"
                    value={editingCompany.phone || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, phone: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Email</label>
                  <input
                    type="email"
                    value={editingCompany.email || ''}
                    onChange={(e) => setEditingCompany({ ...editingCompany, email: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
              </div>

              <div className="flex justify-end space-x-2 pt-4 border-t border-slate-100">
                <button
                  type="button"
                  onClick={() => setEditingCompany(null)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-medium cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-medium shadow cursor-pointer"
                >
                  Save Entity Details
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Edit Branch Modal */}
      {editingBranch && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-lg w-full p-6 shadow-2xl border border-slate-100 max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
              <h3 className="text-base font-bold text-slate-900">Edit Branch ({editingBranch.name})</h3>
              <button onClick={() => setEditingBranch(null)} className="text-slate-400 hover:text-slate-600">
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleUpdateBranch} className="space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Branch Name</label>
                  <input
                    type="text"
                    required
                    value={editingBranch.name}
                    onChange={(e) => setEditingBranch({ ...editingBranch, name: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Branch Code</label>
                  <input
                    type="text"
                    required
                    value={editingBranch.branchCode}
                    onChange={(e) => setEditingBranch({ ...editingBranch, branchCode: e.target.value.toUpperCase() })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono uppercase"
                  />
                </div>
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">Invoice Prefix (Series)</label>
                <input
                  type="text"
                  required
                  value={editingBranch.invoicePrefix || ''}
                  onChange={(e) => setEditingBranch({ ...editingBranch, invoicePrefix: e.target.value.toUpperCase() })}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono uppercase"
                />
              </div>

              <div>
                <label className="block font-semibold text-slate-700 mb-1">Physical Address</label>
                <input
                  type="text"
                  value={editingBranch.addressLine1 || ''}
                  onChange={(e) => setEditingBranch({ ...editingBranch, addressLine1: e.target.value })}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">City</label>
                  <input
                    type="text"
                    value={editingBranch.city || ''}
                    onChange={(e) => setEditingBranch({ ...editingBranch, city: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">State</label>
                  <input
                    type="text"
                    value={editingBranch.state || ''}
                    onChange={(e) => setEditingBranch({ ...editingBranch, state: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">State Code</label>
                  <input
                    type="text"
                    value={editingBranch.stateCode || ''}
                    onChange={(e) => setEditingBranch({ ...editingBranch, stateCode: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Phone</label>
                  <input
                    type="text"
                    value={editingBranch.phone || ''}
                    onChange={(e) => setEditingBranch({ ...editingBranch, phone: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Email</label>
                  <input
                    type="email"
                    value={editingBranch.email || ''}
                    onChange={(e) => setEditingBranch({ ...editingBranch, email: e.target.value })}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
              </div>

              <div className="flex items-center space-x-6 pt-2">
                <label className="flex items-center space-x-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={editingBranch.isMainBranch}
                    onChange={(e) => setEditingBranch({ ...editingBranch, isMainBranch: e.target.checked })}
                    className="rounded text-indigo-600 focus:ring-indigo-500"
                  />
                  <span className="text-xs font-semibold text-slate-700">Headquarters / Main Branch</span>
                </label>
                <label className="flex items-center space-x-2 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={editingBranch.isActive}
                    onChange={(e) => setEditingBranch({ ...editingBranch, isActive: e.target.checked })}
                    className="rounded text-indigo-600 focus:ring-indigo-500"
                  />
                  <span className="text-xs font-semibold text-slate-700">Active</span>
                </label>
              </div>

              <div className="flex justify-end space-x-2 pt-4 border-t border-slate-100">
                <button
                  type="button"
                  onClick={() => setEditingBranch(null)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-medium cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-medium shadow cursor-pointer"
                >
                  Save Branch Changes
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Add Counter Modal */}
      {showAddCounter && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl border border-slate-100">
            <h3 className="text-base font-bold text-slate-900 mb-1">Add POS Billing Counter</h3>
            <p className="text-xs text-slate-500 mb-4">Counters belong to a specific branch and share branch inventory.</p>

            <form onSubmit={handleCreateCounter} className="space-y-3 text-xs">
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Select Branch</label>
                <select
                  value={counterBranchId}
                  onChange={(e) => setCounterBranchId(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                >
                  {branches.map((b) => (
                    <option key={b.id} value={b.id}>
                      {b.name} ({b.branchCode})
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Counter Station Code</label>
                <input
                  type="text"
                  required
                  placeholder="e.g. CTR-03"
                  value={counterCode}
                  onChange={(e) => setCounterCode(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs uppercase"
                />
              </div>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Counter Name</label>
                <input
                  type="text"
                  required
                  placeholder="e.g. Fast Track Counter 3"
                  value={counterName}
                  onChange={(e) => setCounterName(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div className="flex justify-end space-x-2 pt-4">
                <button
                  type="button"
                  onClick={() => setShowAddCounter(false)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-medium cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-medium shadow cursor-pointer"
                >
                  Save Counter
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

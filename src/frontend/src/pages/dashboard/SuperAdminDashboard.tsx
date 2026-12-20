import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import { Plus, Shield, CheckCircle, RefreshCw, SlidersHorizontal, X } from 'lucide-react';
import { FeatureConfigPanel } from '../../components/FeatureConfigPanel';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';

interface TenantItem {
  id: string;
  name: string;
  code: string;
  slug: string;
  profileType: number;
  isActive: boolean;
  contactEmail: string;
  contactPhone: string;
  createdAt: string;
  branchesCount: number;
}

export const SuperAdminDashboard: React.FC = () => {
  const [tenants, setTenants] = useState<TenantItem[]>([]);
  const tenantsTable = useTableSort(tenants);
  const [isLoading, setIsLoading] = useState(true);
  const [showCreateModal, setShowCreateModal] = useState(false);

  // Form states
  const [name, setName] = useState('');
  const [code, setCode] = useState('');
  const [profileType, setProfileType] = useState('1'); // 1 = PaintRetail
  const [contactEmail, setContactEmail] = useState('');
  const [contactPhone, setContactPhone] = useState('');
  const [adminUsername, setAdminUsername] = useState('');
  const [adminEmail, setAdminEmail] = useState('');
  const [adminPassword, setAdminPassword] = useState('Password@123');
  const [adminFullName, setAdminFullName] = useState('');
  const [createError, setCreateError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [configTenant, setConfigTenant] = useState<TenantItem | null>(null);
  const [configBranches, setConfigBranches] = useState<{ id: string; name: string; branchCode?: string }[]>([]);

  const handleOpenTenantConfig = async (tenant: TenantItem) => {
    setConfigTenant(tenant);
    try {
      const res = await api.get('/branches', { params: { tenantId: tenant.id } });
      setConfigBranches(res.data || []);
    } catch {
      setConfigBranches([]);
    }
  };

  const fetchTenants = async () => {
    setIsLoading(true);
    try {
      const res = await api.get('/tenants');
      setTenants(res.data);
    } catch (err) {
      console.error(err);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    fetchTenants();
  }, []);

  const handleCreateTenant = async (e: React.FormEvent) => {
    e.preventDefault();
    setCreateError(null);
    setIsSubmitting(true);
    try {
      await api.post('/tenants', {
        name,
        code,
        profileType: parseInt(profileType),
        contactEmail,
        contactPhone,
        adminUsername,
        adminEmail,
        adminPassword,
        adminFullName,
      });
      setShowCreateModal(false);
      setName('');
      setCode('');
      setContactEmail('');
      setContactPhone('');
      setAdminUsername('');
      setAdminEmail('');
      setAdminFullName('');
      fetchTenants();
    } catch (err: any) {
      setCreateError(err.response?.data?.message || 'Failed to create tenant');
    } finally {
      setIsSubmitting(false);
    }
  };

  const getProfileName = (type: number) => {
    switch (type) {
      case 1: return 'Paint Retail';
      case 2: return 'Electrical Retail';
      case 3: return 'Plumbing Retail';
      case 4: return 'Hardware Retail';
      case 5: return 'Supermarket';
      case 6: return 'Electronics Retail';
      default: return 'General Retail';
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Top Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between pb-6 border-b border-slate-200 mb-8">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 flex items-center space-x-2">
            <Shield className="w-6 h-6 text-indigo-600" />
            <span>Platform Super Admin</span>
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            Global multi-tenant onboarding, business profile provisioning and tenant isolation control.
          </p>
        </div>
        <div className="mt-4 md:mt-0 flex space-x-3">
          <button
            onClick={fetchTenants}
            className="p-2 border border-slate-300 rounded-lg hover:bg-slate-50 text-slate-700"
            title="Refresh list"
          >
            <RefreshCw className="w-4 h-4" />
          </button>
          <button
            onClick={() => setShowCreateModal(true)}
            className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-2 rounded-lg font-medium text-sm shadow transition"
          >
            <Plus className="w-4 h-4" />
            <span>Onboard New Client</span>
          </button>
        </div>
      </div>

      {/* Tenants Table */}
      <div className="bg-white border border-slate-200 rounded-xl shadow-sm overflow-hidden">
        <div className="p-4 border-b border-slate-200 bg-slate-50/50 flex justify-between items-center">
          <h2 className="font-semibold text-slate-800 text-sm">Provisioned Business Tenants ({tenants.length})</h2>
          <span className="text-xs text-slate-500">PostgreSQL Shared Database + Tenant Isolation</span>
        </div>

        {isLoading ? (
          <div className="p-8 text-center text-slate-500 text-sm">Loading tenants from database...</div>
        ) : (
          <div className="overflow-x-auto">
            <TableToolbar
              sort={tenantsTable.sort}
              filterText={tenantsTable.filterText}
              onFilterTextChange={tenantsTable.setFilterText}
              placeholder="Quick filter tenants..."
              totalCount={tenants.length}
              filteredCount={tenantsTable.processedRows.length}
              onClear={tenantsTable.clearSortAndFilter}
            />
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 text-slate-500 text-[11px] uppercase tracking-wider border-b border-slate-200">
                <tr>
                  <SortableTh label="Business Name & Code" sortKey="name" sort={tenantsTable.sort} onSort={tenantsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Industry Profile" sortKey="profileType" sort={tenantsTable.sort} onSort={tenantsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Branches" sortKey="branchesCount" sort={tenantsTable.sort} onSort={tenantsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Contact" sortKey="contactEmail" sort={tenantsTable.sort} onSort={tenantsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Status" sortKey="isActive" sort={tenantsTable.sort} onSort={tenantsTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Onboarded At" sortKey="createdAt" sort={tenantsTable.sort} onSort={tenantsTable.toggleSort} className="py-3 px-4" />
                  <th className="py-3 px-4 text-right">Configure</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {tenantsTable.processedRows.map((t) => (
                  <tr key={t.id} className="hover:bg-slate-50/80 transition">
                    <td className="py-3.5 px-4">
                      <div className="font-semibold text-slate-900">{t.name}</div>
                      <div className="text-xs text-slate-500 font-mono">Code: {t.code}</div>
                    </td>
                    <td className="py-3.5 px-4">
                      <span className="inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-indigo-50 text-indigo-700 border border-indigo-200">
                        {getProfileName(t.profileType)}
                      </span>
                    </td>
                    <td className="py-3.5 px-4 font-medium text-slate-700">
                      {t.branchesCount} Active {t.branchesCount === 1 ? 'Branch' : 'Branches'}
                    </td>
                    <td className="py-3.5 px-4 text-xs text-slate-600">
                      <div>{t.contactEmail || 'N/A'}</div>
                      <div className="text-slate-400">{t.contactPhone}</div>
                    </td>
                    <td className="py-3.5 px-4">
                      {t.isActive ? (
                        <span className="inline-flex items-center text-xs text-emerald-700 font-medium bg-emerald-50 px-2 py-0.5 rounded-md border border-emerald-200">
                          <CheckCircle className="w-3 h-3 mr-1 text-emerald-600" />
                          Active
                        </span>
                      ) : (
                        <span className="text-xs text-red-600 bg-red-50 px-2 py-0.5 rounded-md border border-red-200">
                          Suspended
                        </span>
                      )}
                    </td>
                    <td className="py-3.5 px-4 text-xs text-slate-500">
                      {new Date(t.createdAt).toLocaleDateString()}
                    </td>
                    <td className="py-3.5 px-4 text-right">
                      <button
                        type="button"
                        onClick={() => handleOpenTenantConfig(t)}
                        className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 text-xs font-bold transition cursor-pointer"
                      >
                        <SlidersHorizontal className="w-3.5 h-3.5" />
                        <span>Configure</span>
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Onboard Client Modal */}
      {showCreateModal && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-lg w-full p-6 shadow-2xl border border-slate-100 max-h-[90vh] overflow-y-auto">
            <h3 className="text-lg font-bold text-slate-900 mb-1">Onboard New Retail Client</h3>
            <p className="text-xs text-slate-500 mb-4">
              Instantly provisions a tenant record, company details, default branch, counter, and administrative owner.
            </p>

            {createError && (
              <div className="mb-4 p-3 bg-red-50 text-red-700 text-xs rounded-lg border border-red-200">
                {createError}
              </div>
            )}

            <form onSubmit={handleCreateTenant} className="space-y-3 text-xs">
              <div>
                <label className="block font-semibold text-slate-700 mb-1">Business Name</label>
                <input
                  type="text"
                  required
                  placeholder="e.g. Apex Hardware & Electricals"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Tenant Code</label>
                  <input
                    type="text"
                    required
                    placeholder="e.g. APEX"
                    value={code}
                    onChange={(e) => setCode(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs uppercase"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Business Profile</label>
                  <select
                    value={profileType}
                    onChange={(e) => setProfileType(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  >
                    <option value="1">Paint Retail</option>
                    <option value="2">Electrical Retail</option>
                    <option value="3">Plumbing Retail</option>
                    <option value="4">Hardware Retail</option>
                    <option value="5">Supermarket</option>
                    <option value="6">Electronics Retail</option>
                    <option value="7">General Retail</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Contact Email</label>
                  <input
                    type="email"
                    value={contactEmail}
                    onChange={(e) => setContactEmail(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Contact Phone</label>
                  <input
                    type="text"
                    value={contactPhone}
                    onChange={(e) => setContactPhone(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
              </div>

              <div className="pt-2 border-t border-slate-200">
                <span className="font-semibold text-slate-800">Initial Tenant Owner Account</span>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Admin Full Name</label>
                  <input
                    type="text"
                    required
                    placeholder="Owner Name"
                    value={adminFullName}
                    onChange={(e) => setAdminFullName(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Admin Username</label>
                  <input
                    type="text"
                    required
                    placeholder="username"
                    value={adminUsername}
                    onChange={(e) => setAdminUsername(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Admin Email</label>
                  <input
                    type="email"
                    required
                    value={adminEmail}
                    onChange={(e) => setAdminEmail(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Initial Password</label>
                  <input
                    type="password"
                    required
                    value={adminPassword}
                    onChange={(e) => setAdminPassword(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
              </div>

              <div className="flex justify-end space-x-2 pt-4">
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-medium"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isSubmitting}
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-medium shadow"
                >
                  {isSubmitting ? 'Onboarding...' : 'Confirm & Onboard'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
      {/* Centralized Tenant Feature Configuration Modal */}
      {configTenant && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-slate-50 rounded-2xl max-w-5xl w-full p-5 shadow-2xl border border-slate-200 max-h-[92vh] overflow-y-auto space-y-4">
            <div className="flex items-center justify-between pb-3 border-b border-slate-200">
              <div className="flex items-center gap-2">
                <SlidersHorizontal className="w-5 h-5 text-indigo-600" />
                <h3 className="text-base font-bold text-slate-900">
                  Configure Features: {configTenant.name}
                </h3>
              </div>
              <button
                type="button"
                onClick={() => setConfigTenant(null)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-200 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>
            <FeatureConfigPanel
              tenantId={configTenant.id}
              tenantName={configTenant.name}
              branches={configBranches}
            />
          </div>
        </div>
      )}
    </div>
  );
};

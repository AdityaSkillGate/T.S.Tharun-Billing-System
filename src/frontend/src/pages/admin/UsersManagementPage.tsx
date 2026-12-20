import React, { useEffect, useMemo, useState } from 'react';
import api from '../../api/client';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  Users,
  Plus,
  Pencil,
  KeyRound,
  Trash2,
  ShieldCheck,
  Search,
  MapPin,
  CheckCircle2,
  XCircle,
  X,
  Save,
  Building2
} from 'lucide-react';

interface BranchOption {
  branchId: string;
  branchName: string;
  branchCode: string;
  companyId?: string;
  companyName?: string;
  companyGstin?: string;
  isDefault: boolean;
}

interface RoleOption {
  id: string;
  name: string;
  description?: string;
}

interface UserAccount {
  id: string;
  tenantId?: string;
  username: string;
  email: string;
  fullName: string;
  phone?: string;
  isSuperAdmin: boolean;
  isActive: boolean;
  lastLoginAt?: string;
  createdAt: string;
  roleId?: string;
  roleName: string;
  branches: BranchOption[];
}

export const UsersManagementPage: React.FC = () => {
  const [users, setUsers] = useState<UserAccount[]>([]);
  const [roles, setRoles] = useState<RoleOption[]>([]);
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [successMsg, setSuccessMsg] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState('');

  // Create / Edit User modal state
  const [modalOpen, setModalOpen] = useState(false);
  const [editingUser, setEditingUser] = useState<UserAccount | null>(null);
  const [formUsername, setFormUsername] = useState('');
  const [formFullName, setFormFullName] = useState('');
  const [formEmail, setFormEmail] = useState('');
  const [formPhone, setFormPhone] = useState('');
  const [formPassword, setFormPassword] = useState('');
  const [formRoleId, setFormRoleId] = useState('');
  const [formIsActive, setFormIsActive] = useState(true);
  const [formBranchIds, setFormBranchIds] = useState<string[]>([]);
  const [formDefaultBranchId, setFormDefaultBranchId] = useState('');
  const [submitting, setSubmitting] = useState(false);

  // Quick Reset Password modal state
  const [pwModalUser, setPwModalUser] = useState<UserAccount | null>(null);
  const [newPasswordInput, setNewPasswordInput] = useState('');

  const loadData = async () => {
    setLoading(true);
    setError(null);
    try {
      const [usersRes, metaRes] = await Promise.all([
        api.get('/users'),
        api.get('/users/meta'),
      ]);
      setUsers(usersRes.data || []);
      setRoles(metaRes.data?.roles || []);
      setBranches(metaRes.data?.branches || []);
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to load user accounts.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const selectedRole = useMemo(
    () => roles.find((r) => r.id === formRoleId) || null,
    [roles, formRoleId]
  );

  const isSelectedSuperAdminRole = selectedRole?.name === 'Platform Super Admin';

  const openCreateModal = () => {
    const cashierRole = roles.find((r) => r.name === 'Cashier') || roles[0];
    setEditingUser(null);
    setFormUsername('');
    setFormFullName('');
    setFormEmail('');
    setFormPhone('');
    setFormPassword('');
    setFormRoleId(cashierRole?.id || '');
    setFormIsActive(true);
    setFormBranchIds(branches[0] ? [branches[0].branchId] : []);
    setFormDefaultBranchId(branches[0]?.branchId || '');
    setError(null);
    setModalOpen(true);
  };

  const openEditModal = (u: UserAccount) => {
    setEditingUser(u);
    setFormUsername(u.username);
    setFormFullName(u.fullName);
    setFormEmail(u.email);
    setFormPhone(u.phone || '');
    setFormPassword('');
    setFormRoleId(u.roleId || roles.find((r) => r.name === u.roleName)?.id || roles[0]?.id || '');
    setFormIsActive(u.isActive);
    const assigned = u.branches.map((b) => b.branchId);
    setFormBranchIds(assigned);
    setFormDefaultBranchId(u.branches.find((b) => b.isDefault)?.branchId || assigned[0] || '');
    setError(null);
    setModalOpen(true);
  };

  const handleToggleBranch = (branchId: string) => {
    setFormBranchIds((prev) => {
      const next = prev.includes(branchId) ? prev.filter((id) => id !== branchId) : [...prev, branchId];
      if (!next.includes(formDefaultBranchId)) {
        setFormDefaultBranchId(next[0] || '');
      }
      return next;
    });
  };

  const handleSaveUser = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    setSuccessMsg(null);

    try {
      if (editingUser) {
        await api.put(`/users/${editingUser.id}`, {
          username: formUsername,
          email: formEmail,
          fullName: formFullName,
          phone: formPhone || null,
          roleId: formRoleId,
          isActive: formIsActive,
          newPassword: formPassword.trim() || null,
          branchIds: isSelectedSuperAdminRole ? [] : formBranchIds,
          defaultBranchId: isSelectedSuperAdminRole ? null : (formDefaultBranchId || null),
        });
        setSuccessMsg(`Updated account '${formUsername}' successfully.`);
      } else {
        await api.post('/users', {
          username: formUsername,
          email: formEmail,
          fullName: formFullName,
          phone: formPhone || null,
          password: formPassword,
          roleId: formRoleId,
          isActive: formIsActive,
          branchIds: isSelectedSuperAdminRole ? [] : formBranchIds,
          defaultBranchId: isSelectedSuperAdminRole ? null : (formDefaultBranchId || null),
        });
        setSuccessMsg(`Created login account '${formUsername}' successfully.`);
      }
      setModalOpen(false);
      await loadData();
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to save user account.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleResetPassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!pwModalUser) return;
    setSubmitting(true);
    setError(null);
    setSuccessMsg(null);
    try {
      await api.put(`/users/${pwModalUser.id}/password`, { newPassword: newPasswordInput });
      setSuccessMsg(`Password updated for '${pwModalUser.username}'.`);
      setPwModalUser(null);
      setNewPasswordInput('');
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to reset password.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleDeleteUser = async (u: UserAccount) => {
    if (!window.confirm(`Remove login account '${u.username}' (${u.fullName})? This will revoke access immediately.`)) {
      return;
    }
    setError(null);
    setSuccessMsg(null);
    try {
      await api.delete(`/users/${u.id}`);
      setSuccessMsg(`Removed account '${u.username}'.`);
      await loadData();
    } catch (err: any) {
      setError(err?.response?.data?.message || 'Failed to remove account.');
    }
  };

  const filteredUsers = useMemo(() => {
    const q = searchTerm.trim().toLowerCase();
    if (!q) return users;
    return users.filter(
      (u) =>
        u.username.toLowerCase().includes(q) ||
        u.fullName.toLowerCase().includes(q) ||
        u.email.toLowerCase().includes(q) ||
        u.roleName.toLowerCase().includes(q) ||
        u.branches.some((b) => b.branchCode.toLowerCase().includes(q) || b.branchName.toLowerCase().includes(q))
    );
  }, [users, searchTerm]);

  const usersTable = useTableSort(filteredUsers);

  return (
    <div className="p-6 max-w-7xl mx-auto space-y-6">
      {/* Header Banner */}
      <div className="bg-slate-900 rounded-2xl p-6 text-white flex flex-col md:flex-row md:items-center justify-between gap-4 shadow-lg">
        <div>
          <div className="inline-flex items-center space-x-2 px-2.5 py-1 rounded-full bg-amber-500/20 text-amber-300 text-[11px] font-bold mb-2">
            <ShieldCheck className="w-3.5 h-3.5" />
            <span>Developer Super Admin Only</span>
          </div>
          <h2 className="text-xl font-extrabold tracking-tight flex items-center space-x-2">
            <Users className="w-6 h-6 text-indigo-400" />
            <span>User Logins &amp; Branch Access Management</span>
          </h2>
          <p className="text-xs text-slate-300 mt-1">
            Create, edit, reset passwords, and lock staff counter credentials to single or multi-branch access across T.S. Tharun Paints &amp; UniTech.
          </p>
        </div>

        <button
          onClick={openCreateModal}
          className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-500 text-white px-4 py-2.5 rounded-xl text-xs font-bold shadow transition cursor-pointer shrink-0"
        >
          <Plus className="w-4 h-4" />
          <span>Create Login Account</span>
        </button>
      </div>

      {/* Feedback banners */}
      {error && (
        <div className="p-3 bg-rose-50 border border-rose-200 text-rose-700 rounded-xl text-xs font-semibold flex items-center justify-between">
          <span>{error}</span>
          <button onClick={() => setError(null)} className="text-rose-500 hover:text-rose-800"><X className="w-4 h-4" /></button>
        </div>
      )}
      {successMsg && (
        <div className="p-3 bg-emerald-50 border border-emerald-200 text-emerald-700 rounded-xl text-xs font-semibold flex items-center justify-between">
          <span>{successMsg}</span>
          <button onClick={() => setSuccessMsg(null)} className="text-emerald-500 hover:text-emerald-800"><X className="w-4 h-4" /></button>
        </div>
      )}

      {/* Search Bar & Summary */}
      <div className="bg-white rounded-2xl border border-slate-200 shadow-xs p-4 flex flex-col sm:flex-row items-center justify-between gap-3">
        <div className="relative w-full sm:w-96">
          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
          <input
            type="text"
            placeholder="Search username, staff name, role, or branch code..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="w-full pl-9 pr-3 py-2 border border-slate-300 rounded-xl text-xs focus:ring-2 focus:ring-indigo-500 outline-none"
          />
        </div>
        <div className="text-xs text-slate-500 font-medium">
          Showing <strong className="text-slate-900">{filteredUsers.length}</strong> of {users.length} accounts
        </div>
      </div>

      {/* Accounts Table */}
      <div className="bg-white rounded-2xl border border-slate-200 shadow-xs overflow-hidden">
        <TableToolbar
          sort={usersTable.sort}
          filterText={usersTable.filterText}
          onFilterTextChange={usersTable.setFilterText}
          placeholder="Quick filter accounts..."
          totalCount={filteredUsers.length}
          filteredCount={usersTable.processedRows.length}
          hasExtraFilters={Boolean(searchTerm)}
          extraClear={() => setSearchTerm('')}
          onClear={usersTable.clearSortAndFilter}
        />
        {loading ? (
          <div className="p-10 text-center text-slate-500 text-xs">Loading login accounts...</div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-slate-50 border-b border-slate-200 text-slate-600 font-bold uppercase text-[10px] tracking-wider">
                  <SortableTh label="Username / Login" sortKey="username" sort={usersTable.sort} onSort={usersTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Staff / Account Name" sortKey="fullName" sort={usersTable.sort} onSort={usersTable.toggleSort} className="py-3 px-4" />
                  <th className="py-3 px-4">Access Role</th>
                  <th className="py-3 px-4">Assigned Branch Scope</th>
                  <SortableTh label="Status" sortKey="isActive" sort={usersTable.sort} onSort={usersTable.toggleSort} className="py-3 px-4" />
                  <th className="py-3 px-4 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {usersTable.processedRows.map((u) => (
                  <tr key={u.id} className="hover:bg-slate-50/80 transition">
                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-slate-900">{u.username}</div>
                      <div className="text-[11px] text-slate-500">{u.email}</div>
                    </td>
                    <td className="py-3 px-4">
                      <div className="font-semibold text-slate-900">{u.fullName}</div>
                      {u.phone && <div className="text-[11px] text-slate-500">{u.phone}</div>}
                    </td>
                    <td className="py-3 px-4">
                      <span
                        className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-[11px] font-bold border ${
                          u.isSuperAdmin
                            ? 'bg-amber-50 text-amber-800 border-amber-200'
                            : u.roleName.includes('Owner')
                            ? 'bg-indigo-50 text-indigo-700 border-indigo-200'
                            : 'bg-emerald-50 text-emerald-700 border-emerald-200'
                        }`}
                      >
                        {u.roleName}
                      </span>
                    </td>
                    <td className="py-3 px-4">
                      {u.isSuperAdmin ? (
                        <span className="text-[11px] font-semibold text-amber-700 bg-amber-50 px-2 py-0.5 rounded border border-amber-200">
                          Universal (All 5 Branches + Platform)
                        </span>
                      ) : u.branches.length === 0 ? (
                        <span className="text-[11px] text-slate-400 italic">No branches assigned</span>
                      ) : (
                        <div className="flex flex-wrap gap-1">
                          {u.branches.map((b) => (
                            <span
                              key={b.branchId}
                              className="inline-flex items-center space-x-1 px-2 py-0.5 rounded bg-slate-100 border border-slate-200 text-slate-700 font-semibold text-[10px]"
                            >
                              <MapPin className="w-2.5 h-2.5 text-indigo-600" />
                              <span>{b.branchCode}</span>
                            </span>
                          ))}
                        </div>
                      )}
                    </td>
                    <td className="py-3 px-4">
                      {u.isActive ? (
                        <span className="inline-flex items-center space-x-1 text-emerald-700 font-semibold">
                          <CheckCircle2 className="w-3.5 h-3.5" />
                          <span>Active</span>
                        </span>
                      ) : (
                        <span className="inline-flex items-center space-x-1 text-rose-600 font-semibold">
                          <XCircle className="w-3.5 h-3.5" />
                          <span>Inactive</span>
                        </span>
                      )}
                    </td>
                    <td className="py-3 px-4 text-right space-x-1.5 whitespace-nowrap">
                      <button
                        onClick={() => openEditModal(u)}
                        title="Edit user & branch access"
                        className="inline-flex items-center space-x-1 px-2.5 py-1.5 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 rounded-lg font-semibold transition cursor-pointer"
                      >
                        <Pencil className="w-3.5 h-3.5" />
                        <span>Edit</span>
                      </button>
                      <button
                        onClick={() => {
                          setPwModalUser(u);
                          setNewPasswordInput('');
                        }}
                        title="Change password"
                        className="inline-flex items-center space-x-1 px-2.5 py-1.5 bg-amber-50 hover:bg-amber-100 text-amber-800 rounded-lg font-semibold transition cursor-pointer"
                      >
                        <KeyRound className="w-3.5 h-3.5" />
                        <span>Password</span>
                      </button>
                      {!u.isSuperAdmin && (
                        <button
                          onClick={() => handleDeleteUser(u)}
                          title="Delete account"
                          className="inline-flex items-center px-2 py-1.5 bg-rose-50 hover:bg-rose-100 text-rose-700 rounded-lg font-semibold transition cursor-pointer"
                        >
                          <Trash2 className="w-3.5 h-3.5" />
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Create / Edit Modal */}
      {modalOpen && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-lg w-full p-6 shadow-2xl border border-slate-200 max-h-[92vh] overflow-y-auto">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
              <h3 className="text-base font-bold text-slate-900">
                {editingUser ? `Edit Login: ${editingUser.username}` : 'Create Login Account'}
              </h3>
              <button onClick={() => setModalOpen(false)} className="text-slate-400 hover:text-slate-700">
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleSaveUser} className="space-y-3 text-xs">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Username *</label>
                  <input
                    type="text"
                    required
                    value={formUsername}
                    onChange={(e) => setFormUsername(e.target.value)}
                    placeholder="e.g. MDU-UNITECH"
                    className="w-full border border-slate-300 rounded-lg p-2 font-mono"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Role *</label>
                  <select
                    value={formRoleId}
                    onChange={(e) => setFormRoleId(e.target.value)}
                    required
                    className="w-full border border-slate-300 rounded-lg p-2"
                  >
                    {roles.map((r) => (
                      <option key={r.id} value={r.id}>
                        {r.name}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Full Name *</label>
                  <input
                    type="text"
                    required
                    value={formFullName}
                    onChange={(e) => setFormFullName(e.target.value)}
                    placeholder="e.g. Madurai Counter Staff"
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Email *</label>
                  <input
                    type="email"
                    required
                    value={formEmail}
                    onChange={(e) => setFormEmail(e.target.value)}
                    placeholder="staff@unitechchemicals.com"
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">
                    {editingUser ? 'New Password (optional)' : 'Password * (min 6 chars)'}
                  </label>
                  <input
                    type="password"
                    required={!editingUser}
                    minLength={editingUser ? undefined : 6}
                    value={formPassword}
                    onChange={(e) => setFormPassword(e.target.value)}
                    placeholder={editingUser ? 'Leave blank to keep existing' : 'Enter password'}
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Phone (optional)</label>
                  <input
                    type="text"
                    value={formPhone}
                    onChange={(e) => setFormPhone(e.target.value)}
                    placeholder="97505 07565"
                    className="w-full border border-slate-300 rounded-lg p-2"
                  />
                </div>
              </div>

              {!isSelectedSuperAdminRole && (
                <div className="pt-2">
                  <div className="flex items-center justify-between mb-1.5">
                    <label className="font-semibold text-slate-700 flex items-center space-x-1">
                      <Building2 className="w-3.5 h-3.5 text-indigo-600" />
                      <span>Allowed Branch Access ({formBranchIds.length} selected)</span>
                    </label>
                    <button
                      type="button"
                      onClick={() => {
                        const allIds = branches.map((b) => b.branchId);
                        setFormBranchIds(allIds);
                        if (!formDefaultBranchId && allIds[0]) setFormDefaultBranchId(allIds[0]);
                      }}
                      className="text-[11px] font-semibold text-indigo-600 hover:underline cursor-pointer"
                    >
                      Select All 5 Branches
                    </button>
                  </div>
                  <div className="grid grid-cols-1 gap-1.5 bg-slate-50 border border-slate-200 rounded-xl p-2.5 max-h-48 overflow-y-auto">
                    {branches.map((b) => {
                      const checked = formBranchIds.includes(b.branchId);
                      return (
                        <label
                          key={b.branchId}
                          className="flex items-center justify-between p-1.5 rounded-lg hover:bg-white cursor-pointer"
                        >
                          <div className="flex items-center space-x-2">
                            <input
                              type="checkbox"
                              checked={checked}
                              onChange={() => handleToggleBranch(b.branchId)}
                              className="rounded text-indigo-600 focus:ring-indigo-500"
                            />
                            <span className="font-bold text-slate-800">{b.branchCode}</span>
                            <span className="text-slate-600">{b.branchName}</span>
                          </div>
                          {checked && (
                            <button
                              type="button"
                              onClick={(ev) => {
                                ev.preventDefault();
                                setFormDefaultBranchId(b.branchId);
                              }}
                              className={`text-[10px] px-2 py-0.5 rounded font-bold ${
                                formDefaultBranchId === b.branchId
                                  ? 'bg-indigo-600 text-white'
                                  : 'bg-slate-200 text-slate-600 hover:bg-slate-300'
                              }`}
                            >
                              {formDefaultBranchId === b.branchId ? 'Default' : 'Set Default'}
                            </button>
                          )}
                        </label>
                      );
                    })}
                  </div>
                </div>
              )}

              <label className="flex items-center space-x-2 pt-1 cursor-pointer">
                <input
                  type="checkbox"
                  checked={formIsActive}
                  onChange={(e) => setFormIsActive(e.target.checked)}
                  className="rounded text-indigo-600"
                />
                <span className="font-semibold text-slate-700">Account is Active</span>
              </label>

              <div className="flex justify-end space-x-2 pt-4 border-t border-slate-100">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-semibold"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="inline-flex items-center space-x-1.5 px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-bold shadow disabled:opacity-60 cursor-pointer"
                >
                  <Save className="w-3.5 h-3.5" />
                  <span>{submitting ? 'Saving...' : editingUser ? 'Save Account' : 'Create Account'}</span>
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Quick Password Reset Modal */}
      {pwModalUser && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-sm w-full p-6 shadow-2xl border border-slate-200">
            <h3 className="text-base font-bold text-slate-900 mb-1">Reset Password</h3>
            <p className="text-xs text-slate-500 mb-4">
              Set a new login password for <strong className="font-mono text-slate-800">{pwModalUser.username}</strong>.
            </p>
            <form onSubmit={handleResetPassword} className="space-y-4 text-xs">
              <div>
                <label className="block font-semibold text-slate-700 mb-1">New Password (min 6 chars) *</label>
                <input
                  type="password"
                  required
                  minLength={6}
                  autoFocus
                  value={newPasswordInput}
                  onChange={(e) => setNewPasswordInput(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>
              <div className="flex justify-end space-x-2">
                <button
                  type="button"
                  onClick={() => setPwModalUser(null)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-semibold"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="px-4 py-2 bg-amber-600 hover:bg-amber-700 text-white rounded-lg font-bold shadow cursor-pointer"
                >
                  {submitting ? 'Updating...' : 'Update Password'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

export default UsersManagementPage;

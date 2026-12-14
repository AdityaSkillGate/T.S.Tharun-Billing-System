import React, { useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import BrandLogo from '../../components/BrandLogo';
import { Building2, Lock, User, AlertCircle, ArrowRight, MapPin } from 'lucide-react';

export const LoginPage: React.FC = () => {
  const { login } = useAuth();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsLoading(true);
    try {
      await login(username, password);
    } catch (err: any) {
      const serverMessage = err?.response?.data?.message;
      const status = err?.response?.status;
      if (typeof serverMessage === 'string' && serverMessage.trim().length > 0) {
        setError(serverMessage);
      } else if (!err?.response) {
        setError(
          'Unable to reach the backend API server. Verify the backend service is awake, VITE_API_BASE_URL is configured for the frontend build, and CORS allows this site origin.'
        );
      } else if (status === 404 || status === 405) {
        setError(
          `Login endpoint not found (HTTP ${status}). Verify VITE_API_BASE_URL points to the Render backend URL and redeploy the frontend.`
        );
      } else {
        setError(`Login failed (HTTP ${status ?? 'unknown'}). Please verify backend deployment logs.`);
      }
    } finally {
      setIsLoading(false);
    }
  };

  const setCredentials = (u: string, p: string) => {
    setUsername(u);
    setPassword(p);
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-slate-900 via-slate-800 to-indigo-950 flex flex-col justify-center items-center px-4 py-8">
      <div className="max-w-lg w-full bg-white rounded-2xl shadow-2xl p-8 border border-slate-100">
        <div className="text-center mb-6">
          <div className="inline-flex items-center justify-center gap-3 mb-3">
            <BrandLogo companyCode="TST" size="lg" />
            <div className="h-10 w-px bg-slate-200" />
            <BrandLogo companyCode="UT" size="lg" />
          </div>
          <h1 className="text-xl font-black text-slate-900 tracking-tight">T.S. THARUN PAINTS &amp; UNITECH</h1>
          <p className="text-xs text-slate-500 mt-1 font-medium">Multi-Company Billing, Inventory &amp; Accounting ERP</p>
        </div>

        {error && (
          <div className="mb-5 p-3.5 bg-red-50 border border-red-200 rounded-xl flex items-center text-red-700 text-xs">
            <AlertCircle className="w-4 h-4 mr-2 flex-shrink-0" />
            <span>{error}</span>
          </div>
        )}

        <form onSubmit={handleSubmit} className="space-y-4">
          <div>
            <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
              Username or Email
            </label>
            <div className="relative">
              <User className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
              <input
                type="text"
                required
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder="Enter username"
                className="w-full pl-10 pr-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:bg-white transition"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
              Password
            </label>
            <div className="relative">
              <Lock className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
              <input
                type="password"
                required
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Enter password"
                className="w-full pl-10 pr-4 py-2.5 bg-slate-50 border border-slate-200 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:bg-white transition"
              />
            </div>
          </div>

          <button
            type="submit"
            disabled={isLoading}
            className="w-full mt-2 py-3 bg-indigo-600 hover:bg-indigo-700 text-white font-bold rounded-xl text-sm shadow-md shadow-indigo-600/30 flex items-center justify-center space-x-2 transition disabled:opacity-70"
          >
            <span>{isLoading ? 'Authenticating...' : 'Sign In to Portal'}</span>
            {!isLoading && <ArrowRight className="w-4 h-4" />}
          </button>
        </form>

        {/* Dedicated Branch & Role Logins */}
        <div className="mt-8 pt-5 border-t border-slate-100">
          <p className="text-[11px] font-bold text-slate-400 uppercase tracking-wider text-center mb-3">
            Quick Login by Branch & Role
          </p>

          <div className="space-y-2">
            {/* Owner: All 5 Branches */}
            <button
              type="button"
              onClick={() => setCredentials('tharunadmin', 'TharunOwner@123')}
              className="w-full text-left p-2.5 rounded-xl border border-indigo-200 hover:bg-indigo-50/60 transition flex items-center justify-between cursor-pointer"
            >
              <div className="flex items-center space-x-2.5">
                <span className="p-1.5 bg-indigo-100 text-indigo-700 rounded-lg">
                  <Building2 className="w-4 h-4" />
                </span>
                <div>
                  <div className="text-xs font-bold text-slate-800">Store Proprietor (All 5 Branches · Both Companies)</div>
                  <div className="text-[10px] text-slate-500 font-mono">Click to fill owner credentials</div>
                </div>
              </div>
              <span className="text-[10px] bg-indigo-600 text-white font-semibold px-2 py-0.5 rounded-full">
                Owner
              </span>
            </button>

            {/* Company Cashiers */}
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => setCredentials('tharuncashier', 'Cashier@123')}
                className="text-left p-2.5 rounded-xl border border-slate-200 hover:bg-slate-50 transition cursor-pointer"
              >
                <div className="flex items-center space-x-1.5 text-xs font-bold text-slate-800">
                  <MapPin className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                  <span>T.S. Tharun Paints Cashier</span>
                </div>
                <div className="text-[10px] text-emerald-700 font-semibold mt-0.5">TSTP-SKL · TSTP-VLG</div>
              </button>

              <button
                type="button"
                onClick={() => setCredentials('unitechcashier', 'Cashier@123')}
                className="text-left p-2.5 rounded-xl border border-slate-200 hover:bg-slate-50 transition cursor-pointer"
              >
                <div className="flex items-center space-x-1.5 text-xs font-bold text-slate-800">
                  <MapPin className="w-3.5 h-3.5 text-indigo-600 shrink-0" />
                  <span>UniTech Chemicals Cashier</span>
                </div>
                <div className="text-[10px] text-indigo-700 font-semibold mt-0.5">UT-MDU · UT-TNV · UT-SKL</div>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

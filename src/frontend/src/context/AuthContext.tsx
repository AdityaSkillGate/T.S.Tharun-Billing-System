import React, { createContext, useContext, useState, useEffect } from 'react';
import api from '../api/client';

export interface BranchContextItem {
  branchId: string;
  branchName: string;
  branchCode: string;
  companyId?: string;
  companyName?: string;
  companyGstin?: string;
  isDefault: boolean;
}

export interface UserDto {
  id: string;
  tenantId?: string;
  tenantName?: string;
  username: string;
  email: string;
  fullName: string;
  isSuperAdmin: boolean;
  roles: string[];
  permissions: string[];
  branches: BranchContextItem[];
}

interface AuthContextType {
  user: UserDto | null;
  token: string | null;
  isLoading: boolean;
  login: (usernameOrEmail: string, password: string) => Promise<void>;
  logout: () => void;
  selectedBranchId: string | null;
  setSelectedBranchId: (branchId: string) => void;
  selectedBranch: BranchContextItem | null;
  activeCompanyId: string | null;
  activeCompanyName: string | null;
  activeCompanyGstin: string | null;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserDto | null>(() => {
    const saved = localStorage.getItem('aditya_pos_user');
    return saved ? JSON.parse(saved) : null;
  });
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('aditya_pos_token'));
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [selectedBranchId, setSelectedBranchId] = useState<string | null>(() => {
    return localStorage.getItem('aditya_selected_branch_id');
  });

  useEffect(() => {
    const initAuth = async () => {
      if (token) {
        try {
          const res = await api.get('/auth/me');
          const userData = res.data;
          setUser(userData);
          localStorage.setItem('aditya_pos_user', JSON.stringify(userData));

          if (userData.isSuperAdmin && userData.tenantId && !localStorage.getItem('aditya_selected_tenant_id')) {
            localStorage.setItem('aditya_selected_tenant_id', userData.tenantId);
          }

          // Validate and restore authorized branch context on page refresh
          if (userData.branches && userData.branches.length > 0) {
            const savedBranchId = localStorage.getItem('aditya_selected_branch_id');
            const hasBranchAccess = savedBranchId && userData.branches.some((b: any) => b.branchId === savedBranchId);

            if (savedBranchId === '' && userData.branches.length > 1) {
              // Valid 'All Branches' selection for multi-branch user
              setSelectedBranchId('');
            } else if (hasBranchAccess) {
              // Valid specific branch selection
              setSelectedBranchId(savedBranchId);
            } else {
              // Fallback to safe defaults if stored branch is invalid or unassigned
              if (userData.branches.length > 1) {
                // Multi-branch user: default to consolidated view
                setSelectedBranchId('');
                localStorage.removeItem('aditya_selected_branch_id');
              } else {
                // Single-branch user: default to their primary assigned branch
                const defaultBranch = userData.branches.find((b: any) => b.isDefault) || userData.branches[0];
                setSelectedBranchId(defaultBranch.branchId);
                localStorage.setItem('aditya_selected_branch_id', defaultBranch.branchId);
              }
            }
          }
        } catch {
          logout();
        }
      }
      setIsLoading(false);
    };
    initAuth();
  }, [token]);

  const login = async (usernameOrEmail: string, password: string) => {
    const res = await api.post('/auth/login', { usernameOrEmail, password });
    const { accessToken, user: loggedInUser } = res.data;

    setToken(accessToken);
    setUser(loggedInUser);
    localStorage.setItem('aditya_pos_token', accessToken);
    localStorage.setItem('aditya_pos_user', JSON.stringify(loggedInUser));

    if (loggedInUser.isSuperAdmin && loggedInUser.tenantId) {
      localStorage.setItem('aditya_selected_tenant_id', loggedInUser.tenantId);
    } else {
      localStorage.removeItem('aditya_selected_tenant_id');
    }

    if (loggedInUser.branches?.length > 0) {
      if (loggedInUser.branches.length > 1) {
        // Multi-branch user (Store Owner / Admin): default to ALL BRANCHES so they see consolidated sales across all branches!
        setSelectedBranchId('');
        localStorage.removeItem('aditya_selected_branch_id');
      } else {
        // Single branch user (Branch Cashier): default to their assigned branch
        const defaultBranch = loggedInUser.branches.find((b: any) => b.isDefault) || loggedInUser.branches[0];
        setSelectedBranchId(defaultBranch.branchId);
        localStorage.setItem('aditya_selected_branch_id', defaultBranch.branchId);
      }
    }
  };

  const logout = () => {
    setToken(null);
    setUser(null);
    setSelectedBranchId(null);
    localStorage.removeItem('aditya_pos_token');
    localStorage.removeItem('aditya_pos_user');
    localStorage.removeItem('aditya_selected_branch_id');
    localStorage.removeItem('aditya_selected_tenant_id');
    if (window.location.hash) {
      window.history.replaceState(null, '', window.location.pathname + window.location.search);
    }
  };

  const selectedBranch = user?.branches?.find((b) => b.branchId === selectedBranchId) || null;
  const activeCompanyId = selectedBranch?.companyId || null;
  const activeCompanyName = selectedBranch?.companyName || null;
  const activeCompanyGstin = selectedBranch?.companyGstin || null;

  return (
    <AuthContext.Provider
      value={{
        user,
        token,
        isLoading,
        login,
        logout,
        selectedBranchId,
        selectedBranch,
        activeCompanyId,
        activeCompanyName,
        activeCompanyGstin,
        setSelectedBranchId: (id) => {
          // Single-branch counter logins remain locked to their sole authorized branch
          if (user?.branches?.length === 1) {
            const soleBranchId = user.branches[0].branchId;
            setSelectedBranchId(soleBranchId);
            localStorage.setItem('aditya_selected_branch_id', soleBranchId);
            return;
          }
          setSelectedBranchId(id);
          if (id) {
            localStorage.setItem('aditya_selected_branch_id', id);
          } else {
            localStorage.removeItem('aditya_selected_branch_id');
          }
        },
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used within an AuthProvider');
  return context;
};

import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import api from '../api/client';
import { useAuth } from './AuthContext';

interface FeatureConfigContextType {
  features: Record<string, boolean>;
  isLoadingFeatures: boolean;
  hasFeature: (featureKey: string) => boolean;
  refreshFeatures: () => Promise<void>;
}

const FeatureConfigContext = createContext<FeatureConfigContextType>({
  features: {},
  isLoadingFeatures: false,
  hasFeature: () => true,
  refreshFeatures: async () => {},
});

export const FeatureConfigProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const { user, selectedBranchId } = useAuth();
  const [features, setFeatures] = useState<Record<string, boolean>>({});
  const [isLoadingFeatures, setIsLoadingFeatures] = useState(false);

  const refreshFeatures = useCallback(async () => {
    if (!user) {
      setFeatures({});
      return;
    }
    setIsLoadingFeatures(true);
    try {
      const params: Record<string, string> = {};
      if (selectedBranchId) params.branchId = selectedBranchId;
      const res = await api.get('/tenant-configurations/features/effective', { params });
      setFeatures(res.data?.features || {});
    } catch (err) {
      // Fail-open to keep existing live workflows intact if config endpoint is temporarily unreachable
      console.warn('Could not load feature flags; defaulting to enabled.', err);
    } finally {
      setIsLoadingFeatures(false);
    }
  }, [user, selectedBranchId]);

  useEffect(() => {
    void refreshFeatures();
  }, [refreshFeatures]);

  const hasFeature = useCallback(
    (featureKey: string): boolean => {
      if (!user) return false;
      if (user.isSuperAdmin) return true;
      if (featureKey in features) return Boolean(features[featureKey]);
      return true;
    },
    [user, features]
  );

  return (
    <FeatureConfigContext.Provider value={{ features, isLoadingFeatures, hasFeature, refreshFeatures }}>
      {children}
    </FeatureConfigContext.Provider>
  );
};

export const useFeatures = () => useContext(FeatureConfigContext);

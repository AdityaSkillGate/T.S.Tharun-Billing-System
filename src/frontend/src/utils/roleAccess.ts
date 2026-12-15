import { UserDto } from '../context/AuthContext';
import type { ViewType } from '../components/Sidebar';

export type AccessTier = 'superadmin' | 'owner' | 'counter';

export function getUserAccessTier(user: UserDto | null | undefined): AccessTier {
  if (!user) return 'counter';
  if (user.isSuperAdmin) return 'superadmin';
  const hasOwnerOrAdminRole = user.roles?.some((r) => /owner|admin|manager/i.test(r)) ?? false;
  if (hasOwnerOrAdminRole) return 'owner';
  return 'counter';
}

const OWNER_ALLOWED_VIEWS: ReadonlySet<ViewType> = new Set<ViewType>([
  'dashboard',
  'pos',
  'returns',
  'estimates',
  'estimate-reports',
  'customers',
  'suppliers',
  'expenses',
  'products',
  'import',
  'inventory',
  'purchases',
  'reports',
  'organization',
]);

const COUNTER_ALLOWED_VIEWS: ReadonlySet<ViewType> = new Set<ViewType>([
  'pos',
  'returns',
  'estimates',
  'customers',
  'suppliers',
  'expenses',
  'products',
  'inventory',
  'purchases',
]);

export function isViewAllowedForUser(view: ViewType, user: UserDto | null | undefined): boolean {
  const tier = getUserAccessTier(user);
  if (tier === 'superadmin') return true;
  if (tier === 'owner') return OWNER_ALLOWED_VIEWS.has(view);
  return COUNTER_ALLOWED_VIEWS.has(view);
}

export function getDefaultViewForUser(user: UserDto | null | undefined): ViewType {
  const tier = getUserAccessTier(user);
  if (tier === 'counter') return 'pos';
  return 'dashboard';
}

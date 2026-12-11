export const GSTIN_FORMAT_REGEX = /^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$/;

export function normalizeGstin(value?: string | null): string {
  return (value || '').trim().toUpperCase();
}

export function isValidGstinFormat(value?: string | null): boolean {
  const normalized = normalizeGstin(value);
  return normalized.length === 15 && GSTIN_FORMAT_REGEX.test(normalized);
}

export type VerificationStatusCode = 0 | 1 | 2 | 3 | 4 | 5 | 6;

export interface CustomerRecord {
  id: string;
  companyId?: string | null;
  code: string;
  name: string;
  legalName?: string | null;
  tradeName?: string | null;
  customerType: number;
  customerTypeName: string;
  contactPerson?: string | null;
  phone: string;
  email?: string | null;
  gstin?: string | null;
  registeredAddress?: string | null;
  address?: string | null;
  billingAddress?: string | null;
  deliveryAddress?: string | null;
  district?: string | null;
  city?: string | null;
  state?: string | null;
  stateCode?: string | null;
  pincode?: string | null;
  creditLimit: number;
  outstandingBalance: number;
  creditDays: number;
  isCreditBlocked: boolean;
  creditStatus: number;
  creditStatusName: string;
  isWalkIn: boolean;
  isActive: boolean;
  gstinStatus?: string | null;
  taxpayerType?: string | null;
  registrationDate?: string | null;
  cancellationDate?: string | null;
  lastVerifiedAt?: string | null;
  lastVerificationResult?: string | null;
  lastVerificationSource?: string | null;
  verificationStatus: VerificationStatusCode;
  verificationStatusLabel: string;
}

export interface GstinStructuredAddress {
  buildingNumber?: string | null;
  buildingName?: string | null;
  floor?: string | null;
  street?: string | null;
  locality?: string | null;
  district?: string | null;
  city?: string | null;
  state?: string | null;
  stateCode?: string | null;
  landmark?: string | null;
  pincode?: string | null;
}

export interface GstinVerificationResult {
  isSuccess: boolean;
  gstin: string;
  legalName?: string | null;
  tradeName?: string | null;
  registrationStatus?: string | null;
  verificationStatus: VerificationStatusCode;
  verificationStatusLabel: string;
  taxpayerType?: string | null;
  registrationDate?: string | null;
  cancellationDate?: string | null;
  registeredAddress?: string | null;
  structuredAddress?: GstinStructuredAddress | null;
  creditsRemaining?: number | null;
  verifiedAt: string;
  responseTimeMs?: number | null;
  httpStatusCode: number;
  errorCode?: string | null;
  errorMessage?: string | null;
  source: string;
  servedFromCache: boolean;
  verificationHistoryId?: string | null;
}

export interface GstinVerificationHistoryItem {
  id: string;
  companyId: string;
  companyName?: string | null;
  branchId?: string | null;
  branchName?: string | null;
  customerId?: string | null;
  customerName?: string | null;
  performedByUserName?: string | null;
  gstinQueried: string;
  verificationStatus: VerificationStatusCode;
  resultStatusLabel: string;
  returnedLegalName?: string | null;
  returnedTradeName?: string | null;
  returnedAddress?: string | null;
  returnedState?: string | null;
  returnedDistrict?: string | null;
  returnedCity?: string | null;
  returnedPincode?: string | null;
  returnedTaxpayerType?: string | null;
  returnedRegistrationDate?: string | null;
  returnedCancellationDate?: string | null;
  verifiedAt: string;
  apiResponseStatusCode: number;
  creditsRemaining?: number | null;
  responseTimeMs?: number | null;
  errorCode?: string | null;
  errorMessage?: string | null;
  source: string;
  wasFromCache: boolean;
}

export interface GstinIntegrationDiagnostics {
  isConfigured: boolean;
  configurationStatus: string;
  connectionStatus: string;
  lastKnownCreditsRemaining?: number | null;
  balanceLabel: string;
  lastCreditsReportedAt?: string | null;
  lastSuccessfulLookupAt?: string | null;
  lastAttemptedLookupAt?: string | null;
  totalSuccessfulLookups: number;
  totalFailedLookups: number;
  lowCreditThreshold: number;
  criticalCreditThreshold: number;
  isLowCreditWarning: boolean;
  isCriticalCreditWarning: boolean;
  isOutOfCredits: boolean;
  lastErrorCode?: string | null;
  lastErrorMessage?: string | null;
  usageStats?: {
    available: boolean;
    totalCalls?: number | null;
    successCalls?: number | null;
    errorCalls?: number | null;
    creditsUsed?: number | null;
    fetchedAt?: string | null;
    note?: string | null;
  } | null;
}

export function getVerificationBadgeStyle(status?: number | null): {
  label: string;
  badgeClass: string;
  isWarning: boolean;
  isActive: boolean;
} {
  switch (status) {
    case 1:
      return {
        label: 'Verified – Active',
        badgeClass: 'bg-emerald-50 text-emerald-800 border-emerald-200',
        isWarning: false,
        isActive: true,
      };
    case 2:
      return {
        label: 'Verified – Suspended',
        badgeClass: 'bg-amber-50 text-amber-800 border-amber-300',
        isWarning: true,
        isActive: false,
      };
    case 3:
      return {
        label: 'Verified – Cancelled',
        badgeClass: 'bg-rose-50 text-rose-800 border-rose-300',
        isWarning: true,
        isActive: false,
      };
    case 4:
      return {
        label: 'Verified – Inactive',
        badgeClass: 'bg-amber-50 text-amber-800 border-amber-300',
        isWarning: true,
        isActive: false,
      };
    case 5:
      return {
        label: 'Not Found',
        badgeClass: 'bg-rose-50 text-rose-800 border-rose-200',
        isWarning: true,
        isActive: false,
      };
    case 6:
      return {
        label: 'Verification Failed',
        badgeClass: 'bg-rose-50 text-rose-800 border-rose-200',
        isWarning: true,
        isActive: false,
      };
    default:
      return {
        label: 'Not Yet Verified',
        badgeClass: 'bg-slate-100 text-slate-700 border-slate-200',
        isWarning: false,
        isActive: false,
      };
  }
}

export function getGstinBillingWarning(customer?: {
  gstin?: string | null;
  verificationStatus?: number | null;
  verificationStatusLabel?: string | null;
} | null): string | null {
  if (!customer || !customer.gstin || !customer.gstin.trim()) return null;
  const st = customer.verificationStatus ?? 0;
  if (st === 1) return null;
  if (st === 2) return `Warning: Customer GSTIN (${customer.gstin}) is Suspended. Verify tax compliance before issuing B2B Tax Invoice.`;
  if (st === 3) return `Warning: Customer GSTIN (${customer.gstin}) is Cancelled. Recipient may be ineligible for B2B ITC.`;
  if (st === 4) return `Warning: Customer GSTIN (${customer.gstin}) is Inactive.`;
  if (st === 5) return `Warning: Customer GSTIN (${customer.gstin}) was Not Found in GST registry.`;
  if (st === 6) return `Warning: GSTIN (${customer.gstin}) verification previously failed. Re-verify before B2B billing.`;
  return `Notice: Customer GSTIN (${customer.gstin}) has Not Yet Verified status.`;
}

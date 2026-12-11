export type EstimateStatusCode = 1 | 2 | 3 | 4 | 5 | 6;

export const ESTIMATE_STATUS = {
  Draft: 1 as EstimateStatusCode,
  Sent: 2 as EstimateStatusCode,
  Accepted: 3 as EstimateStatusCode,
  Rejected: 4 as EstimateStatusCode,
  Expired: 5 as EstimateStatusCode,
  Converted: 6 as EstimateStatusCode,
};

export interface EstimateItemDto {
  id: string;
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  hsnCode?: string | null;
  description?: string | null;
  unitName: string;
  quantity: number;
  unitPrice: number;
  catalogUnitPriceSnapshot: number;
  discountPercentage: number;
  discountAmount: number;
  taxRatePercentage: number;
  cgstPercentage: number;
  sgstPercentage: number;
  igstPercentage: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  lineTotal: number;
}

export interface EstimateStatusHistoryDto {
  id: string;
  fromStatus?: EstimateStatusCode | null;
  fromStatusName?: string | null;
  toStatus: EstimateStatusCode;
  toStatusName: string;
  changedAt: string;
  changedByUserName?: string | null;
  reasonOrNotes?: string | null;
}

export interface EstimateDto {
  id: string;
  companyId: string;
  branchId: string;
  branchName: string;
  branchCode?: string | null;
  branchAddress?: string | null;
  branchCity?: string | null;
  branchState?: string | null;
  branchStateCode?: string | null;
  branchPincode?: string | null;
  branchPhone?: string | null;
  branchEmail?: string | null;

  companyLegalName?: string | null;
  companyTradeName?: string | null;
  companyGstin?: string | null;
  companyAddress?: string | null;

  estimateNumber: string;
  financialYear: string;
  estimateDate: string;
  validUntil: string;
  status: EstimateStatusCode;
  statusName: string;
  isExpired: boolean;

  preparedByUserId?: string | null;
  preparedByUserName?: string | null;
  customerId?: string | null;
  customerName: string;
  customerLegalName?: string | null;
  customerTradeName?: string | null;
  customerPhone?: string | null;
  customerGstin?: string | null;
  customerBillingAddress?: string | null;
  customerDeliveryAddress?: string | null;
  customerState?: string | null;
  customerStateCode?: string | null;
  customerVerificationStatusSnapshot?: string | null;

  referenceNumber?: string | null;
  termsAndConditions?: string | null;
  customerNotes?: string | null;

  taxMode: number;
  isTaxInclusivePricing: boolean;
  isInterState: boolean;
  subTotal: number;
  itemDiscountTotal: number;
  overallDiscountPercentage: number;
  overallDiscountAmount: number;
  totalDiscountAmount: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  otherCharges: number;
  otherChargesDescription?: string | null;
  roundOffAmount: number;
  grandTotal: number;

  sentAt?: string | null;
  acceptedAt?: string | null;
  rejectedAt?: string | null;
  rejectionReason?: string | null;
  expiredAt?: string | null;
  convertedAt?: string | null;
  convertedSaleId?: string | null;
  convertedInvoiceNumber?: string | null;

  items: EstimateItemDto[];
  statusHistories: EstimateStatusHistoryDto[];
}

export interface EstimateSummaryDto {
  totalEstimates: number;
  draftCount: number;
  sentCount: number;
  acceptedCount: number;
  rejectedCount: number;
  expiredCount: number;
  convertedCount: number;
  totalEstimateValue: number;
  convertedEstimateValue: number;
}

export interface EstimatePagedResponseDto {
  items: EstimateDto[];
  totalCount: number;
  page: number;
  pageSize: number;
  summary: EstimateSummaryDto;
}

export interface EstimateConversionLineCheckDto {
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  requestedQuantity: number;
  availableBranchStock: number;
  isStockSufficient: boolean;
  estimateUnitPrice: number;
  currentUnitPrice: number;
  hasPriceChanged: boolean;
  estimateTaxRate: number;
  currentTaxRate: number;
  hasTaxChanged: boolean;
}

export interface EstimateConversionPreviewDto {
  estimateId: string;
  estimateNumber: string;
  canConvert: boolean;
  isExpired: boolean;
  hasPriceChanges: boolean;
  hasTaxChanges: boolean;
  hasInsufficientStock: boolean;
  warnings: string[];
  estimateGrandTotal: number;
  currentPricesGrandTotal: number;
  lineChecks: EstimateConversionLineCheckDto[];
}

export interface EstimateCustomerReportRowDto {
  customerId?: string | null;
  customerName: string;
  customerGstin?: string | null;
  estimateCount: number;
  acceptedCount: number;
  convertedCount: number;
  totalValue: number;
  convertedValue: number;
}

export interface EstimateBranchReportRowDto {
  branchId: string;
  branchCode: string;
  branchName: string;
  companyName: string;
  estimateCount: number;
  convertedCount: number;
  totalValue: number;
  convertedValue: number;
}

export interface EstimateStatusReportRowDto {
  status: EstimateStatusCode;
  statusName: string;
  count: number;
  totalValue: number;
}

export interface EstimateConversionReportRowDto {
  estimateId: string;
  estimateNumber: string;
  estimateDate: string;
  customerName: string;
  branchName: string;
  estimateTotal: number;
  convertedInvoiceNumber?: string | null;
  convertedAt?: string | null;
  invoiceGrandTotal: number;
}

export interface EstimateReportsDto {
  summary: EstimateSummaryDto;
  register: EstimateDto[];
  byCustomer: EstimateCustomerReportRowDto[];
  byBranch: EstimateBranchReportRowDto[];
  byStatus: EstimateStatusReportRowDto[];
  conversionReport: EstimateConversionReportRowDto[];
  pendingFollowUp: EstimateDto[];
  expiringEstimates: EstimateDto[];
}

export interface CreateEstimateItemRequest {
  productVariantId: string;
  description?: string | null;
  quantity: number;
  unitPrice: number;
  discountPercentage: number;
  discountAmount: number;
}

export interface CreateOrUpdateEstimateRequest {
  branchId: string;
  customerId?: string | null;
  estimateDate?: string;
  validUntil?: string;
  taxMode: number;
  customerName: string;
  customerLegalName?: string | null;
  customerTradeName?: string | null;
  customerPhone?: string | null;
  customerGstin?: string | null;
  customerBillingAddress?: string | null;
  customerDeliveryAddress?: string | null;
  customerState?: string | null;
  referenceNumber?: string | null;
  termsAndConditions?: string | null;
  customerNotes?: string | null;
  overallDiscountPercentage: number;
  overallDiscountAmount: number;
  otherCharges: number;
  otherChargesDescription?: string | null;
  items: CreateEstimateItemRequest[];
}

export interface ConvertEstimateToInvoiceRequest {
  primaryPaymentMethod: number;
  paidAmount: number;
  confirmWithWarnings: boolean;
  useCurrentCatalogPrices: boolean;
  dueDate?: string | null;
  notes?: string | null;
  idempotencyKey?: string;
}

export function getEstimateStatusBadge(status: EstimateStatusCode, isExpired?: boolean) {
  if (isExpired && status !== ESTIMATE_STATUS.Converted && status !== ESTIMATE_STATUS.Rejected && status !== ESTIMATE_STATUS.Expired) {
    return {
      label: 'Expired',
      className: 'bg-amber-50 text-amber-800 border-amber-300',
    };
  }
  switch (status) {
    case 1:
      return { label: 'Draft', className: 'bg-slate-100 text-slate-700 border-slate-300' };
    case 2:
      return { label: 'Sent', className: 'bg-sky-50 text-sky-800 border-sky-200' };
    case 3:
      return { label: 'Accepted', className: 'bg-emerald-50 text-emerald-800 border-emerald-300' };
    case 4:
      return { label: 'Rejected', className: 'bg-rose-50 text-rose-800 border-rose-200' };
    case 5:
      return { label: 'Expired', className: 'bg-amber-50 text-amber-800 border-amber-300' };
    case 6:
      return { label: 'Converted to Invoice', className: 'bg-indigo-50 text-indigo-800 border-indigo-300' };
    default:
      return { label: 'Draft', className: 'bg-slate-100 text-slate-700 border-slate-300' };
  }
}

export function formatInr(amount?: number | null): string {
  const n = Number(amount || 0);
  return `₹${n.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

export function formatDateShort(value?: string | null): string {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
}

export interface DraftLineInput {
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  hsnCode?: string | null;
  unitName: string;
  description?: string;
  quantity: number;
  unitPrice: number;
  discountPercentage: number;
  taxRatePercentage: number;
}

export function computeEstimateDraftPreview(params: {
  items: DraftLineInput[];
  overallDiscountPercentage: number;
  otherCharges: number;
  taxMode: number; // 1 = GstTaxInvoice, 2 = RetailCashMemo
  isInterState: boolean;
  isTaxInclusive: boolean;
}) {
  const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;
  const isTaxInvoice = params.taxMode === 1;

  const grossLines = params.items.map((item) => {
    const gross = round2(item.quantity * item.unitPrice);
    const itemDisc = round2(gross * (Math.max(0, Math.min(100, item.discountPercentage)) / 100));
    const net = round2(gross - itemDisc);
    return { item, gross, itemDisc, net };
  });

  const subTotal = round2(grossLines.reduce((s, l) => s + l.gross, 0));
  const itemDiscountTotal = round2(grossLines.reduce((s, l) => s + l.itemDisc, 0));
  const preOverallNet = round2(subTotal - itemDiscountTotal);
  const overallDisc = round2(preOverallNet * (Math.max(0, Math.min(100, params.overallDiscountPercentage)) / 100));

  let taxableTotal = 0;
  let cgstTotal = 0;
  let sgstTotal = 0;
  let igstTotal = 0;
  let netItemsSum = 0;

  grossLines.forEach((l) => {
    const share = preOverallNet > 0 ? round2((l.net / preOverallNet) * overallDisc) : 0;
    const finalGross = Math.max(0, round2(l.net - share));
    const rate = isTaxInvoice ? Math.max(0, l.item.taxRatePercentage) : 0;

    let taxable = finalGross;
    let totalTax = 0;
    if (isTaxInvoice && rate > 0) {
      if (params.isTaxInclusive) {
        taxable = round2(finalGross / (1 + rate / 100));
        totalTax = round2(finalGross - taxable);
      } else {
        taxable = finalGross;
        totalTax = round2((taxable * rate) / 100);
      }
    }

    let cgst = 0;
    let sgst = 0;
    let igst = 0;
    if (params.isInterState) {
      igst = totalTax;
    } else {
      cgst = round2(totalTax / 2);
      sgst = round2(totalTax - cgst);
    }

    taxableTotal = round2(taxableTotal + taxable);
    cgstTotal = round2(cgstTotal + cgst);
    sgstTotal = round2(sgstTotal + sgst);
    igstTotal = round2(igstTotal + igst);
    netItemsSum = round2(netItemsSum + taxable + totalTax);
  });

  const totalTax = round2(cgstTotal + sgstTotal + igstTotal);
  const rawGrand = round2(netItemsSum + Math.max(0, params.otherCharges));
  const roundedGrand = Math.round(rawGrand);
  const roundOff = round2(roundedGrand - rawGrand);

  return {
    subTotal,
    itemDiscountTotal,
    overallDiscountAmount: overallDisc,
    taxableAmount: taxableTotal,
    cgstAmount: cgstTotal,
    sgstAmount: sgstTotal,
    igstAmount: igstTotal,
    totalTaxAmount: totalTax,
    roundOffAmount: roundOff,
    grandTotal: roundedGrand,
  };
}

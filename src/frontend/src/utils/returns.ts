export type SalesReturnSettlementType = 1 | 2; // 1 = Refund, 2 = Exchange
export type ReturnSettlementDirection = 1 | 2 | 3 | 4; // 1 = RefundToCustomer, 2 = CollectFromCustomer, 3 = EvenExchange, 4 = CustomerCreditAdjustment

export interface SalesReturnItemDto {
  id: string;
  saleItemId?: string | null;
  productVariantId: string;
  productName: string;
  variantName: string;
  sku: string;
  hsnCode?: string | null;
  unitName: string;
  quantity: number;
  unitPrice: number;
  taxRatePercentage: number;
  taxableAmount: number;
  cgstAmount: number;
  sgstAmount: number;
  igstAmount: number;
  totalTaxAmount: number;
  refundAmount: number;
}

export interface SalesReturnSummaryDto {
  id: string;
  returnNumber: string;
  returnDate: string;
  settlementType: SalesReturnSettlementType;
  settlementTypeName: string;
  refundAmount: number;
  exchangeAmount: number;
  netSettlementAmount: number;
  settlementDirection: ReturnSettlementDirection;
  settlementDirectionName: string;
  refundPaymentMethod: number;
  refundPaymentMethodName: string;
  paymentReference?: string | null;
  paymentDetails?: string | null;
  exchangeSaleId?: string | null;
  exchangeInvoiceNumber?: string | null;
  reason: string;
  items: SalesReturnItemDto[];
}

export interface SalesReturnDto extends SalesReturnSummaryDto {
  companyId?: string | null;
  companyLegalName?: string | null;
  companyTradeName?: string | null;
  companyGstin?: string | null;
  companyAddress?: string | null;
  companyPhone?: string | null;
  companyEmail?: string | null;

  branchId: string;
  branchName: string;
  branchCode?: string | null;
  branchAddress?: string | null;
  branchCity?: string | null;
  branchState?: string | null;
  branchStateCode?: string | null;
  branchPhone?: string | null;
  branchEmail?: string | null;

  originalSaleId: string;
  originalInvoiceNumber: string;
  originalInvoiceDate: string;
  originalInvoiceTotal: number;
  customerId?: string | null;
  customerName: string;
  customerPhone?: string | null;
  customerGstin?: string | null;
  customerBillingAddress?: string | null;
  processedByName: string;

  returnItemsTaxable: number;
  returnItemsCgst: number;
  returnItemsSgst: number;
  returnItemsIgst: number;
  returnItemsTotalTax: number;

  originalSale?: any | null;
  exchangeSale?: any | null;
}

export const PAYMENT_METHOD_OPTIONS = [
  { value: 1, label: 'Cash' },
  { value: 2, label: 'UPI / QR' },
  { value: 3, label: 'Card (POS / Bank)' },
  { value: 6, label: 'Bank Transfer / NEFT' },
  { value: 4, label: 'Customer Khata (Credit Note)' },
  { value: 5, label: 'Split (Cash + UPI)' },
];

export function formatPaymentMethodLabel(method: number, name?: string): string {
  switch (method) {
    case 1:
      return 'Cash';
    case 2:
      return 'UPI';
    case 3:
      return 'Card';
    case 4:
      return 'Customer Khata (Credit)';
    case 5:
      return 'Split (Cash + UPI)';
    case 6:
      return 'Bank Transfer / Other';
    default:
      return name || 'Cash';
  }
}

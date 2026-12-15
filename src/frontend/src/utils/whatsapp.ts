import { getBrandUpiId, OFFICIAL_BANK_DETAILS } from '../components/BillBankQrSection';
import { formatBillCompanyName, resolveBrandKey } from '../components/BrandLogo';
import type { SaleInvoice } from '../components/A4InvoiceModal';
import type { EstimateDto } from './estimates';

export const OWNER_WHATSAPP_PHONE = OFFICIAL_BANK_DETAILS.ownerPhone || '9750507565';

export function normalizeWhatsAppDigits(raw?: string | null): string {
  const digits = (raw || '').replace(/\D/g, '');
  if (!digits) return '';
  if (digits.length === 10) return `91${digits}`;
  if (digits.length === 11 && digits.startsWith('0')) return `91${digits.slice(1)}`;
  return digits;
}

export function buildWhatsAppShareUrl(phone: string | undefined | null, text: string): string {
  const normalized = normalizeWhatsAppDigits(phone);
  const encodedText = encodeURIComponent(text);
  if (normalized) {
    return `https://wa.me/${normalized}?text=${encodedText}`;
  }
  return `https://wa.me/?text=${encodedText}`;
}

export function formatInvoiceWhatsAppMessage(invoice: SaleInvoice): string {
  const brand = resolveBrandKey({
    companyCode: invoice.companyCode,
    companyName: invoice.companyTradeName || invoice.companyLegalName || invoice.branchName,
    branchCode: invoice.branchCode,
    gstin: invoice.companyGstin,
  });
  const companyName = formatBillCompanyName(
    invoice.companyTradeName || invoice.companyLegalName || invoice.branchName,
    brand
  );
  const upiId = getBrandUpiId(brand);
  const dateStr = new Date(invoice.invoiceDate).toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
  const docLabel = invoice.documentType === 2 ? 'Cash Memo' : 'Tax Invoice';

  const lines: string[] = [
    `*${companyName}* — ${docLabel}`,
    `Invoice No: *${invoice.invoiceNumber}*`,
    `Date: ${dateStr}`,
  ];

  if (invoice.branchName) {
    lines.push(`Dispatch From: ${invoice.branchName}${invoice.branchCode ? ` (${invoice.branchCode})` : ''}`);
  }
  lines.push(`Customer: ${invoice.customerLegalName || invoice.customerName || 'Walk-in Customer'}`);
  if (invoice.customerDeliveryAddress) {
    lines.push(`Delivery To: ${invoice.customerDeliveryAddress}`);
  }

  lines.push('');
  lines.push('*Items:*');
  (invoice.items || []).slice(0, 15).forEach((item, idx) => {
    lines.push(
      `${idx + 1}. ${item.productName}${item.variantName ? ` (${item.variantName})` : ''} × ${item.quantity} = ₹${Number(item.lineTotal).toFixed(2)}`
    );
  });
  if ((invoice.items || []).length > 15) {
    lines.push(`...and ${(invoice.items || []).length - 15} more item(s)`);
  }

  lines.push('');
  lines.push(`*Total Amount: ₹${Number(invoice.grandTotal).toFixed(2)}*`);
  if ((invoice.balanceDue || 0) > 0) {
    lines.push(`Paid: ₹${Number(invoice.paidAmount || 0).toFixed(2)} | *Balance Due: ₹${Number(invoice.balanceDue).toFixed(2)}*`);
  } else {
    lines.push(`Payment: ${invoice.primaryPaymentMethodName || 'Cash'} (Paid ₹${Number(invoice.paidAmount ?? invoice.grandTotal).toFixed(2)})`);
  }
  lines.push(`UPI ID: ${upiId}`);
  lines.push('Thank you for your business!');

  return lines.join('\n');
}

export function formatEstimateWhatsAppMessage(estimate: EstimateDto): string {
  const brand = resolveBrandKey({
    companyName: estimate.companyTradeName || estimate.companyLegalName || estimate.branchName,
    branchCode: estimate.branchCode || undefined,
    gstin: estimate.companyGstin || undefined,
  });
  const companyName = formatBillCompanyName(
    estimate.companyTradeName || estimate.companyLegalName || estimate.branchName,
    brand
  );
  const upiId = getBrandUpiId(brand);
  const validStr = new Date(estimate.validUntil).toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });

  const lines: string[] = [
    `*${companyName}* — Quotation / Estimate`,
    `Estimate No: *${estimate.estimateNumber}*`,
    `Valid Until: ${validStr}`,
    `Customer: ${estimate.customerLegalName || estimate.customerName}`,
  ];
  if (estimate.customerDeliveryAddress) {
    lines.push(`Delivery To: ${estimate.customerDeliveryAddress}`);
  }

  lines.push('');
  lines.push('*Quoted Items:*');
  (estimate.items || []).slice(0, 15).forEach((item, idx) => {
    lines.push(
      `${idx + 1}. ${item.productName}${item.variantName ? ` (${item.variantName})` : ''} × ${item.quantity} = ₹${Number(item.lineTotal).toFixed(2)}`
    );
  });

  lines.push('');
  lines.push(`*Estimated Total: ₹${Number(estimate.grandTotal).toFixed(2)}*`);
  lines.push(`UPI ID: ${upiId}`);
  lines.push('Note: Estimate / Quotation only — Not a Tax Invoice.');

  return lines.join('\n');
}

export function formatCustomerDueWhatsAppMessage(options: {
  customerName: string;
  phone?: string;
  netBalance: number;
  creditLimit?: number;
  branchOrCompany?: string;
}): string {
  const lines = [
    `*T.S. Tharun Paints / UniTech* — Account Statement`,
    `Customer: *${options.customerName}*`,
    options.branchOrCompany ? `Outlet: ${options.branchOrCompany}` : '',
    `Current Receivable Balance: *₹${Number(options.netBalance || 0).toLocaleString('en-IN', { minimumFractionDigits: 2 })}*`,
    options.creditLimit && options.creditLimit > 0
      ? `Approved Credit Limit: ₹${Number(options.creditLimit).toLocaleString('en-IN')}`
      : '',
    '',
    `UPI Payment IDs:`,
    `• T.S. Tharun Paints: tmb919750507565@tmb`,
    `• UniTech: t.sermaraj2005-3@okicici`,
    'Please reach out at +91 97505 07565 for statement details.',
  ].filter(Boolean);

  return lines.join('\n');
}

export function formatReportWhatsAppMessage(options: {
  title: string;
  scopeLabel?: string;
  periodLabel?: string;
  highlights: string[];
}): string {
  const lines = [
    `*Aditya POS ERP — ${options.title}*`,
    options.scopeLabel ? `Scope: ${options.scopeLabel}` : '',
    options.periodLabel ? `Period: ${options.periodLabel}` : '',
    '',
    ...options.highlights,
  ].filter(Boolean);

  return lines.join('\n');
}

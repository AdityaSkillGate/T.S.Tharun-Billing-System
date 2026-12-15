import React, { useState } from 'react';
import { Printer, X, FileCheck2, RotateCcw, MessageCircle, Pencil } from 'lucide-react';
import BrandLogo, {
  BillCompanyWordmark,
  formatBillCompanyName,
  resolveBrandKey,
} from './BrandLogo';
import {
  BillBankQrSection,
  BillItemsColGroup,
  BillPartnersStrip,
  OFFICIAL_BANK_DETAILS,
  printDocumentElement,
} from './BillBankQrSection';
import WhatsAppShareModal from './WhatsAppShareModal';
import { formatInvoiceWhatsAppMessage } from '../utils/whatsapp';

export interface SaleItem {
  id?: string;
  productName: string;
  variantName?: string;
  sku?: string;
  barcode?: string;
  hsnCode?: string;
  unitName?: string;
  quantity: number;
  unitPrice: number;
  discountPercentage?: number;
  discountAmount?: number;
  taxRatePercentage?: number;
  taxableAmount: number;
  cgstPercentage?: number;
  cgstAmount?: number;
  sgstPercentage?: number;
  sgstAmount?: number;
  igstPercentage?: number;
  igstAmount?: number;
  totalTaxAmount?: number;
  lineTotal: number;
  returnedQuantity?: number;
  returnedAmount?: number;
  remainingReturnableQuantity?: number;
}

export interface SaleInvoice {
  id?: string;
  invoiceNumber: string;
  invoiceDate: string | Date;
  documentType?: number;
  documentTypeName?: string;
  statusName?: string;

  branchName?: string;
  branchCode?: string;
  branchAddress?: string;
  branchCity?: string;
  branchState?: string;
  branchStateCode?: string;
  branchPincode?: string;
  branchPhone?: string;
  branchEmail?: string;

  companyCode?: string;
  companyLegalName?: string;
  companyTradeName?: string;
  companyGstin?: string;
  companyPan?: string;
  companyAddress?: string;
  companyPhone?: string;
  companyEmail?: string;
  companyStateCode?: string;

  counterName?: string;
  cashierName?: string;

  customerName: string;
  customerLegalName?: string;
  customerTradeName?: string;
  customerPhone?: string;
  customerGstin?: string;
  customerAddress?: string;
  customerBillingAddress?: string;
  customerDeliveryAddress?: string;
  customerVerificationStatusSnapshot?: string;

  subTotal: number;
  itemDiscountTotal?: number;
  billDiscountPercentage?: number;
  billDiscountAmount?: number;
  totalDiscountAmount?: number;
  taxableAmount: number;
  cgstAmount?: number;
  sgstAmount?: number;
  igstAmount?: number;
  totalTaxAmount?: number;
  roundOffAmount?: number;
  grandTotal: number;
  paidAmount?: number;
  changeGiven?: number;
  balanceDue?: number;

  primaryPaymentMethodName?: string;
  notes?: string;

  returnedAmount?: number;
  netActiveTotal?: number;
  returns?: Array<{
    id: string;
    returnNumber: string;
    returnDate: string;
    settlementType: number;
    settlementTypeName: string;
    refundAmount: number;
    exchangeAmount: number;
    netSettlementAmount: number;
    settlementDirectionName: string;
    refundPaymentMethodName: string;
    paymentReference?: string | null;
    paymentDetails?: string | null;
    exchangeInvoiceNumber?: string | null;
    reason?: string;
  }>;

  items: SaleItem[];
  payments?: Array<{
    paymentMethodName: string;
    amount: number;
    referenceNumber?: string;
  }>;
}

interface A4InvoiceModalProps {
  invoice: SaleInvoice;
  onClose: () => void;
  autoPrint?: boolean;
  onReturnOrExchange?: (invoice: SaleInvoice) => void;
  onEditBill?: (invoice: SaleInvoice) => void;
}

export function numberToWordsIndian(num: number): string {
  if (!num || isNaN(num) || num === 0) return 'Rupees Zero Only';
  const a = [
    '', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight', 'Nine', 'Ten',
    'Eleven', 'Twelve', 'Thirteen', 'Fourteen', 'Fifteen', 'Sixteen', 'Seventeen', 'Eighteen', 'Nineteen'
  ];
  const b = ['', '', 'Twenty', 'Thirty', 'Forty', 'Fifty', 'Sixty', 'Seventy', 'Eighty', 'Ninety'];

  const convertTwoDigits = (n: number): string => {
    if (n < 20) return a[n];
    return b[Math.floor(n / 10)] + (n % 10 !== 0 ? ' ' + a[n % 10] : '');
  };

  const convertThreeDigits = (n: number): string => {
    let str = '';
    if (Math.floor(n / 100) > 0) {
      str += a[Math.floor(n / 100)] + ' Hundred ';
    }
    const rem = n % 100;
    if (rem > 0) {
      str += convertTwoDigits(rem);
    }
    return str.trim();
  };

  const intPart = Math.floor(Math.abs(num));
  const decPart = Math.round((Math.abs(num) - intPart) * 100);

  const crore = Math.floor(intPart / 10000000);
  const lakh = Math.floor((intPart % 10000000) / 100000);
  const thousand = Math.floor((intPart % 100000) / 1000);
  const hundred = intPart % 1000;

  let result = '';
  if (crore > 0) result += convertThreeDigits(crore) + ' Crore ';
  if (lakh > 0) result += convertTwoDigits(lakh) + ' Lakh ';
  if (thousand > 0) result += convertTwoDigits(thousand) + ' Thousand ';
  if (hundred > 0) result += convertThreeDigits(hundred) + ' ';

  result = result.trim();
  let finalStr = 'Rupees ' + (result.length > 0 ? result : 'Zero');
  if (decPart > 0) {
    finalStr += ' and ' + convertTwoDigits(decPart) + ' Paise';
  }
  return finalStr + ' Only';
}

export function formatCompactUnit(unit?: string | null): string {
  const u = (unit || 'Nos').trim();
  const lower = u.toLowerCase();
  if (lower === 'piece' || lower === 'pieces') return 'Pcs';
  if (lower === 'kilogram' || lower === 'kilograms') return 'Kg';
  if (lower === 'litre' || lower === 'litres' || lower === 'liter' || lower === 'liters') return 'Ltr';
  if (lower === 'metre' || lower === 'meter' || lower === 'metres' || lower === 'meters') return 'Mtr';
  if (lower === 'packet' || lower === 'packets') return 'Pkt';
  if (lower === 'bag' || lower === 'bags') return 'Bag';
  return u;
}

export const A4InvoiceModal: React.FC<A4InvoiceModalProps> = ({
  invoice,
  onClose,
  autoPrint = false,
  onReturnOrExchange,
  onEditBill,
}) => {
  const items = invoice.items || [];
  const [showWhatsAppModal, setShowWhatsAppModal] = useState(false);

  const handlePrint = () => {
    printDocumentElement(
      'a4-invoice-print-area',
      'aditya-pos-print-frame',
      `Invoice - ${invoice.invoiceNumber || 'Bill'}`
    );
  };

  React.useEffect(() => {
    if (autoPrint) {
      const timer = setTimeout(() => {
        handlePrint();
      }, 400);
      return () => clearTimeout(timer);
    }
  }, [autoPrint]);

  const tradeName = invoice.companyTradeName || invoice.branchName || 'Billing Outlet';
  const legalName = invoice.companyLegalName || '';
  const gstin = invoice.companyGstin || '';
  const brandKey = resolveBrandKey({
    companyCode: invoice.companyCode,
    companyName: tradeName || legalName,
    branchCode: invoice.branchCode,
    gstin,
  });
  const displayCompanyName = formatBillCompanyName(tradeName || legalName, brandKey);
  const borderClass = 'border-slate-800';
  const divideClass = 'divide-slate-800';
  const themeText = 'text-slate-900';
  const themeMutedText = 'text-slate-600';

  const pan = invoice.companyPan || '';
  const branchName = invoice.branchName || '';
  const address = invoice.branchAddress || invoice.companyAddress || '';
  const city = invoice.branchCity || '';
  const state = invoice.branchState || 'Tamil Nadu';
  const stateCode = invoice.branchStateCode || invoice.companyStateCode || '33';
  const pincode = invoice.branchPincode || '';
  const phone = invoice.branchPhone || invoice.companyPhone || '';
  const email = invoice.branchEmail || invoice.companyEmail || '';

  const docTypeName = invoice.documentTypeName || (invoice.documentType === 1 ? 'GST Tax Invoice' : 'Retail Cash Memo');
  const isTaxInvoice = invoice.documentType === 1 || (invoice.documentType !== 2 && docTypeName.toLowerCase().includes('tax'));
  const isInterState =
    isTaxInvoice &&
    Number(invoice.igstAmount || 0) > 0 &&
    Number(invoice.cgstAmount || 0) === 0 &&
    Number(invoice.sgstAmount || 0) === 0;

  const totalDiscount = (invoice.itemDiscountTotal || 0) + (invoice.billDiscountAmount || 0);
  const hasAnyItemDiscount = items.some((i) => Number(i.discountAmount || 0) > 0);
  const grandTotalWords = numberToWordsIndian(invoice.grandTotal || 0);
  const totalQty = items.reduce((acc, curr) => acc + Number(curr.quantity || 0), 0);
  const returnsList = invoice.returns || [];
  const totalReturnedAmount = Number(
    invoice.returnedAmount ?? returnsList.reduce((sum, r) => sum + Number(r.refundAmount || 0), 0)
  );
  const netActiveTotal = Math.max(0, Number(invoice.netActiveTotal ?? (Number(invoice.grandTotal || 0) - totalReturnedAmount)));
  const canReturn =
    Boolean(onReturnOrExchange) &&
    invoice.id &&
    invoice.statusName !== 'Cancelled' &&
    invoice.statusName !== 'Held' &&
    invoice.statusName !== 'Refunded';
  const canEditBill =
    Boolean(onEditBill) &&
    Boolean(invoice.id) &&
    invoice.statusName !== 'Cancelled' &&
    invoice.statusName !== 'Held' &&
    returnsList.length === 0;

  const invoiceDateObj = new Date(invoice.invoiceDate);
  const formattedDate = invoiceDateObj.toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
  const formattedTime = invoiceDateObj.toLocaleTimeString('en-IN', {
    hour: '2-digit',
    minute: '2-digit',
    hour12: true,
  });

  const branchAddressSummary = [
    address,
    city,
    state ? `${state}${pincode ? ` - ${pincode}` : ''}` : pincode,
  ]
    .filter(Boolean)
    .join(', ');
  const mainBranchAddress = invoice.companyAddress || branchAddressSummary;
  const headerPhone = invoice.companyPhone || phone;
  const headerEmail = invoice.companyEmail || email;
  const dispatchFromLabel = [
    branchName ? `${branchName}${invoice.branchCode ? ` (${invoice.branchCode})` : ''}` : '',
    branchAddressSummary,
  ]
    .filter(Boolean)
    .join(' · ');

  return (
    <div id="a4-modal-root" className="fixed inset-0 bg-slate-900/80 backdrop-blur-sm z-[60] flex items-center justify-center p-2 sm:p-4 overflow-y-auto">
      <style data-modal-print-style="true">
        {`
          @media print {
            body > * {
              visibility: hidden !important;
            }
            #a4-modal-root, #a4-modal-root * {
              visibility: visible !important;
            }
            #a4-modal-root {
              position: absolute !important;
              left: 0 !important;
              top: 0 !important;
              width: 100% !important;
              height: auto !important;
              overflow: visible !important;
              background: transparent !important;
              padding: 0 !important;
              margin: 0 !important;
            }
            .print\\:hidden {
              display: none !important;
            }
            .overflow-y-auto, .overflow-auto, .overflow-hidden, .max-h-\\[96vh\\] {
              overflow: visible !important;
              max-height: none !important;
              height: auto !important;
              padding: 0 !important;
              background: transparent !important;
            }
            #a4-modal-root > div {
              box-shadow: none !important;
              border: none !important;
              border-radius: 0 !important;
              max-width: 100% !important;
              width: 100% !important;
            }
            #a4-invoice-print-area {
              position: static !important;
              width: 100% !important;
              max-width: 190mm !important;
              min-height: 264mm !important;
              margin: 0 auto !important;
              padding: 4mm 2mm 2mm 2mm !important;
              border: none !important;
              box-shadow: none !important;
              border-radius: 0 !important;
              display: flex !important;
              flex-direction: column !important;
              overflow: hidden !important;
            }
            table { page-break-inside: auto; }
            thead { display: table-header-group; }
            tfoot { display: table-row-group; }
            tr, .avoid-break {
              break-inside: avoid !important;
              page-break-inside: avoid !important;
            }
            @page {
              size: A4 portrait;
              margin: 12mm 10mm 10mm 10mm;
            }
          }
        `}
      </style>

      {/* Main Modal Wrapper */}
      <div className="bg-white rounded-2xl shadow-2xl max-w-5xl w-full flex flex-col max-h-[96vh] overflow-hidden border border-slate-200">
        {/* Modal Top Control Bar (Hidden in Print) */}
        <div className="px-6 py-3 bg-slate-900 text-white flex items-center justify-between shrink-0 print:hidden border-b border-slate-800">
          <div className="flex items-center space-x-3">
            <span className="p-2 bg-indigo-600 rounded-xl text-white">
              <FileCheck2 className="w-5 h-5" />
            </span>
            <div>
              <div className="flex items-center space-x-2">
                <h3 className="text-sm font-bold tracking-tight">
                  {isTaxInvoice ? 'GST Tax Invoice Print Preview (A4 Compact)' : 'Retail Cash Memo Print Preview (A4 Compact)'}
                </h3>
                <span className="text-[10px] bg-emerald-500/20 text-emerald-300 px-2 py-0.5 rounded font-mono font-semibold border border-emerald-500/30">
                  A4 Single-Page Fit
                </span>
              </div>
              <p className="text-xs text-slate-400">
                {isTaxInvoice ? 'Invoice' : 'Cash Memo'} #{invoice.invoiceNumber} · {branchName}
              </p>
            </div>
          </div>

          <div className="flex items-center space-x-2">
            {canEditBill && onEditBill && (
              <button
                onClick={() => onEditBill(invoice)}
                className="px-3 py-2 bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold rounded-xl text-xs flex items-center space-x-1.5 shadow-md transition cursor-pointer"
              >
                <Pencil className="w-3.5 h-3.5" />
                <span>Edit Bill</span>
              </button>
            )}
            <button
              onClick={() => setShowWhatsAppModal(true)}
              className="px-3 py-2 bg-emerald-600 hover:bg-emerald-500 text-white font-bold rounded-xl text-xs flex items-center space-x-1.5 shadow-md transition cursor-pointer"
            >
              <MessageCircle className="w-3.5 h-3.5" />
              <span>WhatsApp</span>
            </button>
            {canReturn && onReturnOrExchange && (
              <button
                onClick={() => onReturnOrExchange(invoice)}
                className="px-3 py-2 bg-rose-600 hover:bg-rose-500 text-white font-bold rounded-xl text-xs flex items-center space-x-1.5 shadow-md transition cursor-pointer"
              >
                <RotateCcw className="w-3.5 h-3.5" />
                <span>Return / Exchange</span>
              </button>
            )}
            <button
              onClick={handlePrint}
              className="px-4 py-2 bg-indigo-600 hover:bg-indigo-500 text-white font-bold rounded-xl text-xs flex items-center space-x-1.5 shadow-md shadow-indigo-600/30 transition cursor-pointer"
            >
              <Printer className="w-4 h-4" />
              <span>{isTaxInvoice ? 'Print A4 Invoice' : 'Print Cash Memo'}</span>
            </button>
            <button
              onClick={onClose}
              className="p-2 text-slate-400 hover:text-white hover:bg-slate-800 rounded-xl transition cursor-pointer"
              title="Close Preview"
            >
              <X className="w-5 h-5" />
            </button>
          </div>
        </div>

        {/* Scrollable A4 Document View Area */}
        <div className="flex-1 overflow-auto p-4 sm:p-6 bg-slate-100/80">
          {/* Compact Full-Page A4 Sheet Container */}
          <div
            id="a4-invoice-print-area"
            className={`w-[210mm] max-w-full min-h-[264mm] mx-auto flex flex-col bg-white p-[7mm] pt-[8mm] shadow-xl border border-slate-300 text-[10px] leading-tight font-sans ${themeText}`}
          >
            {!gstin && isTaxInvoice && (
              <div className="mb-2 p-2 bg-amber-50 border border-amber-300 rounded text-amber-900 text-[10px] font-medium shrink-0">
                <strong>Notice:</strong> GSTIN is not configured for this branch/company. Please update Master Settings.
              </div>
            )}

            {/* Seller Header: Centered Logo & 3-Line Tamil Lockup for T.S. Tharun Paints; Left-Aligned for UniTech */}
            {brandKey === 'THARUN' ? (
              <div className="grid grid-cols-12 items-start gap-2 pb-1.5 shrink-0">
                <div className="col-span-3 text-[9px] leading-[1.3] pt-0.5 text-slate-600">
                  <div className="font-bold text-slate-800 uppercase tracking-tight">
                    {branchName || 'T.S. Tharun Paints'}
                  </div>
                  {invoice.branchCode && (
                    <div className="font-mono text-[8.5px] font-semibold text-indigo-700">
                      Branch: {invoice.branchCode}
                    </div>
                  )}
                </div>

                <div className="col-span-6 flex flex-col items-center text-center min-w-0">
                  <div className="flex items-center justify-center gap-2.5">
                    <BrandLogo
                      companyCode={invoice.companyCode}
                      companyName={displayCompanyName}
                      branchCode={invoice.branchCode}
                      gstin={gstin}
                      size="md"
                    />
                    <BillCompanyWordmark brand={brandKey} centered />
                  </div>
                  {mainBranchAddress && (
                    <div className="text-[8.75px] leading-[1.25] mt-1 text-slate-700 text-center">
                      <span className="font-semibold">Main Office: </span>
                      {mainBranchAddress}
                    </div>
                  )}
                </div>

                <div className={`col-span-3 text-right text-[9px] leading-[1.3] pt-0.5 min-w-0 ${themeText}`}>
                  <div>
                    <span className={themeMutedText}>Name : </span>
                    <strong className="font-bold">{OFFICIAL_BANK_DETAILS.contactName}</strong>
                  </div>
                  {headerPhone && (
                    <div>
                      <span className={themeMutedText}>Phone : </span>
                      <strong className="font-semibold">{headerPhone}</strong>
                    </div>
                  )}
                  {headerEmail && (
                    <div className="break-all">
                      <span className={themeMutedText}>Email : </span>
                      <strong className="font-medium">{headerEmail}</strong>
                    </div>
                  )}
                </div>
              </div>
            ) : (
              <div className="flex items-start justify-between gap-2 pb-1.5 shrink-0">
                <div className="flex items-start gap-2.5 min-w-0 flex-1">
                  <BrandLogo
                    companyCode={invoice.companyCode}
                    companyName={displayCompanyName}
                    branchCode={invoice.branchCode}
                    gstin={gstin}
                    size="md"
                  />
                  <div className="min-w-0">
                    <BillCompanyWordmark brand={brandKey} />
                    <div className="text-[8.75px] leading-[1.25] mt-0.5 text-slate-700 break-words">
                      <span className="font-semibold">Main Branch / Head Office: </span>
                      {mainBranchAddress}
                    </div>
                  </div>
                </div>

                <div className={`text-right text-[9px] leading-[1.3] shrink-0 max-w-[36%] ${themeText}`}>
                  <div>
                    <span className={themeMutedText}>Name : </span>
                    <strong className="font-bold">{OFFICIAL_BANK_DETAILS.contactName}</strong>
                  </div>
                  {headerPhone && (
                    <div>
                      <span className={themeMutedText}>Phone : </span>
                      <strong className="font-semibold">{headerPhone}</strong>
                    </div>
                  )}
                  {headerEmail && (
                    <div className="break-all">
                      <span className={themeMutedText}>Email : </span>
                      <strong className="font-medium">{headerEmail}</strong>
                    </div>
                  )}
                </div>
              </div>
            )}

            {/* Main Boxed Document Frame (stretches full printable height with extra space in center items table) */}
            <div className={`flex-1 flex flex-col border ${borderClass} ${divideClass} divide-y`}>
              {/* GSTIN / Document Title / Copy Bar */}
              <div className="grid grid-cols-12 items-center px-2 py-1 bg-slate-100 shrink-0">
                <div className="col-span-4 text-[9.5px] font-bold">
                  {isTaxInvoice ? (
                    <>
                      <span>GSTIN : </span>
                      <span className="font-mono tracking-tight">{gstin || 'NOT CONFIGURED'}</span>
                      {pan && <span className="ml-2 font-normal text-[8.5px]">(PAN: {pan})</span>}
                    </>
                  ) : (
                    <span className="uppercase tracking-wide">Non-GST Retail Bill</span>
                  )}
                </div>
                <div className="col-span-4 text-center font-black text-[12px] tracking-wider uppercase text-slate-900">
                  {isTaxInvoice ? 'TAX INVOICE' : 'RETAIL CASH MEMO'}
                </div>
                <div className="col-span-4 text-right text-[8.5px] font-bold uppercase tracking-wide">
                  ORIGINAL FOR RECIPIENT
                </div>
              </div>

              {/* Customer Detail & Invoice Metadata Grid */}
              <div className={`grid grid-cols-12 ${divideClass} divide-x text-[9.5px] leading-[1.25] shrink-0`}>
                {/* Left: Customer Detail */}
                <div className="col-span-7 px-2 py-1.5">
                  <div className={`text-[8.5px] font-bold uppercase tracking-wider border-b pb-0.5 mb-1 ${borderClass} ${themeMutedText}`}>
                    Customer Detail
                  </div>
                  <div className="space-y-0.5">
                    <div className="flex">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>M/S</span>
                      <span className="font-bold">
                        {invoice.customerLegalName || invoice.customerName || 'Walk-in Cash Customer'}
                        {invoice.customerTradeName &&
                          invoice.customerTradeName.trim().toLowerCase() !==
                            (invoice.customerLegalName || invoice.customerName || '').trim().toLowerCase() && (
                            <span className="font-normal"> ({invoice.customerTradeName})</span>
                          )}
                      </span>
                    </div>
                    <div className="flex">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Billing Addr</span>
                      <span className="leading-snug break-words">
                        {invoice.customerBillingAddress || invoice.customerAddress || 'Local Over-the-counter sale'}
                      </span>
                    </div>
                    <div className="flex border-t border-slate-300 pt-0.5 mt-0.5">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Delivery To</span>
                      <span className="leading-snug font-semibold break-words">
                        {invoice.customerDeliveryAddress?.trim()
                          ? invoice.customerDeliveryAddress
                          : (invoice.customerBillingAddress || invoice.customerAddress || 'Same as Billing / Counter Pickup')}
                      </span>
                    </div>
                    <div className="flex flex-wrap gap-x-4">
                      <div className="flex">
                        <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Phone</span>
                        <span className="font-semibold">{invoice.customerPhone || '—'}</span>
                      </div>
                      {isTaxInvoice && (
                        <div>
                          <span className={`font-medium ${themeMutedText}`}>GSTIN : </span>
                          <span className="font-mono font-bold">{invoice.customerGstin || 'Unregistered / Consumer'}</span>
                        </div>
                      )}
                    </div>
                    <div className="flex flex-wrap gap-x-4">
                      <div className="flex">
                        <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Supply</span>
                        <span className="font-medium">{state} ({stateCode})</span>
                      </div>
                      {isTaxInvoice && (
                        <div>
                          <span className={`font-medium ${themeMutedText}`}>Reverse Charge : </span>
                          <span className="font-medium">No</span>
                        </div>
                      )}
                    </div>
                  </div>
                </div>

                {/* Right: Invoice No, Date & Payment Meta */}
                <div className="col-span-5 px-2 py-1.5 flex flex-col justify-center space-y-0.5">
                  <div className="flex justify-between items-baseline">
                    <span className={`font-medium ${themeMutedText}`}>{isTaxInvoice ? 'Invoice No.' : 'Memo No.'}</span>
                    <span className="font-mono font-black text-[11px] tracking-tight">{invoice.invoiceNumber}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className={`font-medium ${themeMutedText}`}>{isTaxInvoice ? 'Invoice Date' : 'Memo Date'}</span>
                    <span className="font-bold">{formattedDate} · {formattedTime}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className={`font-medium ${themeMutedText}`}>Payment Mode</span>
                    <span className="font-bold uppercase">
                      {invoice.primaryPaymentMethodName || 'CASH'} · {invoice.statusName || 'COMPLETED'}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className={`font-medium ${themeMutedText}`}>Counter / By</span>
                    <span className="font-medium truncate max-w-[160px] text-right">
                      {invoice.counterName || 'Counter 01'} · {invoice.cashierName || 'Staff'}
                    </span>
                  </div>
                </div>
              </div>

              {/* Dispatch From Branch Strip */}
              {dispatchFromLabel && (
                <div className="px-2 py-1 bg-slate-50 text-[8.75px] leading-snug flex flex-wrap items-center justify-between gap-2 shrink-0">
                  <div>
                    <span className={`font-bold uppercase tracking-wider mr-1.5 ${themeMutedText}`}>Dispatch From :</span>
                    <span className="font-semibold text-slate-900">{dispatchFromLabel}</span>
                  </div>
                  {phone && (
                    <span className="font-mono text-[8.5px] text-slate-600 shrink-0">
                      Branch Ph: {phone}
                    </span>
                  )}
                </div>
              )}

              {/* Items Table: split into fixed-height Items, flex-1 Vertical Spacer, and fixed-height Total row so Print never stretches Total */}
              <div className="flex-1 flex flex-col min-h-[70mm]">
                <table className="w-full border-collapse table-fixed text-[8.75px] leading-[1.2] shrink-0">
                  <BillItemsColGroup showDisc={hasAnyItemDiscount} showGst={isTaxInvoice} isInterState={isInterState} />
                  <thead>
                    <tr className={`bg-slate-100 text-slate-900 font-bold border-b ${borderClass}`}>
                      <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1 text-center border-r ${borderClass}`}>Sr.</th>
                      <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1.5 text-left border-r ${borderClass}`}>Name of Product / Service</th>
                      <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1 text-center border-r ${borderClass}`}>HSN</th>
                      <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1 text-right border-r ${borderClass}`}>Qty</th>
                      <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1 text-center border-r ${borderClass}`}>Unit</th>
                      <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1 text-right border-r ${borderClass}`}>Rate</th>
                      {hasAnyItemDiscount && (
                        <th rowSpan={isTaxInvoice ? 2 : 1} className={`py-1 px-1 text-right border-r ${borderClass}`}>Disc</th>
                      )}
                      {isTaxInvoice && (
                        <th rowSpan={2} className={`py-1 px-1 text-right border-r ${borderClass}`}>Taxable</th>
                      )}
                      {isTaxInvoice && !isInterState && (
                        <>
                          <th colSpan={2} className={`py-0.5 px-1 text-center border-r border-b ${borderClass}`}>CGST</th>
                          <th colSpan={2} className={`py-0.5 px-1 text-center border-r border-b ${borderClass}`}>SGST</th>
                        </>
                      )}
                      {isTaxInvoice && isInterState && (
                        <th colSpan={2} className={`py-0.5 px-1 text-center border-r border-b ${borderClass}`}>IGST</th>
                      )}
                      <th rowSpan={isTaxInvoice ? 2 : 1} className="py-1 px-1.5 text-right">Total</th>
                    </tr>
                    {isTaxInvoice && (
                      <tr className={`bg-slate-100 text-slate-900 font-semibold text-[8px] border-b ${borderClass}`}>
                        {!isInterState ? (
                          <>
                            <th className={`py-0.5 px-1 text-center border-l border-r ${borderClass}`}>%</th>
                            <th className={`py-0.5 px-1 text-right border-r ${borderClass}`}>Amt</th>
                            <th className={`py-0.5 px-1 text-center border-r ${borderClass}`}>%</th>
                            <th className={`py-0.5 px-1 text-right border-r ${borderClass}`}>Amt</th>
                          </>
                        ) : (
                          <>
                            <th className={`py-0.5 px-1 text-center border-l border-r ${borderClass}`}>%</th>
                            <th className={`py-0.5 px-1 text-right border-r ${borderClass}`}>Amt</th>
                          </>
                        )}
                      </tr>
                    )}
                  </thead>

                  <tbody className="divide-y divide-slate-200 border-b border-slate-200">
                    {items.map((item, idx) => {
                      const cgst = isTaxInvoice ? Number(item.cgstAmount ?? 0) : 0;
                      const sgst = isTaxInvoice ? Number(item.sgstAmount ?? 0) : 0;
                      const igst = isTaxInvoice ? Number(item.igstAmount ?? 0) : 0;
                      const cgstPct = item.cgstPercentage ?? (item.taxRatePercentage ? item.taxRatePercentage / 2 : 0);
                      const sgstPct = item.sgstPercentage ?? (item.taxRatePercentage ? item.taxRatePercentage / 2 : 0);
                      const igstPct = item.igstPercentage ?? (item.taxRatePercentage ?? 0);
                      const unitShort = formatCompactUnit(item.unitName);
                      const qtyFormatted = Number(item.quantity).toFixed(
                        unitShort === 'Mtr' || unitShort === 'Ltr' || unitShort === 'Kg' ? 2 : 0
                      );
                      const showVariant =
                        item.variantName &&
                        item.variantName.trim() !== '' &&
                        item.variantName.trim().toLowerCase() !== item.productName.trim().toLowerCase();
                      const returnedQty = Number(item.returnedQuantity || 0);
                      const returnedAmt = Number(item.returnedAmount || 0);
                      const isFullyReturned = returnedQty > 0 && returnedQty >= Number(item.quantity || 0) - 0.001;
                      const isPartiallyReturned = returnedQty > 0 && !isFullyReturned;
                      const retQtyFormatted = returnedQty.toFixed(
                        unitShort === 'Mtr' || unitShort === 'Ltr' || unitShort === 'Kg' ? 2 : 0
                      );

                      return (
                        <tr
                          key={item.id || idx}
                          className={`divide-x divide-slate-300 align-middle ${
                            isFullyReturned ? 'bg-rose-50/40 text-rose-800' : ''
                          }`}
                        >
                          <td className={`py-[3px] px-1 text-center font-mono ${isFullyReturned ? 'text-rose-700' : themeMutedText}`}>{idx + 1}</td>
                          <td className="py-[3px] px-1.5">
                            <span className={`font-semibold ${isFullyReturned ? 'line-through' : ''}`}>{item.productName}</span>
                            {showVariant && (
                              <span className={`${isFullyReturned ? 'line-through text-rose-700' : themeMutedText} font-normal`}> — {item.variantName}</span>
                            )}
                            {isFullyReturned && (
                              <span className="ml-1.5 inline-block px-1 py-0 bg-rose-100 text-rose-800 border border-rose-300 rounded text-[7.5px] font-black uppercase">
                                RETURNED (-₹{returnedAmt.toFixed(2)})
                              </span>
                            )}
                            {isPartiallyReturned && (
                              <div className="text-[8px] font-semibold text-rose-700 leading-tight mt-0.5">
                                <span className="line-through">
                                  Returned {retQtyFormatted} {unitShort} (-₹{returnedAmt.toFixed(2)})
                                </span>{' '}
                                <span className="text-emerald-700 font-bold">
                                  · Active: {(Number(item.quantity) - returnedQty).toFixed(unitShort === 'Mtr' || unitShort === 'Ltr' || unitShort === 'Kg' ? 2 : 0)}
                                </span>
                              </div>
                            )}
                          </td>
                          <td className={`py-[3px] px-1 text-center font-mono ${isFullyReturned ? 'line-through' : ''}`}>{item.hsnCode || '3208'}</td>
                          <td className={`py-[3px] px-1 text-right font-mono font-semibold ${isFullyReturned ? 'line-through' : ''}`}>{qtyFormatted}</td>
                          <td className={`py-[3px] px-1 text-center text-[8.5px] ${isFullyReturned ? 'line-through' : ''}`}>{unitShort}</td>
                          <td className={`py-[3px] px-1 text-right font-mono ${isFullyReturned ? 'line-through' : ''}`}>{Number(item.unitPrice).toFixed(2)}</td>
                          {hasAnyItemDiscount && (
                            <td className={`py-[3px] px-1 text-right font-mono ${isFullyReturned ? 'line-through' : ''}`}>
                              {item.discountAmount && item.discountAmount > 0 ? Number(item.discountAmount).toFixed(2) : '—'}
                            </td>
                          )}
                          {isTaxInvoice && (
                            <td className={`py-[3px] px-1 text-right font-mono font-medium ${isFullyReturned ? 'line-through' : ''}`}>
                              {Number(item.taxableAmount).toFixed(2)}
                            </td>
                          )}
                          {isTaxInvoice && !isInterState && (
                            <>
                              <td className={`py-[3px] px-1 text-center font-mono text-[8.5px] ${themeMutedText} ${isFullyReturned ? 'line-through' : ''}`}>{cgstPct}</td>
                              <td className={`py-[3px] px-1 text-right font-mono ${isFullyReturned ? 'line-through' : ''}`}>{cgst.toFixed(2)}</td>
                              <td className={`py-[3px] px-1 text-center font-mono text-[8.5px] ${themeMutedText} ${isFullyReturned ? 'line-through' : ''}`}>{sgstPct}</td>
                              <td className={`py-[3px] px-1 text-right font-mono ${isFullyReturned ? 'line-through' : ''}`}>{sgst.toFixed(2)}</td>
                            </>
                          )}
                          {isTaxInvoice && isInterState && (
                            <>
                              <td className={`py-[3px] px-1 text-center font-mono text-[8.5px] ${themeMutedText} ${isFullyReturned ? 'line-through' : ''}`}>{igstPct}</td>
                              <td className={`py-[3px] px-1 text-right font-mono ${isFullyReturned ? 'line-through' : ''}`}>{igst.toFixed(2)}</td>
                            </>
                          )}
                          <td className={`py-[3px] px-1.5 text-right font-mono font-bold ${isFullyReturned ? 'line-through' : ''}`}>
                            {Number(item.lineTotal).toFixed(2)}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>

                {/* Dedicated expandable vertical-divider spacer so leftover A4 space stays strictly above Total row */}
                <div className="flex-1 flex flex-col min-h-[8mm]">
                  <table className="w-full border-collapse table-fixed flex-1" style={{ height: '100%' }}>
                    <BillItemsColGroup showDisc={hasAnyItemDiscount} showGst={isTaxInvoice} isInterState={isInterState} />
                    <tbody>
                      <tr className="divide-x divide-slate-300 text-transparent select-none" style={{ height: '100%' }} aria-hidden="true">
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        {hasAnyItemDiscount && <td className="p-0">&nbsp;</td>}
                        {isTaxInvoice && <td className="p-0">&nbsp;</td>}
                        {isTaxInvoice && !isInterState && (
                          <>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                          </>
                        )}
                        {isTaxInvoice && isInterState && (
                          <>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                          </>
                        )}
                        <td className="p-0">&nbsp;</td>
                      </tr>
                    </tbody>
                  </table>
                </div>

                {/* Compact non-stretching Totals Row */}
                <table className={`w-full border-collapse table-fixed text-[8.75px] leading-[1.2] shrink-0 border-t ${borderClass}`}>
                  <BillItemsColGroup showDisc={hasAnyItemDiscount} showGst={isTaxInvoice} isInterState={isInterState} />
                  <tbody>
                    <tr className={`bg-slate-100 font-bold ${divideClass} divide-x`}>
                      <td colSpan={3} className="py-1 px-1.5 text-right uppercase text-[8.5px]">
                        Total ({items.length} {items.length === 1 ? 'item' : 'items'})
                      </td>
                      <td className="py-1 px-1 text-right font-mono">{totalQty.toFixed(0)}</td>
                      <td></td>
                      <td></td>
                      {hasAnyItemDiscount && (
                        <td className="py-1 px-1 text-right font-mono">
                          {Number(invoice.itemDiscountTotal || 0).toFixed(2)}
                        </td>
                      )}
                      {isTaxInvoice && (
                        <td className="py-1 px-1 text-right font-mono">
                          {Number(invoice.taxableAmount).toFixed(2)}
                        </td>
                      )}
                      {isTaxInvoice && !isInterState && (
                        <>
                          <td></td>
                          <td className="py-1 px-1 text-right font-mono">{Number(invoice.cgstAmount || 0).toFixed(2)}</td>
                          <td></td>
                          <td className="py-1 px-1 text-right font-mono">{Number(invoice.sgstAmount || 0).toFixed(2)}</td>
                        </>
                      )}
                      {isTaxInvoice && isInterState && (
                        <>
                          <td></td>
                          <td className="py-1 px-1 text-right font-mono">{Number(invoice.igstAmount || 0).toFixed(2)}</td>
                        </>
                      )}
                      <td className="py-1 px-1.5 text-right font-mono font-black">
                        {Number(invoice.subTotal).toFixed(2)}
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>

              {/* Bottom 2-Column Block: Words + Bank Details & UPI QR + Terms | Totals + Signatory */}
              <div className={`grid grid-cols-12 ${divideClass} divide-x avoid-break shrink-0`}>
                {/* Left 7 Cols */}
                <div className={`col-span-7 ${divideClass} divide-y flex flex-col justify-between`}>
                  <div className="px-2 py-1">
                    <div className={`text-center font-bold text-[8.5px] uppercase tracking-wider border-b pb-0.5 mb-0.5 ${borderClass} ${themeMutedText}`}>
                      Total in words
                    </div>
                    <div className="text-[9.5px] font-bold uppercase text-center leading-snug">
                      {grandTotalWords}
                    </div>
                  </div>

                  {/* Official TMB Bank Details & Brand-Specific Dynamic UPI QR */}
                  <BillBankQrSection
                    amount={invoice.grandTotal}
                    docNumber={invoice.invoiceNumber}
                    payeeName={displayCompanyName}
                    brand={brandKey}
                    borderClass={borderClass}
                  />

                  {/* Compact Terms & Conditions */}
                  <div className="px-2 py-1 flex-1">
                    <div className={`text-center font-bold text-[8.5px] uppercase tracking-wider border-b pb-0.5 mb-0.5 ${borderClass} ${themeMutedText}`}>
                      Terms and Conditions
                    </div>
                    <div className={`text-[8.5px] leading-[1.3] space-y-0.5 ${themeMutedText}`}>
                      <div>Subject to {city || 'Sankarankovil'} Jurisdiction.</div>
                      <div>Goods once sold will not be taken back or exchanged without original {isTaxInvoice ? 'invoice' : 'cash memo'}.</div>
                      <div>Any discrepancy must be notified within 24 hours. Delivery Ex-Premises.</div>
                    </div>
                  </div>
                </div>

                {/* Right 5 Cols */}
                <div className={`col-span-5 ${divideClass} divide-y flex flex-col justify-between`}>
                  {/* Summary Rows */}
                  <div className="divide-y divide-slate-300 text-[9.5px]">
                    {isTaxInvoice ? (
                      <>
                        <div className="flex justify-between px-2 py-1">
                          <span className="font-semibold">Taxable Amount</span>
                          <span className="font-mono font-bold">{Number(invoice.taxableAmount).toFixed(2)}</span>
                        </div>
                        {!isInterState ? (
                          <>
                            <div className="flex justify-between px-2 py-1">
                              <span>Add : CGST</span>
                              <span className="font-mono font-semibold">{Number(invoice.cgstAmount || 0).toFixed(2)}</span>
                            </div>
                            <div className="flex justify-between px-2 py-1">
                              <span>Add : SGST</span>
                              <span className="font-mono font-semibold">{Number(invoice.sgstAmount || 0).toFixed(2)}</span>
                            </div>
                          </>
                        ) : (
                          <div className="flex justify-between px-2 py-1">
                            <span>Add : IGST</span>
                            <span className="font-mono font-semibold">{Number(invoice.igstAmount || 0).toFixed(2)}</span>
                          </div>
                        )}
                        <div className="flex justify-between px-2 py-1">
                          <span className="font-semibold">Total Tax</span>
                          <span className="font-mono font-bold">
                            {Number(
                              invoice.totalTaxAmount ??
                                (invoice.cgstAmount || 0) + (invoice.sgstAmount || 0) + (invoice.igstAmount || 0)
                            ).toFixed(2)}
                          </span>
                        </div>
                      </>
                    ) : (
                      <div className="flex justify-between px-2 py-1">
                        <span className="font-semibold">Gross Sub-Total</span>
                        <span className="font-mono font-bold">{Number(invoice.subTotal).toFixed(2)}</span>
                      </div>
                    )}

                    {totalDiscount > 0 && (
                      <div className="flex justify-between px-2 py-1">
                        <span>Discount</span>
                        <span className="font-mono font-semibold">-₹{Number(totalDiscount).toFixed(2)}</span>
                      </div>
                    )}

                    {invoice.roundOffAmount && invoice.roundOffAmount !== 0 ? (
                      <div className="flex justify-between px-2 py-1 text-[9px]">
                        <span>Round Off</span>
                        <span className="font-mono">
                          {invoice.roundOffAmount > 0 ? '+' : ''}
                          {Number(invoice.roundOffAmount).toFixed(2)}
                        </span>
                      </div>
                    ) : null}

                    {/* Highlighted Grand Total Row */}
                    <div className="flex justify-between items-center px-2 py-1.5 bg-slate-100">
                      <span className="font-black text-[10px]">
                        {isTaxInvoice ? 'Total Amount After Tax' : 'Net Payable Amount'}
                      </span>
                      <span className={`font-mono font-black text-[13px] ${totalReturnedAmount > 0 ? 'line-through text-slate-500' : ''}`}>
                        ₹{Number(invoice.grandTotal).toFixed(2)}
                      </span>
                    </div>

                    {totalReturnedAmount > 0 && (
                      <>
                        <div className="flex justify-between items-center px-2 py-1 bg-rose-50 text-rose-800">
                          <span className="font-bold text-[9.5px]">Less: Returned Items</span>
                          <span className="font-mono font-bold text-[10.5px]">-₹{totalReturnedAmount.toFixed(2)}</span>
                        </div>
                        <div className="flex justify-between items-center px-2 py-1 bg-emerald-50 text-emerald-950">
                          <span className="font-black text-[10px]">Net Retained Bill Value</span>
                          <span className="font-mono font-black text-[12px]">₹{netActiveTotal.toFixed(2)}</span>
                        </div>
                        {returnsList.map((r) => (
                          <div key={r.id} className="px-2 py-0.5 text-[8px] text-slate-700 bg-slate-50">
                            <strong>{r.returnNumber}</strong> ({r.settlementTypeName}): {r.refundPaymentMethodName} · ₹{Number(r.netSettlementAmount).toFixed(2)}
                            {r.exchangeInvoiceNumber ? ` · Exch: ${r.exchangeInvoiceNumber}` : ''}
                            {r.paymentReference ? ` · Ref: ${r.paymentReference}` : ''}
                          </div>
                        ))}
                      </>
                    )}

                    <div className="flex justify-between items-center px-2 py-0.5 text-[8.5px]">
                      <span>
                        Paid ({invoice.primaryPaymentMethodName || 'Cash'}): <strong>₹{Number(invoice.paidAmount ?? invoice.grandTotal).toFixed(2)}</strong>
                        {invoice.balanceDue && invoice.balanceDue > 0 ? (
                          <span className="ml-2 font-bold text-rose-700">Bal Due: ₹{Number(invoice.balanceDue).toFixed(2)}</span>
                        ) : null}
                      </span>
                      <span className="font-semibold">(E &amp; O.E.)</span>
                    </div>
                  </div>

                  {/* Authorized Signatory Box */}
                  <div className="px-2 py-1.5 flex-1 flex flex-col justify-between text-center min-h-[66px]">
                    <div className={`text-[8px] ${themeMutedText}`}>
                      Certified that the particulars given above are true and correct.
                    </div>
                    <div className="text-[10px] font-black text-slate-900">
                      For {displayCompanyName}
                    </div>
                    <div className="h-6"></div>
                    <div className="text-[8.5px] font-bold border-t pt-0.5 border-slate-300">
                      Authorised Signatory
                    </div>
                  </div>
                </div>
              </div>

              {/* Partner Brand Logos Strip */}
              <BillPartnersStrip brand={brandKey} />
            </div>
          </div>
        </div>
      </div>

      <WhatsAppShareModal
        isOpen={showWhatsAppModal}
        onClose={() => setShowWhatsAppModal(false)}
        title={`Share Invoice ${invoice.invoiceNumber}`}
        defaultPhone={invoice.customerPhone}
        customerLabel={invoice.customerName}
        initialMessage={formatInvoiceWhatsAppMessage(invoice)}
        onDownloadOrPrintPdf={handlePrint}
      />
    </div>
  );
};

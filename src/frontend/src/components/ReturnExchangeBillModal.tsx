import React from 'react';
import { Printer, X, RotateCcw, ArrowLeftRight, FileText } from 'lucide-react';
import BrandLogo, {
  BillCompanyWordmark,
  formatBillCompanyName,
  resolveBrandKey,
} from './BrandLogo';
import { formatCompactUnit, numberToWordsIndian } from './A4InvoiceModal';
import {
  BillBankQrSection,
  BillPartnersStrip,
  OFFICIAL_BANK_DETAILS,
  printDocumentElement,
} from './BillBankQrSection';
import {
  SalesReturnDto,
  formatPaymentMethodLabel,
} from '../utils/returns';

interface ReturnExchangeBillModalProps {
  salesReturn: SalesReturnDto;
  onClose: () => void;
  onViewOriginalBill?: (sale: any) => void;
  onViewExchangeBill?: (sale: any) => void;
  autoPrint?: boolean;
}

export const ReturnExchangeBillModal: React.FC<ReturnExchangeBillModalProps> = ({
  salesReturn,
  onClose,
  onViewOriginalBill,
  onViewExchangeBill,
  autoPrint = false,
}) => {
  const isExchange = salesReturn.settlementType === 2;
  const returnedItems = salesReturn.items || [];
  const exchangeItems = salesReturn.exchangeSale?.items || [];

  const handlePrint = () => {
    printDocumentElement(
      'a4-return-print-area',
      'aditya-pos-return-print-frame',
      `${isExchange ? 'Exchange' : 'Return'} - ${salesReturn.returnNumber}`
    );
  };

  React.useEffect(() => {
    if (autoPrint) {
      const timer = setTimeout(() => handlePrint(), 400);
      return () => clearTimeout(timer);
    }
  }, [autoPrint]);

  const tradeName =
    salesReturn.companyTradeName ||
    salesReturn.companyLegalName ||
    salesReturn.branchName ||
    'Seller';
  const legalName = salesReturn.companyLegalName || tradeName;
  const brandKey = resolveBrandKey({
    companyName: tradeName || legalName,
    branchCode: salesReturn.branchCode || undefined,
    gstin: salesReturn.companyGstin || undefined,
  });
  const displayCompanyName = formatBillCompanyName(tradeName || legalName, brandKey);

  const borderClass = 'border-slate-800';
  const divideClass = 'divide-slate-800';
  const themeText = 'text-slate-900';
  const themeMutedText = 'text-slate-600';

  const dateObj = new Date(salesReturn.returnDate);
  const formattedDate = dateObj.toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  });
  const formattedTime = dateObj.toLocaleTimeString('en-IN', {
    hour: '2-digit',
    minute: '2-digit',
  });

  const branchAddressFull = [
    salesReturn.branchAddress,
    salesReturn.branchCity,
    salesReturn.branchState,
  ]
    .filter(Boolean)
    .join(', ');

  const paymentLabel = formatPaymentMethodLabel(
    salesReturn.refundPaymentMethod,
    salesReturn.refundPaymentMethodName
  );

  const netLabel =
    salesReturn.settlementDirection === 2
      ? 'Balance Paid by Customer'
      : salesReturn.settlementDirection === 3
        ? 'Even Exchange Settlement'
        : salesReturn.settlementDirection === 4
          ? 'Credited to Customer Khata'
          : 'Refund Paid to Customer';

  const wordsAmount =
    salesReturn.settlementDirection === 2 || salesReturn.settlementDirection === 1 || salesReturn.settlementDirection === 4
      ? salesReturn.netSettlementAmount
      : salesReturn.refundAmount;

  return (
    <div
      id="a4-return-modal-root"
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/75 backdrop-blur-sm p-2 sm:p-4 overflow-y-auto"
    >
      <style data-modal-print-style="true">
        {`
          @media print {
            body > * {
              visibility: hidden !important;
            }
            #a4-return-modal-root, #a4-return-modal-root * {
              visibility: visible !important;
            }
            #a4-return-modal-root {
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
            @page {
              size: A4 portrait;
              margin: 6mm 7mm;
            }
            .avoid-break {
              page-break-inside: avoid;
              break-inside: avoid;
            }
          }
        `}
      </style>

      <div className="bg-white rounded-2xl shadow-2xl max-w-[230mm] w-full max-h-[95vh] flex flex-col overflow-hidden border border-slate-300">
        {/* Top Action Bar */}
        <div className="bg-slate-900 text-white px-5 py-3 flex flex-wrap items-center justify-between gap-2 print:hidden shrink-0">
          <div className="flex items-center space-x-2.5">
            {isExchange ? (
              <ArrowLeftRight className="w-5 h-5 text-indigo-400" />
            ) : (
              <RotateCcw className="w-5 h-5 text-rose-400" />
            )}
            <span className="font-bold text-sm">
              {isExchange ? 'Return & Exchange Bill' : 'Sales Return / Credit Note'} —{' '}
              <span className="font-mono text-indigo-300">{salesReturn.returnNumber}</span>
            </span>
          </div>

          <div className="flex items-center space-x-2">
            {onViewOriginalBill && salesReturn.originalSale && (
              <button
                onClick={() => onViewOriginalBill(salesReturn.originalSale)}
                className="px-3 py-1.5 bg-slate-700 hover:bg-slate-600 text-white font-semibold rounded-lg text-xs flex items-center space-x-1.5 cursor-pointer"
              >
                <FileText className="w-3.5 h-3.5" />
                <span>Original Bill (Updated)</span>
              </button>
            )}
            {onViewExchangeBill && salesReturn.exchangeSale && (
              <button
                onClick={() => onViewExchangeBill(salesReturn.exchangeSale)}
                className="px-3 py-1.5 bg-emerald-600 hover:bg-emerald-700 text-white font-semibold rounded-lg text-xs flex items-center space-x-1.5 cursor-pointer"
              >
                <FileText className="w-3.5 h-3.5" />
                <span>Exchange Tax Invoice</span>
              </button>
            )}
            <button
              onClick={handlePrint}
              className="px-4 py-1.5 bg-indigo-600 hover:bg-indigo-700 text-white font-bold rounded-lg text-xs flex items-center space-x-1.5 shadow cursor-pointer"
            >
              <Printer className="w-4 h-4" />
              <span>Print / Save PDF</span>
            </button>
            <button
              onClick={onClose}
              className="p-1.5 bg-slate-800 hover:bg-slate-700 text-slate-300 rounded-lg cursor-pointer"
              title="Close"
            >
              <X className="w-4 h-4" />
            </button>
          </div>
        </div>

        {/* Printable A4 Sheet */}
        <div className="p-3 sm:p-5 overflow-y-auto bg-slate-200 flex justify-center">
          <div
            id="a4-return-print-area"
            className={`w-[210mm] min-h-[260mm] bg-white px-5 py-4 text-[10.5px] leading-snug shadow-lg ${themeText}`}
            style={{ fontFamily: "'Inter', 'Segoe UI', Arial, sans-serif" }}
          >
            <div className={`border-[1.5px] ${borderClass} flex flex-col`}>
              {/* Header */}
              <div className={`px-3 py-2 border-b ${borderClass} flex items-center justify-between gap-3`}>
                <div className="flex items-center gap-2.5 min-w-0">
                  <BrandLogo
                    companyName={tradeName}
                    branchCode={salesReturn.branchCode || undefined}
                    gstin={salesReturn.companyGstin || undefined}
                    size="md"
                  />
                  <div className="min-w-0">
                    <BillCompanyWordmark brand={brandKey} />
                    <div className="text-[8.5px] text-slate-600 mt-0.5 leading-tight">
                      <span className="font-bold text-slate-800">{salesReturn.branchName}</span>
                      {salesReturn.branchCode ? ` (${salesReturn.branchCode})` : ''}
                      {branchAddressFull ? ` · ${branchAddressFull}` : ''}
                    </div>
                  </div>
                </div>
                <div className="text-right text-[8.5px] leading-[1.35] shrink-0">
                  <div>
                    <span className={themeMutedText}>Name : </span>
                    <span className="font-bold">{OFFICIAL_BANK_DETAILS.contactName}</span>
                  </div>
                  <div>
                    <span className={themeMutedText}>Phone : </span>
                    <span className="font-bold">{salesReturn.branchPhone || salesReturn.companyPhone || '97505 07565'}</span>
                  </div>
                  <div>
                    <span className={themeMutedText}>Email : </span>
                    <span className="font-semibold">{salesReturn.branchEmail || salesReturn.companyEmail || 't.s.tharunpaints@gmail.com'}</span>
                  </div>
                </div>
              </div>

              {/* Document Title Strip */}
              <div className={`px-3 py-1 border-b ${borderClass} flex items-center justify-between bg-slate-100`}>
                <div className="text-[9px] font-bold">
                  GSTIN : <span className="font-mono">{salesReturn.companyGstin || 'UNREGISTERED'}</span>
                </div>
                <div className="text-[12px] font-black tracking-wide uppercase text-rose-800">
                  {isExchange ? 'RETURN & PRODUCT EXCHANGE BILL' : 'SALES RETURN / CREDIT NOTE'}
                </div>
                <div className="text-[8.5px] font-bold uppercase tracking-wider text-slate-700">
                  {isExchange ? 'EXCHANGE RECORD' : 'RETURN RECEIPT'}
                </div>
              </div>

              {/* Customer & Return Metadata */}
              <div className={`grid grid-cols-12 border-b ${borderClass} ${divideClass} divide-x`}>
                <div className="col-span-7 px-2.5 py-1.5 text-[9.5px] space-y-0.5">
                  <div className="text-[8.5px] font-extrabold uppercase tracking-wider text-slate-500">
                    Customer &amp; Original Bill Reference
                  </div>
                  <div className="flex">
                    <span className={`w-24 shrink-0 ${themeMutedText}`}>Customer</span>
                    <span className="font-bold">: {salesReturn.customerName}</span>
                  </div>
                  {salesReturn.customerPhone && (
                    <div className="flex">
                      <span className={`w-24 shrink-0 ${themeMutedText}`}>Phone</span>
                      <span className="font-semibold">: {salesReturn.customerPhone}</span>
                    </div>
                  )}
                  <div className="flex">
                    <span className={`w-24 shrink-0 ${themeMutedText}`}>Original Bill #</span>
                    <span className="font-mono font-bold">: {salesReturn.originalInvoiceNumber}</span>
                  </div>
                  <div className="flex">
                    <span className={`w-24 shrink-0 ${themeMutedText}`}>Return Reason</span>
                    <span className="font-medium">: {salesReturn.reason}</span>
                  </div>
                </div>

                <div className="col-span-5 px-2.5 py-1.5 text-[9.5px] space-y-0.5">
                  <div className="flex justify-between">
                    <span className={themeMutedText}>Return Bill #</span>
                    <span className="font-mono font-black text-[10.5px]">{salesReturn.returnNumber}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className={themeMutedText}>Return Date</span>
                    <span className="font-bold">{formattedDate} · {formattedTime}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className={themeMutedText}>Settlement Type</span>
                    <span className="font-bold uppercase">
                      {isExchange ? 'Product Exchange' : 'Direct Refund'}
                    </span>
                  </div>
                  {salesReturn.exchangeInvoiceNumber && (
                    <div className="flex justify-between">
                      <span className={themeMutedText}>Exchange Inv #</span>
                      <span className="font-mono font-bold text-indigo-700">{salesReturn.exchangeInvoiceNumber}</span>
                    </div>
                  )}
                  <div className="flex justify-between">
                    <span className={themeMutedText}>Processed By</span>
                    <span className="font-semibold">{salesReturn.processedByName || 'Cashier'}</span>
                  </div>
                </div>
              </div>

              {/* Section 1: Returned Items (Struck Out) */}
              <div className={`border-b ${borderClass}`}>
                <div className="px-2.5 py-1 bg-rose-50 border-b border-rose-200 flex items-center justify-between">
                  <span className="text-[9px] font-black uppercase tracking-wider text-rose-800">
                    Returned Items — Struck Out From Bill #{salesReturn.originalInvoiceNumber}
                  </span>
                  <span className="text-[9px] font-bold text-rose-700">
                    Return Credit Value: ₹{Number(salesReturn.refundAmount).toFixed(2)}
                  </span>
                </div>
                <table className="w-full border-collapse text-[9px] leading-[1.2]">
                  <thead>
                    <tr className={`bg-slate-100 text-slate-900 font-bold border-b ${borderClass}`}>
                      <th className={`py-1 px-1 text-center w-7 border-r ${borderClass}`}>Sr.</th>
                      <th className={`py-1 px-1.5 text-left border-r ${borderClass}`}>Returned Product (Struck Out)</th>
                      <th className={`py-1 px-1 text-center w-14 border-r ${borderClass}`}>HSN</th>
                      <th className={`py-1 px-1 text-right w-12 border-r ${borderClass}`}>Ret. Qty</th>
                      <th className={`py-1 px-1 text-center w-10 border-r ${borderClass}`}>Unit</th>
                      <th className={`py-1 px-1 text-right w-16 border-r ${borderClass}`}>Unit Value</th>
                      <th className="py-1 px-1.5 text-right w-20">Return Value</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-200">
                    {returnedItems.map((item, idx) => (
                      <tr key={item.id || idx} className="divide-x divide-slate-300 bg-rose-50/30 text-rose-800">
                        <td className="py-1 px-1 text-center font-mono">{idx + 1}</td>
                        <td className="py-1 px-1.5">
                          <span className="line-through font-semibold">{item.productName}</span>
                          {item.variantName && item.variantName.toLowerCase() !== item.productName.toLowerCase() && (
                            <span className="line-through font-normal text-rose-600"> — {item.variantName}</span>
                          )}
                          <span className="ml-1.5 inline-block px-1 py-0.2 bg-rose-100 text-rose-800 border border-rose-300 rounded text-[7.5px] font-black uppercase no-underline">
                            RETURNED
                          </span>
                        </td>
                        <td className="py-1 px-1 text-center font-mono line-through">{item.hsnCode || '3208'}</td>
                        <td className="py-1 px-1 text-right font-mono font-bold line-through">
                          {Number(item.quantity).toFixed(item.quantity % 1 === 0 ? 0 : 2)}
                        </td>
                        <td className="py-1 px-1 text-center text-[8.5px]">{formatCompactUnit(item.unitName)}</td>
                        <td className="py-1 px-1 text-right font-mono line-through">{Number(item.unitPrice).toFixed(2)}</td>
                        <td className="py-1 px-1.5 text-right font-mono font-black text-rose-700">
                          -₹{Number(item.refundAmount).toFixed(2)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {/* Section 2: Replacement / Exchange Items (when Exchange was chosen) */}
              {isExchange && exchangeItems.length > 0 && (
                <div className={`border-b ${borderClass}`}>
                  <div className="px-2.5 py-1 bg-emerald-50 border-b border-emerald-200 flex items-center justify-between">
                    <span className="text-[9px] font-black uppercase tracking-wider text-emerald-900">
                      Replacement / Exchange Items Issued — Invoice #{salesReturn.exchangeInvoiceNumber}
                    </span>
                    <span className="text-[9px] font-bold text-emerald-800">
                      Exchange Items Total: ₹{Number(salesReturn.exchangeAmount).toFixed(2)}
                    </span>
                  </div>
                  <table className="w-full border-collapse text-[9px] leading-[1.2]">
                    <thead>
                      <tr className={`bg-slate-100 text-slate-900 font-bold border-b ${borderClass}`}>
                        <th className={`py-1 px-1 text-center w-7 border-r ${borderClass}`}>Sr.</th>
                        <th className={`py-1 px-1.5 text-left border-r ${borderClass}`}>Replacement Product / Service</th>
                        <th className={`py-1 px-1 text-center w-14 border-r ${borderClass}`}>HSN</th>
                        <th className={`py-1 px-1 text-right w-12 border-r ${borderClass}`}>Qty</th>
                        <th className={`py-1 px-1 text-center w-10 border-r ${borderClass}`}>Unit</th>
                        <th className={`py-1 px-1 text-right w-16 border-r ${borderClass}`}>Rate</th>
                        <th className={`py-1 px-1 text-right w-16 border-r ${borderClass}`}>GST Amt</th>
                        <th className="py-1 px-1.5 text-right w-20">Total</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-200">
                      {exchangeItems.map((ex: any, idx: number) => (
                        <tr key={ex.id || idx} className="divide-x divide-slate-300">
                          <td className="py-1 px-1 text-center font-mono text-slate-500">{idx + 1}</td>
                          <td className="py-1 px-1.5 font-semibold text-slate-900">
                            {ex.productName}
                            {ex.variantName && ex.variantName.toLowerCase() !== ex.productName.toLowerCase() && (
                              <span className="font-normal text-slate-500"> — {ex.variantName}</span>
                            )}
                          </td>
                          <td className="py-1 px-1 text-center font-mono">{ex.hsnCode || '3208'}</td>
                          <td className="py-1 px-1 text-right font-mono font-bold">
                            {Number(ex.quantity).toFixed(ex.quantity % 1 === 0 ? 0 : 2)}
                          </td>
                          <td className="py-1 px-1 text-center text-[8.5px]">{formatCompactUnit(ex.unitName)}</td>
                          <td className="py-1 px-1 text-right font-mono">{Number(ex.unitPrice).toFixed(2)}</td>
                          <td className="py-1 px-1 text-right font-mono">{Number(ex.totalTaxAmount || 0).toFixed(2)}</td>
                          <td className="py-1 px-1.5 text-right font-mono font-bold">₹{Number(ex.lineTotal).toFixed(2)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {/* Settlement, Payment Details & Signatory */}
              <div className={`grid grid-cols-12 ${divideClass} divide-x avoid-break`}>
                <div className={`col-span-7 ${divideClass} divide-y flex flex-col justify-between`}>
                  <div className="px-2.5 py-1.5">
                    <div className={`text-[8.5px] font-bold uppercase tracking-wider border-b pb-0.5 mb-1 ${borderClass} ${themeMutedText}`}>
                      Settlement &amp; Payment Details
                    </div>
                    <div className="text-[9.5px] space-y-0.5">
                      <div>
                        <span className={themeMutedText}>Payment Mode: </span>
                        <span className="font-bold text-slate-900">{paymentLabel}</span>
                      </div>
                      {salesReturn.paymentReference && (
                        <div>
                          <span className={themeMutedText}>Reference / UTR / Ref #: </span>
                          <span className="font-mono font-bold text-slate-900">{salesReturn.paymentReference}</span>
                        </div>
                      )}
                      {salesReturn.paymentDetails && (
                        <div>
                          <span className={themeMutedText}>Details / Breakdown: </span>
                          <span className="font-medium text-slate-800">{salesReturn.paymentDetails}</span>
                        </div>
                      )}
                      <div className="pt-0.5 text-[9px] font-bold uppercase text-slate-800">
                        Amount in Words: {numberToWordsIndian(wordsAmount)}
                      </div>
                    </div>
                  </div>

                  <BillBankQrSection
                    amount={salesReturn.settlementDirection === 2 ? salesReturn.netSettlementAmount : 0}
                    docNumber={salesReturn.returnNumber}
                    payeeName={displayCompanyName}
                    borderClass={borderClass}
                  />
                </div>

                <div className={`col-span-5 ${divideClass} divide-y flex flex-col justify-between`}>
                  <div className="divide-y divide-slate-300 text-[9.5px]">
                    <div className="flex justify-between px-2.5 py-1">
                      <span className="font-semibold">Returned Items Credit</span>
                      <span className="font-mono font-bold text-rose-700">-₹{Number(salesReturn.refundAmount).toFixed(2)}</span>
                    </div>
                    {isExchange && (
                      <div className="flex justify-between px-2.5 py-1">
                        <span className="font-semibold">Exchange Items Value</span>
                        <span className="font-mono font-bold text-emerald-700">+₹{Number(salesReturn.exchangeAmount).toFixed(2)}</span>
                      </div>
                    )}
                    <div className="flex justify-between px-2.5 py-1 text-[9px] text-slate-600">
                      <span>Return GST Included</span>
                      <span className="font-mono">₹{Number(salesReturn.returnItemsTotalTax || 0).toFixed(2)}</span>
                    </div>
                    <div className="flex justify-between items-center px-2.5 py-1.5 bg-slate-100">
                      <span className="font-black text-[10px]">{netLabel}</span>
                      <span className="font-mono font-black text-[13px]">
                        ₹{Number(salesReturn.netSettlementAmount).toFixed(2)}
                      </span>
                    </div>
                  </div>

                  <div className="px-2 py-2 flex-1 flex flex-col justify-between text-center min-h-[70px]">
                    <div className={`text-[8px] ${themeMutedText}`}>
                      Inventory updated automatically upon return / exchange confirmation.
                    </div>
                    <div className="text-[10px] font-black text-slate-900">
                      For {displayCompanyName}
                    </div>
                    <div className="h-5"></div>
                    <div className="flex justify-between text-[8px] font-bold border-t pt-1 border-slate-300 px-2">
                      <span>Customer Signature</span>
                      <span>Authorised Signatory</span>
                    </div>
                  </div>
                </div>
              </div>

              <BillPartnersStrip brand={brandKey} />
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default ReturnExchangeBillModal;

import React, { useState } from 'react';
import { Printer, X, FileText, ShieldCheck, AlertTriangle, MessageCircle } from 'lucide-react';
import BrandLogo, {
  BillCompanyWordmark,
  formatBillCompanyName,
  resolveBrandKey,
} from './BrandLogo';
import { formatCompactUnit, numberToWordsIndian } from './A4InvoiceModal';
import {
  BillBankQrSection,
  BillItemsColGroup,
  BillPartnersStrip,
  OFFICIAL_BANK_DETAILS,
  printDocumentElement,
} from './BillBankQrSection';
import WhatsAppShareModal from './WhatsAppShareModal';
import { formatEstimateWhatsAppMessage } from '../utils/whatsapp';
import { EstimateDto, formatDateShort, formatInr } from '../utils/estimates';

interface EstimatePrintModalProps {
  estimate: EstimateDto;
  onClose: () => void;
  autoPrint?: boolean;
}

export const EstimatePrintModal: React.FC<EstimatePrintModalProps> = ({
  estimate,
  onClose,
  autoPrint = false,
}) => {
  const items = estimate.items || [];
  const [showWhatsAppModal, setShowWhatsAppModal] = useState(false);

  const handlePrint = () => {
    printDocumentElement(
      'a4-estimate-print-area',
      'aditya-pos-estimate-print-frame',
      `Estimate - ${estimate.estimateNumber}`
    );
  };

  React.useEffect(() => {
    if (autoPrint) {
      const timer = setTimeout(() => handlePrint(), 400);
      return () => clearTimeout(timer);
    }
  }, [autoPrint]);

  const tradeName = estimate.companyTradeName || estimate.companyLegalName || estimate.branchName || 'Seller';
  const legalName = estimate.companyLegalName || tradeName;
  const brandKey = resolveBrandKey({
    companyName: tradeName || legalName,
    branchCode: estimate.branchCode || undefined,
    gstin: estimate.companyGstin || undefined,
  });
  const displayCompanyName = formatBillCompanyName(tradeName || legalName, brandKey);
  const borderClass = 'border-slate-800';
  const divideClass = 'divide-slate-800';
  const themeText = 'text-slate-900';
  const themeMutedText = 'text-slate-600';

  const showGstColumns = estimate.taxMode === 1;
  const hasAnyItemDiscount = items.some((i) => Number(i.discountAmount || 0) > 0);
  const isVerifiedGstin =
    estimate.customerGstin &&
    estimate.customerVerificationStatusSnapshot &&
    estimate.customerVerificationStatusSnapshot.toLowerCase().includes('active');

  const totalQty = items.reduce((acc, curr) => acc + Number(curr.quantity || 0), 0);
  const branchAddressSummary = [
    estimate.branchAddress || estimate.companyAddress,
    estimate.branchCity,
    estimate.branchState
      ? `${estimate.branchState}${estimate.branchPincode ? ` - ${estimate.branchPincode}` : ''}`
      : estimate.branchPincode,
  ]
    .filter(Boolean)
    .join(', ');
  const mainBranchAddress = estimate.companyAddress || branchAddressSummary;
  const dispatchFromLabel = [
    estimate.branchName ? `${estimate.branchName}${estimate.branchCode ? ` (${estimate.branchCode})` : ''}` : '',
    branchAddressSummary,
  ]
    .filter(Boolean)
    .join(' · ');

  return (
    <div id="a4-estimate-modal-root" className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-900/75 backdrop-blur-sm p-2 sm:p-4 overflow-y-auto">
      <style data-modal-print-style="true">
        {`
          @media print {
            body > * {
              visibility: hidden !important;
            }
            #a4-estimate-modal-root, #a4-estimate-modal-root * {
              visibility: visible !important;
            }
            #a4-estimate-modal-root {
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
            .overflow-y-auto, .overflow-auto, .overflow-hidden, .max-h-\\[95vh\\] {
              overflow: visible !important;
              max-height: none !important;
              height: auto !important;
              padding: 0 !important;
              background: transparent !important;
            }
            #a4-estimate-modal-root > div {
              box-shadow: none !important;
              border: none !important;
              border-radius: 0 !important;
              max-width: 100% !important;
              width: 100% !important;
            }
            #a4-estimate-print-area {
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

      <div className="bg-slate-100 rounded-2xl shadow-2xl border border-slate-300 w-full max-w-5xl max-h-[95vh] flex flex-col overflow-hidden">
        {/* Toolbar */}
        <div className="px-5 py-3 bg-white border-b border-slate-200 flex items-center justify-between shrink-0 print:hidden">
          <div className="flex items-center space-x-3">
            <div className="p-2 rounded-lg bg-amber-100 text-amber-800">
              <FileText className="w-5 h-5" />
            </div>
            <div>
              <div className="flex items-center space-x-2">
                <h3 className="text-sm font-bold text-slate-900">
                  Quotation Preview — {estimate.estimateNumber}
                </h3>
                <span className="text-[10px] bg-emerald-100 text-emerald-800 px-2 py-0.5 rounded font-mono font-semibold">
                  A4 Single-Page Fit
                </span>
              </div>
              <p className="text-xs text-amber-700 font-semibold">
                ESTIMATE / QUOTATION — NOT A TAX INVOICE
              </p>
            </div>
          </div>
          <div className="flex items-center space-x-2">
            <button
              onClick={() => setShowWhatsAppModal(true)}
              className="px-3.5 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold flex items-center space-x-1.5 shadow-sm transition cursor-pointer"
            >
              <MessageCircle className="w-3.5 h-3.5" />
              <span>WhatsApp</span>
            </button>
            <button
              onClick={handlePrint}
              className="px-4 py-2 rounded-lg bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-bold flex items-center space-x-2 shadow-sm transition cursor-pointer"
            >
              <Printer className="w-4 h-4" />
              <span>Print / Save PDF (A4)</span>
            </button>
            <button
              onClick={onClose}
              className="p-2 rounded-lg text-slate-500 hover:text-slate-800 hover:bg-slate-100 transition cursor-pointer"
              title="Close Preview"
            >
              <X className="w-5 h-5" />
            </button>
          </div>
        </div>

        {/* Printable A4 Sheet */}
        <div className="flex-1 overflow-auto p-4 sm:p-6 bg-slate-200/60">
          <div
            id="a4-estimate-print-area"
            className={`w-[210mm] max-w-full min-h-[264mm] mx-auto flex flex-col bg-white p-[7mm] pt-[8mm] shadow-lg border border-slate-300 text-[10px] leading-tight font-sans ${themeText}`}
          >
            {/* Seller Header: Centered Logo & 3-Line Tamil Lockup for T.S. Tharun Paints */}
            {brandKey === 'THARUN' ? (
              <div className="grid grid-cols-12 items-start gap-2 pb-1.5 shrink-0">
                <div className="col-span-3 text-[9px] leading-[1.3] pt-0.5 text-slate-600">
                  <div className="font-bold text-slate-800 uppercase tracking-tight">
                    {estimate.branchName || 'T.S. Tharun Paints'}
                  </div>
                  {estimate.branchCode && (
                    <div className="font-mono text-[8.5px] font-semibold text-indigo-700">
                      Branch: {estimate.branchCode}
                    </div>
                  )}
                </div>

                <div className="col-span-6 flex flex-col items-center text-center min-w-0">
                  <div className="flex items-center justify-center gap-2.5">
                    <BrandLogo
                      companyName={displayCompanyName}
                      branchCode={estimate.branchCode || undefined}
                      gstin={estimate.companyGstin || undefined}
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
                  {estimate.branchPhone && (
                    <div>
                      <span className={themeMutedText}>Phone : </span>
                      <strong className="font-semibold">{estimate.branchPhone}</strong>
                    </div>
                  )}
                  {estimate.branchEmail && (
                    <div className="break-all">
                      <span className={themeMutedText}>Email : </span>
                      <strong className="font-medium">{estimate.branchEmail}</strong>
                    </div>
                  )}
                </div>
              </div>
            ) : (
              <div className="flex items-start justify-between gap-2 pb-1.5 shrink-0">
                <div className="flex items-start gap-2.5 min-w-0 flex-1">
                  <BrandLogo
                    companyName={displayCompanyName}
                    branchCode={estimate.branchCode || undefined}
                    gstin={estimate.companyGstin || undefined}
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
                  {estimate.branchPhone && (
                    <div>
                      <span className={themeMutedText}>Phone : </span>
                      <strong className="font-semibold">{estimate.branchPhone}</strong>
                    </div>
                  )}
                  {estimate.branchEmail && (
                    <div className="break-all">
                      <span className={themeMutedText}>Email : </span>
                      <strong className="font-medium">{estimate.branchEmail}</strong>
                    </div>
                  )}
                </div>
              </div>
            )}

            {/* Distinct Quotation Banner Strip */}
            <div className="bg-amber-600 text-white px-2.5 py-1 flex items-center justify-between border-x border-t border-amber-700 shrink-0">
              <div className="flex items-center space-x-1.5">
                <AlertTriangle className="w-3.5 h-3.5 text-amber-100 shrink-0" />
                <span className="text-[10px] font-black tracking-wider uppercase">
                  ESTIMATE / QUOTATION — NOT A TAX INVOICE
                </span>
              </div>
              <div className="flex items-center space-x-2 text-[9px] font-bold uppercase">
                {estimate.companyGstin && <span>GSTIN: {estimate.companyGstin}</span>}
                <span className="bg-amber-800/70 px-2 py-0.5 rounded">Status: {estimate.statusName}</span>
              </div>
            </div>

            {/* Main Boxed Document Frame */}
            <div className={`flex-1 flex flex-col border ${borderClass} ${divideClass} divide-y`}>
              {/* Customer & Estimate Metadata */}
              <div className={`grid grid-cols-12 ${divideClass} divide-x text-[9.5px] leading-[1.25] shrink-0`}>
                <div className="col-span-7 px-2 py-1.5">
                  <div className={`text-[8.5px] font-bold uppercase tracking-wider border-b pb-0.5 mb-1 ${borderClass} ${themeMutedText}`}>
                    Quoted To / Prospective Customer
                  </div>
                  <div className="space-y-0.5">
                    <div className="flex">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>M/S</span>
                      <span className="font-bold">
                        {estimate.customerLegalName || estimate.customerName}
                        {estimate.customerTradeName &&
                          estimate.customerTradeName !== estimate.customerLegalName && (
                            <span className="font-normal"> ({estimate.customerTradeName})</span>
                          )}
                      </span>
                    </div>
                    <div className="flex">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Billing Addr</span>
                      <span className="leading-snug break-words">
                        {estimate.customerBillingAddress || 'Local Counter Quotation'}
                      </span>
                    </div>
                    <div className="flex border-t border-slate-300 pt-0.5 mt-0.5">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Delivery To</span>
                      <span className="leading-snug font-semibold break-words">
                        {estimate.customerDeliveryAddress?.trim()
                          ? estimate.customerDeliveryAddress
                          : (estimate.customerBillingAddress || 'Same as Billing / Counter Pickup')}
                      </span>
                    </div>
                    <div className="flex flex-wrap items-center gap-x-3">
                      <div className="flex">
                        <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Phone</span>
                        <span className="font-semibold">{estimate.customerPhone || '—'}</span>
                      </div>
                      {estimate.customerGstin ? (
                        <span className="inline-flex items-center gap-1 font-mono font-bold">
                          <span>GSTIN: {estimate.customerGstin}</span>
                          {isVerifiedGstin && (
                            <span className="inline-flex items-center px-1 py-0 rounded text-[8px] font-sans font-bold bg-emerald-50 text-emerald-700 border border-emerald-300">
                              <ShieldCheck className="w-2.5 h-2.5 mr-0.5" /> Verified
                            </span>
                          )}
                        </span>
                      ) : (
                        <span className={themeMutedText}>GSTIN: Unregistered / Retail</span>
                      )}
                    </div>
                    <div className="flex">
                      <span className={`w-16 shrink-0 font-medium ${themeMutedText}`}>Supply</span>
                      <span className="font-medium">
                        {!showGstColumns
                          ? 'Non-GST Retail Estimate'
                          : estimate.isInterState
                            ? `Inter-State IGST (${estimate.customerState || 'Outside TN'})`
                            : `Intra-State CGST + SGST (${estimate.customerState || 'Tamil Nadu'})`}
                      </span>
                    </div>
                  </div>
                </div>

                <div className="col-span-5 px-2 py-1.5 flex flex-col justify-center space-y-0.5">
                  <div className="flex justify-between items-baseline">
                    <span className={`font-medium ${themeMutedText}`}>Estimate No.</span>
                    <span className="font-mono font-black text-[10.5px] tracking-tight">
                      {estimate.estimateNumber}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className={`font-medium ${themeMutedText}`}>Estimate Date</span>
                    <span className="font-bold">{formatDateShort(estimate.estimateDate)}</span>
                  </div>
                  <div className="flex justify-between">
                    <span className={`font-medium ${themeMutedText}`}>Valid Until</span>
                    <span className={`font-bold ${estimate.isExpired ? 'text-rose-700' : 'text-amber-800'}`}>
                      {formatDateShort(estimate.validUntil)} · FY {estimate.financialYear}
                    </span>
                  </div>
                  <div className="flex justify-between">
                    <span className={`font-medium ${themeMutedText}`}>Prepared By</span>
                    <span className="font-medium truncate max-w-[160px] text-right">
                      {estimate.preparedByUserName || 'Staff'}
                      {estimate.referenceNumber ? ` · Ref: ${estimate.referenceNumber}` : ''}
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
                  {estimate.branchPhone && (
                    <span className="font-mono text-[8.5px] text-slate-600 shrink-0">
                      Branch Ph: {estimate.branchPhone}
                    </span>
                  )}
                </div>
              )}

              {/* Items Table: split into fixed-height Items, flex-1 Vertical Spacer, and fixed-height Total row so Print never stretches Total */}
              <div className="flex-1 flex flex-col min-h-[70mm]">
                <table className="w-full border-collapse table-fixed text-[8.75px] leading-[1.2] shrink-0">
                  <BillItemsColGroup showDisc={hasAnyItemDiscount} showGst={showGstColumns} isInterState={estimate.isInterState} />
                  <thead>
                    <tr className={`bg-slate-100 text-slate-900 font-bold border-b ${borderClass}`}>
                      <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1 text-center border-r ${borderClass}`}>Sr.</th>
                      <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1.5 text-left border-r ${borderClass}`}>Name of Product / Service</th>
                      <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1 text-center border-r ${borderClass}`}>HSN</th>
                      <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1 text-right border-r ${borderClass}`}>Qty</th>
                      <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1 text-center border-r ${borderClass}`}>Unit</th>
                      <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1 text-right border-r ${borderClass}`}>Rate</th>
                      {hasAnyItemDiscount && (
                        <th rowSpan={showGstColumns ? 2 : 1} className={`py-1 px-1 text-right border-r ${borderClass}`}>Disc</th>
                      )}
                      {showGstColumns && (
                        <th rowSpan={2} className={`py-1 px-1 text-right border-r ${borderClass}`}>Taxable</th>
                      )}
                      {showGstColumns && !estimate.isInterState && (
                        <>
                          <th colSpan={2} className={`py-0.5 px-1 text-center border-r border-b ${borderClass}`}>CGST</th>
                          <th colSpan={2} className={`py-0.5 px-1 text-center border-r border-b ${borderClass}`}>SGST</th>
                        </>
                      )}
                      {showGstColumns && estimate.isInterState && (
                        <th colSpan={2} className={`py-0.5 px-1 text-center border-r border-b ${borderClass}`}>IGST</th>
                      )}
                      <th rowSpan={showGstColumns ? 2 : 1} className="py-1 px-1.5 text-right">Total</th>
                    </tr>
                    {showGstColumns && (
                      <tr className={`bg-slate-100 text-slate-900 font-semibold text-[8px] border-b ${borderClass}`}>
                        {!estimate.isInterState ? (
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
                      const unitShort = formatCompactUnit(item.unitName);
                      const qtyFormatted = Number(item.quantity).toFixed(
                        unitShort === 'Mtr' || unitShort === 'Ltr' || unitShort === 'Kg' ? 2 : 0
                      );
                      const showVariant =
                        item.variantName &&
                        item.variantName.trim() !== '' &&
                        item.variantName.trim().toLowerCase() !== item.productName.trim().toLowerCase();

                      return (
                        <tr key={item.id || idx} className="divide-x divide-slate-300 align-middle">
                          <td className={`py-[3px] px-1 text-center font-mono ${themeMutedText}`}>{idx + 1}</td>
                          <td className="py-[3px] px-1.5">
                            <span className="font-semibold">{item.productName}</span>
                            {showVariant && (
                              <span className={`${themeMutedText} font-normal`}> — {item.variantName}</span>
                            )}
                            {item.description && (
                              <span className={`text-[8px] italic ${themeMutedText}`}> ({item.description})</span>
                            )}
                          </td>
                          <td className="py-[3px] px-1 text-center font-mono">{item.hsnCode || '—'}</td>
                          <td className="py-[3px] px-1 text-right font-mono font-semibold">{qtyFormatted}</td>
                          <td className="py-[3px] px-1 text-center text-[8.5px]">{unitShort}</td>
                          <td className="py-[3px] px-1 text-right font-mono">{Number(item.unitPrice).toFixed(2)}</td>
                          {hasAnyItemDiscount && (
                            <td className="py-[3px] px-1 text-right font-mono">
                              {item.discountAmount > 0 ? Number(item.discountAmount).toFixed(2) : '—'}
                            </td>
                          )}
                          {showGstColumns && (
                            <td className="py-[3px] px-1 text-right font-mono font-medium">
                              {Number(item.taxableAmount).toFixed(2)}
                            </td>
                          )}
                          {showGstColumns && !estimate.isInterState && (
                            <>
                              <td className={`py-[3px] px-1 text-center font-mono text-[8.5px] ${themeMutedText}`}>
                                {item.cgstPercentage || item.taxRatePercentage / 2}
                              </td>
                              <td className="py-[3px] px-1 text-right font-mono">
                                {Number(item.cgstAmount).toFixed(2)}
                              </td>
                              <td className={`py-[3px] px-1 text-center font-mono text-[8.5px] ${themeMutedText}`}>
                                {item.sgstPercentage || item.taxRatePercentage / 2}
                              </td>
                              <td className="py-[3px] px-1 text-right font-mono">
                                {Number(item.sgstAmount).toFixed(2)}
                              </td>
                            </>
                          )}
                          {showGstColumns && estimate.isInterState && (
                            <>
                              <td className={`py-[3px] px-1 text-center font-mono text-[8.5px] ${themeMutedText}`}>
                                {item.igstPercentage || item.taxRatePercentage}
                              </td>
                              <td className="py-[3px] px-1 text-right font-mono">
                                {Number(item.igstAmount).toFixed(2)}
                              </td>
                            </>
                          )}
                          <td className="py-[3px] px-1.5 text-right font-mono font-bold">
                            {Number(item.lineTotal).toFixed(2)}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>

                <div className="flex-1 flex flex-col min-h-[8mm]">
                  <table className="w-full border-collapse table-fixed flex-1" style={{ height: '100%' }}>
                    <BillItemsColGroup showDisc={hasAnyItemDiscount} showGst={showGstColumns} isInterState={estimate.isInterState} />
                    <tbody>
                      <tr className="divide-x divide-slate-300 text-transparent select-none" style={{ height: '100%' }} aria-hidden="true">
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        <td className="p-0">&nbsp;</td>
                        {hasAnyItemDiscount && <td className="p-0">&nbsp;</td>}
                        {showGstColumns && <td className="p-0">&nbsp;</td>}
                        {showGstColumns && !estimate.isInterState && (
                          <>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                            <td className="p-0">&nbsp;</td>
                          </>
                        )}
                        {showGstColumns && estimate.isInterState && (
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

                <table className={`w-full border-collapse table-fixed text-[8.75px] leading-[1.2] shrink-0 border-t ${borderClass}`}>
                  <BillItemsColGroup showDisc={hasAnyItemDiscount} showGst={showGstColumns} isInterState={estimate.isInterState} />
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
                          {Number(estimate.itemDiscountTotal || 0).toFixed(2)}
                        </td>
                      )}
                      {showGstColumns && (
                        <td className="py-1 px-1 text-right font-mono">{Number(estimate.taxableAmount).toFixed(2)}</td>
                      )}
                      {showGstColumns && !estimate.isInterState && (
                        <>
                          <td></td>
                          <td className="py-1 px-1 text-right font-mono">{Number(estimate.cgstAmount).toFixed(2)}</td>
                          <td></td>
                          <td className="py-1 px-1 text-right font-mono">{Number(estimate.sgstAmount).toFixed(2)}</td>
                        </>
                      )}
                      {showGstColumns && estimate.isInterState && (
                        <>
                          <td></td>
                          <td className="py-1 px-1 text-right font-mono">{Number(estimate.igstAmount).toFixed(2)}</td>
                        </>
                      )}
                      <td className="py-1 px-1.5 text-right font-mono font-black">
                        {Number(estimate.subTotal).toFixed(2)}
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
                      Estimated Amount in Words
                    </div>
                    <div className="text-[9.5px] font-bold uppercase text-center leading-snug">
                      {numberToWordsIndian(estimate.grandTotal)}
                    </div>
                  </div>

                  {/* Official TMB Bank Details & Brand-Specific Dynamic UPI QR */}
                  <BillBankQrSection
                    amount={estimate.grandTotal}
                    docNumber={estimate.estimateNumber}
                    payeeName={displayCompanyName}
                    brand={brandKey}
                    borderClass={borderClass}
                  />

                  {/* Terms & Conditions + Notes */}
                  <div className="px-2 py-1 flex-1 text-[8.5px] leading-[1.3] space-y-0.5">
                    <div className={`text-center font-bold uppercase tracking-wider border-b pb-0.5 mb-0.5 ${borderClass} ${themeMutedText}`}>
                      Terms &amp; Conditions
                    </div>
                    {estimate.termsAndConditions ? (
                      <div className={`whitespace-pre-line ${themeMutedText}`}>{estimate.termsAndConditions}</div>
                    ) : (
                      <div className={themeMutedText}>
                        <div>1. This is an Estimate / Price Quotation only and is NOT a Tax Invoice.</div>
                        <div>2. Rates are valid until expiry date shown above. Stock is confirmed upon conversion.</div>
                      </div>
                    )}
                    {estimate.customerNotes && (
                      <div className="pt-0.5">
                        <strong>Notes: </strong>{estimate.customerNotes}
                      </div>
                    )}
                  </div>
                </div>

                {/* Right 5 Cols */}
                <div className={`col-span-5 ${divideClass} divide-y flex flex-col justify-between`}>
                  <div className="divide-y divide-slate-300 text-[9.5px]">
                    {showGstColumns ? (
                      <>
                        <div className="flex justify-between px-2 py-1">
                          <span className="font-semibold">Taxable Value</span>
                          <span className="font-mono font-bold">{Number(estimate.taxableAmount).toFixed(2)}</span>
                        </div>
                        {estimate.isInterState ? (
                          <div className="flex justify-between px-2 py-1">
                            <span>Add : IGST</span>
                            <span className="font-mono font-semibold">{Number(estimate.igstAmount).toFixed(2)}</span>
                          </div>
                        ) : (
                          <>
                            <div className="flex justify-between px-2 py-1">
                              <span>Add : CGST</span>
                              <span className="font-mono font-semibold">{Number(estimate.cgstAmount).toFixed(2)}</span>
                            </div>
                            <div className="flex justify-between px-2 py-1">
                              <span>Add : SGST</span>
                              <span className="font-mono font-semibold">{Number(estimate.sgstAmount).toFixed(2)}</span>
                            </div>
                          </>
                        )}
                      </>
                    ) : (
                      <div className="flex justify-between px-2 py-1">
                        <span className="font-semibold">Gross Sub-Total</span>
                        <span className="font-mono font-bold">{Number(estimate.subTotal).toFixed(2)}</span>
                      </div>
                    )}

                    {estimate.totalDiscountAmount > 0 && (
                      <div className="flex justify-between px-2 py-1">
                        <span>Total Discount</span>
                        <span className="font-mono font-semibold">-{formatInr(estimate.totalDiscountAmount)}</span>
                      </div>
                    )}

                    {estimate.otherCharges > 0 && (
                      <div className="flex justify-between px-2 py-1">
                        <span>{estimate.otherChargesDescription || 'Transport / Handling'}</span>
                        <span className="font-mono font-semibold">{Number(estimate.otherCharges).toFixed(2)}</span>
                      </div>
                    )}

                    {estimate.roundOffAmount !== 0 && (
                      <div className="flex justify-between px-2 py-1 text-[9px]">
                        <span>Round Off</span>
                        <span className="font-mono">{Number(estimate.roundOffAmount).toFixed(2)}</span>
                      </div>
                    )}

                    <div className="flex justify-between items-center px-2 py-1.5 bg-slate-100">
                      <span className="font-black text-[10px]">Estimated Total</span>
                      <span className="font-mono font-black text-[13px]">{formatInr(estimate.grandTotal)}</span>
                    </div>
                  </div>

                  {/* Signatories */}
                  <div className="px-2 py-1.5 flex-1 flex flex-col justify-between min-h-[68px]">
                    <div className={`text-[8px] text-center ${themeMutedText}`}>
                      For <span className="font-semibold text-slate-900">{displayCompanyName}</span> — Validity &amp; stock subject to confirmation.
                    </div>
                    <div className="h-6"></div>
                    <div className="grid grid-cols-2 gap-2 pt-1 border-t text-[8.5px] font-semibold border-slate-300">
                      <div>Customer Acceptance</div>
                      <div className="text-right font-bold">Authorised Signatory</div>
                    </div>
                  </div>
                </div>
              </div>

              {/* Compact Bottom Disclaimer */}
              <div className="px-2 py-1 bg-amber-50/70 text-[8px] font-semibold text-amber-900 leading-tight avoid-break shrink-0">
                Disclaimer: This is an Estimate / Price Quotation only and is NOT a GST Tax Invoice. Stock is not reserved and Input Tax Credit (ITC) cannot be claimed against this document. Rates and stock availability are subject to confirmation at conversion.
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
        title={`Share Estimate ${estimate.estimateNumber}`}
        defaultPhone={estimate.customerPhone}
        customerLabel={estimate.customerName}
        initialMessage={formatEstimateWhatsAppMessage(estimate)}
        onDownloadOrPrintPdf={handlePrint}
      />
    </div>
  );
};

export default EstimatePrintModal;

import React, { useMemo } from 'react';
import QRCode from 'qrcode';
import { BrandKey } from './BrandLogo';
import asianPaintsLogo from '../assets/partners/asian-paints.jpeg';
import havellsLogo from '../assets/partners/Havells_Logo.svg.webp';
import fosrocLogo from '../assets/partners/FOSROC.png';
import mykLogo from '../assets/partners/MYK.jpeg';
import ccpCeraChemLogo from '../assets/partners/CCP-cera-chem.jpeg';
import somanyLogo from '../assets/partners/somany.png';
import polyhoseLogo from '../assets/partners/polyhose.png';
import greeLogo from '../assets/partners/GREE.png';
import keiLogo from '../assets/partners/kei-wires&cables.png';
import vGuardLogo from '../assets/partners/v-gaurd.png';
import avLightLogo from '../assets/partners/av-light.png';
import criLogo from '../assets/partners/CRI.png';

export const BRAND_UPI_IDS: Record<BrandKey, string> = {
  THARUN: 'tmb919750507565@tmb',
  UNITECH: 't.sermaraj2005-3@okicici',
};

export const BRAND_GPAY_NUMBERS: Record<BrandKey, string> = {
  THARUN: '9750507565',
  UNITECH: '9487857565',
};

export function getBrandUpiId(brand?: BrandKey): string {
  return brand === 'THARUN' ? BRAND_UPI_IDS.THARUN : BRAND_UPI_IDS.UNITECH;
}

export function getBrandGpayNumber(brand?: BrandKey): string {
  return brand === 'THARUN' ? BRAND_GPAY_NUMBERS.THARUN : BRAND_GPAY_NUMBERS.UNITECH;
}

export const OFFICIAL_BANK_DETAILS = {
  bankName: 'Tamil Nadu Mercantile Bank Limited',
  branch: 'SANKARANKOVIL',
  accountNumber: '139539487857565',
  ifsc: 'TMBL0000139',
  upiId: BRAND_UPI_IDS.UNITECH,
  contactName: 'Sermaraj',
  ownerPhone: '9750507565',
} as const;

interface PartnerLogoItem {
  name: string;
  src: string;
}

const THARUN_PARTNER_LOGOS: PartnerLogoItem[] = [
  { name: 'Asian Paints', src: asianPaintsLogo },
  { name: 'Havells', src: havellsLogo },
  { name: 'KEI Wires & Cables', src: keiLogo },
  { name: 'V-Guard', src: vGuardLogo },
  { name: 'AV Light', src: avLightLogo },
  { name: 'Polyhose', src: polyhoseLogo },
  { name: 'Somany', src: somanyLogo },
  { name: 'FOSROC', src: fosrocLogo },
  { name: 'MYK Laticrete', src: mykLogo },
  { name: 'CCP Cera-Chem', src: ccpCeraChemLogo },
  { name: 'CRI', src: criLogo },
];

const UNITECH_PARTNER_LOGOS: PartnerLogoItem[] = [
  { name: 'FOSROC', src: fosrocLogo },
  { name: 'MYK Laticrete', src: mykLogo },
  { name: 'CCP Cera-Chem', src: ccpCeraChemLogo },
  { name: 'Somany', src: somanyLogo },
  { name: 'GREE', src: greeLogo },
  { name: 'Polyhose', src: polyhoseLogo },
];

export const BillPartnersStrip: React.FC<{ brand: BrandKey }> = ({ brand }) => {
  const logos = brand === 'UNITECH' ? UNITECH_PARTNER_LOGOS : THARUN_PARTNER_LOGOS;

  return (
    <div className="px-2 py-1 bg-white avoid-break shrink-0">
      <div className="flex items-center justify-between gap-1">
        {logos.map((partner) => (
          <div
            key={partner.name}
            className="flex-1 h-[22px] flex items-center justify-center overflow-hidden"
            title={partner.name}
          >
            <img
              src={partner.src}
              alt={partner.name}
              className={`w-auto object-contain ${
                logos.length > 8 ? 'max-h-[18px] max-w-[54px]' : 'max-h-[20px] max-w-[66px]'
              }`}
            />
          </div>
        ))}
      </div>
    </div>
  );
};

export function buildUpiPaymentUri(options: {
  upiId?: string;
  payeeName: string;
  amount: number;
  docNumber?: string;
}): string {
  const upiId = options.upiId || OFFICIAL_BANK_DETAILS.upiId;
  const numericAmount = Math.max(0, Number(options.amount) || 0);
  const params = new URLSearchParams();
  params.set('pa', upiId);
  params.set('pn', (options.payeeName || 'T.S. Tharun Paints').trim());
  params.set('cu', 'INR');
  if (numericAmount > 0) {
    params.set('am', numericAmount.toFixed(2));
  }
  if (options.docNumber) {
    params.set('tn', `Bill ${options.docNumber}`.slice(0, 50));
  }
  return `upi://pay?${params.toString()}`;
}

/**
 * Renders a synchronous, print-safe SVG QR code (no async effect delay or external request)
 * so both on-screen preview and outerHTML iframe printing always include the exact QR.
 */
export const UpiQrSvg: React.FC<{
  uri: string;
  size?: number;
  className?: string;
}> = ({ uri, size = 72, className = '' }) => {
  const qrData = useMemo(() => {
    const code = QRCode.create(uri, { errorCorrectionLevel: 'M' });
    const modules = code.modules;
    const count = modules.size;
    const margin = 1;
    const total = count + margin * 2;
    let d = '';
    for (let r = 0; r < count; r++) {
      let runStart = -1;
      for (let c = 0; c <= count; c++) {
        const isDark = c < count && Boolean(modules.get(r, c));
        if (isDark && runStart === -1) {
          runStart = c;
        } else if (!isDark && runStart !== -1) {
          const x = runStart + margin;
          const y = r + margin;
          const w = c - runStart;
          d += `M${x},${y}h${w}v1h-${w}z`;
          runStart = -1;
        }
      }
    }
    return { total, path: d };
  }, [uri]);

  return (
    <svg
      viewBox={`0 0 ${qrData.total} ${qrData.total}`}
      width={size}
      height={size}
      className={className}
      shapeRendering="crispEdges"
      role="img"
      aria-label="Pay using UPI QR Code"
    >
      <rect x="0" y="0" width={qrData.total} height={qrData.total} fill="#FFFFFF" />
      <path d={qrData.path} fill="#0F172A" />
    </svg>
  );
};

interface BillBankQrSectionProps {
  amount: number;
  docNumber?: string;
  payeeName: string;
  brand?: BrandKey;
  borderClass?: string;
}

export const BillBankQrSection: React.FC<BillBankQrSectionProps> = ({
  amount,
  docNumber,
  payeeName,
  brand,
  borderClass = 'border-slate-800',
}) => {
  const numericAmount = Math.max(0, Number(amount) || 0);
  const activeUpiId = getBrandUpiId(brand);
  const activeGpayNo = getBrandGpayNumber(brand);
  const upiUri = useMemo(
    () =>
      buildUpiPaymentUri({
        upiId: activeUpiId,
        payeeName,
        amount: numericAmount,
        docNumber,
      }),
    [activeUpiId, payeeName, numericAmount, docNumber]
  );

  return (
    <div className="px-2 py-1.5">
      <div
        className={`text-center font-bold text-[9.5px] uppercase tracking-wide border-b pb-0.5 mb-1 ${borderClass} text-slate-900`}
      >
        Bank Details
      </div>
      <div className="flex items-center justify-between gap-2">
        <table className="text-[9px] leading-[1.35] w-full text-slate-800">
          <tbody>
            <tr>
              <td className="font-medium pr-2 py-[0.5px] whitespace-nowrap align-top w-[68px]">Name</td>
              <td className="font-semibold py-[0.5px] leading-tight">{OFFICIAL_BANK_DETAILS.bankName}</td>
            </tr>
            <tr>
              <td className="font-medium pr-2 py-[0.5px] whitespace-nowrap">Branch</td>
              <td className="font-semibold py-[0.5px]">{OFFICIAL_BANK_DETAILS.branch}</td>
            </tr>
            <tr>
              <td className="font-medium pr-2 py-[0.5px] whitespace-nowrap">Acc. Number</td>
              <td className="font-mono font-bold py-[0.5px]">{OFFICIAL_BANK_DETAILS.accountNumber}</td>
            </tr>
            <tr>
              <td className="font-medium pr-2 py-[0.5px] whitespace-nowrap">IFSC</td>
              <td className="font-mono font-bold py-[0.5px]">{OFFICIAL_BANK_DETAILS.ifsc}</td>
            </tr>
            <tr>
              <td className="font-medium pr-2 py-[0.5px] whitespace-nowrap">UPI ID</td>
              <td className="font-mono font-bold py-[0.5px]">{activeUpiId}</td>
            </tr>
            <tr>
              <td className="font-medium pr-2 py-[0.5px] whitespace-nowrap">G-Pay No</td>
              <td className="font-mono font-bold py-[0.5px]">{activeGpayNo}</td>
            </tr>
          </tbody>
        </table>

        <div className="flex flex-col items-center shrink-0 pl-1">
          <div className="p-0.5 bg-white border border-slate-300 rounded-xs">
            <UpiQrSvg uri={upiUri} size={68} />
          </div>
          <div className="text-[8.5px] font-bold leading-tight mt-0.5 text-slate-900">
            Pay using UPI
          </div>
          <div className="text-[8px] font-mono font-semibold leading-none text-slate-600">
            ₹{numericAmount.toFixed(2)}
          </div>
        </div>
      </div>
    </div>
  );
};

/**
 * Shared fixed-width column definition used across the Header/Items table,
 * expandable vertical-divider spacer table, and fixed-height Totals row table
 * so columns stay pixel-aligned without Chrome Print stretching the Totals row.
 */
export const BillItemsColGroup: React.FC<{
  showDisc: boolean;
  showGst: boolean;
  isInterState: boolean;
}> = ({ showDisc, showGst, isInterState }) => (
  <colgroup>
    <col style={{ width: '22px' }} />
    <col />
    <col style={{ width: '44px' }} />
    <col style={{ width: '38px' }} />
    <col style={{ width: '32px' }} />
    <col style={{ width: '52px' }} />
    {showDisc && <col style={{ width: '44px' }} />}
    {showGst && <col style={{ width: '54px' }} />}
    {showGst && !isInterState && (
      <>
        <col style={{ width: '24px' }} />
        <col style={{ width: '46px' }} />
        <col style={{ width: '24px' }} />
        <col style={{ width: '46px' }} />
      </>
    )}
    {showGst && isInterState && (
      <>
        <col style={{ width: '28px' }} />
        <col style={{ width: '52px' }} />
      </>
    )}
    <col style={{ width: '60px' }} />
  </colgroup>
);

/**
 * Shared A4 iframe print dispatcher used across Invoices, Cash Memos, and Estimates.
 * Filters out parent-modal visibility-hiding rules and waits for all logo images before printing.
 */
export function printDocumentElement(elementId: string, frameId: string, documentTitle: string): void {
  const printElement = document.getElementById(elementId);
  if (!printElement) {
    window.print();
    return;
  }

  const oldIframe = document.getElementById(frameId);
  if (oldIframe) oldIframe.remove();

  const iframe = document.createElement('iframe');
  iframe.id = frameId;
  iframe.style.position = 'fixed';
  iframe.style.left = '-10000px';
  iframe.style.top = '0';
  iframe.style.width = '190mm';
  iframe.style.height = '277mm';
  iframe.style.border = 'none';
  iframe.style.opacity = '1';
  iframe.style.pointerEvents = 'none';
  document.body.appendChild(iframe);

  const doc = iframe.contentWindow?.document;
  if (!doc) {
    window.print();
    return;
  }

  let stylesHtml = '';
  document.querySelectorAll('link[rel="stylesheet"], style').forEach((node) => {
    if (node instanceof HTMLElement && node.dataset.modalPrintStyle === 'true') {
      return;
    }
    const text = node.textContent || '';
    if (text.includes('visibility: hidden')) {
      return;
    }
    stylesHtml += node.outerHTML;
  });

  try {
    let sheetRules = '';
    for (let i = 0; i < document.styleSheets.length; i++) {
      const sheet = document.styleSheets[i];
      const owner = sheet.ownerNode;
      if (owner instanceof HTMLElement && owner.dataset.modalPrintStyle === 'true') {
        continue;
      }
      try {
        if (sheet.cssRules) {
          for (let j = 0; j < sheet.cssRules.length; j++) {
            const ruleCss = sheet.cssRules[j].cssText;
            if (ruleCss.includes('visibility: hidden')) {
              continue;
            }
            sheetRules += ruleCss + '\n';
          }
        }
      } catch {
        // ignore cross-origin stylesheets
      }
    }
    if (sheetRules) {
      stylesHtml += `<style>${sheetRules}</style>`;
    }
  } catch {
    // ignore
  }

  const originBase = `<base href="${window.location.origin}/" />`;
  const printHtml = `
    <!DOCTYPE html>
    <html lang="en">
      <head>
        <meta charset="utf-8" />
        ${originBase}
        <title>${documentTitle}</title>
        ${stylesHtml}
        <style>
          @page {
            size: A4 portrait;
            margin: 12mm 10mm 10mm 10mm;
          }
          * {
            -webkit-print-color-adjust: exact !important;
            print-color-adjust: exact !important;
            color-adjust: exact !important;
            box-sizing: border-box;
          }
          html, body {
            margin: 0 !important;
            padding: 0 !important;
            width: 100% !important;
            max-width: 100% !important;
            background-color: #ffffff !important;
            color: #0f172a !important;
            visibility: visible !important;
            opacity: 1 !important;
            font-family: ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif !important;
          }
          @media print {
            html, body, body > *, #${elementId}, #${elementId} * {
              visibility: visible !important;
            }
          }
          #${elementId} {
            box-shadow: none !important;
            border: none !important;
            padding: 4mm 2mm 2mm 2mm !important;
            margin: 0 auto !important;
            max-width: 190mm !important;
            width: 100% !important;
            min-height: 264mm !important;
            height: auto !important;
            display: flex !important;
            flex-direction: column !important;
            border-radius: 0 !important;
            overflow-x: hidden !important;
            overflow-y: visible !important;
          }
          table { page-break-inside: auto; }
          thead { display: table-header-group; }
          tfoot { display: table-footer-group; }
          tr, .avoid-break {
            break-inside: avoid !important;
            page-break-inside: avoid !important;
          }
        </style>
      </head>
      <body>
        ${printElement.outerHTML}
      </body>
    </html>
  `;

  doc.open();
  doc.write(printHtml);
  doc.close();

  let printed = false;
  const trigger = () => {
    if (printed) return;
    printed = true;
    try {
      iframe.contentWindow?.focus();
      iframe.contentWindow?.print();
    } catch {
      window.print();
    }
  };

  const waitForImages = Array.from(doc.images || []).map(
    (img) =>
      new Promise<void>((resolve) => {
        if (img.complete) {
          resolve();
          return;
        }
        img.addEventListener('load', () => resolve(), { once: true });
        img.addEventListener('error', () => resolve(), { once: true });
      })
  );

  Promise.all(waitForImages).then(() => {
    setTimeout(trigger, 150);
  });

  // Safety fallback in case an image stalls
  setTimeout(trigger, 1500);
}

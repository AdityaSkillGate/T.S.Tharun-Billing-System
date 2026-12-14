import React from 'react';
import tstLogoImg from '../assets/logos/tst-logo.png';
import unitechLogoImg from '../assets/logos/unitech-logo.png';

export type BrandKey = 'THARUN' | 'UNITECH';

export interface BrandLogoProps {
  companyCode?: string;
  companyName?: string;
  branchCode?: string;
  gstin?: string;
  size?: 'xs' | 'sm' | 'md' | 'lg' | 'xl';
  variant?: 'badge' | 'lockup';
  theme?: 'light' | 'dark';
  className?: string;
}

export function resolveBrandKey({
  companyCode,
  companyName,
  branchCode,
  gstin,
}: Pick<BrandLogoProps, 'companyCode' | 'companyName' | 'branchCode' | 'gstin'>): BrandKey {
  const code = (companyCode || '').trim().toUpperCase();
  const branch = (branchCode || '').trim().toUpperCase();
  const name = (companyName || '').trim().toUpperCase();
  const taxId = (gstin || '').trim().toUpperCase();

  if (
    code === 'UT' ||
    code.startsWith('UT-') ||
    code.includes('UNITECH') ||
    branch.startsWith('UT-') ||
    name.includes('UNITECH') ||
    taxId === '33EXLPS0720R1ZW'
  ) {
    return 'UNITECH';
  }

  return 'THARUN';
}

const SIZE_CLASSES: Record<NonNullable<BrandLogoProps['size']>, string> = {
  xs: 'h-9 w-auto',
  sm: 'h-11 w-auto',
  md: 'h-14 w-auto',
  lg: 'h-16 w-auto',
  xl: 'h-20 w-auto',
};

/**
 * Returns clean bill-print company display name:
 * strips "Construction Chemicals" for UniTech so bills display only "UniTech".
 */
export function formatBillCompanyName(
  companyName?: string | null,
  brand?: BrandKey
): string {
  const key = brand ?? resolveBrandKey({ companyName: companyName ?? undefined });
  if (key === 'UNITECH') {
    return 'UniTech';
  }
  const trimmed = (companyName || '').trim();
  return trimmed || 'T.S. Tharun Paints';
}

/**
 * Storefront-faithful bill wordmark:
 * - T.S. Tharun Paints:
 *   Line 1: royal-blue "T.S. தருண்"
 *   Line 2: multicolored "பெயிண்ட்ஸ்" starting directly under "ண்" at the end of Line 1
 *   Line 3: centered "எலக்ட்ரிக்கல்ஸ் & ஹார்டுவேர்ஸ்"
 * - UniTech: red serif "UniTech" (red color applies ONLY to UniTech's name, not the full bill).
 */
export const BillCompanyWordmark: React.FC<{
  brand: BrandKey;
  centered?: boolean;
}> = ({ brand, centered = false }) => {
  if (brand === 'UNITECH') {
    return (
      <div
        className="text-2xl font-black tracking-tight leading-none"
        style={{
          color: '#DC2626',
          fontFamily: "Georgia, 'Times New Roman', serif",
        }}
      >
        UniTech
      </div>
    );
  }

  return (
    <div
      className={`inline-grid grid-cols-[auto_auto] leading-none select-none ${
        centered ? 'justify-items-start' : 'justify-items-start'
      }`}
      style={{
        fontFamily: "Georgia, 'Times New Roman', 'Nirmala UI', 'Latha', 'Noto Serif Tamil', serif",
      }}
    >
      <div
        className="col-start-1 row-start-1 justify-self-end text-[20px] sm:text-[22px] font-black tracking-tight leading-tight whitespace-nowrap"
        style={{ color: '#1B4796' }}
      >
        T.S. தரு
      </div>
      <div
        className="col-start-2 row-start-1 justify-self-start text-[20px] sm:text-[22px] font-black tracking-tight leading-tight whitespace-nowrap"
        style={{ color: '#1B4796' }}
      >
        ண்
      </div>
      <div className="col-start-2 row-start-2 justify-self-start -mt-0.5 text-[13px] sm:text-[14px] font-extrabold tracking-normal leading-tight whitespace-nowrap">
        <span style={{ color: '#D62828' }}>பெ</span>
        <span style={{ color: '#136F3A' }}>யி</span>
        <span style={{ color: '#D63384' }}>ண்</span>
        <span style={{ color: '#1D56A5' }}>ட்</span>
        <span style={{ color: '#136F3A' }}>ஸ்</span>
      </div>
      <div
        className="col-span-2 row-start-3 justify-self-center text-[10px] sm:text-[10.5px] font-bold tracking-tight leading-tight mt-0.5 text-center whitespace-nowrap"
        style={{ color: '#1B4796' }}
      >
        எலக்ட்ரிக்கல்ஸ் &amp; ஹார்டுவேர்ஸ்
      </div>
    </div>
  );
};

export const BrandLogo: React.FC<BrandLogoProps> = ({
  companyCode,
  companyName,
  branchCode,
  gstin,
  size = 'md',
  variant = 'badge',
  theme = 'light',
  className = '',
}) => {
  const brand = resolveBrandKey({ companyCode, companyName, branchCode, gstin });
  const dimClass = SIZE_CLASSES[size];
  const logoSrc = brand === 'UNITECH' ? unitechLogoImg : tstLogoImg;
  const altText = brand === 'UNITECH' ? 'UniTech Logo' : 'T.S. Tharun Paints Logo';

  const emblem = (
    <img
      src={logoSrc}
      alt={altText}
      className={`${dimClass} shrink-0 object-contain ${
        theme === 'dark' ? 'drop-shadow-[0_0_2px_rgba(255,255,255,0.85)]' : ''
      }`}
    />
  );

  if (variant === 'badge') {
    return <div className={`inline-flex items-center justify-center shrink-0 ${className}`}>{emblem}</div>;
  }

  const title = brand === 'UNITECH' ? 'UniTech' : 'T.S. Tharun Paints';
  const subtitle =
    brand === 'UNITECH'
      ? 'Tile Adhesives · Waterproofing · Sanitaryware · Electricals'
      : 'Paints · Electricals · Pipe Fittings · Construction Chemicals';

  return (
    <div className={`inline-flex items-center gap-3 ${className}`}>
      {emblem}
      <div className="min-w-0 leading-tight">
        <div
          className={`font-black tracking-tight truncate ${
            theme === 'dark' ? 'text-white' : brand === 'UNITECH' ? 'text-red-600' : 'text-slate-900'
          } ${size === 'xl' ? 'text-lg' : size === 'lg' ? 'text-base' : 'text-sm'}`}
        >
          {title}
        </div>
        <div
          className={`text-[10px] font-medium truncate ${
            theme === 'dark' ? 'text-slate-300' : 'text-slate-500'
          }`}
        >
          {subtitle}
        </div>
      </div>
    </div>
  );
};

export default BrandLogo;

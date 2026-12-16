import React from 'react';
import { Minus, Plus } from 'lucide-react';

interface QuantityStepperProps {
  value: number;
  onChange: (nextValue: number) => void;
  min?: number;
  max?: number;
  step?: number;
  buttonStep?: number;
  size?: 'sm' | 'md';
  required?: boolean;
  ariaLabel?: string;
  className?: string;
  inputClassName?: string;
}

/**
 * Reusable quantity stepper with decrease (-), direct numeric entry, and increase (+) controls.
 */
export const QuantityStepper: React.FC<QuantityStepperProps> = ({
  value,
  onChange,
  min = 1,
  max,
  step = 1,
  buttonStep = 1,
  size = 'sm',
  required = false,
  ariaLabel = 'Quantity',
  className = '',
  inputClassName = '',
}) => {
  const isIntegerStep = step >= 1 && min >= 1;
  const numericValue = Number.isFinite(Number(value)) ? Number(value) : min;
  const decrementFloor = min > 0 && min < 1 ? 1 : min;

  const normalizeQty = (raw: number) =>
    isIntegerStep ? Math.round(raw) : Number(raw.toFixed(2));

  const handleDecrease = () => {
    const nextRaw = normalizeQty(numericValue - buttonStep);
    const clamped =
      numericValue > decrementFloor
        ? Math.max(decrementFloor, nextRaw)
        : Math.max(min, numericValue);
    onChange(clamped);
  };

  const handleIncrease = () => {
    const nextRaw = normalizeQty(numericValue + buttonStep);
    const clamped = max !== undefined ? Math.min(max, nextRaw) : nextRaw;
    onChange(clamped);
  };

  const handleInputChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const parsed = Number(e.target.value);
    if (Number.isNaN(parsed)) {
      onChange(min);
      return;
    }
    let next = Math.max(min, normalizeQty(parsed));
    if (max !== undefined) {
      next = Math.min(max, next);
    }
    onChange(next);
  };

  const isCompact = size === 'sm';
  const canDecrease = numericValue > decrementFloor;
  const canIncrease = max === undefined || numericValue < max;

  return (
    <div
      className={`inline-flex items-center border border-slate-300 rounded-lg bg-white overflow-hidden ${
        isCompact ? 'h-7' : 'h-9 w-full'
      } ${className}`}
    >
      <button
        type="button"
        onClick={handleDecrease}
        disabled={!canDecrease}
        aria-label={`Decrease ${ariaLabel}`}
        title={`Decrease ${ariaLabel}`}
        className={`flex items-center justify-center bg-slate-100 hover:bg-slate-200 active:bg-slate-300 text-slate-700 border-r border-slate-300 transition disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer shrink-0 ${
          isCompact ? 'w-6 h-full' : 'w-9 h-full'
        }`}
      >
        <Minus className={isCompact ? 'w-3 h-3' : 'w-3.5 h-3.5'} />
      </button>

      <input
        type="number"
        step={step}
        min={min}
        max={max}
        required={required}
        value={value}
        onChange={handleInputChange}
        aria-label={ariaLabel}
        className={`min-w-0 text-center font-bold text-slate-900 bg-white focus:outline-none [appearance:textfield] [&::-webkit-outer-spin-button]:appearance-none [&::-webkit-inner-spin-button]:appearance-none ${
          isCompact ? 'w-11 px-1 text-xs' : 'flex-1 px-2 text-xs'
        } ${inputClassName}`}
      />

      <button
        type="button"
        onClick={handleIncrease}
        disabled={!canIncrease}
        aria-label={`Increase ${ariaLabel}`}
        title={`Increase ${ariaLabel}`}
        className={`flex items-center justify-center bg-slate-100 hover:bg-slate-200 active:bg-slate-300 text-slate-700 border-l border-slate-300 transition disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer shrink-0 ${
          isCompact ? 'w-6 h-full' : 'w-9 h-full'
        }`}
      >
        <Plus className={isCompact ? 'w-3 h-3' : 'w-3.5 h-3.5'} />
      </button>
    </div>
  );
};

export default QuantityStepper;

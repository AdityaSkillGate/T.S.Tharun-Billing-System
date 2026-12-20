import React, { useState, useMemo, useCallback } from 'react';
import { ArrowUpDown, ArrowUp, ArrowDown, FilterX, Search } from 'lucide-react';

export type SortDirection = 'asc' | 'desc' | null;

export interface SortState {
  key: string;
  dir: SortDirection;
}

function normalizeComparable(val: unknown): number | string {
  if (val === null || val === undefined) return '';
  if (typeof val === 'number') return Number.isFinite(val) ? val : 0;
  if (typeof val === 'boolean') return val ? 1 : 0;
  if (val instanceof Date) return val.getTime();
  if (typeof val === 'string') {
    const trimmed = val.trim();
    if (!trimmed) return '';
    // ISO date string detection
    if (/^\d{4}-\d{2}-\d{2}/.test(trimmed)) {
      const ts = Date.parse(trimmed);
      if (!Number.isNaN(ts)) return ts;
    }
    // Currency / plain numeric string detection
    const cleaned = trimmed.replace(/[₹,\s]/g, '');
    if (/^-?\d+(\.\d+)?$/.test(cleaned)) {
      const num = Number(cleaned);
      if (Number.isFinite(num)) return num;
    }
    return trimmed.toLowerCase();
  }
  return String(val).toLowerCase();
}

export function compareTableValues(a: unknown, b: unknown, dir: 'asc' | 'desc'): number {
  const va = normalizeComparable(a);
  const vb = normalizeComparable(b);
  let res = 0;
  if (typeof va === 'number' && typeof vb === 'number') {
    res = va - vb;
  } else {
    res = String(va).localeCompare(String(vb), undefined, { numeric: true, sensitivity: 'base' });
  }
  return dir === 'asc' ? res : -res;
}

export function useTableSort<T>(
  rows: T[],
  getValue?: (row: T, key: string) => unknown
) {
  const [sort, setSort] = useState<SortState>({ key: '', dir: null });
  const [filterText, setFilterText] = useState<string>('');

  const toggleSort = useCallback((key: string) => {
    setSort((prev) => {
      if (prev.key !== key) return { key, dir: 'asc' };
      if (prev.dir === 'asc') return { key, dir: 'desc' };
      return { key: '', dir: null };
    });
  }, []);

  const clearSortAndFilter = useCallback(() => {
    setSort({ key: '', dir: null });
    setFilterText('');
  }, []);

  const processedRows = useMemo(() => {
    if (!Array.isArray(rows) || rows.length === 0) return rows;
    let next = rows;

    const q = filterText.trim().toLowerCase();
    if (q) {
      next = next.filter((row) => {
        try {
          return Object.values(row as Record<string, unknown>).some((v) =>
            v !== null && v !== undefined && String(v).toLowerCase().includes(q)
          );
        } catch {
          return true;
        }
      });
    }

    if (sort.key && sort.dir) {
      const accessor =
        getValue ?? ((row: T, k: string) => (row as Record<string, unknown>)?.[k]);
      next = [...next].sort((a, b) =>
        compareTableValues(accessor(a, sort.key), accessor(b, sort.key), sort.dir!)
      );
    }

    return next;
  }, [rows, sort, filterText, getValue]);

  const hasActiveFilterOrSort = Boolean((sort.key && sort.dir) || filterText.trim());

  return {
    sort,
    setSort,
    filterText,
    setFilterText,
    toggleSort,
    clearSortAndFilter,
    hasActiveFilterOrSort,
    processedRows,
  };
}

interface SortableThProps {
  label: React.ReactNode;
  sortKey: string;
  sort: SortState;
  onSort: (key: string) => void;
  align?: 'left' | 'right' | 'center';
  className?: string;
}

export const SortableTh: React.FC<SortableThProps> = ({
  label,
  sortKey,
  sort,
  onSort,
  align = 'left',
  className = '',
}) => {
  const isActive = sort.key === sortKey && sort.dir !== null;
  const justify =
    align === 'right'
      ? 'justify-end'
      : align === 'center'
        ? 'justify-center'
        : 'justify-start';

  return (
    <th
      onClick={() => onSort(sortKey)}
      title={`Click to sort ${isActive && sort.dir === 'asc' ? 'descending' : 'ascending'}`}
      className={`cursor-pointer select-none hover:bg-slate-200/70 transition-colors group ${
        isActive ? 'text-indigo-700 bg-indigo-50/70' : ''
      } ${className}`}
    >
      <div className={`inline-flex items-center gap-1 ${justify} w-full`}>
        <span>{label}</span>
        {isActive && sort.dir === 'asc' ? (
          <ArrowUp className="w-3 h-3 text-indigo-600 shrink-0" />
        ) : isActive && sort.dir === 'desc' ? (
          <ArrowDown className="w-3 h-3 text-indigo-600 shrink-0" />
        ) : (
          <ArrowUpDown className="w-3 h-3 text-slate-300 group-hover:text-slate-500 shrink-0" />
        )}
      </div>
    </th>
  );
};

interface TableClearBarProps {
  filterText?: string;
  onFilterTextChange?: (val: string) => void;
  placeholder?: string;
  sort: SortState;
  onClear: () => void;
  totalCount?: number;
  filteredCount?: number;
  extraClear?: () => void;
  hasExtraFilters?: boolean;
  className?: string;
}

export const TableToolbar: React.FC<TableClearBarProps> = ({
  filterText,
  onFilterTextChange,
  placeholder = 'Filter table...',
  sort,
  onClear,
  totalCount,
  filteredCount,
  extraClear,
  hasExtraFilters = false,
  className = '',
}) => {
  const isSorted = Boolean(sort.key && sort.dir);
  const isFiltered = Boolean(filterText && filterText.trim());
  const showClear = isSorted || isFiltered || hasExtraFilters;

  return (
    <div
      className={`flex flex-wrap items-center justify-between gap-2 px-3 py-2 bg-slate-50/80 border-b border-slate-200 text-xs ${className}`}
    >
      <div className="flex items-center gap-2 flex-1 min-w-[200px]">
        {onFilterTextChange && (
          <div className="relative flex-1 max-w-xs">
            <Search className="w-3.5 h-3.5 text-slate-400 absolute left-2.5 top-2 pointer-events-none" />
            <input
              type="text"
              value={filterText || ''}
              onChange={(e) => onFilterTextChange(e.target.value)}
              placeholder={placeholder}
              className="w-full pl-8 pr-2.5 py-1.5 border border-slate-200 rounded-lg bg-white text-xs focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
          </div>
        )}
        {isSorted && (
          <span className="inline-flex items-center gap-1 px-2 py-0.5 rounded-full bg-indigo-50 text-indigo-700 border border-indigo-200 text-[10px] font-bold">
            Sorted: {sort.key} ({sort.dir === 'asc' ? 'ASC ▲' : 'DESC ▼'})
          </span>
        )}
        {typeof filteredCount === 'number' && typeof totalCount === 'number' && filteredCount !== totalCount && (
          <span className="text-[11px] text-slate-500 font-medium">
            {filteredCount} / {totalCount} rows
          </span>
        )}
      </div>

      {showClear && (
        <button
          type="button"
          onClick={() => {
            onClear();
            if (extraClear) extraClear();
          }}
          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg bg-rose-50 hover:bg-rose-100 text-rose-700 border border-rose-200 text-[11px] font-bold transition cursor-pointer shrink-0"
        >
          <FilterX className="w-3.5 h-3.5" />
          <span>Clear Filter</span>
        </button>
      )}
    </div>
  );
};

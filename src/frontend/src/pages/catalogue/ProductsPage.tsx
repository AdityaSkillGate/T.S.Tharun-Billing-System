import React, { useState, useEffect } from 'react';
import api from '../../api/client';
import { useFeatures } from '../../context/FeatureConfigContext';
import { BulkStockPriceModal } from '../../components/BulkStockPriceModal';
import { SortableTh, TableToolbar, useTableSort } from '../../components/TableControls';
import {
  Package,
  Search,
  Plus,
  Pencil,
  Trash2,
  Tag,
  Barcode,
  Layers,
  ChevronDown,
  ChevronUp,
  X,
  Boxes,
  CheckCircle2,
  RefreshCw,
  FileSpreadsheet,
  LayoutGrid,
  ListFilter
} from 'lucide-react';

interface ProductsPageProps {
  onNavigateToImport?: () => void;
}

export type DepartmentId = 'ALL' | 'PAINT' | 'CHEMICALS' | 'ELECTRICAL' | 'PLUMBING';

interface DepartmentMeta {
  id: DepartmentId;
  name: string;
  icon: string;
  badge: string;
  description: string;
  theme: {
    activeBg: string;
    activeText: string;
    border: string;
    badgeBg: string;
    badgeText: string;
  };
}

const DEPARTMENTS: DepartmentMeta[] = [
  {
    id: 'ALL',
    name: 'All Departments',
    icon: '🌐',
    badge: 'Universal Multi-Store',
    description: 'Complete cross-industry catalogue across all retail lines',
    theme: {
      activeBg: 'bg-indigo-600',
      activeText: 'text-white',
      border: 'border-indigo-600',
      badgeBg: 'bg-indigo-50',
      badgeText: 'text-indigo-700',
    },
  },
  {
    id: 'PAINT',
    name: 'Paint & Coatings',
    icon: '🎨',
    badge: 'Paint & Hardware Store',
    description: 'Interior & Exterior Emulsions, Enamels, Primers, Waterproofing',
    theme: {
      activeBg: 'bg-purple-600',
      activeText: 'text-white',
      border: 'border-purple-600',
      badgeBg: 'bg-purple-50',
      badgeText: 'text-purple-700',
    },
  },
  {
    id: 'ELECTRICAL',
    name: 'Electricals & Lighting',
    icon: '⚡',
    badge: 'Electrical Store',
    description: 'House Wires, Cables, Modular Switches, LED Lamps, MCBs',
    theme: {
      activeBg: 'bg-amber-600',
      activeText: 'text-white',
      border: 'border-amber-600',
      badgeBg: 'bg-amber-50',
      badgeText: 'text-amber-800',
    },
  },
  {
    id: 'PLUMBING',
    name: 'Plumbing & Sanitaryware',
    icon: '🚰',
    badge: 'Plumbing Store',
    description: 'CPVC & PVC Pipes, 90° Elbows, Taps, Couplers, Valves',
    theme: {
      activeBg: 'bg-sky-600',
      activeText: 'text-white',
      border: 'border-sky-600',
      badgeBg: 'bg-sky-50',
      badgeText: 'text-sky-800',
    },
  },
  {
    id: 'CHEMICALS',
    name: 'Construction Chemicals',
    icon: '🧪',
    badge: 'Chemicals & Adhesives',
    description: 'Tile Adhesives, Epoxy Grout, Waterproofing Compounds & Thinners',
    theme: {
      activeBg: 'bg-emerald-600',
      activeText: 'text-white',
      border: 'border-emerald-600',
      badgeBg: 'bg-emerald-50',
      badgeText: 'text-emerald-800',
    },
  },
];

interface ProductListItem {
  id: string;
  name: string;
  aliasName?: string;
  code: string;
  categoryId: string;
  categoryName: string;
  brandName?: string;
  hsnCode?: string;
  variantsCount: number;
  minSellingPrice: number;
  maxSellingPrice: number;
  isActive: boolean;
}

interface ProductDetail {
  id: string;
  name: string;
  aliasName?: string;
  code: string;
  categoryId?: string;
  categoryName: string;
  brandId?: string;
  brandName?: string;
  description?: string;
  hsnCode?: string;
  isActive?: boolean;
  variants: Array<{
    id: string;
    variantName: string;
    sku: string;
    primaryBarcode?: string;
    unitId?: string;
    unitSymbol: string;
    taxRateId?: string;
    size?: string;
    colour?: string;
    sellingPrice: number;
    mrp: number;
    purchasePrice: number;
    reorderLevel: number;
  }>;
}

interface Category {
  id: string;
  name: string;
  code: string;
  description?: string;
}

interface Brand {
  id: string;
  name: string;
  code: string;
}

interface Unit {
  id: string;
  name: string;
  symbol: string;
  allowDecimals: boolean;
}

interface TaxRate {
  id: string;
  name: string;
  ratePercentage: number;
}

export function getCategoryDepartment(catName: string, catCode?: string): DepartmentId {
  const text = `${catName} ${catCode || ''}`.toLowerCase();
  if (
    text.includes('paint') ||
    text.includes('emulsion') ||
    text.includes('enamel') ||
    text.includes('waterproof') ||
    text.includes('interior') ||
    text.includes('exterior')
  ) {
    return 'PAINT';
  }
  if (
    text.includes('electr') ||
    text.includes('cable') ||
    text.includes('wire') ||
    text.includes('switch') ||
    text.includes('light') ||
    text.includes('mcb') ||
    text.includes('lamp')
  ) {
    return 'ELECTRICAL';
  }
  // Check Supermarket BEFORE Plumbing so "staples" doesn't match "tap"
  if (
    text.includes('chem') ||
    text.includes('adhesive') ||
    text.includes('grout') ||
    text.includes('epoxy') ||
    text.includes('waterproof') ||
    text.includes('thinner') ||
    text.includes('putty') ||
    text.includes('termite') ||
    text.includes('solvent')
  ) {
    return 'CHEMICALS';
  }
  if (
    text.includes('paint') ||
    text.includes('emulsion') ||
    text.includes('enamel') ||
    text.includes('primer')
  ) {
    return 'PAINT';
  }
  if (
    text.includes('elec') ||
    text.includes('wire') ||
    text.includes('cable') ||
    text.includes('switch') ||
    text.includes('led') ||
    text.includes('light') ||
    text.includes('mcb') ||
    text.includes('motor')
  ) {
    return 'ELECTRICAL';
  }
  if (
    text.includes('plumb') ||
    text.includes('pipe') ||
    text.includes('sanitary') ||
    text.includes('valve') ||
    /\btaps?\b/.test(text) ||
    text.includes('cpvc') ||
    text.includes('pvc') ||
    text.includes('cock')
  ) {
    return 'PLUMBING';
  }
  return 'ALL';
}

export function getCategoryBadgeStyle(catName: string, catCode?: string) {
  const dept = getCategoryDepartment(catName, catCode);
  switch (dept) {
    case 'PAINT':
      return 'bg-purple-50 text-purple-700 border-purple-200';
    case 'CHEMICALS':
      return 'bg-emerald-50 text-emerald-800 border-emerald-200';
    case 'ELECTRICAL':
      return 'bg-amber-50 text-amber-800 border-amber-200';
    case 'PLUMBING':
      return 'bg-sky-50 text-sky-800 border-sky-200';
    default:
      return 'bg-slate-100 text-slate-700 border-slate-200';
  }
}

export const ProductsPage: React.FC<ProductsPageProps> = ({ onNavigateToImport }) => {
  const [products, setProducts] = useState<ProductListItem[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  const [brands, setBrands] = useState<Brand[]>([]);
  const [units, setUnits] = useState<Unit[]>([]);
  const [taxRates, setTaxRates] = useState<TaxRate[]>([]);

  // Department & Category Filters
  const [selectedDept, setSelectedDept] = useState<DepartmentId>('ALL');
  const [selectedCategory, setSelectedCategory] = useState<string>('');
  const [selectedBrand, setSelectedBrand] = useState<string>('');
  const [search, setSearch] = useState('');
  const [groupByCategory, setGroupByCategory] = useState<boolean>(true);
  const [isLoading, setIsLoading] = useState(true);

  // Pagination State
  const [currentPage, setCurrentPage] = useState<number>(1);
  const [pageSize, setPageSize] = useState<number>(50);
  const [totalCount, setTotalCount] = useState<number>(0);

  // Expanded Product Row for viewing variants
  const [expandedProductId, setExpandedProductId] = useState<string | null>(null);
  const [expandedProductDetail, setExpandedProductDetail] = useState<ProductDetail | null>(null);
  const [isDetailLoading, setIsDetailLoading] = useState(false);

  const { hasFeature } = useFeatures();
  const canCreateProduct = hasFeature('product.create');
  const canEditProduct = hasFeature('product.edit');
  const canDeleteProduct = hasFeature('product.delete');
  const canQuickAddMaster = hasFeature('product.quick_add_master');

  // New / Edit Product Modal
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showBulkModal, setShowBulkModal] = useState(false);
  const [editingProductId, setEditingProductId] = useState<string | null>(null);
  const [modalDept, setModalDept] = useState<DepartmentId>('PAINT');
  const [name, setName] = useState('');
  const [aliasName, setAliasName] = useState('');
  const [code, setCode] = useState('');
  const [hsnCode, setHsnCode] = useState('3208');
  const [categoryId, setCategoryId] = useState('');
  const [brandId, setBrandId] = useState('');
  const [description, setDescription] = useState('');

  // Quick-add Category / Brand / Unit mini-modal
  const [quickAddType, setQuickAddType] = useState<'category' | 'brand' | 'unit' | null>(null);
  const [quickAddTargetVariantIdx, setQuickAddTargetVariantIdx] = useState<number | null>(null);
  const [quickAddName, setQuickAddName] = useState('');
  const [quickAddCode, setQuickAddCode] = useState('');
  const [quickAddSymbol, setQuickAddSymbol] = useState('');
  const [quickAddSaving, setQuickAddSaving] = useState(false);
  const [quickAddError, setQuickAddError] = useState<string | null>(null);

  // Variants in Modal (NO default values in Purchase Cost, Selling Price, or MRP)
  const [variants, setVariants] = useState<Array<{
    id?: string;
    variantName: string;
    sku: string;
    primaryBarcode: string;
    unitId: string;
    taxRateId: string;
    size: string;
    colour: string;
    sellingPrice: string;
    mrp: string;
    purchasePrice: string;
  }>>([
    {
      variantName: '',
      sku: '',
      primaryBarcode: '',
      unitId: '',
      taxRateId: '',
      size: '',
      colour: '',
      sellingPrice: '',
      mrp: '',
      purchasePrice: '',
    },
  ]);

  const [createError, setCreateError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadFilterData = async () => {
    try {
      const [catRes, brandRes, unitRes, taxRes] = await Promise.all([
        api.get('/categories'),
        api.get('/brands'),
        api.get('/units'),
        api.get('/tax-rates'),
      ]);
      setCategories(catRes.data);
      setBrands(brandRes.data);
      setUnits(unitRes.data);
      setTaxRates(taxRes.data);

      if (catRes.data?.length > 0) setCategoryId(catRes.data[0].id);
      if (brandRes.data?.length > 0) setBrandId(brandRes.data[0].id);
      if (unitRes.data?.length > 0) {
        setVariants((prev) =>
          prev.map((v) => ({ ...v, unitId: v.unitId || unitRes.data[0].id }))
        );
      }
      if (taxRes.data?.length > 0) {
        const defaultTaxId =
          taxRes.data.find((t: TaxRate) => Number(t.ratePercentage) === 18)?.id ||
          taxRes.data.find((t: TaxRate) => Number(t.ratePercentage) > 0)?.id ||
          taxRes.data[0].id;
        setVariants((prev) =>
          prev.map((v) => ({ ...v, taxRateId: v.taxRateId || defaultTaxId }))
        );
      }
    } catch (err) {
      console.error('Failed to load filter metadata', err);
    }
  };

  const fetchProducts = async () => {
    setIsLoading(true);
    try {
      const params = new URLSearchParams();
      if (search) params.append('search', search);
      if (selectedCategory) params.append('categoryId', selectedCategory);
      if (selectedBrand) params.append('brandId', selectedBrand);
      params.append('page', currentPage.toString());
      params.append('pageSize', pageSize.toString());

      const res = await api.get(`/products?${params.toString()}`);
      setProducts(res.data);

      const totalHeader = res.headers['x-total-count'];
      if (totalHeader) {
        setTotalCount(parseInt(totalHeader, 10) || 0);
      } else {
        setTotalCount(res.data.length);
      }
    } catch (err) {
      console.error('Failed to fetch catalogue products', err);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    loadFilterData();
  }, []);

  useEffect(() => {
    setCurrentPage(1);
  }, [search, selectedCategory, selectedBrand]);

  useEffect(() => {
    const delayDebounce = setTimeout(() => {
      fetchProducts();
    }, 200);
    return () => clearTimeout(delayDebounce);
  }, [search, selectedCategory, selectedBrand, currentPage, pageSize]);

  // Filter products by selected department in UI
  const filteredProducts = products.filter((p) => {
    if (selectedDept === 'ALL') return true;
    const prodDept = getCategoryDepartment(p.categoryName);
    return prodDept === selectedDept;
  });

  const productTable = useTableSort(filteredProducts);

  // Calculate department counts
  const departmentCounts: Record<DepartmentId, number> = {
    ALL: products.length,
    PAINT: products.filter((p) => getCategoryDepartment(p.categoryName) === 'PAINT').length,
    CHEMICALS: products.filter((p) => getCategoryDepartment(p.categoryName) === 'CHEMICALS').length,
    ELECTRICAL: products.filter((p) => getCategoryDepartment(p.categoryName) === 'ELECTRICAL').length,
    PLUMBING: products.filter((p) => getCategoryDepartment(p.categoryName) === 'PLUMBING').length,
  };

  // Categories belonging to current department
  const visibleCategories = categories.filter((c) => {
    if (selectedDept === 'ALL') return true;
    return getCategoryDepartment(c.name, c.code) === selectedDept;
  });

  // Group products by category (respecting current sort & quick filter!)
  const productsByCategory: { [catName: string]: ProductListItem[] } = {};
  productTable.processedRows.forEach((p) => {
    const cat = p.categoryName || 'Uncategorized';
    if (!productsByCategory[cat]) {
      productsByCategory[cat] = [];
    }
    productsByCategory[cat].push(p);
  });

  const toggleExpand = async (productId: string) => {
    if (expandedProductId === productId) {
      setExpandedProductId(null);
      setExpandedProductDetail(null);
      return;
    }

    setExpandedProductId(productId);
    setIsDetailLoading(true);
    try {
      const res = await api.get(`/products/${productId}`);
      setExpandedProductDetail(res.data);
    } catch (err) {
      console.error('Failed to load variant details', err);
    } finally {
      setIsDetailLoading(false);
    }
  };

  const addVariantRow = () => {
    const defaultUnit = units[0]?.id || '';
    const defaultTax =
      taxRates.find((t) => Number(t.ratePercentage) === 18)?.id ||
      taxRates.find((t) => Number(t.ratePercentage) > 0)?.id ||
      taxRates[0]?.id ||
      '';
    setVariants([
      ...variants,
      {
        variantName: '',
        sku: '',
        primaryBarcode: '',
        unitId: defaultUnit,
        taxRateId: defaultTax,
        size: '',
        colour: '',
        sellingPrice: '',
        mrp: '',
        purchasePrice: '',
      },
    ]);
  };

  const removeVariantRow = (index: number) => {
    if (variants.length <= 1) return;
    setVariants(variants.filter((_, i) => i !== index));
  };

  const updateVariant = (index: number, field: string, val: string) => {
    setVariants(variants.map((v, i) => (i === index ? { ...v, [field]: val } : v)));
  };

  const handleOpenCreateModal = () => {
    setEditingProductId(null);
    setCreateError(null);
    setName('');
    setAliasName('');
    setCode('');
    setDescription('');
    setHsnCode('');
    setVariants([
      {
        variantName: '',
        sku: '',
        primaryBarcode: '',
        unitId: units[0]?.id || '',
        taxRateId: taxRates.find((t) => t.ratePercentage === 18)?.id || taxRates[0]?.id || '',
        size: '',
        colour: '',
        sellingPrice: '',
        mrp: '',
        purchasePrice: '',
      },
    ]);
    setShowCreateModal(true);
  };

  const handleOpenEditProduct = async (productId: string, e?: React.MouseEvent) => {
    if (e) e.stopPropagation();
    setCreateError(null);
    try {
      const res = await api.get(`/products/${productId}`);
      const detail: ProductDetail = res.data;
      setEditingProductId(detail.id);
      setName(detail.name || '');
      setAliasName(detail.aliasName || '');
      setCode(detail.code || '');
      setHsnCode(detail.hsnCode || '');
      setCategoryId(detail.categoryId || categories[0]?.id || '');
      setBrandId(detail.brandId || '');
      setDescription(detail.description || '');
      setVariants(
        (detail.variants || []).map((v) => ({
          id: v.id,
          variantName: v.variantName || '',
          sku: v.sku || '',
          primaryBarcode: v.primaryBarcode || '',
          unitId: v.unitId || units[0]?.id || '',
          taxRateId:
            v.taxRateId ||
            taxRates.find((t) => Number(t.ratePercentage) === 18)?.id ||
            taxRates.find((t) => Number(t.ratePercentage) > 0)?.id ||
            taxRates[0]?.id ||
            '',
          size: v.size || '',
          colour: v.colour || '',
          sellingPrice: v.sellingPrice ? String(v.sellingPrice) : '',
          mrp: v.mrp ? String(v.mrp) : '',
          purchasePrice: v.purchasePrice ? String(v.purchasePrice) : '',
        }))
      );
      setShowCreateModal(true);
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to load product details for editing.');
    }
  };

  const handleDeleteProduct = async (p: ProductListItem, e: React.MouseEvent) => {
    e.stopPropagation();
    if (!window.confirm(`Delete product "${p.name}"? It will be hidden from the catalogue and billing search.`)) return;
    try {
      await api.delete(`/products/${p.id}`);
      fetchProducts();
    } catch (err: any) {
      alert(err.response?.data?.message || 'Failed to delete product.');
    }
  };

  const handleQuickAddSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!quickAddType || !quickAddName.trim()) return;
    setQuickAddSaving(true);
    setQuickAddError(null);
    try {
      if (quickAddType === 'category') {
        const res = await api.post('/categories', {
          name: quickAddName.trim(),
          code: quickAddCode.trim(),
        });
        const created: Category = res.data;
        setCategories((prev) => [...prev, created].sort((a, b) => a.name.localeCompare(b.name)));
        setCategoryId(created.id);
      } else if (quickAddType === 'brand') {
        const res = await api.post('/brands', {
          name: quickAddName.trim(),
          code: quickAddCode.trim(),
        });
        const created: Brand = res.data;
        setBrands((prev) => [...prev, created].sort((a, b) => a.name.localeCompare(b.name)));
        setBrandId(created.id);
      } else if (quickAddType === 'unit') {
        const res = await api.post('/units', {
          name: quickAddName.trim(),
          code: quickAddCode.trim(),
          symbol: quickAddSymbol.trim() || quickAddName.trim(),
          allowDecimals: false,
          decimalPlaces: 2,
        });
        const created: Unit = res.data;
        setUnits((prev) => [...prev, created].sort((a, b) => a.name.localeCompare(b.name)));
        if (quickAddTargetVariantIdx !== null) {
          updateVariant(quickAddTargetVariantIdx, 'unitId', created.id);
        }
      }
      setQuickAddType(null);
      setQuickAddTargetVariantIdx(null);
      setQuickAddName('');
      setQuickAddCode('');
      setQuickAddSymbol('');
    } catch (err: any) {
      setQuickAddError(err.response?.data?.message || 'Failed to add item.');
    } finally {
      setQuickAddSaving(false);
    }
  };

  const handleDeptChangeInModal = (dept: DepartmentId) => {
    setModalDept(dept);
    const matchingCats = categories.filter((c) => getCategoryDepartment(c.name, c.code) === dept);
    if (matchingCats.length > 0) {
      setCategoryId(matchingCats[0].id);
    }

    // Set sensible HSN/unit hints for this department without pre-filling price defaults
    if (dept === 'PAINT') {
      setHsnCode('3208');
      const unitLtr = units.find((u) => u.symbol === 'L' || u.name.includes('Litre'))?.id || units[0]?.id;
      setVariants((prev) => prev.map((v, i) => (i === 0 ? { ...v, unitId: unitLtr || v.unitId, taxRateId: taxRates.find((t) => t.ratePercentage === 18)?.id || v.taxRateId } : v)));
    } else if (dept === 'ELECTRICAL') {
      setHsnCode('8544');
      const unitMtr = units.find((u) => u.symbol === 'm' || u.name.includes('Metre'))?.id || units[0]?.id;
      setVariants((prev) => prev.map((v, i) => (i === 0 ? { ...v, unitId: unitMtr || v.unitId, taxRateId: taxRates.find((t) => t.ratePercentage === 18)?.id || v.taxRateId } : v)));
    } else if (dept === 'PLUMBING') {
      setHsnCode('3917');
      const unitPc = units.find((u) => u.symbol === 'pc' || u.name.includes('Piece'))?.id || units[0]?.id;
      setVariants((prev) => prev.map((v, i) => (i === 0 ? { ...v, unitId: unitPc || v.unitId, taxRateId: taxRates.find((t) => t.ratePercentage === 18)?.id || v.taxRateId } : v)));
    } else if (dept === 'CHEMICALS') {
      setHsnCode('3824');
      const unitKg = units.find((u) => u.symbol === 'kg' || u.name.includes('Kilogram'))?.id || units[0]?.id;
      setVariants((prev) => prev.map((v, i) => (i === 0 ? { ...v, unitId: unitKg || v.unitId, taxRateId: taxRates.find((t) => t.ratePercentage === 18)?.id || v.taxRateId } : v)));
    }
  };

  const handleCreateProduct = async (e: React.FormEvent) => {
    e.preventDefault();
    setCreateError(null);
    setIsSubmitting(true);

    try {
      const payload = {
        name,
        aliasName: aliasName.trim() || null,
        code,
        hsnCode,
        categoryId,
        brandId: brandId || null,
        description,
        isActive: true,
        variants: variants.map((v) => ({
          id: v.id || undefined,
          variantName: v.variantName,
          sku: v.sku,
          primaryBarcode: v.primaryBarcode || null,
          unitId: v.unitId,
          taxRateId: v.taxRateId || null,
          size: v.size,
          colour: v.colour,
          sellingPrice: parseFloat(v.sellingPrice) || 0,
          mrp: parseFloat(v.mrp) || 0,
          purchasePrice: parseFloat(v.purchasePrice) || 0,
          isActive: true,
        })),
      };

      if (editingProductId) {
        await api.put(`/products/${editingProductId}`, payload);
      } else {
        await api.post('/products', payload);
      }

      setShowCreateModal(false);
      setEditingProductId(null);
      setName('');
      setAliasName('');
      setCode('');
      setHsnCode('');
      setDescription('');
      if (expandedProductId === editingProductId) {
        setExpandedProductId(null);
        setExpandedProductDetail(null);
      }
      fetchProducts();
    } catch (err: any) {
      setCreateError(err.response?.data?.message || (editingProductId ? 'Failed to update product' : 'Failed to create product'));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
      {/* Top Header */}
      <div className="flex flex-col md:flex-row md:items-center justify-between pb-4 border-b border-slate-200">
        <div>
          <div className="flex items-center space-x-2">
            <div className="p-2 bg-indigo-600 rounded-xl text-white shadow-md shadow-indigo-600/30">
              <Package className="w-5 h-5" />
            </div>
            <div>
              <h1 className="text-2xl font-black text-slate-900 tracking-tight">
                Product Master & Category Catalogue
              </h1>
              <p className="text-xs text-slate-500 mt-0.5">
                Segmented multi-industry catalogue for Paints, Construction Chemicals, Electricals &amp; Plumbing
              </p>
            </div>
          </div>
        </div>

        <div className="mt-4 md:mt-0 flex items-center space-x-2.5">
          <button
            onClick={fetchProducts}
            className="p-2.5 border border-slate-300 rounded-xl hover:bg-slate-50 text-slate-700 transition"
            title="Refresh catalogue"
          >
            <RefreshCw className={`w-4 h-4 ${isLoading ? 'animate-spin' : ''}`} />
          </button>
          <button
            type="button"
            onClick={() => setShowBulkModal(true)}
            className="inline-flex items-center space-x-2 bg-amber-600 hover:bg-amber-700 text-white px-3.5 py-2.5 rounded-xl font-bold text-xs shadow-sm transition cursor-pointer"
          >
            <FileSpreadsheet className="w-4 h-4" />
            <span>Bulk Qty &amp; Price Excel</span>
          </button>
          {onNavigateToImport && (
            <button
              onClick={onNavigateToImport}
              className="inline-flex items-center space-x-2 bg-emerald-600 hover:bg-emerald-500 text-white px-3.5 py-2.5 rounded-xl font-bold text-xs shadow-sm transition"
            >
              <FileSpreadsheet className="w-4 h-4" />
              <span>Import Excel</span>
            </button>
          )}
          {canCreateProduct && (
            <button
              onClick={handleOpenCreateModal}
              className="inline-flex items-center space-x-2 bg-indigo-600 hover:bg-indigo-700 text-white px-4 py-2.5 rounded-xl font-bold text-xs shadow-md shadow-indigo-600/30 transition cursor-pointer"
            >
              <Plus className="w-4 h-4" />
              <span>Add New Product</span>
            </button>
          )}
        </div>
      </div>

      {/* Industry Department Switcher Bar */}
      <div>
        <div className="flex items-center justify-between mb-2">
          <span className="text-xs font-bold uppercase tracking-wider text-slate-500">
            Select Industry Vertical / Department
          </span>
          <span className="text-xs text-slate-400 font-medium">
            Showing {filteredProducts.length} of {products.length} Products
          </span>
        </div>

        <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-5 gap-3">
          {DEPARTMENTS.map((dept) => {
            const isSelected = selectedDept === dept.id;
            const count = departmentCounts[dept.id] || 0;

            return (
              <button
                key={dept.id}
                onClick={() => {
                  setSelectedDept(dept.id);
                  setSelectedCategory(''); // Reset sub-category filter on department change
                }}
                className={`p-3.5 rounded-2xl border text-left transition-all cursor-pointer relative overflow-hidden group ${
                  isSelected
                    ? `${dept.theme.activeBg} ${dept.theme.activeText} border-transparent shadow-lg shadow-indigo-900/20 ring-2 ring-indigo-400/40`
                    : 'bg-white hover:bg-slate-50/80 border-slate-200 text-slate-800 hover:border-slate-300 shadow-xs'
                }`}
              >
                <div className="flex items-center justify-between">
                  <span className="text-2xl">{dept.icon}</span>
                  <span
                    className={`text-[11px] font-black px-2 py-0.5 rounded-full ${
                      isSelected
                        ? 'bg-white/20 text-white font-mono'
                        : `${dept.theme.badgeBg} ${dept.theme.badgeText} font-mono`
                    }`}
                  >
                    {count} {count === 1 ? 'item' : 'items'}
                  </span>
                </div>

                <div className="mt-2.5">
                  <div className={`font-extrabold text-sm leading-tight ${isSelected ? 'text-white' : 'text-slate-900'}`}>
                    {dept.name}
                  </div>
                  <div
                    className={`text-[10px] mt-0.5 truncate ${
                      isSelected ? 'text-white/80' : 'text-slate-400'
                    }`}
                  >
                    {dept.badge}
                  </div>
                </div>
              </button>
            );
          })}
        </div>
      </div>

      {/* Sub-Category Filter Chips Strip */}
      <div className="bg-white border border-slate-200 rounded-2xl p-4 shadow-xs space-y-3">
        <div className="flex flex-col lg:flex-row gap-3 items-stretch lg:items-center justify-between text-xs">
          {/* Search Input */}
          <div className="relative flex-1">
            <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-3" />
            <input
              type="text"
              placeholder="Search product title, SKU variant, or scan barcode..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="w-full pl-10 pr-4 py-2.5 bg-slate-50/70 border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:bg-white text-xs transition"
            />
          </div>

          {/* Brand Filter */}
          <div className="flex items-center space-x-2">
            <select
              value={selectedBrand}
              onChange={(e) => setSelectedBrand(e.target.value)}
              className="border border-slate-200 rounded-xl px-3 py-2.5 bg-slate-50/70 text-xs font-medium focus:ring-2 focus:ring-indigo-500 focus:bg-white"
            >
              <option value="">All Brands ({brands.length})</option>
              {brands.map((b) => (
                <option key={b.id} value={b.id}>
                  {b.name}
                </option>
              ))}
            </select>

            {/* View Mode Toggle */}
            <div className="bg-slate-100 p-1 rounded-xl flex items-center space-x-1 border border-slate-200">
              <button
                type="button"
                onClick={() => setGroupByCategory(true)}
                className={`px-2.5 py-1.5 rounded-lg font-bold text-xs flex items-center space-x-1.5 transition ${
                  groupByCategory ? 'bg-white text-indigo-700 shadow-xs' : 'text-slate-500 hover:text-slate-800'
                }`}
                title="Group products by category"
              >
                <LayoutGrid className="w-3.5 h-3.5" />
                <span>Grouped</span>
              </button>
              <button
                type="button"
                onClick={() => setGroupByCategory(false)}
                className={`px-2.5 py-1.5 rounded-lg font-bold text-xs flex items-center space-x-1.5 transition ${
                  !groupByCategory ? 'bg-white text-indigo-700 shadow-xs' : 'text-slate-500 hover:text-slate-800'
                }`}
                title="View flat table"
              >
                <ListFilter className="w-3.5 h-3.5" />
                <span>Table</span>
              </button>
            </div>
          </div>
        </div>

        {/* Category Pill Filters */}
        <div className="flex flex-wrap items-center gap-1.5 pt-2 border-t border-slate-100">
          <span className="text-[10px] font-bold uppercase text-slate-400 tracking-wider mr-1">
            Category Filter:
          </span>
          <button
            type="button"
            onClick={() => setSelectedCategory('')}
            className={`px-3 py-1 rounded-full text-xs font-semibold transition cursor-pointer ${
              selectedCategory === ''
                ? 'bg-slate-900 text-white shadow-xs'
                : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
            }`}
          >
            All Categories ({visibleCategories.length})
          </button>

          {visibleCategories.map((c) => {
            const isCatActive = selectedCategory === c.id;
            const catCount = products.filter((p) => p.categoryId === c.id || p.categoryName === c.name).length;
            const badgeClass = getCategoryBadgeStyle(c.name, c.code);

            return (
              <button
                key={c.id}
                type="button"
                onClick={() => setSelectedCategory(isCatActive ? '' : c.id)}
                className={`px-3 py-1 rounded-full text-xs font-semibold flex items-center space-x-1.5 transition cursor-pointer border ${
                  isCatActive
                    ? 'bg-indigo-600 text-white border-indigo-600 shadow-xs'
                    : `${badgeClass} hover:opacity-80`
                }`}
              >
                <span>{c.name}</span>
                <span className={`text-[10px] font-mono px-1.5 rounded-full ${isCatActive ? 'bg-white/20' : 'bg-black/5'}`}>
                  {catCount}
                </span>
              </button>
            );
          })}
        </div>
      </div>

      {/* Products Content Area */}
      {isLoading ? (
        <div className="bg-white border border-slate-200 rounded-2xl p-12 text-center text-slate-500 text-xs shadow-xs">
          <div className="w-7 h-7 border-2 border-indigo-600 border-t-transparent rounded-full animate-spin mx-auto mb-2" />
          Loading products catalogue...
        </div>
      ) : filteredProducts.length === 0 ? (
        <div className="bg-white border border-slate-200 rounded-2xl p-16 text-center text-slate-400 text-xs shadow-xs space-y-2">
          <Boxes className="w-10 h-10 mx-auto text-slate-300" />
          <div className="text-base font-bold text-slate-700">No products found in this category</div>
          <p className="text-slate-400 max-w-sm mx-auto">
            Try switching to another department above or use the "+ Add New Product" button to add catalogue items.
          </p>
        </div>
      ) : groupByCategory ? (
        /* CATEGORY GROUPED ACCORDION VIEW */
        <div className="space-y-6">
          {Object.entries(productsByCategory).map(([categoryName, catProducts]) => {
            const sample = catProducts[0];
            const dept = getCategoryDepartment(categoryName);
            const badgeStyle = getCategoryBadgeStyle(categoryName);

            return (
              <div
                key={categoryName}
                className="bg-white border border-slate-200 rounded-2xl shadow-xs overflow-hidden"
              >
                {/* Category Header Bar */}
                <div className="bg-slate-50/80 px-6 py-3.5 border-b border-slate-200 flex items-center justify-between">
                  <div className="flex items-center space-x-3">
                    <span className="text-lg">
                      {dept === 'PAINT'
                        ? '🎨'
                        : dept === 'CHEMICALS'
                        ? '🧪'
                        : dept === 'ELECTRICAL'
                        ? '⚡'
                        : dept === 'PLUMBING'
                        ? '🚰'
                        : '📦'}
                    </span>
                    <div>
                      <div className="flex items-center space-x-2">
                        <h3 className="font-extrabold text-sm text-slate-900">{categoryName}</h3>
                        <span className={`text-[10px] font-bold px-2 py-0.5 rounded-full border ${badgeStyle}`}>
                          {dept}
                        </span>
                      </div>
                      <p className="text-[11px] text-slate-500">
                        {catProducts.length} {catProducts.length === 1 ? 'Product line' : 'Product lines'} · HSN: {sample.hsnCode || '3208'}
                      </p>
                    </div>
                  </div>

                  <span className="text-xs font-mono font-bold text-indigo-700 bg-indigo-50 px-2.5 py-1 rounded-lg border border-indigo-100">
                    {catProducts.reduce((sum, p) => sum + p.variantsCount, 0)} Total SKUs
                  </span>
                </div>

                {/* Table for this category */}
                <div className="overflow-x-auto">
                  <table className="w-full text-left text-xs">
                    <thead className="bg-slate-100/50 text-slate-500 uppercase tracking-wider text-[10px] border-b border-slate-200">
                      <tr>
                        <SortableTh label="Product Name & Code" sortKey="name" sort={productTable.sort} onSort={productTable.toggleSort} className="py-2.5 px-4" />
                        <SortableTh label="Brand" sortKey="brandName" sort={productTable.sort} onSort={productTable.toggleSort} className="py-2.5 px-4" />
                        <SortableTh label="HSN" sortKey="hsnCode" sort={productTable.sort} onSort={productTable.toggleSort} className="py-2.5 px-4" />
                        <SortableTh label="SKU Variants" sortKey="variantsCount" sort={productTable.sort} onSort={productTable.toggleSort} className="py-2.5 px-4" />
                        <SortableTh label="Selling Price Range" sortKey="minSellingPrice" sort={productTable.sort} onSort={productTable.toggleSort} align="right" className="py-2.5 px-4" />
                        <SortableTh label="Status" sortKey="isActive" sort={productTable.sort} onSort={productTable.toggleSort} align="center" className="py-2.5 px-4" />
                        <th className="py-2.5 px-4 text-right">Action</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {catProducts.map((p) => {
                        const isExpanded = expandedProductId === p.id;
                        return (
                          <React.Fragment key={p.id}>
                            <tr
                              onClick={() => toggleExpand(p.id)}
                              className={`cursor-pointer transition hover:bg-slate-50/80 ${
                                isExpanded ? 'bg-indigo-50/30' : ''
                              }`}
                            >
                              <td className="py-3 px-4 font-semibold text-slate-900">
                                <div className="text-xs font-bold">{p.name}</div>
                                <div className="flex items-center gap-1.5 mt-0.5">
                                  <span className="text-[10px] text-slate-400 font-mono">{p.code}</span>
                                  {p.aliasName && (
                                    <span className="text-[10px] font-semibold text-indigo-700 bg-indigo-50 border border-indigo-100 px-1.5 rounded">
                                      Alias: {p.aliasName}
                                    </span>
                                  )}
                                </div>
                              </td>
                              <td className="py-3 px-4 font-medium text-slate-700">
                                {p.brandName || '—'}
                              </td>
                              <td className="py-3 px-4 font-mono text-slate-500">
                                {p.hsnCode || '—'}
                              </td>
                              <td className="py-3 px-4">
                                <span className="inline-flex items-center text-[11px] font-semibold text-indigo-700 bg-indigo-50 px-2 py-0.5 rounded-md border border-indigo-100">
                                  {p.variantsCount} {p.variantsCount === 1 ? 'Variant' : 'Variants'}
                                </span>
                              </td>
                              <td className="py-3 px-4 text-right font-mono font-bold text-emerald-700 text-xs">
                                {p.minSellingPrice === p.maxSellingPrice
                                  ? `₹${p.minSellingPrice.toFixed(2)}`
                                  : `₹${p.minSellingPrice.toFixed(2)} - ₹${p.maxSellingPrice.toFixed(2)}`}
                              </td>
                              <td className="py-3 px-4 text-center">
                                <span className="inline-flex items-center text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-full border border-emerald-200">
                                  <CheckCircle2 className="w-3 h-3 mr-1 text-emerald-600" />
                                  Active
                                </span>
                              </td>
                              <td className="py-3 px-4 text-right whitespace-nowrap">
                                <div className="inline-flex items-center gap-1">
                                  {canEditProduct && (
                                    <button
                                      type="button"
                                      onClick={(e) => handleOpenEditProduct(p.id, e)}
                                      title="Edit Product"
                                      className="p-1.5 rounded-lg text-amber-700 hover:bg-amber-50 transition cursor-pointer"
                                    >
                                      <Pencil className="w-3.5 h-3.5" />
                                    </button>
                                  )}
                                  {canDeleteProduct && (
                                    <button
                                      type="button"
                                      onClick={(e) => handleDeleteProduct(p, e)}
                                      title="Delete Product"
                                      className="p-1.5 rounded-lg text-rose-600 hover:bg-rose-50 transition cursor-pointer"
                                    >
                                      <Trash2 className="w-3.5 h-3.5" />
                                    </button>
                                  )}
                                  <button className="p-1 text-slate-400 hover:text-indigo-600 transition">
                                    {isExpanded ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
                                  </button>
                                </div>
                              </td>
                            </tr>

                            {/* Expanded Variants Accordion */}
                            {isExpanded && (
                              <tr>
                                <td colSpan={7} className="bg-slate-50/90 p-4 border-b border-slate-200">
                                  {isDetailLoading ? (
                                    <div className="text-center py-4 text-slate-400 text-xs">Loading variant details...</div>
                                  ) : expandedProductDetail ? (
                                    <div className="space-y-3">
                                      <div className="text-xs font-bold text-slate-700 flex items-center space-x-1.5">
                                        <Layers className="w-4 h-4 text-indigo-600" />
                                        <span>SKU Pack Variants for {expandedProductDetail.name}</span>
                                      </div>
                                      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
                                        {expandedProductDetail.variants.map((v) => (
                                          <div
                                            key={v.id}
                                            className="bg-white border border-slate-200 rounded-xl p-3 shadow-2xs space-y-2 text-xs"
                                          >
                                            <div className="flex justify-between items-start">
                                              <span className="font-bold text-slate-900">{v.variantName}</span>
                                              <span className="text-[10px] font-mono bg-slate-100 text-slate-700 px-1.5 py-0.5 rounded font-semibold">
                                                {v.sku}
                                              </span>
                                            </div>

                                            <div className="flex items-center space-x-2 text-[11px] text-slate-500">
                                              {v.primaryBarcode ? (
                                                <span className="flex items-center font-mono text-indigo-600 font-medium">
                                                  <Barcode className="w-3.5 h-3.5 mr-1" />
                                                  {v.primaryBarcode}
                                                </span>
                                              ) : (
                                                <span className="text-slate-400 italic">No Barcode (Manual Search)</span>
                                              )}
                                            </div>

                                            <div className="pt-2 border-t border-slate-100 grid grid-cols-3 gap-1 text-[11px]">
                                              <div>
                                                <span className="text-slate-400 block text-[9px] uppercase font-bold">Cost</span>
                                                <span className="font-semibold text-slate-700">₹{v.purchasePrice}</span>
                                              </div>
                                              <div>
                                                <span className="text-slate-400 block text-[9px] uppercase font-bold">Selling</span>
                                                <span className="font-bold text-emerald-700">₹{v.sellingPrice}</span>
                                              </div>
                                              <div>
                                                <span className="text-slate-400 block text-[9px] uppercase font-bold">MRP</span>
                                                <span className="font-semibold text-slate-400 line-through">₹{v.mrp}</span>
                                              </div>
                                            </div>
                                          </div>
                                        ))}
                                      </div>
                                    </div>
                                  ) : null}
                                </td>
                              </tr>
                            )}
                          </React.Fragment>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              </div>
            );
          })}
        </div>
      ) : (
        /* FLAT TABLE VIEW */
        <div className="bg-white border border-slate-200 rounded-2xl shadow-xs overflow-hidden">
          <TableToolbar
            sort={productTable.sort}
            filterText={productTable.filterText}
            onFilterTextChange={productTable.setFilterText}
            placeholder="Quick filter loaded products..."
            totalCount={filteredProducts.length}
            filteredCount={productTable.processedRows.length}
            hasExtraFilters={Boolean(search || selectedCategory || selectedBrand || selectedDept !== 'ALL')}
            extraClear={() => {
              setSearch('');
              setSelectedCategory('');
              setSelectedBrand('');
              setSelectedDept('ALL');
              setCurrentPage(1);
            }}
            onClear={productTable.clearSortAndFilter}
          />
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 text-slate-500 uppercase tracking-wider text-[11px] border-b border-slate-200">
                <tr>
                  <SortableTh label="Product Name & Code" sortKey="name" sort={productTable.sort} onSort={productTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Category" sortKey="categoryName" sort={productTable.sort} onSort={productTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Brand" sortKey="brandName" sort={productTable.sort} onSort={productTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="HSN" sortKey="hsnCode" sort={productTable.sort} onSort={productTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Variants" sortKey="variantsCount" sort={productTable.sort} onSort={productTable.toggleSort} className="py-3 px-4" />
                  <SortableTh label="Price Range" sortKey="minSellingPrice" sort={productTable.sort} onSort={productTable.toggleSort} align="right" className="py-3 px-4" />
                  <SortableTh label="Status" sortKey="isActive" sort={productTable.sort} onSort={productTable.toggleSort} align="center" className="py-3 px-4" />
                  <th className="py-3 px-4 text-right">Details</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {productTable.processedRows.map((p) => {
                  const isExpanded = expandedProductId === p.id;
                  const badgeStyle = getCategoryBadgeStyle(p.categoryName);

                  return (
                    <React.Fragment key={p.id}>
                      <tr
                        onClick={() => toggleExpand(p.id)}
                        className={`cursor-pointer transition hover:bg-slate-50/80 ${
                          isExpanded ? 'bg-indigo-50/40' : ''
                        }`}
                      >
                        <td className="py-3.5 px-4 font-semibold text-slate-900">
                          <div>{p.name}</div>
                          <div className="flex items-center gap-1.5 mt-0.5">
                            <span className="text-[10px] text-slate-400 font-mono">{p.code}</span>
                            {p.aliasName && (
                              <span className="text-[10px] font-semibold text-indigo-700 bg-indigo-50 border border-indigo-100 px-1.5 rounded">
                                Alias: {p.aliasName}
                              </span>
                            )}
                          </div>
                        </td>
                        <td className="py-3.5 px-4 font-medium">
                          <span className={`inline-flex items-center px-2 py-0.5 rounded-md border text-[11px] font-semibold ${badgeStyle}`}>
                            {p.categoryName}
                          </span>
                        </td>
                        <td className="py-3.5 px-4 text-slate-600 font-medium">{p.brandName || '—'}</td>
                        <td className="py-3.5 px-4 font-mono text-slate-500">{p.hsnCode || '—'}</td>
                        <td className="py-3.5 px-4">
                          <span className="inline-flex items-center text-xs font-semibold text-indigo-700 bg-indigo-50 px-2 py-0.5 rounded-md">
                            {p.variantsCount} {p.variantsCount === 1 ? 'Variant' : 'Variants'}
                          </span>
                        </td>
                        <td className="py-3.5 px-4 font-semibold text-emerald-700 font-mono text-right">
                          {p.minSellingPrice === p.maxSellingPrice
                            ? `₹${p.minSellingPrice.toFixed(2)}`
                            : `₹${p.minSellingPrice.toFixed(2)} - ₹${p.maxSellingPrice.toFixed(2)}`}
                        </td>
                        <td className="py-3.5 px-4 text-center">
                          <span className="inline-flex items-center text-[11px] font-semibold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-md">
                            <CheckCircle2 className="w-3 h-3 mr-1 text-emerald-600" />
                            Active
                          </span>
                        </td>
                        <td className="py-3.5 px-4 text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1">
                            {canEditProduct && (
                              <button
                                type="button"
                                onClick={(e) => handleOpenEditProduct(p.id, e)}
                                title="Edit Product"
                                className="p-1.5 rounded-lg text-amber-700 hover:bg-amber-50 transition cursor-pointer"
                              >
                                <Pencil className="w-3.5 h-3.5" />
                              </button>
                            )}
                            {canDeleteProduct && (
                              <button
                                type="button"
                                onClick={(e) => handleDeleteProduct(p, e)}
                                title="Delete Product"
                                className="p-1.5 rounded-lg text-rose-600 hover:bg-rose-50 transition cursor-pointer"
                              >
                                <Trash2 className="w-3.5 h-3.5" />
                              </button>
                            )}
                            <button className="text-slate-400 hover:text-indigo-600 p-1">
                              {isExpanded ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
                            </button>
                          </div>
                        </td>
                      </tr>

                      {/* Expanded Variants Accordion */}
                      {isExpanded && (
                        <tr>
                          <td colSpan={8} className="bg-slate-50/70 p-4 border-b border-slate-200">
                            {isDetailLoading ? (
                              <div className="text-center py-4 text-slate-400 text-xs">Loading variant details...</div>
                            ) : expandedProductDetail ? (
                              <div className="space-y-3">
                                <div className="text-xs font-bold text-slate-700 flex items-center space-x-1.5">
                                  <Layers className="w-4 h-4 text-indigo-600" />
                                  <span>SKU Variants for {expandedProductDetail.name}</span>
                                </div>
                                <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
                                  {expandedProductDetail.variants.map((v) => (
                                    <div
                                      key={v.id}
                                      className="bg-white border border-slate-200 rounded-xl p-3 shadow-xs space-y-2 text-xs"
                                    >
                                      <div className="flex justify-between items-start">
                                        <span className="font-bold text-slate-900">{v.variantName}</span>
                                        <span className="text-[10px] font-mono bg-slate-100 text-slate-600 px-1.5 py-0.5 rounded">
                                          {v.sku}
                                        </span>
                                      </div>

                                      <div className="flex items-center space-x-2 text-[11px] text-slate-500">
                                        {v.primaryBarcode ? (
                                          <span className="flex items-center font-mono text-indigo-600">
                                            <Barcode className="w-3.5 h-3.5 mr-1" />
                                            {v.primaryBarcode}
                                          </span>
                                        ) : (
                                          <span className="text-slate-400 italic">No Barcode (Manual Search)</span>
                                        )}
                                      </div>

                                      <div className="pt-2 border-t border-slate-100 grid grid-cols-3 gap-1 text-[11px]">
                                        <div>
                                          <span className="text-slate-400 block text-[10px]">Cost</span>
                                          <span className="font-semibold text-slate-700">₹{v.purchasePrice}</span>
                                        </div>
                                        <div>
                                          <span className="text-slate-400 block text-[10px]">Selling</span>
                                          <span className="font-bold text-emerald-700">₹{v.sellingPrice}</span>
                                        </div>
                                        <div>
                                          <span className="text-slate-400 block text-[10px]">MRP</span>
                                          <span className="font-semibold text-slate-500 line-through">₹{v.mrp}</span>
                                        </div>
                                      </div>
                                    </div>
                                  ))}
                                </div>
                              </div>
                            ) : null}
                          </td>
                        </tr>
                      )}
                    </React.Fragment>
                  );
                })}
              </tbody>
            </table>
          </div>

          {/* Server-Side Pagination Bar */}
          {totalCount > 0 && (
            <div className="px-6 py-4 bg-slate-50 border-t border-slate-100 flex flex-col sm:flex-row items-center justify-between gap-4">
              <div className="text-xs text-slate-500">
                Showing{' '}
                <span className="font-semibold text-slate-700">
                  {Math.min((currentPage - 1) * pageSize + 1, totalCount)}
                </span>{' '}
                to{' '}
                <span className="font-semibold text-slate-700">
                  {Math.min(currentPage * pageSize, totalCount)}
                </span>{' '}
                of <span className="font-semibold text-slate-700">{totalCount}</span> products
              </div>

              <div className="flex items-center gap-2">
                <div className="flex items-center gap-1.5 mr-2">
                  <span className="text-xs text-slate-500">Per page:</span>
                  <select
                    value={pageSize}
                    onChange={(e) => {
                      setPageSize(Number(e.target.value));
                      setCurrentPage(1);
                    }}
                    className="text-xs font-medium bg-white border border-slate-200 rounded-lg px-2 py-1 text-slate-700 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                  >
                    <option value={20}>20</option>
                    <option value={50}>50</option>
                    <option value={100}>100</option>
                  </select>
                </div>

                <button
                  type="button"
                  onClick={() => setCurrentPage((p) => Math.max(p - 1, 1))}
                  disabled={currentPage <= 1 || isLoading}
                  className="px-3 py-1.5 text-xs font-semibold rounded-lg border border-slate-200 bg-white text-slate-600 hover:bg-slate-100 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
                >
                  Previous
                </button>

                <span className="text-xs font-medium text-slate-600 px-2">
                  Page {currentPage} of {Math.max(1, Math.ceil(totalCount / pageSize))}
                </span>

                <button
                  type="button"
                  onClick={() => setCurrentPage((p) => p + 1)}
                  disabled={currentPage >= Math.ceil(totalCount / pageSize) || isLoading}
                  className="px-3 py-1.5 text-xs font-semibold rounded-lg border border-slate-200 bg-white text-slate-600 hover:bg-slate-100 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
                >
                  Next
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {/* Add New Product Modal with Department Guidance */}
      {showCreateModal && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-sm flex items-center justify-center p-4 z-50">
          <div className="bg-white rounded-2xl max-w-2xl w-full p-6 shadow-2xl border border-slate-100 max-h-[90vh] overflow-y-auto">
            <div className="flex justify-between items-center mb-4">
              <div>
                <h3 className="text-base font-bold text-slate-900">
                  {editingProductId ? 'Edit Product & Variants' : 'Add New Product & Variants'}
                </h3>
                <p className="text-xs text-slate-500">
                  {editingProductId
                    ? 'Update product name, alias, category, brand, or variant pricing'
                    : 'Select industry category to auto-apply units and GST tax standards'}
                </p>
              </div>
              <button
                onClick={() => setShowCreateModal(false)}
                className="text-slate-400 hover:text-slate-700 p-1"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {/* Department Quick Switcher in Modal */}
            <div className="mb-4">
              <label className="block text-[10px] font-bold uppercase tracking-wider text-slate-500 mb-1.5">
                Industry Department
              </label>
              <div className="grid grid-cols-4 gap-2">
                {[
                  { id: 'PAINT' as DepartmentId, name: 'Paint', icon: '🎨' },
                  { id: 'CHEMICALS' as DepartmentId, name: 'Chemicals', icon: '🧪' },
                  { id: 'ELECTRICAL' as DepartmentId, name: 'Electrical', icon: '⚡' },
                  { id: 'PLUMBING' as DepartmentId, name: 'Plumbing', icon: '🚰' },
                ].map((d) => (
                  <button
                    key={d.id}
                    type="button"
                    onClick={() => handleDeptChangeInModal(d.id)}
                    className={`py-2 px-2 rounded-xl border text-xs font-bold flex items-center justify-center space-x-1.5 transition ${
                      modalDept === d.id
                        ? 'bg-indigo-600 text-white border-indigo-600 shadow-sm'
                        : 'bg-slate-50 text-slate-700 border-slate-200 hover:bg-slate-100'
                    }`}
                  >
                    <span>{d.icon}</span>
                    <span>{d.name}</span>
                  </button>
                ))}
              </div>
            </div>

            {createError && (
              <div className="mb-4 p-3 bg-red-50 text-red-700 text-xs rounded-xl border border-red-200">
                {createError}
              </div>
            )}

            <form onSubmit={handleCreateProduct} className="space-y-4 text-xs">
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Product Title *</label>
                  <input
                    type="text"
                    required
                    placeholder="e.g. Tractor Emulsion or MYK Tile Adhesive"
                    value={name}
                    onChange={(e) => setName(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Alias Name (Optional)</label>
                  <input
                    type="text"
                    placeholder="Short / local name for easy search"
                    value={aliasName}
                    onChange={(e) => setAliasName(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Product Code (Optional)</label>
                  <input
                    type="text"
                    placeholder="e.g. PRD-TRAC"
                    value={code}
                    onChange={(e) => setCode(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs uppercase font-mono"
                  />
                </div>
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Category</label>
                  <div className="flex items-center gap-1">
                    <select
                      value={categoryId}
                      onChange={(e) => setCategoryId(e.target.value)}
                      className="flex-1 min-w-0 border border-slate-300 rounded-lg p-2 text-xs bg-white"
                    >
                      {categories.map((c) => (
                        <option key={c.id} value={c.id}>
                          {c.name}
                        </option>
                      ))}
                    </select>
                    {canQuickAddMaster && (
                      <button
                        type="button"
                        onClick={() => {
                          setQuickAddType('category');
                          setQuickAddTargetVariantIdx(null);
                          setQuickAddName('');
                          setQuickAddCode('');
                          setQuickAddError(null);
                        }}
                        title="Add new Category"
                        className="p-2 rounded-lg bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 shrink-0 cursor-pointer"
                      >
                        <Plus className="w-3.5 h-3.5" />
                      </button>
                    )}
                  </div>
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Brand</label>
                  <div className="flex items-center gap-1">
                    <select
                      value={brandId}
                      onChange={(e) => setBrandId(e.target.value)}
                      className="flex-1 min-w-0 border border-slate-300 rounded-lg p-2 text-xs bg-white"
                    >
                      <option value="">No Brand</option>
                      {brands.map((b) => (
                        <option key={b.id} value={b.id}>
                          {b.name}
                        </option>
                      ))}
                    </select>
                    {canQuickAddMaster && (
                      <button
                        type="button"
                        onClick={() => {
                          setQuickAddType('brand');
                          setQuickAddTargetVariantIdx(null);
                          setQuickAddName('');
                          setQuickAddCode('');
                          setQuickAddError(null);
                        }}
                        title="Add new Brand"
                        className="p-2 rounded-lg bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 shrink-0 cursor-pointer"
                      >
                        <Plus className="w-3.5 h-3.5" />
                      </button>
                    )}
                  </div>
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">HSN Code</label>
                  <input
                    type="text"
                    placeholder="3209"
                    value={hsnCode}
                    onChange={(e) => setHsnCode(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 text-xs font-mono"
                  />
                </div>
              </div>

              {/* Dynamic Variants Section */}
              <div className="pt-3 border-t border-slate-200">
                <div className="flex justify-between items-center mb-2">
                  <span className="font-bold text-slate-800 text-xs flex items-center space-x-1.5">
                    <Tag className="w-3.5 h-3.5 text-indigo-600" />
                    <span>Product Variants & SKU Pricing</span>
                  </span>
                  <button
                    type="button"
                    onClick={addVariantRow}
                    className="text-indigo-600 hover:text-indigo-800 font-semibold text-xs"
                  >
                    + Add Variant
                  </button>
                </div>

                <div className="space-y-3">
                  {variants.map((vr, idx) => (
                    <div
                      key={idx}
                      className="p-3 bg-slate-50 border border-slate-200 rounded-xl space-y-2"
                    >
                      <div className="flex justify-between items-center">
                        <span className="text-[11px] font-semibold text-slate-600">Variant #{idx + 1}</span>
                        {variants.length > 1 && (
                          <button
                            type="button"
                            onClick={() => removeVariantRow(idx)}
                            className="text-red-500 hover:text-red-700 text-[11px]"
                          >
                            Remove
                          </button>
                        )}
                      </div>

                      <div className="grid grid-cols-3 gap-2">
                        <div>
                          <input
                            type="text"
                            required
                            placeholder="Variant Name (e.g. 1L, 1kg, 90m)"
                            value={vr.variantName}
                            onChange={(e) => updateVariant(idx, 'variantName', e.target.value)}
                            className="w-full border border-slate-300 rounded-lg p-1.5 text-xs bg-white"
                          />
                        </div>
                        <div>
                          <input
                            type="text"
                            placeholder="SKU (Auto if blank)"
                            value={vr.sku}
                            onChange={(e) => updateVariant(idx, 'sku', e.target.value.toUpperCase())}
                            className="w-full border border-slate-300 rounded-lg p-1.5 text-xs font-mono uppercase bg-white"
                          />
                        </div>
                        <div>
                          <input
                            type="text"
                            placeholder="Barcode (Optional)"
                            value={vr.primaryBarcode}
                            onChange={(e) => updateVariant(idx, 'primaryBarcode', e.target.value)}
                            className="w-full border border-slate-300 rounded-lg p-1.5 text-xs font-mono bg-white"
                          />
                        </div>
                      </div>

                      <div className="grid grid-cols-4 gap-2">
                        <div>
                          <label className="text-[10px] text-slate-500 block">Unit</label>
                          <div className="flex items-center gap-1">
                            <select
                              value={vr.unitId}
                              onChange={(e) => updateVariant(idx, 'unitId', e.target.value)}
                              className="flex-1 min-w-0 border border-slate-300 rounded-lg p-1.5 text-xs bg-white"
                            >
                              {units.map((u) => (
                                <option key={u.id} value={u.id}>
                                  {u.name} ({u.symbol})
                                </option>
                              ))}
                            </select>
                            {canQuickAddMaster && (
                              <button
                                type="button"
                                onClick={() => {
                                  setQuickAddType('unit');
                                  setQuickAddTargetVariantIdx(idx);
                                  setQuickAddName('');
                                  setQuickAddCode('');
                                  setQuickAddSymbol('');
                                  setQuickAddError(null);
                                }}
                                title="Add new Unit"
                                className="p-1.5 rounded-lg bg-indigo-50 hover:bg-indigo-100 text-indigo-700 border border-indigo-200 shrink-0 cursor-pointer"
                              >
                                <Plus className="w-3 h-3" />
                              </button>
                            )}
                          </div>
                        </div>
                        <div>
                          <label className="text-[10px] text-slate-500 block">Purchase Cost</label>
                          <input
                            type="number"
                            step="0.01"
                            placeholder="Enter cost"
                            value={vr.purchasePrice}
                            onChange={(e) => updateVariant(idx, 'purchasePrice', e.target.value)}
                            className="w-full border border-slate-300 rounded-lg p-1.5 text-xs bg-white"
                          />
                        </div>
                        <div>
                          <label className="text-[10px] text-slate-500 block">Selling Price *</label>
                          <input
                            type="number"
                            step="0.01"
                            required
                            placeholder="Enter price"
                            value={vr.sellingPrice}
                            onChange={(e) => updateVariant(idx, 'sellingPrice', e.target.value)}
                            className="w-full border border-slate-300 rounded-lg p-1.5 text-xs bg-white font-semibold text-emerald-700"
                          />
                        </div>
                        <div>
                          <label className="text-[10px] text-slate-500 block">MRP</label>
                          <input
                            type="number"
                            step="0.01"
                            placeholder="Enter MRP"
                            value={vr.mrp}
                            onChange={(e) => updateVariant(idx, 'mrp', e.target.value)}
                            className="w-full border border-slate-300 rounded-lg p-1.5 text-xs bg-white"
                          />
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="flex justify-end space-x-2 pt-4 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  className="px-4 py-2 border border-slate-300 rounded-lg hover:bg-slate-50 font-medium"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isSubmitting}
                  className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-medium shadow"
                >
                  {isSubmitting
                    ? 'Saving Product...'
                    : editingProductId
                      ? 'Update Product & Variants'
                      : 'Save Product & Variants'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Quick-Add Brand / Category / Unit Mini-Modal */}
      {quickAddType && (
        <div className="fixed inset-0 bg-slate-900/60 backdrop-blur-xs flex items-center justify-center p-4 z-[60]">
          <div className="bg-white rounded-2xl max-w-sm w-full p-5 shadow-2xl border border-slate-200">
            <div className="flex items-center justify-between mb-3">
              <h4 className="text-sm font-bold text-slate-900 capitalize">
                Add New {quickAddType}
              </h4>
              <button
                type="button"
                onClick={() => setQuickAddType(null)}
                className="text-slate-400 hover:text-slate-700 p-1 cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
            {quickAddError && (
              <div className="mb-3 p-2.5 bg-rose-50 border border-rose-200 text-rose-700 text-xs rounded-lg">
                {quickAddError}
              </div>
            )}
            <form onSubmit={handleQuickAddSubmit} className="space-y-3 text-xs">
              <div>
                <label className="block font-semibold text-slate-700 mb-1 capitalize">
                  {quickAddType} Name *
                </label>
                <input
                  type="text"
                  required
                  autoFocus
                  placeholder={
                    quickAddType === 'brand'
                      ? 'e.g. Asian Paints'
                      : quickAddType === 'category'
                        ? 'e.g. Exterior Emulsion'
                        : 'e.g. Litre'
                  }
                  value={quickAddName}
                  onChange={(e) => setQuickAddName(e.target.value)}
                  className="w-full border border-slate-300 rounded-lg p-2"
                />
              </div>
              <div>
                <label className="block font-semibold text-slate-700 mb-1">
                  Code (Optional — auto-generated)
                </label>
                <input
                  type="text"
                  placeholder="Auto if blank"
                  value={quickAddCode}
                  onChange={(e) => setQuickAddCode(e.target.value.toUpperCase())}
                  className="w-full border border-slate-300 rounded-lg p-2 font-mono uppercase"
                />
              </div>
              {quickAddType === 'unit' && (
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Symbol</label>
                  <input
                    type="text"
                    placeholder="e.g. L, kg, pc, m"
                    value={quickAddSymbol}
                    onChange={(e) => setQuickAddSymbol(e.target.value)}
                    className="w-full border border-slate-300 rounded-lg p-2 font-mono"
                  />
                </div>
              )}
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setQuickAddType(null)}
                  className="px-3 py-1.5 border border-slate-300 rounded-lg text-slate-700 hover:bg-slate-50 font-semibold cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={quickAddSaving}
                  className="px-3 py-1.5 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-bold shadow cursor-pointer"
                >
                  {quickAddSaving ? 'Adding...' : `Add ${quickAddType}`}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
      {showBulkModal && (
        <BulkStockPriceModal
          onClose={() => setShowBulkModal(false)}
          onSuccess={fetchProducts}
        />
      )}
    </div>
  );
};

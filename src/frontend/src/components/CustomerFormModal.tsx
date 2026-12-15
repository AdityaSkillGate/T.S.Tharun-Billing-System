import React, { useState, useEffect } from 'react';
import api from '../api/client';
import { useAuth } from '../context/AuthContext';
import {
  X,
  ShieldCheck,
  AlertTriangle,
  CheckCircle2,
  Loader2,
  MapPin,
  RefreshCw,
  ArrowDownToLine
} from 'lucide-react';
import {
  CustomerRecord,
  GstinVerificationResult,
  getVerificationBadgeStyle,
  isValidGstinFormat,
  normalizeGstin
} from '../utils/gstin';

export interface CustomerFormModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSaved: (customer: CustomerRecord) => void;
  initialCustomer?: CustomerRecord | null;
  defaultSearchName?: string;
  companyId?: string | null;
  branchId?: string | null;
  companyName?: string | null;
}

export const CustomerFormModal: React.FC<CustomerFormModalProps> = ({
  isOpen,
  onClose,
  onSaved,
  initialCustomer,
  defaultSearchName = '',
  companyId,
  branchId,
  companyName,
}) => {
  const { user } = useAuth();
  const isEditing = Boolean(initialCustomer?.id);

  const [name, setName] = useState('');
  const [legalName, setLegalName] = useState('');
  const [tradeName, setTradeName] = useState('');
  const [customerType, setCustomerType] = useState<number>(1);
  const [gstin, setGstin] = useState('');
  const [registeredAddress, setRegisteredAddress] = useState('');
  const [billingAddress, setBillingAddress] = useState('');
  const [deliveryAddress, setDeliveryAddress] = useState('');
  const [stateName, setStateName] = useState('Tamil Nadu');
  const [district, setDistrict] = useState('');
  const [city, setCity] = useState('');
  const [pincode, setPincode] = useState('');
  const [contactPerson, setContactPerson] = useState('');
  const [phone, setPhone] = useState('');
  const [email, setEmail] = useState('');
  const [creditLimit, setCreditLimit] = useState('0');
  const [creditDays, setCreditDays] = useState('30');
  const [isCreditBlocked, setIsCreditBlocked] = useState(false);

  const [isVerifying, setIsVerifying] = useState(false);
  const [verificationResult, setVerificationResult] = useState<GstinVerificationResult | null>(null);
  const [verificationHistoryId, setVerificationHistoryId] = useState<string | null>(null);
  const [verifyFeedback, setVerifyFeedback] = useState<string | null>(null);

  const [isSaving, setIsSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  useEffect(() => {
    if (!isOpen) return;
    setSaveError(null);
    setVerificationResult(null);
    setVerificationHistoryId(null);
    setVerifyFeedback(null);

    if (initialCustomer) {
      setName(initialCustomer.name || '');
      setLegalName(initialCustomer.legalName || '');
      setTradeName(initialCustomer.tradeName || '');
      setCustomerType(initialCustomer.customerType || (initialCustomer.gstin ? 2 : 1));
      setGstin(initialCustomer.gstin || '');
      setRegisteredAddress(initialCustomer.registeredAddress || '');
      setBillingAddress(initialCustomer.billingAddress || initialCustomer.address || '');
      setDeliveryAddress(initialCustomer.deliveryAddress || '');
      setStateName(initialCustomer.state || 'Tamil Nadu');
      setDistrict(initialCustomer.district || '');
      setCity(initialCustomer.city || '');
      setPincode(initialCustomer.pincode || '');
      setContactPerson(initialCustomer.contactPerson || '');
      setPhone(initialCustomer.phone || '');
      setEmail(initialCustomer.email || '');
      setCreditLimit(String(initialCustomer.creditLimit ?? 0));
      setCreditDays(String(initialCustomer.creditDays ?? 30));
      setIsCreditBlocked(Boolean(initialCustomer.isCreditBlocked));
    } else {
      setName(defaultSearchName || '');
      setLegalName('');
      setTradeName('');
      setCustomerType(1);
      setGstin('');
      setRegisteredAddress('');
      setBillingAddress('');
      setDeliveryAddress('');
      setStateName('Tamil Nadu');
      setDistrict('');
      setCity('');
      setPincode('');
      setContactPerson('');
      setPhone('');
      setEmail('');
      setCreditLimit('0');
      setCreditDays('30');
      setIsCreditBlocked(false);
    }
  }, [isOpen, initialCustomer, defaultSearchName]);

  if (!isOpen) return null;

  const normalizedGstin = normalizeGstin(gstin);
  const gstinFormatValid = isValidGstinFormat(normalizedGstin);

  const handleVerifyGstin = async (forceRefresh = false) => {
    if (!gstinFormatValid || isVerifying) return;
    setIsVerifying(true);
    setVerifyFeedback(null);
    setSaveError(null);

    try {
      const res = await api.post('/customers/gstin/verify', {
        gstin: normalizedGstin,
        companyId: companyId || initialCustomer?.companyId || null,
        branchId: branchId || null,
        customerId: initialCustomer?.id || null,
        forceRefresh,
      });
      const data = res.data as GstinVerificationResult;
      setVerificationResult(data);
      setVerificationHistoryId(data.verificationHistoryId || null);
      if (data.servedFromCache) {
        setVerifyFeedback('Loaded recent verification snapshot (no extra API credit used).');
      }
    } catch (err: any) {
      const data = err.response?.data as GstinVerificationResult | undefined;
      if (data && typeof data === 'object' && 'verificationStatus' in data) {
        setVerificationResult(data);
        setVerificationHistoryId(data.verificationHistoryId || null);
      } else {
        setVerificationResult({
          isSuccess: false,
          gstin: normalizedGstin,
          verificationStatus: 6,
          verificationStatusLabel: 'Verification Failed',
          verifiedAt: new Date().toISOString(),
          httpStatusCode: err.response?.status || 500,
          errorMessage: err.response?.data?.message || 'Unable to verify GSTIN right now. You may still save customer details manually.',
          source: 'GSTINAPI.in',
          servedFromCache: false,
        });
      }
    } finally {
      setIsVerifying(false);
    }
  };

  const handleUseRegisteredDetails = () => {
    if (!verificationResult || !verificationResult.isSuccess) return;

    // Populate legal & trade names safely without overwriting custom display name
    if (verificationResult.legalName) {
      setLegalName(verificationResult.legalName);
    }
    if (verificationResult.tradeName) {
      setTradeName(verificationResult.tradeName);
    }
    if (!name.trim()) {
      setName(verificationResult.tradeName || verificationResult.legalName || '');
    }

    // Set GST registered principal business address distinctly
    if (verificationResult.registeredAddress) {
      setRegisteredAddress(verificationResult.registeredAddress);
      // Do not silently overwrite an existing manually entered billing address
      if (!billingAddress.trim()) {
        setBillingAddress(verificationResult.registeredAddress);
      }
    }

    const sa = verificationResult.structuredAddress;
    if (sa) {
      if (sa.state && !stateName.trim()) setStateName(sa.state);
      else if (sa.state) setStateName(sa.state);
      if (sa.district) setDistrict(sa.district);
      if (sa.city || sa.locality) setCity(sa.city || sa.locality || '');
      if (sa.pincode) setPincode(sa.pincode);
    }

    const tType = (verificationResult.taxpayerType || '').toLowerCase();
    setCustomerType(tType.includes('comp') ? 3 : 2);
    setVerifyFeedback('Registered GST details copied. Review display name, billing, and delivery addresses before saving.');
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaveError(null);

    if (!name.trim() || !phone.trim()) {
      setSaveError('Customer Display Name and Mobile Number are required.');
      return;
    }

    if (normalizedGstin && !gstinFormatValid) {
      setSaveError('GSTIN must be a valid 15-character format (or leave blank for unregistered customers).');
      return;
    }

    setIsSaving(true);
    try {
      const resolvedBilling = billingAddress.trim() || registeredAddress.trim() || null;
      const resolvedDelivery = deliveryAddress.trim() || resolvedBilling;
      const payload = {
        // Centralized customer master across all branches & companies (null = shared tenant directory)
        companyId: initialCustomer?.companyId ?? null,
        name: name.trim(),
        legalName: legalName.trim() || null,
        tradeName: tradeName.trim() || null,
        customerType: Number(customerType) || (normalizedGstin ? 2 : 1),
        contactPerson: contactPerson.trim() || null,
        phone: phone.trim(),
        email: email.trim() || null,
        gstin: normalizedGstin || null,
        registeredAddress: registeredAddress.trim() || null,
        address: resolvedBilling,
        billingAddress: billingAddress.trim() || null,
        deliveryAddress: resolvedDelivery,
        district: district.trim() || null,
        city: city.trim() || null,
        state: stateName.trim() || null,
        pincode: pincode.trim() || null,
        creditLimit: Number(creditLimit) || 0,
        creditDays: Math.max(1, Number(creditDays) || 30),
        isCreditBlocked,
        isActive: initialCustomer?.isActive ?? true,
        verificationHistoryId,
      };

      const res = isEditing && initialCustomer
        ? await api.put(`/customers/${initialCustomer.id}`, payload)
        : await api.post('/customers', payload);

      onSaved(res.data as CustomerRecord);
      onClose();
    } catch (err: any) {
      setSaveError(err.response?.data?.message || 'Failed to save customer record.');
    } finally {
      setIsSaving(false);
    }
  };

  const currentStatus = verificationResult
    ? verificationResult.verificationStatus
    : initialCustomer?.verificationStatus ?? 0;
  const badge = getVerificationBadgeStyle(currentStatus);

  return (
    <div className="fixed inset-0 bg-slate-900/65 backdrop-blur-xs flex items-center justify-center p-4 z-50 overflow-y-auto">
      <div className="bg-white rounded-2xl shadow-2xl max-w-3xl w-full border border-slate-200 my-4 overflow-hidden flex flex-col max-h-[92vh]">
        {/* Header */}
        <div className="px-6 py-4 bg-slate-900 text-white flex items-center justify-between shrink-0">
          <div>
            <h3 className="text-base font-bold">
              {isEditing ? `Edit Customer Account · ${initialCustomer?.code}` : 'Register New Customer Account'}
            </h3>
            <p className="text-xs text-slate-300 mt-0.5">
              {companyName ? `${companyName} · ` : ''}Complete identity, GSTIN verification &amp; separate billing/delivery addresses
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 text-slate-400 hover:text-white hover:bg-slate-800 rounded-lg transition"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Form Body */}
        <form onSubmit={handleSubmit} className="p-6 space-y-5 overflow-y-auto text-xs flex-1">
          {saveError && (
            <div className="p-3 bg-rose-50 border border-rose-200 text-rose-800 rounded-xl flex items-center space-x-2">
              <AlertTriangle className="w-4 h-4 shrink-0 text-rose-600" />
              <span>{saveError}</span>
            </div>
          )}

          {/* GSTIN Lookup Section */}
          <div className="bg-slate-50 border border-slate-200 rounded-xl p-4 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center space-x-2">
                <ShieldCheck className="w-4 h-4 text-indigo-600" />
                <span className="font-bold text-slate-800 text-xs uppercase tracking-wider">
                  GSTIN Verification (GSTINAPI)
                </span>
              </div>
              <span className={`text-[10px] font-bold px-2.5 py-0.5 rounded-full border ${badge.badgeClass}`}>
                {badge.label}
              </span>
            </div>

            <div className="flex flex-col sm:flex-row gap-2">
              <div className="flex-1">
                <input
                  type="text"
                  maxLength={15}
                  value={gstin}
                  onChange={(e) => {
                    setGstin(e.target.value.toUpperCase().replace(/[^0-9A-Z]/g, ''));
                    if (verificationResult) setVerificationResult(null);
                  }}
                  placeholder="Enter 15-character GSTIN (e.g. 33EXLPS0720R1ZW)"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg font-mono uppercase text-sm bg-white focus:ring-2 focus:ring-indigo-500 focus:outline-none"
                />
                {gstin.length > 0 && !gstinFormatValid && (
                  <p className="text-[10px] text-amber-700 mt-1">
                    Enter valid 15-char GSTIN format (`2 digits + 5 letters + 4 digits + 1 letter + 1 alphanumeric + Z + 1 check digit`).
                  </p>
                )}
              </div>
              <button
                type="button"
                disabled={!gstinFormatValid || isVerifying}
                onClick={() => handleVerifyGstin(false)}
                className="px-4 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg font-bold flex items-center justify-center space-x-1.5 transition disabled:opacity-45 shrink-0 h-10 cursor-pointer"
              >
                {isVerifying ? (
                  <>
                    <Loader2 className="w-4 h-4 animate-spin" />
                    <span>Verifying...</span>
                  </>
                ) : (
                  <>
                    <ShieldCheck className="w-4 h-4" />
                    <span>Verify GSTIN</span>
                  </>
                )}
              </button>
              {verificationResult?.servedFromCache && (
                <button
                  type="button"
                  disabled={!gstinFormatValid || isVerifying}
                  onClick={() => handleVerifyGstin(true)}
                  className="px-3 py-2 border border-slate-300 bg-white hover:bg-slate-100 text-slate-700 rounded-lg font-semibold flex items-center space-x-1 shrink-0 h-10 cursor-pointer"
                  title="Force fresh provider lookup"
                >
                  <RefreshCw className="w-3.5 h-3.5" />
                  <span>Fresh</span>
                </button>
              )}
            </div>

            {verifyFeedback && (
              <div className="text-[11px] text-indigo-700 bg-indigo-50 border border-indigo-200 rounded-lg px-3 py-1.5">
                {verifyFeedback}
              </div>
            )}

            {/* Verification Response Panel */}
            {verificationResult && (
              <div
                className={`rounded-xl border p-3.5 space-y-2.5 ${
                  verificationResult.isSuccess && verificationResult.verificationStatus === 1
                    ? 'bg-emerald-50/70 border-emerald-200'
                    : verificationResult.isSuccess
                    ? 'bg-amber-50/80 border-amber-300'
                    : 'bg-rose-50/80 border-rose-200'
                }`}
              >
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="flex items-center space-x-2">
                    {verificationResult.isSuccess && verificationResult.verificationStatus === 1 ? (
                      <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                    ) : (
                      <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0" />
                    )}
                    <span className="font-bold text-slate-900 text-xs">
                      {verificationResult.verificationStatusLabel}
                    </span>
                    {verificationResult.taxpayerType && (
                      <span className="text-[10px] px-2 py-0.5 rounded bg-white border border-slate-200 text-slate-700 font-semibold">
                        {verificationResult.taxpayerType}
                      </span>
                    )}
                  </div>
                  <div className="flex items-center space-x-3 text-[10px] text-slate-600 font-mono">
                    {user?.isSuperAdmin && verificationResult.creditsRemaining !== null && verificationResult.creditsRemaining !== undefined && (
                      <span>Credits left: <strong>{verificationResult.creditsRemaining}</strong></span>
                    )}
                    {verificationResult.responseTimeMs !== null && verificationResult.responseTimeMs !== undefined && (
                      <span>{verificationResult.responseTimeMs}ms</span>
                    )}
                  </div>
                </div>

                {verificationResult.isSuccess ? (
                  <>
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 text-[11px]">
                      <div>
                        <span className="text-slate-500 block text-[10px] uppercase font-semibold">Legal Name</span>
                        <strong className="text-slate-900">{verificationResult.legalName || '—'}</strong>
                      </div>
                      <div>
                        <span className="text-slate-500 block text-[10px] uppercase font-semibold">Trade Name</span>
                        <strong className="text-slate-900">{verificationResult.tradeName || '—'}</strong>
                      </div>
                      <div className="sm:col-span-2">
                        <span className="text-slate-500 block text-[10px] uppercase font-semibold">
                          Registered Principal Business Address
                        </span>
                        <span className="text-slate-800">{verificationResult.registeredAddress || '—'}</span>
                      </div>
                    </div>

                    {verificationResult.verificationStatus !== 1 && (
                      <div className="text-[11px] text-amber-900 font-semibold bg-amber-100/70 border border-amber-300 rounded-lg px-2.5 py-1.5">
                        Caution: GST registration is not Active ({verificationResult.verificationStatusLabel}). Review carefully before B2B invoicing.
                      </div>
                    )}

                    <div className="pt-1 flex items-center justify-end">
                      <button
                        type="button"
                        onClick={handleUseRegisteredDetails}
                        className="px-3 py-1.5 bg-slate-900 hover:bg-slate-800 text-white rounded-lg font-bold text-xs inline-flex items-center space-x-1.5 transition cursor-pointer"
                      >
                        <ArrowDownToLine className="w-3.5 h-3.5" />
                        <span>Use Registered Details</span>
                      </button>
                    </div>
                  </>
                ) : (
                  <div className="text-[11px] text-rose-800">
                    <strong>{verificationResult.errorCode || 'ERROR'}:</strong>{' '}
                    {verificationResult.errorMessage || 'Verification failed. Customer can still be saved manually.'}
                  </div>
                )}
              </div>
            )}
          </div>

          {/* Core Identity Fields */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
            <div>
              <label className="block font-bold text-slate-700 mb-1">
                Customer Display Name *
              </label>
              <input
                type="text"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="e.g. Sri Murugan Builders"
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm"
              />
            </div>

            <div>
              <label className="block font-bold text-slate-700 mb-1">Customer Type</label>
              <select
                value={customerType}
                onChange={(e) => setCustomerType(Number(e.target.value))}
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm bg-white"
              >
                <option value={1}>Unregistered Retail</option>
                <option value={2}>Registered B2B</option>
                <option value={3}>Composition Dealer</option>
                <option value={4}>Contractor / Builder</option>
                <option value={5}>Government / Institutional</option>
              </select>
            </div>

            <div>
              <label className="block font-bold text-slate-700 mb-1">
                Customer Legal Name
              </label>
              <input
                type="text"
                value={legalName}
                onChange={(e) => setLegalName(e.target.value)}
                placeholder="Legal Name as per GST / PAN"
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm"
              />
            </div>

            <div>
              <label className="block font-bold text-slate-700 mb-1">
                Customer Trade Name
              </label>
              <input
                type="text"
                value={tradeName}
                onChange={(e) => setTradeName(e.target.value)}
                placeholder="Commercial / Shop Trade Name"
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm"
              />
            </div>

            <div>
              <label className="block font-bold text-slate-700 mb-1">Contact Person</label>
              <input
                type="text"
                value={contactPerson}
                onChange={(e) => setContactPerson(e.target.value)}
                placeholder="Site Engineer / Proprietor"
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm"
              />
            </div>

            <div className="grid grid-cols-2 gap-2">
              <div>
                <label className="block font-bold text-slate-700 mb-1">Mobile Number *</label>
                <input
                  type="tel"
                  required
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  placeholder="9842100000"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm font-mono"
                />
              </div>
              <div>
                <label className="block font-bold text-slate-700 mb-1">Email</label>
                <input
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="billing@customer.in"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-sm"
                />
              </div>
            </div>
          </div>

          {/* Distinct Addresses Section */}
          <div className="border-t border-slate-200 pt-4 space-y-3">
            <div className="flex items-center space-x-2 text-slate-800 font-bold uppercase tracking-wider text-[11px]">
              <MapPin className="w-3.5 h-3.5 text-indigo-600" />
              <span>Addresses (Registered vs Billing vs Delivery)</span>
            </div>

            <div>
              <label className="block font-bold text-slate-700 mb-1">
                GST Registered Principal Business Address
              </label>
              <input
                type="text"
                value={registeredAddress}
                onChange={(e) => setRegisteredAddress(e.target.value)}
                placeholder="Official GST-registered principal place of business"
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs bg-slate-50"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <div className="flex items-center justify-between mb-1">
                  <label className="font-bold text-slate-700">Billing Address</label>
                  {registeredAddress.trim() && billingAddress !== registeredAddress && (
                    <button
                      type="button"
                      onClick={() => setBillingAddress(registeredAddress)}
                      className="text-[10px] font-semibold text-indigo-600 hover:underline cursor-pointer"
                    >
                      Copy Registered
                    </button>
                  )}
                </div>
                <textarea
                  rows={2}
                  value={billingAddress}
                  onChange={(e) => setBillingAddress(e.target.value)}
                  placeholder="Invoice billing address"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs"
                />
              </div>

              <div>
                <label className="block font-bold text-slate-700 mb-1">
                  Delivery / Site Address (Kept Separate)
                </label>
                <textarea
                  rows={2}
                  value={deliveryAddress}
                  onChange={(e) => setDeliveryAddress(e.target.value)}
                  placeholder="Construction site / delivery drop location"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs"
                />
              </div>
            </div>

            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div>
                <label className="block font-bold text-slate-700 mb-1">State</label>
                <input
                  type="text"
                  value={stateName}
                  onChange={(e) => setStateName(e.target.value)}
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs"
                />
              </div>
              <div>
                <label className="block font-bold text-slate-700 mb-1">District</label>
                <input
                  type="text"
                  value={district}
                  onChange={(e) => setDistrict(e.target.value)}
                  placeholder="Tenkasi / Madurai"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs"
                />
              </div>
              <div>
                <label className="block font-bold text-slate-700 mb-1">City / Locality</label>
                <input
                  type="text"
                  value={city}
                  onChange={(e) => setCity(e.target.value)}
                  placeholder="Sankarankovil"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs"
                />
              </div>
              <div>
                <label className="block font-bold text-slate-700 mb-1">Pincode</label>
                <input
                  type="text"
                  maxLength={10}
                  value={pincode}
                  onChange={(e) => setPincode(e.target.value)}
                  placeholder="627756"
                  className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs font-mono"
                />
              </div>
            </div>
          </div>

          {/* Credit Terms Section */}
          <div className="border-t border-slate-200 pt-4 grid grid-cols-1 sm:grid-cols-3 gap-3 items-end">
            <div>
              <label className="block font-bold text-slate-700 mb-1">Credit Limit (₹)</label>
              <input
                type="number"
                min="0"
                step="500"
                value={creditLimit}
                onChange={(e) => setCreditLimit(e.target.value)}
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs font-mono"
              />
            </div>
            <div>
              <label className="block font-bold text-slate-700 mb-1">Credit Term (Days)</label>
              <input
                type="number"
                min="1"
                value={creditDays}
                onChange={(e) => setCreditDays(e.target.value)}
                className="w-full px-3 py-2 border border-slate-300 rounded-lg text-xs font-mono"
              />
            </div>
            <label className="flex items-center space-x-2 p-2.5 border border-slate-200 rounded-lg bg-slate-50 cursor-pointer">
              <input
                type="checkbox"
                checked={isCreditBlocked}
                onChange={(e) => setIsCreditBlocked(e.target.checked)}
                className="rounded text-rose-600"
              />
              <span className="font-semibold text-slate-700">Block Credit Billing</span>
            </label>
          </div>

          {/* Footer Buttons */}
          <div className="pt-4 border-t border-slate-200 flex items-center justify-end gap-2.5">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 border border-slate-300 rounded-xl text-slate-700 hover:bg-slate-50 font-semibold cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={isSaving}
              className="px-5 py-2 bg-indigo-600 hover:bg-indigo-700 text-white rounded-xl font-bold shadow-sm flex items-center space-x-1.5 disabled:opacity-50 cursor-pointer"
            >
              {isSaving && <Loader2 className="w-3.5 h-3.5 animate-spin" />}
              <span>{isSaving ? 'Saving...' : isEditing ? 'Update Customer Account' : 'Save Customer Account'}</span>
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};

export default CustomerFormModal;

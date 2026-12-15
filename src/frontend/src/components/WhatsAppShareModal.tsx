import React, { useEffect, useState } from 'react';
import { MessageCircle, X, Copy, Check, Send, Printer, User, Building2 } from 'lucide-react';
import { buildWhatsAppShareUrl, OWNER_WHATSAPP_PHONE } from '../utils/whatsapp';

interface WhatsAppShareModalProps {
  isOpen: boolean;
  onClose: () => void;
  title: string;
  defaultPhone?: string | null;
  customerLabel?: string | null;
  initialMessage: string;
  onDownloadOrPrintPdf?: () => void;
}

export const WhatsAppShareModal: React.FC<WhatsAppShareModalProps> = ({
  isOpen,
  onClose,
  title,
  defaultPhone,
  customerLabel,
  initialMessage,
  onDownloadOrPrintPdf,
}) => {
  const [phone, setPhone] = useState(defaultPhone || '');
  const [message, setMessage] = useState(initialMessage);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    if (!isOpen) return;
    setPhone(defaultPhone || '');
    setMessage(initialMessage);
    setCopied(false);
  }, [isOpen, defaultPhone, initialMessage]);

  if (!isOpen) return null;

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(message);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // Fallback noop
    }
  };

  const handleSendWhatsApp = () => {
    const url = buildWhatsAppShareUrl(phone, message);
    window.open(url, '_blank', 'noopener,noreferrer');
  };

  return (
    <div className="fixed inset-0 bg-slate-900/75 backdrop-blur-sm z-[70] flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl shadow-2xl border border-slate-200 max-w-lg w-full overflow-hidden">
        <div className="px-5 py-3.5 bg-emerald-600 text-white flex items-center justify-between">
          <div className="flex items-center space-x-2.5">
            <MessageCircle className="w-5 h-5" />
            <div>
              <h3 className="text-sm font-bold">{title}</h3>
              <p className="text-[11px] text-emerald-100">Share directly to Customer, Owner, or any WhatsApp contact</p>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg hover:bg-emerald-700 text-emerald-100 hover:text-white transition cursor-pointer"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        <div className="p-5 space-y-4 text-xs">
          <div>
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-600 mb-1.5">
              Recipient Mobile / WhatsApp Number (Leave blank to pick contact in WhatsApp)
            </label>
            <div className="flex flex-wrap gap-1.5 mb-2">
              {defaultPhone && (
                <button
                  type="button"
                  onClick={() => setPhone(defaultPhone)}
                  className={`px-2.5 py-1 rounded-lg border font-semibold inline-flex items-center gap-1 cursor-pointer ${
                    phone === defaultPhone
                      ? 'bg-emerald-50 border-emerald-500 text-emerald-800'
                      : 'bg-slate-50 border-slate-200 text-slate-700 hover:bg-slate-100'
                  }`}
                >
                  <User className="w-3 h-3" />
                  <span>{customerLabel || 'Customer'}: {defaultPhone}</span>
                </button>
              )}
              <button
                type="button"
                onClick={() => setPhone(OWNER_WHATSAPP_PHONE)}
                className={`px-2.5 py-1 rounded-lg border font-semibold inline-flex items-center gap-1 cursor-pointer ${
                  phone === OWNER_WHATSAPP_PHONE
                    ? 'bg-indigo-50 border-indigo-500 text-indigo-800'
                    : 'bg-slate-50 border-slate-200 text-slate-700 hover:bg-slate-100'
                }`}
              >
                <Building2 className="w-3 h-3" />
                <span>Owner (Sermaraj): {OWNER_WHATSAPP_PHONE}</span>
              </button>
              <button
                type="button"
                onClick={() => setPhone('')}
                className="px-2.5 py-1 rounded-lg border bg-slate-50 border-slate-200 text-slate-600 hover:bg-slate-100 font-semibold cursor-pointer"
              >
                Pick Contact in WhatsApp
              </button>
            </div>
            <input
              type="text"
              value={phone}
              onChange={(e) => setPhone(e.target.value)}
              placeholder="e.g. 9750507565 or +919750507565 (optional)"
              className="w-full px-3 py-2 bg-slate-50 border border-slate-300 rounded-xl font-mono text-slate-900 focus:ring-2 focus:ring-emerald-500 focus:bg-white focus:outline-none"
            />
          </div>

          <div>
            <label className="block text-[11px] font-bold uppercase tracking-wider text-slate-600 mb-1.5">
              WhatsApp Message Preview (Editable)
            </label>
            <textarea
              rows={9}
              value={message}
              onChange={(e) => setMessage(e.target.value)}
              className="w-full px-3 py-2 bg-slate-50 border border-slate-300 rounded-xl text-xs font-sans text-slate-800 focus:ring-2 focus:ring-emerald-500 focus:bg-white focus:outline-none"
            />
          </div>

          <div className="flex flex-wrap items-center justify-between gap-2 pt-2 border-t border-slate-100">
            <div className="flex items-center gap-2">
              <button
                type="button"
                onClick={handleCopy}
                className="px-3 py-2 border border-slate-300 bg-white hover:bg-slate-50 text-slate-700 font-semibold rounded-xl inline-flex items-center gap-1.5 cursor-pointer"
              >
                {copied ? <Check className="w-3.5 h-3.5 text-emerald-600" /> : <Copy className="w-3.5 h-3.5" />}
                <span>{copied ? 'Copied' : 'Copy Text'}</span>
              </button>
              {onDownloadOrPrintPdf && (
                <button
                  type="button"
                  onClick={onDownloadOrPrintPdf}
                  className="px-3 py-2 border border-indigo-200 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 font-semibold rounded-xl inline-flex items-center gap-1.5 cursor-pointer"
                  title="Save PDF first so you can attach it inside WhatsApp"
                >
                  <Printer className="w-3.5 h-3.5" />
                  <span>Save PDF</span>
                </button>
              )}
            </div>

            <button
              type="button"
              onClick={handleSendWhatsApp}
              className="px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white font-bold rounded-xl inline-flex items-center gap-1.5 shadow-md shadow-emerald-600/20 cursor-pointer"
            >
              <Send className="w-3.5 h-3.5" />
              <span>Send via WhatsApp</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};

export default WhatsAppShareModal;

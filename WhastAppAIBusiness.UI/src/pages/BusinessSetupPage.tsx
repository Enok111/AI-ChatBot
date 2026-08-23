import { FormEvent, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../api/axiosClient";
import { defaultBusinessSetup, getBusinessSetup, saveBusinessSetup } from "../api/businessSetupApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { BusinessSetupDto, BusinessType } from "../types/business";

const businessTypes: BusinessType[] = ["Retail", "Salon", "Restaurant", "Hotel", "Tuition", "Playzone", "Healthcare", "Custom"];

interface BusinessProfileForm {
  businessName: string;
  businessType: BusinessType | string;
  location: string;
  contactNumber: string;
  openingHours: string;
  mainProductsOrServices: string;
  deliveryInfo: string;
  paymentMethods: string;
  extraNotes: string;
}

function profileFromSetup(setup: BusinessSetupDto): BusinessProfileForm {
  return {
    businessName: setup.industry || "",
    businessType: setup.businessType || "Custom",
    location: "",
    contactNumber: "",
    openingHours: "",
    mainProductsOrServices: "",
    deliveryInfo: "",
    paymentMethods: "",
    extraNotes: setup.businessDescription || "",
  };
}

function buildDescription(form: BusinessProfileForm) {
  return [
    form.mainProductsOrServices ? `Products or services: ${form.mainProductsOrServices}` : "",
    form.location ? `Location: ${form.location}` : "",
    form.contactNumber ? `Contact number: ${form.contactNumber}` : "",
    form.openingHours ? `Opening hours: ${form.openingHours}` : "",
    form.deliveryInfo ? `Delivery info: ${form.deliveryInfo}` : "",
    form.paymentMethods ? `Payment methods: ${form.paymentMethods}` : "",
    form.extraNotes ? `Extra notes: ${form.extraNotes}` : "",
  ].filter(Boolean).join("\n");
}

export default function BusinessSetupPage() {
  const [form, setForm] = useState<BusinessProfileForm>(profileFromSetup(defaultBusinessSetup));
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadSetup() {
      try {
        setForm(profileFromSetup(await getBusinessSetup()));
      } catch (err) {
        const message = getApiErrorMessage(err, "");
        if (message && !message.toLowerCase().includes("not found")) setError(message);
      } finally {
        setLoading(false);
      }
    }

    loadSetup();
  }, []);

  const updateField = <Field extends keyof BusinessProfileForm>(field: Field, value: BusinessProfileForm[Field]) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");

    if (!form.businessName.trim() || !form.businessType || !buildDescription(form).trim()) {
      setError("Please complete business name, business type, and at least one business detail.");
      return;
    }

    setSaving(true);
    try {
      const saved = await saveBusinessSetup({
        businessType: form.businessType,
        industry: form.businessName.trim(),
        businessDescription: buildDescription(form),
      });
      setForm((current) => ({ ...current, businessType: saved.businessType, businessName: saved.industry || current.businessName }));
      setSuccess("Business setup saved successfully ✅");
    } catch (err) {
      setError(getApiErrorMessage(err, "Save failed. Please check your connection."));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading business setup" />;

  const inputClass = "mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4";

  return (
    <div className="space-y-6">
      <div className="grid gap-4 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label="Business profile" tone="info" />
          <h2 className="mt-4 text-3xl font-black text-white">Business Setup</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">Tell the AI about your business so it can answer customers correctly.</p>
        </div>
        <StatusBadge label="Required first step" tone="warning" />
      </div>

            <AlertMessage type="success" message={success} />
      {success ? (
        <GlassCard className="border-cyan-400/20 bg-cyan-400/10 p-4">
          <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
            <p className="text-sm font-black text-cyan-100">Next step: Complete your Business Profile.</p>
            <Link to="/business-profile" className="rounded-xl border border-cyan-400/30 bg-cyan-400/10 px-4 py-3 text-sm font-black text-cyan-100 hover:bg-cyan-400/15">Open Business Profile</Link>
          </div>
        </GlassCard>
      ) : null}
      <AlertMessage type="error" message={error} />

      <div className="grid gap-6 xl:grid-cols-[1.2fr_0.8fr]">
        <form onSubmit={handleSubmit}>
          <GlassCard className="p-5 md:p-6">
            <div className="mb-5">
              <h3 className="text-xl font-black text-white">Business details</h3>
              <p className="mt-1 text-sm text-slate-400">Use simple customer-friendly wording. These details guide AI training and menu flow hints.</p>
            </div>
            <div className="grid gap-5 md:grid-cols-2">
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Business Name</span>
                <input value={form.businessName} onChange={(event) => updateField("businessName", event.target.value)} className={inputClass} placeholder="ABC Mobile Shop" required />
                <span className="mt-2 block text-xs text-slate-500">The name customers recognize.</span>
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Business Type</span>
                <select value={form.businessType} onChange={(event) => updateField("businessType", event.target.value)} className={inputClass} required>
                  {businessTypes.map((type) => <option key={type} value={type} className="bg-slate-950 text-white">{type}</option>)}
                </select>
                <span className="mt-2 block text-xs text-slate-500">Used for conversation follow-up flows.</span>
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Location</span>
                <input value={form.location} onChange={(event) => updateField("location", event.target.value)} className={inputClass} placeholder="Jaffna" />
                <span className="mt-2 block text-xs text-slate-500">City, area, or branch location.</span>
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Contact Number</span>
                <input value={form.contactNumber} onChange={(event) => updateField("contactNumber", event.target.value)} className={inputClass} placeholder="9477XXXXXXX" />
                <span className="mt-2 block text-xs text-slate-500">Staff or shop contact number.</span>
              </label>
              <label className="block md:col-span-2">
                <span className="text-sm font-bold text-slate-200">Opening Hours</span>
                <input value={form.openingHours} onChange={(event) => updateField("openingHours", event.target.value)} className={inputClass} placeholder="Monday to Saturday, 9 AM to 6 PM" />
              </label>
              <label className="block md:col-span-2">
                <span className="text-sm font-bold text-slate-200">Main Products or Services</span>
                <textarea value={form.mainProductsOrServices} onChange={(event) => updateField("mainProductsOrServices", event.target.value)} className={`${inputClass} min-h-28`} placeholder="Mobile phones, chargers, accessories, repair support" />
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Delivery Info</span>
                <textarea value={form.deliveryInfo} onChange={(event) => updateField("deliveryInfo", event.target.value)} className={`${inputClass} min-h-24`} placeholder="Local delivery available, fee depends on area" />
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Payment Methods</span>
                <textarea value={form.paymentMethods} onChange={(event) => updateField("paymentMethods", event.target.value)} className={`${inputClass} min-h-24`} placeholder="Cash, bank transfer, card" />
              </label>
              <label className="block md:col-span-2">
                <span className="text-sm font-bold text-slate-200">Extra Notes</span>
                <textarea value={form.extraNotes} onChange={(event) => updateField("extraNotes", event.target.value)} className={`${inputClass} min-h-28`} placeholder="Warranty, policies, special instructions, or important business rules" />
              </label>
            </div>
            <div className="sticky bottom-4 mt-6 flex justify-end rounded-2xl border border-white/10 bg-[#06101d]/90 p-3 backdrop-blur-xl">
              <button type="submit" disabled={saving} className="rounded-xl bg-gradient-to-r from-cyan-500 via-blue-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-blue-950/30 disabled:opacity-70">
                {saving ? "Saving Business Setup..." : "Save Business Setup"}
              </button>
            </div>
          </GlassCard>
        </form>

        <div className="space-y-6">
          <GlassCard className="p-5 md:p-6">
            <StatusBadge label="Live preview" tone="success" />
            <h3 className="mt-4 text-xl font-black text-white">AI Business Profile Preview</h3>
            <div className="mt-5 space-y-3 text-sm">
              {[
                ["Business name", form.businessName || "Not added yet"],
                ["Type", form.businessType || "Custom"],
                ["Location", form.location || "Not added yet"],
                ["Opening hours", form.openingHours || "Not added yet"],
                ["Contact number", form.contactNumber || "Not added yet"],
              ].map(([label, value]) => (
                <div key={label} className="rounded-2xl border border-white/10 bg-white/[0.04] p-4">
                  <p className="text-xs font-black uppercase tracking-[0.14em] text-slate-500">{label}</p>
                  <p className="mt-2 font-bold text-white">{value}</p>
                </div>
              ))}
            </div>
          </GlassCard>
          <GlassCard className="border-cyan-400/20 bg-cyan-400/10 p-5">
            <h3 className="text-lg font-black text-cyan-100">Why this matters</h3>
            <p className="mt-2 text-sm leading-6 text-cyan-100/80">Business Setup helps the assistant choose the right follow-up questions for retail, salon, restaurant, hotel, tuition, playzone, healthcare, or custom businesses.</p>
          </GlassCard>
        </div>
      </div>
    </div>
  );
}




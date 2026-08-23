import { FormEvent, useEffect, useRef, useState } from "react";
import { getApiErrorMessage } from "../api/axiosClient";
import {
  emptyBusinessProfile,
  getBusinessProfile,
  isBusinessProfileComplete,
  resetBusinessProfileDemo,
  saveBusinessProfile,
} from "../api/businessProfileApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { BrandTone, BusinessProfileDto } from "../types/businessProfile";

const brandTones: BrandTone[] = ["Friendly", "Professional", "Premium", "Casual"];

interface FieldConfig {
  name: keyof BusinessProfileDto;
  label: string;
  placeholder: string;
  multiline?: boolean;
  required?: boolean;
  helper?: string;
}

const sections: Array<{ title: string; icon: string; fields: FieldConfig[] }> = [
  {
    title: "Brand Identity",
    icon: "◈",
    fields: [
      { name: "logoUrl", label: "Logo URL", placeholder: "https://example.com/logo.png", helper: "Optional image URL for your logo." },
      { name: "coverImageUrl", label: "Cover Image URL", placeholder: "https://example.com/cover.jpg", helper: "Optional wide cover image." },
      { name: "businessDisplayName", label: "Business Display Name", placeholder: "ABC Retail Shop", required: true },
      { name: "tagline", label: "Tagline", placeholder: "Your trusted mobile and accessories store" },
      { name: "category", label: "Category", placeholder: "Mobile phones and accessories", required: true },
    ],
  },
  {
    title: "Business Details",
    icon: "▦",
    fields: [
      { name: "shortDescription", label: "Short Description", placeholder: "We sell mobile phones, accessories, and provide repair support.", multiline: true, required: true },
      { name: "fullDescription", label: "Full Description", placeholder: "Add a fuller public description for customers and AI answers.", multiline: true },
      { name: "location", label: "Location", placeholder: "Jaffna, Sri Lanka", required: true },
      { name: "address", label: "Address", placeholder: "Shop address or branch address", required: true },
      { name: "openingHours", label: "Opening Hours", placeholder: "Mon - Sat, 9:00 AM - 6:00 PM", required: true },
    ],
  },
  {
    title: "Contact Details",
    icon: "◍",
    fields: [
      { name: "contactNumber", label: "Contact Number", placeholder: "078xxxxxxx", required: true },
      { name: "whatsAppNumber", label: "WhatsApp Number", placeholder: "9478xxxxxxx", required: true },
      { name: "email", label: "Email", placeholder: "hello@example.com" },
      { name: "staffContactUrl", label: "Staff Contact URL", placeholder: "https://wa.me/94787745465" },
      { name: "googleMapUrl", label: "Google Map URL", placeholder: "https://maps.google.com/..." },
    ],
  },
  {
    title: "Products & Services",
    icon: "☰",
    fields: [
      { name: "productsOrServices", label: "Products or Services", placeholder: "Mobile phones, chargers, covers, repair support", multiline: true, required: true },
      { name: "deliveryInfo", label: "Delivery Info", placeholder: "Delivery available in local area. Store pickup available.", multiline: true },
      { name: "paymentMethods", label: "Payment Methods", placeholder: "Cash, bank transfer, card payments", multiline: true },
      { name: "warrantyInfo", label: "Warranty Info", placeholder: "Brand or shop warranty depends on item.", multiline: true },
      { name: "returnPolicy", label: "Return Policy", placeholder: "Add return or exchange policy.", multiline: true },
      { name: "repairSupportInfo", label: "Repair Support Info", placeholder: "Basic mobile repair support available.", multiline: true },
    ],
  },
  {
    title: "Social Links",
    icon: "↗",
    fields: [
      { name: "facebookUrl", label: "Facebook URL", placeholder: "https://facebook.com/..." },
      { name: "instagramUrl", label: "Instagram URL", placeholder: "https://instagram.com/..." },
      { name: "websiteUrl", label: "Website URL", placeholder: "https://example.com" },
    ],
  },
];

function fieldMissing(profile: BusinessProfileDto, field: keyof BusinessProfileDto) {
  if (field === "location" || field === "address") return !profile.location.trim() && !profile.address.trim();
  if (field === "contactNumber" || field === "whatsAppNumber") return !profile.contactNumber.trim() && !profile.whatsAppNumber.trim();
  return !String(profile[field] ?? "").trim();
}

export default function BusinessProfilePage() {
  const [profile, setProfile] = useState<BusinessProfileDto>(emptyBusinessProfile);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [resetting, setResetting] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");
  const previewRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    async function loadProfile() {
      try {
        setProfile(await getBusinessProfile());
      } catch (err) {
        const message = getApiErrorMessage(err, "");
        if (message && !message.toLowerCase().includes("not found")) setError(message);
      } finally {
        setLoading(false);
      }
    }

    loadProfile();
  }, []);

  const updateField = <Field extends keyof BusinessProfileDto>(field: Field, value: BusinessProfileDto[Field]) => {
    setProfile((current) => ({ ...current, [field]: value }));
  };

  const completed = isBusinessProfileComplete(profile);

  const handleSave = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");
    setSaving(true);

    try {
      setProfile(await saveBusinessProfile(profile));
      setSuccess("Business profile saved successfully ✅");
      if (!isBusinessProfileComplete(profile)) setError("Complete the highlighted fields to finish your profile.");
    } catch (err) {
      setError(getApiErrorMessage(err, "Save failed. Please check your connection."));
    } finally {
      setSaving(false);
    }
  };

  const handleResetDemo = async () => {
    const confirmed = window.confirm("This will replace current profile values with retail demo data. Continue?");
    if (!confirmed) return;

    setError("");
    setSuccess("");
    setResetting(true);
    try {
      setProfile(await resetBusinessProfileDemo());
      setSuccess("Retail demo profile loaded ✅");
    } catch (err) {
      setError(getApiErrorMessage(err, "Could not reset retail demo profile."));
    } finally {
      setResetting(false);
    }
  };

  const previewProfile = () => previewRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });

  if (loading) return <LoadingSpinner label="Loading business profile" />;

  const inputClass = "mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4";
  const missingClass = "border-amber-400/50 bg-amber-400/10";

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label={completed ? "Completed ✅" : "Pending ⚠️"} tone={completed ? "success" : "warning"} />
          <h2 className="mt-4 text-3xl font-black text-white">Business Profile</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">Create a clear public profile for your business and help the AI understand your brand.</p>
        </div>
        <div className="flex flex-col gap-3 sm:flex-row">
          <button type="button" onClick={previewProfile} className="rounded-xl border border-cyan-400/30 bg-cyan-400/10 px-4 py-3 text-sm font-black text-cyan-100 hover:bg-cyan-400/15">Preview Profile</button>
          <button type="button" onClick={handleResetDemo} disabled={resetting || saving} className="rounded-xl border border-amber-400/30 bg-amber-400/10 px-4 py-3 text-sm font-black text-amber-100 hover:bg-amber-400/15 disabled:opacity-60">{resetting ? "Loading demo..." : "Reset Retail Demo"}</button>
        </div>
      </div>

      <AlertMessage type="success" message={success} />
      <AlertMessage type="error" message={error} />
      {!completed ? <AlertMessage type="info" message="Complete the highlighted fields to finish your profile." /> : null}

      <div className="grid gap-6 xl:grid-cols-[1.15fr_0.85fr]">
        <form onSubmit={handleSave} className="space-y-5">
          {sections.map((section) => (
            <GlassCard key={section.title} className="p-5 md:p-6">
              <div className="mb-5 flex items-center gap-3">
                <span className="flex h-10 w-10 items-center justify-center rounded-2xl border border-white/10 bg-white/[0.06] text-cyan-100">{section.icon}</span>
                <div>
                  <h3 className="text-xl font-black text-white">{section.title}</h3>
                  <p className="text-sm text-slate-400">Keep this clear and customer-friendly.</p>
                </div>
              </div>
              <div className="grid gap-5 md:grid-cols-2">
                {section.title === "Brand Identity" ? (
                  <label className="block">
                    <span className="text-sm font-bold text-slate-200">Brand Tone</span>
                    <select value={profile.brandTone} onChange={(event) => updateField("brandTone", event.target.value)} className={inputClass}>
                      {brandTones.map((tone) => <option key={tone} value={tone} className="bg-slate-950 text-white">{tone}</option>)}
                    </select>
                    <span className="mt-2 block text-xs text-slate-500">How the AI should sound.</span>
                  </label>
                ) : null}
                {section.fields.map((field) => {
                  const isMissing = Boolean(field.required && fieldMissing(profile, field.name));
                  const value = String(profile[field.name] ?? "");
                  return (
                    <label key={field.name} className={field.multiline ? "block md:col-span-2" : "block"}>
                      <span className="text-sm font-bold text-slate-200">{field.label}{field.required ? " *" : ""}</span>
                      {field.multiline ? (
                        <textarea value={value} onChange={(event) => updateField(field.name, event.target.value)} className={`${inputClass} min-h-28 ${isMissing ? missingClass : ""}`} placeholder={field.placeholder} />
                      ) : (
                        <input value={value} onChange={(event) => updateField(field.name, event.target.value)} className={`${inputClass} ${isMissing ? missingClass : ""}`} placeholder={field.placeholder} />
                      )}
                      {field.helper ? <span className="mt-2 block text-xs text-slate-500">{field.helper}</span> : null}
                    </label>
                  );
                })}
              </div>
            </GlassCard>
          ))}

          <GlassCard className="sticky bottom-4 z-10 p-4">
            <div className="flex flex-col gap-3 sm:flex-row sm:justify-end">
              <button type="button" onClick={handleResetDemo} disabled={resetting || saving} className="rounded-xl border border-amber-400/30 bg-amber-400/10 px-5 py-3 text-sm font-black text-amber-100 hover:bg-amber-400/15 disabled:opacity-60">{resetting ? "Loading demo..." : "Reset Retail Demo"}</button>
              <button type="submit" disabled={saving || resetting} className="rounded-xl bg-gradient-to-r from-cyan-500 via-blue-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-blue-950/30 disabled:opacity-70">{saving ? "Saving Profile..." : "Save Profile"}</button>
            </div>
          </GlassCard>
        </form>

        <div ref={previewRef} className="space-y-5 xl:sticky xl:top-24 xl:self-start">
          <GlassCard className="overflow-hidden">
            <div className="relative h-44 bg-gradient-to-br from-cyan-400/25 via-blue-500/20 to-purple-500/25">
              {profile.coverImageUrl ? <img src={profile.coverImageUrl} alt="Business cover" className="h-full w-full object-cover" /> : <div className="flex h-full items-center justify-center text-5xl text-white/40">⌂</div>}
              <div className="absolute -bottom-10 left-5 flex h-20 w-20 items-center justify-center overflow-hidden rounded-3xl border border-white/20 bg-slate-950 shadow-2xl shadow-slate-950/50">
                {profile.logoUrl ? <img src={profile.logoUrl} alt="Business logo" className="h-full w-full object-cover" /> : <span className="text-3xl text-cyan-100">◈</span>}
              </div>
            </div>
            <div className="p-5 pt-14">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <h3 className="text-2xl font-black text-white">{profile.businessDisplayName || "ABC Retail Shop"}</h3>
                  <p className="mt-1 text-sm text-slate-400">{profile.tagline || "Your trusted mobile and accessories store"}</p>
                </div>
                <StatusBadge label={profile.category || "Category"} tone="info" />
              </div>
              <div className="mt-5 grid gap-3 text-sm text-slate-300">
                <p>📍 {profile.location || profile.address || "Jaffna, Sri Lanka"}</p>
                <p>⏰ {profile.openingHours || "Mon - Sat, 9:00 AM - 6:00 PM"}</p>
                <p>📞 {profile.contactNumber || profile.whatsAppNumber || "078xxxxxxx"}</p>
              </div>
              <p className="mt-5 text-sm leading-6 text-slate-300">{profile.shortDescription || "We sell mobile phones, accessories, and provide basic repair support."}</p>
              <div className="mt-5 grid gap-3">
                {[
                  ["Products / Services", profile.productsOrServices],
                  ["Payment", profile.paymentMethods],
                  ["Delivery", profile.deliveryInfo],
                  ["Warranty", profile.warrantyInfo],
                ].map(([label, value]) => (
                  <div key={label} className="rounded-2xl border border-white/10 bg-white/[0.04] p-4">
                    <p className="text-xs font-black uppercase tracking-[0.14em] text-slate-500">{label}</p>
                    <p className="mt-2 text-sm leading-6 text-slate-200">{value || "Not added yet."}</p>
                  </div>
                ))}
              </div>
            </div>
          </GlassCard>
        </div>
      </div>
    </div>
  );
}

import { FormEvent, useState } from "react";
import { getApiErrorMessage } from "../api/axiosClient";
import { createTenant } from "../api/tenantApi";
import AlertMessage from "../components/AlertMessage";
import GlassCard from "../components/ui/GlassCard";
import type { CreateTenantRequest } from "../types/tenant";

const initialForm: CreateTenantRequest = {
  fullName: "",
  email: "",
  password: "",
  businessName: "",
  businessType: "",
  contactNumber: "",
  address: "",
};

const fields: Array<[keyof CreateTenantRequest, string, string, string]> = [
  ["fullName", "Full Name", "Raj Kumar", "text"],
  ["email", "Email", "raj@gmail.com", "email"],
  ["password", "Password", "Create password", "password"],
  ["businessName", "Business Name", "Hotel ABC", "text"],
  ["businessType", "Business Type", "Individual", "text"],
  ["contactNumber", "Contact Number", "0787745465", "text"],
];

export default function CreateTenant() {
  const [form, setForm] = useState(initialForm);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const updateField = (field: keyof CreateTenantRequest, value: string) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");

    if (Object.values(form).some((value) => !value.trim())) {
      setError("Please complete all tenant fields.");
      return;
    }

    setLoading(true);
    try {
      await createTenant(form);
      setSuccess("Tenant created successfully.");
      setForm(initialForm);
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to create tenant."));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <div>
        <p className="text-sm font-bold uppercase tracking-[0.2em] text-emerald-200">Tenant onboarding</p>
        <h2 className="mt-3 text-3xl font-black text-white">Create a new AI business workspace</h2>
        <p className="mt-2 text-sm text-slate-400">Invite a business owner, define their business profile, and prepare their WhatsApp AI assistant.</p>
      </div>

      <GlassCard className="p-5 md:p-7">
        <form onSubmit={handleSubmit} className="space-y-5">
          <AlertMessage type="success" message={success} />
          <AlertMessage type="error" message={error} />

          <div className="grid gap-5 md:grid-cols-2">
            {fields.map(([field, label, placeholder, type]) => (
              <label key={field} className="block">
                <span className="text-sm font-bold text-slate-200">{label}</span>
                <input
                  type={type}
                  value={form[field]}
                  onChange={(event) => updateField(field, event.target.value)}
                  className="mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 transition placeholder:text-slate-500 focus:border-blue-400 focus:ring-4"
                  placeholder={placeholder}
                />
              </label>
            ))}
          </div>

          <label className="block">
            <span className="text-sm font-bold text-slate-200">Address</span>
            <textarea
              value={form.address}
              onChange={(event) => updateField("address", event.target.value)}
              className="mt-2 min-h-28 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 transition placeholder:text-slate-500 focus:border-blue-400 focus:ring-4"
              placeholder="Jaffna"
            />
          </label>

          <button type="submit" disabled={loading} className="rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">
            {loading ? "Creating tenant..." : "Create Tenant"}
          </button>
        </form>
      </GlassCard>
    </div>
  );
}

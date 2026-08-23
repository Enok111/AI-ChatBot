import { FormEvent, useEffect, useState } from "react";
import { getActionHandoff, saveActionHandoff, defaultActionHandoff } from "../api/actionHandoffApi";
import { getApiErrorMessage } from "../api/axiosClient";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { ActionHandoffDto, ActionType } from "../types/business";

const actionTypes: ActionType[] = ["Booking", "Order", "Appointment", "Contact", "ContactStaff", "Custom"];

const retailSuggestion: ActionHandoffDto = {
  isEnabled: true,
  actionType: "ContactStaff",
  label: "Contact Staff",
  serviceName: "Retail Shop Support",
  actionUrl: "https://wa.me/94787745465",
  triggerKeywords: "contact, staff, call, phone, support, human, agent, manager, price confirm, stock check, help",
};

export default function BookingHandoffPage() {
  const [form, setForm] = useState<ActionHandoffDto>(defaultActionHandoff);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadSettings() {
      try {
        setForm(await getActionHandoff());
      } catch (err) {
        const message = getApiErrorMessage(err, "");
        if (message && !message.toLowerCase().includes("not found")) setError(message);
      } finally {
        setLoading(false);
      }
    }

    loadSettings();
  }, []);

  const updateField = <Field extends keyof ActionHandoffDto>(field: Field, value: ActionHandoffDto[Field]) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const applyRetailSuggestion = () => {
    setError("");
    setSuccess("Retail support suggestion applied. Review it, then click Save Action Handoff.");
    setForm(retailSuggestion);
  };

  const handleSave = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");

    if (!form.label.trim() || !form.serviceName.trim() || !form.actionUrl.trim()) {
      setError("Please complete label, service name, and action URL.");
      return;
    }

    setSaving(true);
    try {
      const saved = await saveActionHandoff({
        isEnabled: form.isEnabled,
        actionType: form.actionType,
        label: form.label.trim(),
        serviceName: form.serviceName.trim(),
        actionUrl: form.actionUrl.trim(),
        triggerKeywords: form.triggerKeywords.trim(),
      });
      setForm({ ...defaultActionHandoff, ...saved });
      setSuccess("Action handoff settings saved successfully.");
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to save action handoff settings."));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading action handoff settings" />;

  const inputClass = "mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4";

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label="Action handoff" tone={form.isEnabled ? "success" : "warning"} />
          <h2 className="mt-4 text-3xl font-black text-white">Action Handoff</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">
            Let AI guide customers and send them to your booking, order, appointment, or contact link.
          </p>
        </div>
        {form.actionUrl ? (
          <a href={form.actionUrl} target="_blank" rel="noreferrer" className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-center text-sm font-black text-emerald-100 hover:bg-emerald-400/15">
            Open Action Link
          </a>
        ) : null}
      </div>

      <AlertMessage type="success" message={success} />
      <AlertMessage type="error" message={error} />

      <div className="grid gap-6 xl:grid-cols-[1.1fr_0.9fr]">
        <form onSubmit={handleSave}>
          <GlassCard className="p-5 md:p-6">
            <div className="mb-6 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h3 className="text-xl font-black text-white">Action link setup</h3>
                <p className="mt-1 text-sm text-slate-400">Configure what action customers should take after the AI guides them.</p>
              </div>
              <button
                type="button"
                role="switch"
                aria-checked={form.isEnabled}
                onClick={() => updateField("isEnabled", !form.isEnabled)}
                className="flex min-w-56 items-center justify-between gap-4 rounded-2xl border border-white/10 bg-white/[0.05] p-4 text-left"
              >
                <span className="text-sm font-black text-white">Enable Action Handoff</span>
                <span className={`relative flex h-7 w-14 shrink-0 items-center rounded-full border p-1 transition ${form.isEnabled ? "border-[#25D366]/60 bg-[#25D366]/25" : "border-white/15 bg-slate-950/60"}`}>
                  <span className={`h-5 w-5 rounded-full shadow-lg transition ${form.isEnabled ? "translate-x-7 bg-[#25D366]" : "translate-x-0 bg-slate-400"}`} />
                </span>
              </button>
            </div>

            <div className="grid gap-5 md:grid-cols-2">
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Action Type</span>
                <select value={form.actionType} onChange={(event) => updateField("actionType", event.target.value)} className={inputClass}>
                  {actionTypes.map((type) => <option key={type} value={type} className="bg-slate-950 text-white">{type}</option>)}
                </select>
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Label</span>
                <input value={form.label} onChange={(event) => updateField("label", event.target.value)} className={inputClass} placeholder="Contact Staff" required />
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Service Name</span>
                <input value={form.serviceName} onChange={(event) => updateField("serviceName", event.target.value)} className={inputClass} placeholder="Retail Shop Support" required />
              </label>
              <label className="block">
                <span className="text-sm font-bold text-slate-200">Action URL</span>
                <input value={form.actionUrl} onChange={(event) => updateField("actionUrl", event.target.value)} className={inputClass} placeholder="https://wa.me/94787745465" required />
              </label>
              <label className="block md:col-span-2">
                <span className="text-sm font-bold text-slate-200">Trigger Keywords</span>
                <textarea value={form.triggerKeywords} onChange={(event) => updateField("triggerKeywords", event.target.value)} className={`${inputClass} min-h-28`} placeholder="contact, staff, call, phone, support, human, agent, manager, price confirm, stock check, help" />
              </label>
            </div>

            <button type="submit" disabled={saving} className="mt-6 rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">
              {saving ? "Saving..." : "Save Action Handoff"}
            </button>
          </GlassCard>
        </form>

        <div className="space-y-6">
          <GlassCard className="p-5 md:p-6">
            <StatusBadge label="Retail default suggestion" tone="success" />
            <h3 className="mt-4 text-xl font-black text-white">Retail Shop Support</h3>
            <p className="mt-3 text-sm leading-6 text-slate-300">
              Use this to connect customers with staff for stock confirmation, latest price, warranty, repair support, or urgent help.
            </p>
            <div className="mt-5 space-y-3 rounded-2xl border border-white/10 bg-slate-950/40 p-4 text-sm text-slate-300">
              <p><span className="font-black text-slate-100">Action Type:</span> ContactStaff</p>
              <p><span className="font-black text-slate-100">Label:</span> Contact Staff</p>
              <p><span className="font-black text-slate-100">Service:</span> Retail Shop Support</p>
              <p className="break-all"><span className="font-black text-slate-100">URL:</span> https://wa.me/94787745465</p>
            </div>
            <button type="button" onClick={applyRetailSuggestion} className="mt-5 w-full rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15">
              Use Retail Suggestion
            </button>
          </GlassCard>

          <GlassCard className="p-5 md:p-6">
            <StatusBadge label="Important behavior" tone="info" />
            <h3 className="mt-4 text-xl font-black text-white">AI action policy</h3>
            <p className="mt-3 text-sm leading-6 text-slate-300">
              AI will not confirm actions directly unless your system creates the booking/order. It will guide customers and send them to this link.
            </p>
            <div className="mt-5 rounded-2xl border border-white/10 bg-slate-950/40 p-4">
              <p className="text-sm font-bold text-slate-400">Current action link</p>
              <p className="mt-2 break-all text-sm font-semibold text-emerald-100">{form.actionUrl || "No action URL saved yet."}</p>
            </div>
          </GlassCard>
        </div>
      </div>
    </div>
  );
}

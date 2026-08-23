import { FormEvent, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { getApiErrorMessage } from "../api/axiosClient";
import { getBusinessProfile } from "../api/businessProfileApi";
import { getBusinessSetup } from "../api/businessSetupApi";
import { getIndustryFlows, getTenantFlowCustomizations, resetTenantFlowCustomizations, saveTenantFlowCustomizations } from "../api/industryFlowsApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { IndustryFlowDefinition, TenantFlowCustomization } from "../types/industryFlows";

const businessTypes = ["Retail", "Salon", "Restaurant", "Hotel", "Tuition", "Playzone", "Healthcare", "Custom"];

const industryExamples: Record<string, string[]> = {
  Retail: ["Product", "variant", "delivery", "staff"],
  Salon: ["Service", "date-time", "contact"],
  Restaurant: ["Item", "quantity", "delivery-pickup", "location"],
  Hotel: ["Room type", "check-in", "nights", "guests"],
  Tuition: ["Subject", "grade", "schedule", "contact"],
  Playzone: ["Date", "time", "kids count", "package"],
  Healthcare: ["Service", "appointment time", "contact"],
  Custom: ["Requirement", "details", "contact"],
};

const fallbackOptionTitles: Record<string, string> = {
  "1": "Services",
  "2": "Prices",
  "3": "Opening Hours",
  "4": "Location",
  "5": "Contact Staff",
};

function normalizeBusinessType(value?: string) {
  const normalized = value?.trim().toLowerCase() ?? "";
  if (normalized.includes("retail")) return "Retail";
  if (normalized.includes("salon")) return "Salon";
  if (normalized.includes("restaurant")) return "Restaurant";
  if (normalized.includes("hotel")) return "Hotel";
  if (normalized.includes("tuition")) return "Tuition";
  if (normalized.includes("playzone") || normalized.includes("play zone")) return "Playzone";
  if (normalized.includes("health")) return "Healthcare";
  return value?.trim() || "Custom";
}

function emptyCustomization(businessType: string, menuOption: string): TenantFlowCustomization {
  return { businessType, menuOption, firstFollowUpQuestion: "", finalSummaryMessage: "", staffHandoffText: "" };
}

function flowKey(flow: Pick<IndustryFlowDefinition, "businessType" | "menuOption">) {
  return `${flow.businessType}-${flow.menuOption}`;
}

export default function IndustryFlowsPage() {
  const navigate = useNavigate();
  const [flows, setFlows] = useState<IndustryFlowDefinition[]>([]);
  const [customizations, setCustomizations] = useState<TenantFlowCustomization[]>([]);
  const [businessType, setBusinessType] = useState("Custom");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [resetting, setResetting] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadFlows() {
      try {
        const [flowResult, customizationResult, setupResult, profileResult] = await Promise.allSettled([
          getIndustryFlows(),
          getTenantFlowCustomizations(),
          getBusinessSetup(),
          getBusinessProfile(),
        ]);
        if (flowResult.status === "fulfilled") setFlows(flowResult.value);
        if (customizationResult.status === "fulfilled") setCustomizations(customizationResult.value);

        const setupType = setupResult.status === "fulfilled" ? setupResult.value.businessType : "";
        const profileType = profileResult.status === "fulfilled" ? profileResult.value.category : "";
        setBusinessType(normalizeBusinessType(String(setupType || profileType || "Custom")));
      } catch (err) {
        setError(getApiErrorMessage(err, "Could not load industry flows. Please try again."));
      } finally {
        setLoading(false);
      }
    }

    loadFlows();
  }, []);

  const visibleFlows = useMemo(() => {
    const normalized = normalizeBusinessType(businessType);
    const exact = flows.filter((flow) => normalizeBusinessType(flow.businessType) === normalized);
    const base = exact.length ? exact : flows.filter((flow) => normalizeBusinessType(flow.businessType) === "Custom");
    const byOption = new Map<string, IndustryFlowDefinition>();
    base.forEach((flow) => byOption.set(flow.menuOption, flow));
    ["1", "2", "3", "4", "5"].forEach((option) => {
      if (!byOption.has(option)) {
        byOption.set(option, {
          businessType,
          menuOption: option,
          title: fallbackOptionTitles[option],
          whatBotAsks: "Bot asks a business-specific follow-up question.",
          customerReply: "Customer replies with the requested details.",
          finalSummary: "Bot summarizes the request and offers next steps.",
        });
      }
    });
    return [...byOption.values()].sort((a, b) => Number(a.menuOption) - Number(b.menuOption));
  }, [businessType, flows]);

  const editableCustomizations = useMemo(
    () => visibleFlows.map((flow) => customizations.find((item) => normalizeBusinessType(item.businessType) === normalizeBusinessType(businessType) && item.menuOption === flow.menuOption) ?? emptyCustomization(businessType, flow.menuOption)),
    [businessType, customizations, visibleFlows],
  );

  const updateCustomization = <Field extends keyof TenantFlowCustomization>(index: number, field: Field, value: TenantFlowCustomization[Field]) => {
    setCustomizations((current) => {
      const target = editableCustomizations[index];
      const nextItem = { ...target, businessType, [field]: value };
      const existingIndex = current.findIndex((item) => normalizeBusinessType(item.businessType) === normalizeBusinessType(businessType) && item.menuOption === target.menuOption);
      if (existingIndex === -1) return [...current, nextItem];
      return current.map((item, itemIndex) => (itemIndex === existingIndex ? nextItem : item));
    });
  };

  const handleSave = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");
    setSaving(true);
    try {
      const relevant = editableCustomizations.map((item) => ({ ...item, businessType }));
      const saved = await saveTenantFlowCustomizations(relevant);
      setCustomizations(saved);
      setSuccess("Conversation flow wording saved ✅");
    } catch (err) {
      setError(getApiErrorMessage(err, "Could not save flow wording. Please try again."));
    } finally {
      setSaving(false);
    }
  };

  const handleReset = async () => {
    setError("");
    setSuccess("");
    setResetting(true);
    try {
      setCustomizations(await resetTenantFlowCustomizations());
      setSuccess("Default flow wording restored ✅");
    } catch (err) {
      setError(getApiErrorMessage(err, "Could not reset default flow wording."));
    } finally {
      setResetting(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading industry conversation flows" />;

  const inputClass = "mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4";

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label="Conversation Training" tone="info" />
          <h2 className="mt-4 text-3xl font-black text-white">Industry Conversation Flow</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">Customize how your WhatsApp bot talks like real staff for your business type.</p>
        </div>
        <button type="button" onClick={() => navigate("/tenant/ai-chat")} className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15">Test This Flow</button>
      </div>

      <AlertMessage type="success" message={success} />
      <AlertMessage type="error" message={error} />

      <GlassCard className="p-5 md:p-6">
        <div className="grid gap-4 lg:grid-cols-[1fr_auto] lg:items-center">
          <div>
            <h3 className="text-xl font-black text-white">Current Business Type</h3>
            <p className="mt-1 text-sm text-slate-400">Detected from Business Setup or Business Profile.</p>
          </div>
          <div className="flex flex-wrap gap-2">
            {businessTypes.map((type) => (
              <button key={type} type="button" onClick={() => setBusinessType(type)} className={`rounded-full border px-4 py-2 text-xs font-black ${businessType === type ? "border-cyan-400/40 bg-cyan-400/15 text-cyan-100" : "border-white/12 bg-white/[0.04] text-slate-300 hover:bg-white/[0.08]"}`}>{type}</button>
            ))}
          </div>
        </div>
      </GlassCard>

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-5">
        {visibleFlows.map((flow) => (
          <GlassCard key={flowKey(flow)} className="p-4">
            <div className="flex items-start justify-between gap-3">
              <span className="flex h-10 w-10 items-center justify-center rounded-2xl border border-cyan-400/25 bg-cyan-400/10 text-lg font-black text-cyan-100">{flow.menuOption}</span>
              <StatusBadge label={flow.title} tone="muted" />
            </div>
            <h3 className="mt-4 text-sm font-black text-white">{flow.menuOption} {flow.title}</h3>
            <div className="mt-4 space-y-3 text-xs leading-5 text-slate-400">
              <p><span className="font-black text-slate-200">Bot asks:</span> {flow.whatBotAsks}</p>
              <p><span className="font-black text-slate-200">Customer replies:</span> {flow.customerReply}</p>
              <p><span className="font-black text-slate-200">Summary:</span> {flow.finalSummary}</p>
            </div>
          </GlassCard>
        ))}
      </div>

      <GlassCard className="p-5 md:p-6">
        <h3 className="text-xl font-black text-white">Industry-specific examples</h3>
        <div className="mt-5 grid gap-4 md:grid-cols-2 xl:grid-cols-4">
          {Object.entries(industryExamples).map(([industry, examples]) => (
            <div key={industry} className={`rounded-2xl border p-4 ${industry === businessType ? "border-cyan-400/30 bg-cyan-400/10" : "border-white/10 bg-white/[0.04]"}`}>
              <p className="font-black text-white">{industry}</p>
              <p className="mt-2 text-sm leading-6 text-slate-400">{examples.join(" / ")}</p>
            </div>
          ))}
        </div>
      </GlassCard>

      <form onSubmit={handleSave}>
        <GlassCard className="p-5 md:p-6">
          <div className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
            <div>
              <h3 className="text-xl font-black text-white">Custom wording editor</h3>
              <p className="mt-1 text-sm text-slate-400">Edit wording templates. Backend still decides actual replies and conversation state.</p>
            </div>
            <div className="flex gap-2">
              <button type="button" onClick={handleReset} disabled={resetting || saving} className="rounded-xl border border-white/12 px-4 py-3 text-sm font-black text-slate-100 hover:bg-white/[0.06] disabled:opacity-60">{resetting ? "Resetting..." : "Reset Default"}</button>
              <button type="submit" disabled={saving || resetting} className="rounded-xl bg-gradient-to-r from-cyan-500 via-blue-500 to-purple-500 px-4 py-3 text-sm font-black text-white disabled:opacity-60">{saving ? "Saving..." : "Save Wording"}</button>
            </div>
          </div>
          <div className="grid gap-4 lg:grid-cols-2">
            {editableCustomizations.map((customization, index) => (
              <div key={`${customization.businessType}-${customization.menuOption}`} className="rounded-2xl border border-white/10 bg-slate-950/30 p-4">
                <h4 className="font-black text-white">Option {customization.menuOption}: {fallbackOptionTitles[customization.menuOption] ?? "Custom"}</h4>
                <label className="mt-4 block"><span className="text-sm font-bold text-slate-200">First follow-up question</span><textarea value={customization.firstFollowUpQuestion} onChange={(event) => updateCustomization(index, "firstFollowUpQuestion", event.target.value)} className={`${inputClass} min-h-20`} placeholder="What should the bot ask first?" /></label>
                <label className="mt-4 block"><span className="text-sm font-bold text-slate-200">Final summary message</span><textarea value={customization.finalSummaryMessage} onChange={(event) => updateCustomization(index, "finalSummaryMessage", event.target.value)} className={`${inputClass} min-h-20`} placeholder="How should the bot summarize?" /></label>
                <label className="mt-4 block"><span className="text-sm font-bold text-slate-200">Staff handoff text</span><textarea value={customization.staffHandoffText} onChange={(event) => updateCustomization(index, "staffHandoffText", event.target.value)} className={`${inputClass} min-h-20`} placeholder="What should the bot say before staff handoff?" /></label>
              </div>
            ))}
          </div>
        </GlassCard>
      </form>
    </div>
  );
}

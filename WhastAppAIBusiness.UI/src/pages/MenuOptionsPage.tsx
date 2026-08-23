import { FormEvent, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { getApiErrorMessage } from "../api/axiosClient";
import { getBusinessSetup } from "../api/businessSetupApi";
import { getDefaultMenuOptions, getMenuOptions, resetMenuOptionsToDefault, saveMenuOptions } from "../api/menuOptionsApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { MenuOptionActionType, MenuOptionDto } from "../types/menuOptions";

const actionTypes: MenuOptionActionType[] = ["Info", "ActionLink", "ContactStaff", "Custom"];
const emoji = {
  wave: "\uD83D\uDC4B",
  smile: "\uD83D\uDE0A",
  check: "\u2705",
  warning: "\u26A0\uFE0F",
  down: "\u2193",
};

const retailReplyPlaceholders: Record<string, string> = {
  "1": "\uD83D\uDED2 We provide mobile phone sales, phone accessories, chargers, earphones, phone covers, tempered glass, power banks, memory cards, SIM cards, and basic mobile repair support.",
  "2": "\uD83D\uDCB0 Prices depend on the product brand, model, and availability.\n\nPlease tell us the product name or model you are looking for, and our staff will confirm the latest price. \uD83D\uDE0A",
  "3": "\u23F0 We are open Monday to Saturday from 9:00 AM to 6:00 PM. We are closed on Sunday.",
  "4": "\uD83D\uDCCD Our shop is located in Jaffna, Sri Lanka.\n\nPlease contact our staff if you need the exact map location or directions. \uD83D\uDE0A",
  "5": "\uD83D\uDC69\u200D\uD83D\uDCBC Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what product or support you need. \uD83D\uDE0A",
};

function normalizeOption(option: Partial<MenuOptionDto>, index: number): MenuOptionDto {
  const defaults = getDefaultMenuOptions();
  const fallback = defaults[index] ?? defaults[0];
  return {
    ...fallback,
    ...option,
    optionNumber: String(option.optionNumber ?? fallback.optionNumber),
    optionTitle: option.optionTitle ?? fallback.optionTitle,
    emoji: option.emoji ?? fallback.emoji,
    keywords: option.keywords ?? fallback.keywords,
    replyMessage: option.replyMessage ?? fallback.replyMessage,
    actionType: option.actionType ?? fallback.actionType,
    actionUrl: option.actionUrl ?? fallback.actionUrl,
    isEnabled: option.isEnabled ?? fallback.isEnabled,
  };
}

function isOptionComplete(option: MenuOptionDto) {
  return Boolean(
    option.isEnabled &&
      String(option.optionNumber).trim() &&
      option.optionTitle.trim() &&
      option.replyMessage.trim(),
  );
}

function optionHelperNote(optionNumber: string | number) {
  const notes: Record<string, string> = {
    "1": "Starts Services flow.",
    "2": "Starts Prices flow.",
    "3": "Starts Opening Hours follow-up.",
    "4": "Starts Location / Directions follow-up.",
    "5": "Starts Contact Staff flow.",
  };
  return notes[String(optionNumber).trim()] ?? "Starts a custom conversation flow.";
}

function optionDigitBadge(optionNumber: string | number) {
  const digits: Record<string, string> = { "1": "1\uFE0F\u20E3", "2": "2\uFE0F\u20E3", "3": "3\uFE0F\u20E3", "4": "4\uFE0F\u20E3", "5": "5\uFE0F\u20E3" };
  return digits[String(optionNumber).trim()] ?? String(optionNumber);
}

export default function MenuOptionsPage() {
  const navigate = useNavigate();
  const [options, setOptions] = useState<MenuOptionDto[]>(getDefaultMenuOptions());
  const [businessName, setBusinessName] = useState("your business");
  const [businessType, setBusinessType] = useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [resetting, setResetting] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadMenuOptions() {
      setLoading(true);
      setError("");
      try {
        const [menuResult, businessResult] = await Promise.allSettled([getMenuOptions(), getBusinessSetup()]);
        if (menuResult.status === "rejected") {
          setError("Could not load menu options. Please try again.");
          return;
        }

        const loadedOptions = menuResult.value.options?.length ? menuResult.value.options : getDefaultMenuOptions();
        setOptions(loadedOptions.map((option, index) => normalizeOption(option, index)));
        setBusinessName(menuResult.value.businessName?.trim() || "your business");
        setBusinessType(menuResult.value.businessType?.trim() || "");

        if (businessResult.status === "fulfilled") {
          setBusinessType((current) => current || businessResult.value.businessType || "");
        }
      } finally {
        setLoading(false);
      }
    }

    loadMenuOptions();
  }, []);

  const completedCount = useMemo(() => options.filter(isOptionComplete).length, [options]);
  const completed = completedCount >= 5;
  const enabledOptions = options.filter((option) => option.isEnabled);
  const isRetail = businessType.toLowerCase().includes("retail");

  const updateOption = <Field extends keyof MenuOptionDto>(index: number, field: Field, value: MenuOptionDto[Field]) => {
    setOptions((current) => current.map((option, optionIndex) => (optionIndex === index ? { ...option, [field]: value } : option)));
  };

  const validateOptions = () => {
    const enabled = options.filter((option) => option.isEnabled);
    return enabled.length > 0 && enabled.every((option) => String(option.optionNumber).trim() && option.optionTitle.trim() && option.replyMessage.trim());
  };

  const handleSave = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");

    if (!validateOptions()) {
      setError("Please complete enabled menu options before saving.");
      return;
    }

    setSaving(true);
    try {
      const response = await saveMenuOptions(options);
      setOptions((response.options ?? options).map((option, index) => normalizeOption(option, index)));
      if (response.businessName) setBusinessName(response.businessName);
      if (response.businessType) setBusinessType(response.businessType);
      setSuccess(`Menu options saved successfully ${emoji.check}`);
    } catch (err) {
      setError(getApiErrorMessage(err, "Save failed. Please try again."));
    } finally {
      setSaving(false);
    }
  };

  const handleReset = async () => {
    setError("");
    setSuccess("");
    setResetting(true);
    try {
      const response = await resetMenuOptionsToDefault();
      setOptions((response.options ?? getDefaultMenuOptions()).map((option, index) => normalizeOption(option, index)));
      if (response.businessName) setBusinessName(response.businessName);
      if (response.businessType) setBusinessType(response.businessType);
      setSuccess(`Default menu options restored ${emoji.check}`);
    } catch (err) {
      setError(getApiErrorMessage(err, "API failed. Please try again."));
    } finally {
      setResetting(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading menu options..." />;

  const inputClass = "mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4";

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label={completed ? `Completed ${emoji.check}` : `Pending ${emoji.warning}`} tone={completed ? "success" : "warning"} />
          <h2 className="mt-4 text-3xl font-black text-white">Menu Options Setup</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">
            Set the direct WhatsApp menu replies customers receive before AI Training or Gemini handles free-form questions. These replies start the conversation. After the customer selects an option, the backend continues the flow based on business type.
          </p>
        </div>
        <button
          type="button"
          onClick={() => navigate("/ai-test-chat")}
          className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15"
        >
          Test in AI Chat
        </button>
      </div>

      <AlertMessage type="success" message={success} />
      <AlertMessage type="error" message={error} />

      <div className="grid gap-6 xl:grid-cols-[0.95fr_1.05fr]">
        <div className="space-y-6">
          <GlassCard className="p-5">
            <h3 className="text-xl font-black text-white">How this works</h3>
            <div className="mt-5 grid gap-3 text-sm font-semibold text-slate-200">
              {["Customer sends \"Hi\"", "Bot shows your menu", "Customer replies \"2\"", "Bot sends your saved price reply"].map((step, index, steps) => (
                <div key={step}>
                  <div className="rounded-xl border border-white/10 bg-white/[0.04] p-3">{step}</div>
                  {index < steps.length - 1 ? <div className="py-2 text-center text-emerald-200">{emoji.down}</div> : null}
                </div>
              ))}
            </div>
            <p className="mt-5 text-sm leading-6 text-slate-400">
              Menu Options are direct WhatsApp replies. They work before AI Training and Gemini, so number replies like 1, 2, 3, 4, and 5 are stable. These are UI guidance only; backend replies and follow-up state are handled by the conversation engine.
            </p>
          </GlassCard>

          <GlassCard className="p-5">
            <h3 className="text-xl font-black text-white">Live WhatsApp-style preview</h3>
            <div className="mt-5 rounded-3xl border border-emerald-400/20 bg-[#0b1f18] p-4 shadow-2xl shadow-emerald-950/30">
              <div className="rounded-2xl rounded-bl-sm bg-white px-4 py-4 text-sm leading-7 text-slate-900 shadow-xl">
                <p>Hi {emoji.wave} Welcome to {businessName}!</p>
                <p className="mt-2">How can I help you today? {emoji.smile}</p>
                <div className="mt-3">
                  {enabledOptions.length === 0 ? (
                    <p>No enabled menu options.</p>
                  ) : (
                    enabledOptions.map((option) => (
                      <p key={`${option.optionNumber}-${option.optionTitle}`}>
                        {optionDigitBadge(option.optionNumber)} {option.optionTitle} {option.emoji}
                      </p>
                    ))
                  )}
                </div>
                <p className="mt-3">Please reply with a number or option name.</p>
              </div>
            </div>
          </GlassCard>
        </div>

        <form onSubmit={handleSave} className="space-y-4">
          {options.map((option, index) => (
            <GlassCard key={`${option.id ?? index}-${option.optionNumber}`} className="p-5">
              <div className="mb-5 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                <div>
                  <h3 className="text-xl font-black text-white">
                    {optionDigitBadge(option.optionNumber)} {option.optionTitle || "Menu option"} {option.emoji}
                  </h3>
                  <p className="mt-2 text-sm font-semibold text-emerald-100">{optionHelperNote(option.optionNumber)}</p>
                </div>
                <button
                  type="button"
                  role="switch"
                  aria-checked={option.isEnabled}
                  onClick={() => updateOption(index, "isEnabled", !option.isEnabled)}
                  className="flex min-w-40 items-center justify-between gap-4 rounded-2xl border border-white/10 bg-white/[0.05] p-3 text-left"
                >
                  <span className="text-sm font-black text-white">{option.isEnabled ? "Enabled" : "Disabled"}</span>
                  <span className={`relative flex h-7 w-14 shrink-0 items-center rounded-full border p-1 transition ${option.isEnabled ? "border-[#25D366]/60 bg-[#25D366]/25" : "border-white/15 bg-slate-950/60"}`}>
                    <span className={`h-5 w-5 rounded-full shadow-lg transition ${option.isEnabled ? "translate-x-7 bg-[#25D366]" : "translate-x-0 bg-slate-400"}`} />
                  </span>
                </button>
              </div>

              <div className="grid gap-4 md:grid-cols-3">
                <label className="block">
                  <span className="text-sm font-bold text-slate-200">Option Number</span>
                  <input value={String(option.optionNumber)} onChange={(event) => updateOption(index, "optionNumber", event.target.value)} className={inputClass} placeholder="1" />
                </label>
                <label className="block">
                  <span className="text-sm font-bold text-slate-200">Title</span>
                  <input value={option.optionTitle} onChange={(event) => updateOption(index, "optionTitle", event.target.value)} className={inputClass} placeholder="Services" />
                </label>
                <label className="block">
                  <span className="text-sm font-bold text-slate-200">Emoji</span>
                  <input value={option.emoji} onChange={(event) => updateOption(index, "emoji", event.target.value)} className={inputClass} placeholder="\uD83D\uDED2" />
                </label>
                <label className="block md:col-span-3">
                  <span className="text-sm font-bold text-slate-200">Keywords</span>
                  <textarea value={option.keywords} onChange={(event) => updateOption(index, "keywords", event.target.value)} className={`${inputClass} min-h-20`} placeholder="services,service,1" />
                </label>
                <label className="block md:col-span-3">
                  <span className="text-sm font-bold text-slate-200">Reply Message</span>
                  <textarea
                    value={option.replyMessage}
                    onChange={(event) => updateOption(index, "replyMessage", event.target.value)}
                    className={`${inputClass} min-h-36`}
                    placeholder={isRetail ? retailReplyPlaceholders[String(option.optionNumber)] || "Type the exact WhatsApp reply..." : "Type the exact WhatsApp reply..."}
                  />
                </label>
                <label className="block">
                  <span className="text-sm font-bold text-slate-200">Action Type</span>
                  <select value={option.actionType} onChange={(event) => updateOption(index, "actionType", event.target.value)} className={inputClass}>
                    {actionTypes.map((type) => (
                      <option key={type} value={type} className="bg-slate-950 text-white">{type}</option>
                    ))}
                  </select>
                </label>
                <label className="block md:col-span-2">
                  <span className="text-sm font-bold text-slate-200">Action URL</span>
                  <input value={option.actionUrl} onChange={(event) => updateOption(index, "actionUrl", event.target.value)} className={inputClass} placeholder="https://example.com/book" />
                </label>
              </div>
            </GlassCard>
          ))}

          <GlassCard className="sticky bottom-4 z-10 p-4">
            <div className="flex flex-col gap-3 sm:flex-row sm:justify-end">
              <button type="button" onClick={handleReset} disabled={resetting || saving} className="rounded-xl border border-white/12 px-5 py-3 text-sm font-black text-slate-100 hover:bg-white/[0.06] disabled:opacity-60">
                {resetting ? "Resetting..." : "Reset to Default"}
              </button>
              <button type="button" onClick={() => navigate("/ai-test-chat")} className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-5 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15">
                Test in AI Chat
              </button>
              <button type="submit" disabled={saving || resetting} className="rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">
                {saving ? "Saving..." : "Save Menu Options"}
              </button>
            </div>
          </GlassCard>
        </form>
      </div>
    </div>
  );
}





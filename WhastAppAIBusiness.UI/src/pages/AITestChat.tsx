import { FormEvent, useEffect, useMemo, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../api/axiosClient";
import { getBusinessProfile } from "../api/businessProfileApi";
import { getBusinessSetup } from "../api/businessSetupApi";
import { askChat, getAiMenuOptions, getChatHistory } from "../api/chatApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { BusinessSetupDto } from "../types/business";
import type { BusinessProfileDto } from "../types/businessProfile";
import type { AiMenuOptionsDto, ChatMessage } from "../types/chat";

interface UiChatMessage {
  id: string;
  sender: "customer" | "ai";
  messageText: string;
  createdAt: string;
}

interface FlowHint {
  trigger: string;
  text: string;
}

interface ButtonGroup {
  title: string;
  buttons: string[];
}

interface DemoScript {
  title: string;
  lines: string[];
}

const genericFallbackOptions = ["Services", "Prices", "Opening Hours", "Location", "Contact Staff"];

const quickStartButtons = ["Hi", "menu", "reset"];
const commonFlowGroup: ButtonGroup = { title: "Common", buttons: ["3", "today", "4", "directions", "5", "stock check", "reset"] };
const flowButtonGroups: ButtonGroup[] = [
  { title: "Retail Delivery", buttons: ["Hi", "1", "iPhone 14 128GB pink delivery Jaffna", "0771234567"] },
  { title: "Retail Pickup", buttons: ["menu", "Samsung charger", "Samsung A15 fast charger", "pickup"] },
  commonFlowGroup,
];

const businessQuickButtons: Record<string, ButtonGroup[]> = {
  retail: flowButtonGroups,
  salon: [{ title: "Salon", buttons: ["menu", "haircut tomorrow 5pm", "0771234567"] }, commonFlowGroup],
  restaurant: [{ title: "Restaurant", buttons: ["menu", "chicken fried rice 2 delivery Jaffna", "burger 2 pickup"] }, commonFlowGroup],
  hotel: [{ title: "Hotel", buttons: ["menu", "double room Friday 2 nights 2 guests", "0771234567"] }, commonFlowGroup],
  tuition: [{ title: "Tuition", buttons: ["menu", "Maths Grade 10 physical", "0771234567"] }, commonFlowGroup],
  playzone: [{ title: "Playzone", buttons: ["menu", "tomorrow 5pm 2 kids birthday package", "0771234567"] }, commonFlowGroup],
  healthcare: [{ title: "Healthcare", buttons: ["menu", "appointment tomorrow 5pm", "0771234567"] }, commonFlowGroup],
  custom: [commonFlowGroup],
};
const flowGuideByBusinessType: Record<string, string[]> = {
  retail: ["Send Hi", "Send 1", "Send a product model", "Send variant or delivery details", "Send contact number when staff help is needed"],
  salon: ["Send Hi", "Send 1", "Send a service name", "Send preferred date and time", "Send contact number"],
  restaurant: ["Send Hi", "Send 1", "Send food item and quantity", "Send delivery or pickup preference", "Send location or contact number"],
  hotel: ["Send Hi", "Send 1", "Send room type", "Send check-in, nights, and guest count", "Send contact number"],
  tuition: ["Send Hi", "Send 1", "Send subject and grade", "Send online or physical preference", "Send contact number"],
  playzone: ["Send Hi", "Send 1", "Send date, time, and kids count", "Send package details", "Send contact number"],
  healthcare: ["Send Hi", "Send 1", "Send service or appointment need", "Send preferred time", "Send contact number"],
  custom: ["Send Hi", "Send 1", "Send your requirement", "Send extra details", "Send contact number if staff help is needed"],
};

const demoScriptsByBusinessType: Record<string, DemoScript[]> = {
  retail: [
    { title: "Retail delivery", lines: ["Hi", "1", "iPhone 14 128GB pink delivery Jaffna", "0771234567"] },
    { title: "Retail pickup", lines: ["menu", "Samsung charger", "Samsung A15 fast charger", "pickup"] },
    { title: "Staff support", lines: ["Hi", "5", "stock check", "0771234567"] },
  ],
  salon: [{ title: "Salon booking", lines: ["menu", "haircut tomorrow 5pm", "0771234567"] }],
  restaurant: [{ title: "Restaurant order", lines: ["menu", "chicken fried rice 2 delivery Jaffna", "burger 2 pickup"] }],
  hotel: [{ title: "Hotel inquiry", lines: ["menu", "double room Friday 2 nights 2 guests", "0771234567"] }],
  tuition: [{ title: "Tuition inquiry", lines: ["menu", "Maths Grade 10 physical", "0771234567"] }],
  playzone: [{ title: "Playzone booking", lines: ["menu", "tomorrow 5pm 2 kids birthday package", "0771234567"] }],
  healthcare: [{ title: "Healthcare appointment", lines: ["menu", "appointment tomorrow 5pm", "0771234567"] }],
  custom: [{ title: "Generic flow", lines: ["Hi", "1", "service details", "5", "0771234567"] }],
};

const businessTypeHints: Record<string, FlowHint[]> = {
  retail: [
    { trigger: "1 Services", text: "product + variant" },
    { trigger: "2 Prices", text: "product + variant" },
    { trigger: "3 Opening Hours", text: "today/weekend" },
    { trigger: "4 Location", text: "directions/area" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
  salon: [
    { trigger: "1 Services/Appointment", text: "service + date/time" },
    { trigger: "2 Prices", text: "service name" },
    { trigger: "3 Opening Hours", text: "today/weekend" },
    { trigger: "4 Location", text: "directions" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
  restaurant: [
    { trigger: "1 Services/Order", text: "food item + quantity + delivery/pickup" },
    { trigger: "2 Prices", text: "menu item" },
    { trigger: "3 Opening Hours", text: "today/weekend" },
    { trigger: "4 Location", text: "directions/delivery area" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
  hotel: [
    { trigger: "1 Services/Room", text: "room type + check-in + guests" },
    { trigger: "2 Prices", text: "room type/date" },
    { trigger: "3 Opening Hours", text: "check-in timing" },
    { trigger: "4 Location", text: "directions" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
  tuition: [
    { trigger: "1 Services/Class", text: "subject + grade" },
    { trigger: "2 Prices", text: "subject/class fees" },
    { trigger: "3 Opening Hours", text: "class timing" },
    { trigger: "4 Location", text: "class location/online" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
  playzone: [
    { trigger: "1 Services/Booking", text: "date + time + kids count" },
    { trigger: "2 Prices", text: "package type" },
    { trigger: "3 Opening Hours", text: "today/weekend" },
    { trigger: "4 Location", text: "directions" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
  custom: [
    { trigger: "1 Services", text: "requirement" },
    { trigger: "2 Prices", text: "price request" },
    { trigger: "3 Opening Hours", text: "timing question" },
    { trigger: "4 Location", text: "directions/area" },
    { trigger: "5 Contact Staff", text: "issue + contact number" },
  ],
};

const flowSteps = ["Customer selects option", "Bot asks follow-up", "Customer gives details", "Bot summarizes request", "Staff support or conversation completed"];

function normalizeHistory(history: ChatMessage[]): UiChatMessage[] {
  return history.flatMap((item, index) => {
    const customerText = item.message ?? item.question;
    const aiText = item.response ?? item.aiReply ?? item.reply ?? item.answer;
    const createdAt = item.createdAt ?? new Date().toISOString();
    const messages: UiChatMessage[] = [];

    if (customerText) messages.push({ id: `${item.id ?? index}-customer`, sender: "customer", messageText: customerText, createdAt });
    if (aiText) messages.push({ id: `${item.id ?? index}-ai`, sender: "ai", messageText: aiText, createdAt });
    if (!customerText && !aiText && item.sender && item.message) messages.push({ id: `${item.id ?? index}`, sender: item.sender, messageText: item.message, createdAt });

    return messages;
  });
}

function normalizeBusinessType(value?: string) {
  const normalized = value?.trim().toLowerCase() ?? "";
  if (!normalized) return "";
  if (normalized.includes("retail")) return "retail";
  if (normalized.includes("salon")) return "salon";
  if (normalized.includes("restaurant")) return "restaurant";
  if (normalized.includes("playzone") || normalized.includes("play zone")) return "playzone";
  if (normalized.includes("hotel")) return "hotel";
  if (normalized.includes("tuition")) return "tuition";
  return "custom";
}

function formatTime(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "";
  return date.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
}

function Accordion({ title, children }: { title: string; children: React.ReactNode }) {
  const [open, setOpen] = useState(false);
  return (
    <div className="rounded-2xl border border-white/10 bg-white/[0.04]">
      <button type="button" onClick={() => setOpen((current) => !current)} className="flex w-full items-center justify-between gap-3 px-4 py-3 text-left text-sm font-black text-white">
        {title}
        <span className="text-cyan-100">{open ? "-" : "+"}</span>
      </button>
      {open ? <div className="border-t border-white/10 px-4 py-4 text-sm text-slate-300">{children}</div> : null}
    </div>
  );
}

export default function AITestChat() {
  const [history, setHistory] = useState<UiChatMessage[]>([]);
  const [menuOptions, setMenuOptions] = useState<AiMenuOptionsDto>({ options: genericFallbackOptions, badge: "Uses your saved menu replies and follow-up flow" });
  const [businessSetup, setBusinessSetup] = useState<BusinessSetupDto | null>(null);
  const [businessProfile, setBusinessProfile] = useState<BusinessProfileDto | null>(null);
  const [input, setInput] = useState("");
  const [loading, setLoading] = useState(true);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");
  const bottomRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    async function loadChatData() {
      try {
        const [historyResult, menuResult, setupResult, profileResult] = await Promise.allSettled([
          getChatHistory(),
          getAiMenuOptions(),
          getBusinessSetup(),
          getBusinessProfile(),
        ]);

        if (historyResult.status === "fulfilled") setHistory(normalizeHistory(historyResult.value));
        if (menuResult.status === "fulfilled") {
          const options = menuResult.value.options?.length ? menuResult.value.options : genericFallbackOptions;
          setMenuOptions({ ...menuResult.value, options, badge: "Uses your saved menu replies and follow-up flow" });
        }
        if (setupResult.status === "fulfilled") setBusinessSetup(setupResult.value);
        if (profileResult.status === "fulfilled") setBusinessProfile(profileResult.value);
        if (historyResult.status === "rejected") setError(getApiErrorMessage(historyResult.reason, "Could not load chat history."));
      } finally {
        setLoading(false);
      }
    }

    loadChatData();
  }, []);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [history, sending]);

  const canSend = useMemo(() => input.trim().length > 0 && !sending, [input, sending]);
  const rawBusinessType = menuOptions.businessType || businessSetup?.businessType || businessProfile?.category || "";
  const businessTypeKey = normalizeBusinessType(rawBusinessType);
  const flowHints = businessTypeHints[businessTypeKey || "custom"];
  const activeFlowButtonGroups = businessQuickButtons[businessTypeKey || "custom"] ?? flowButtonGroups;
  const currentFlowGuide = flowGuideByBusinessType[businessTypeKey || "custom"] ?? flowGuideByBusinessType.custom;
  const activeDemoScripts = demoScriptsByBusinessType[businessTypeKey || "custom"] ?? demoScriptsByBusinessType.custom;
  const businessTypeLabel = rawBusinessType || "Not set";

  const sendMessage = async (message: string) => {
    const trimmedMessage = message.trim();
    if (!trimmedMessage || sending) return;

    const now = new Date().toISOString();
    setInput("");
    setError("");
    setSending(true);
    setHistory((current) => [...current, { id: `${Date.now()}-customer`, sender: "customer", messageText: trimmedMessage, createdAt: now }]);

    try {
      const result = await askChat({ message: trimmedMessage });
      const messageText = result.response?.trim() ? result.response : "No reply returned.";
      setHistory((current) => [...current, { id: `${Date.now()}-ai`, sender: "ai", messageText, createdAt: result.createdAt ?? new Date().toISOString() }]);
    } catch {
      setError("Could not send message. Please try again.");
      setHistory((current) => [
        ...current,
        { id: `${Date.now()}-ai-error`, sender: "ai", messageText: "Something went wrong while testing. Please try again.", createdAt: new Date().toISOString() },
      ]);
    } finally {
      setSending(false);
    }
  };

  const handleSubmit = (event: FormEvent) => {
    event.preventDefault();
    if (!canSend) return;
    void sendMessage(input);
  };

  const handleReset = () => {
    setHistory([]);
    void sendMessage("reset");
  };

  if (loading) return <LoadingSpinner label="Loading test chat..." />;

  return (
    <div className="mx-auto flex max-w-7xl flex-col gap-5">
      <div className="grid gap-4 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <h2 className="text-3xl font-black text-white">AI Test Chat</h2>
          <p className="mt-2 text-sm text-slate-400">Test the same conversation flow used by your live WhatsApp bot.</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <StatusBadge label="WhatsApp Reply Engine" tone="success" />
          <StatusBadge label="Context Memory: 15 minutes" tone="info" />
          <StatusBadge label={`Business Type: ${businessTypeLabel}`} tone={rawBusinessType ? "muted" : "warning"} />
        </div>
      </div>

      <AlertMessage type="error" message={error} />

      <div className="grid gap-5 xl:grid-cols-[minmax(0,1fr)_24rem]">
        <GlassCard className="flex min-h-[680px] flex-col overflow-hidden">
          <div className="border-b border-white/10 bg-gradient-to-r from-cyan-500/15 via-blue-500/15 to-purple-500/15 px-5 py-4">
            <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
              <div>
                <h3 className="text-xl font-black text-white">Test Chat</h3>
                <p className="mt-1 text-sm text-slate-300">Send messages exactly like a WhatsApp customer.</p>
              </div>
              <StatusBadge label={menuOptions.badge || "Uses your saved menu replies and follow-up flow"} tone="success" />
            </div>
          </div>

          <div className="flex-1 overflow-y-auto bg-[radial-gradient(circle_at_20%_0%,rgba(37,211,102,0.08),transparent_24rem)] p-4 glass-scrollbar">
            {history.length === 0 ? (
              <div className="flex h-full items-center justify-center text-center">
                <div className="max-w-sm rounded-3xl border border-white/10 bg-white/[0.05] p-6">
                  <p className="text-lg font-black text-white">Start by sending Hi to see the bot menu.</p>
                  <p className="mt-2 text-sm text-slate-400">Choose a quick button or type a customer message to test follow-up memory.</p>
                </div>
              </div>
            ) : (
              <div className="space-y-4">
                {history.map((message) => (
                  <div key={message.id} className={`flex ${message.sender === "customer" ? "justify-end" : "justify-start"}`}>
                    <div className={`max-w-[84%] rounded-2xl px-4 py-3 text-sm leading-6 shadow-2xl md:max-w-[68%] ${message.sender === "customer" ? "rounded-br-sm bg-[#25D366] font-semibold text-slate-950 shadow-emerald-950/30" : "rounded-bl-sm border border-white/10 bg-white/[0.08] text-slate-100 shadow-slate-950/20"}`}>
                      <p className="whitespace-pre-wrap break-words">{message.messageText}</p>
                      <p className={`mt-2 text-[10px] ${message.sender === "customer" ? "text-slate-800/70" : "text-slate-500"}`}>{formatTime(message.createdAt)}</p>
                    </div>
                  </div>
                ))}
                {sending ? (
                  <div className="flex justify-start">
                    <div className="rounded-2xl rounded-bl-sm border border-white/10 bg-white/[0.08] px-4 py-3 text-sm text-slate-300 shadow-xl">Bot is typing...</div>
                  </div>
                ) : null}
                <div ref={bottomRef} />
              </div>
            )}
          </div>

          <form onSubmit={handleSubmit} className="border-t border-white/10 bg-slate-950/45 p-3">
            <div className="flex flex-col gap-3 sm:flex-row">
              <input value={input} onChange={(event) => setInput(event.target.value)} className="min-w-0 flex-1 rounded-xl border border-white/12 bg-white/[0.06] px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder="Type a customer message... example: Hi, 1, price, location" />
              <button type="submit" disabled={!canSend} className="rounded-xl bg-gradient-to-r from-cyan-500 via-blue-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-blue-950/30 disabled:opacity-60">Send</button>
              <button type="button" onClick={handleReset} disabled={sending} className="rounded-xl border border-white/12 px-5 py-3 text-sm font-black text-slate-100 hover:bg-white/[0.06] disabled:opacity-60">Reset</button>
            </div>
          </form>
        </GlassCard>

        <aside className="space-y-5">
          <GlassCard className="p-5">
            <h3 className="text-lg font-black text-white">Quick Start</h3>
            <div className="mt-4 flex flex-wrap gap-2">
              {quickStartButtons.map((button) => (
                <button key={button} type="button" onClick={() => void sendMessage(button)} disabled={sending} className="rounded-full border border-[#25D366]/40 bg-[#25D366]/12 px-4 py-2 text-xs font-black text-emerald-50 hover:bg-[#25D366]/20 disabled:opacity-50">{button}</button>
              ))}
            </div>
          </GlassCard>

          <GlassCard className="p-5">
            <h3 className="text-lg font-black text-white">Flow Test Buttons</h3>
            <div className="mt-4 space-y-4">
              {activeFlowButtonGroups.map((group) => (
                <div key={group.title}>
                  <p className="mb-2 text-xs font-black uppercase tracking-[0.16em] text-slate-400">{group.title}</p>
                  <div className="flex flex-wrap gap-2">
                    {group.buttons.map((button) => (
                      <button key={`${group.title}-${button}`} type="button" onClick={() => void sendMessage(button)} disabled={sending} className="rounded-full border border-cyan-400/30 bg-cyan-400/10 px-3 py-2 text-xs font-black text-cyan-100 hover:bg-cyan-400/15 disabled:opacity-50">{button}</button>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          </GlassCard>

          <GlassCard className="p-5">
            <h3 className="text-lg font-black text-white">Current Test Guide</h3>
            <ol className="mt-4 space-y-2 text-sm text-slate-300">
              {currentFlowGuide.map((step, index) => (
                <li key={step} className="flex gap-3 rounded-xl border border-white/10 bg-white/[0.04] p-3"><span className="text-cyan-100">{index + 1}.</span>{step}</li>
              ))}
            </ol>
          </GlassCard>

          <GlassCard className="p-5">
            <h3 className="text-lg font-black text-white">Demo Script</h3>
            <div className="mt-4 space-y-4">
              {activeDemoScripts.map((script) => (
                <div key={script.title} className="rounded-2xl border border-white/10 bg-white/[0.04] p-3">
                  <p className="text-sm font-black text-white">{script.title}</p>
                  <div className="mt-3 flex flex-wrap gap-2">
                    {script.lines.map((line, index) => (
                      <button key={`${script.title}-${index}-${line}`} type="button" onClick={() => void sendMessage(line)} disabled={sending} className="rounded-full border border-white/12 bg-white/[0.06] px-3 py-2 text-xs font-bold text-slate-200 hover:bg-white/[0.1] disabled:opacity-50">{line}</button>
                    ))}
                  </div>
                </div>
              ))}
            </div>
          </GlassCard>
        </aside>
      </div>

      <div className="grid gap-4 lg:grid-cols-3">
        <Accordion title="How conversation flow works">
          <div className="grid gap-2">
            {flowSteps.map((step, index) => <p key={step}>{index + 1}. {step}</p>)}
          </div>
        </Accordion>
        <Accordion title="What to test">
          {!rawBusinessType ? <p className="mb-3 text-amber-100">Business Type: Not set. <Link to="/business-setup" className="font-black text-cyan-100 underline">Go to Business Setup</Link></p> : null}
          <div className="grid gap-2">
            {flowHints.map((hint) => <p key={`${hint.trigger}-${hint.text}`}><span className="font-black text-white">{hint.trigger}</span>{" -> "}{hint.text}</p>)}
          </div>
        </Accordion>
        <Accordion title="Saved menu labels">
          <div className="flex flex-wrap gap-2">
            {menuOptions.options.map((option) => <button key={option} type="button" onClick={() => void sendMessage(option)} disabled={sending} className="rounded-full border border-emerald-400/35 bg-white/[0.05] px-3 py-2 text-xs font-black text-emerald-100 hover:bg-emerald-400/15 disabled:opacity-50">{option}</button>)}
          </div>
        </Accordion>
      </div>

      <GlassCard className="border-cyan-400/20 bg-cyan-400/10 p-4">
        <p className="text-sm font-bold leading-6 text-cyan-100">The bot uses Business Profile details for opening hours, location, warranty, delivery, payment, and contact answers.</p>
      </GlassCard>
    </div>
  );
}




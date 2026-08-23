import { FormEvent, useEffect, useState } from "react";
import { getApiErrorMessage } from "../api/axiosClient";
import {
  getWhatsAppMessages,
  getWhatsAppSettings,
  saveWhatsAppSettings,
  sendTestWhatsAppMessage,
  testWhatsAppConnection,
} from "../api/whatsappApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { WhatsAppMessage, WhatsAppSettings as WhatsAppSettingsType } from "../types/whatsapp";

const defaultWebhookUrl = "http://localhost:5191/api/whatsapp/webhook";

interface SettingsFormState {
  phoneNumberId: string;
  whatsAppBusinessAccountId: string;
  accessToken: string;
  verifyToken: string;
  webhookUrl: string;
  isConnected: boolean;
}

const emptySettingsForm: SettingsFormState = {
  phoneNumberId: "",
  whatsAppBusinessAccountId: "",
  accessToken: "",
  verifyToken: "",
  webhookUrl: defaultWebhookUrl,
  isConnected: false,
};

const setupSteps = [
  "Add phone number in Meta WhatsApp Cloud API",
  "Add callback URL",
  "Add verify token",
  "Subscribe to messages webhook",
  "Save Phone Number ID and Access Token here",
  "Send test WhatsApp message",
];

function formatMessageTime(value: string) {
  if (!value) return "";
  return new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeStyle: "short" }).format(new Date(value));
}

export default function WhatsAppSettings() {
  const [settings, setSettings] = useState<WhatsAppSettingsType | null>(null);
  const [messages, setMessages] = useState<WhatsAppMessage[]>([]);
  const [form, setForm] = useState<SettingsFormState>(emptySettingsForm);
  const [testForm, setTestForm] = useState({ toPhoneNumber: "", message: "Hello from WhatsAI Business" });
  const [loading, setLoading] = useState(true);
  const [messagesLoading, setMessagesLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [sending, setSending] = useState(false);
  const [testingConnection, setTestingConnection] = useState(false);
  const [success, setSuccess] = useState("");
  const [error, setError] = useState("");
  const [testResult, setTestResult] = useState("");
  const [showAccessToken, setShowAccessToken] = useState(false);
  const hasSavedSettings = Boolean(settings?.phoneNumberId || settings?.verifyToken);
  const activeWebhookUrl = form.webhookUrl.trim() || defaultWebhookUrl;

  async function loadMessages() {
    setMessagesLoading(true);
    try {
      setMessages(await getWhatsAppMessages());
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to load recent WhatsApp messages."));
    } finally {
      setMessagesLoading(false);
    }
  }

  useEffect(() => {
    async function loadSettings() {
      try {
        const data = await getWhatsAppSettings();
        setSettings(data);
        setForm({
          phoneNumberId: data.phoneNumberId ?? "",
          whatsAppBusinessAccountId: data.whatsAppBusinessAccountId ?? "",
          accessToken: "",
          verifyToken: data.verifyToken ?? "",
          webhookUrl: data.webhookUrl ?? defaultWebhookUrl,
          isConnected: Boolean(data.isConnected),
        });
      } catch (err) {
        const message = getApiErrorMessage(err, "");
        if (message && !message.includes("not been saved")) setError(message);
      } finally {
        setLoading(false);
      }
    }

    loadSettings();
    loadMessages();
  }, []);

  const updateForm = <Field extends keyof SettingsFormState>(field: Field, value: SettingsFormState[Field]) => {
    setForm((current) => ({ ...current, [field]: value }));
  };

  const handleCopyWebhook = async () => {
    setError("");
    setSuccess("");
    try {
      await navigator.clipboard.writeText(activeWebhookUrl);
      setSuccess("Webhook URL copied.");
    } catch {
      setError("Unable to copy webhook URL. Please copy it manually.");
    }
  };

  const handleTestConnection = async () => {
    setError("");
    setSuccess("");
    setTestResult("");
    setTestingConnection(true);

    try {
      const result = await testWhatsAppConnection();
      const message = result.message || result.responseBody || "Connection test completed.";
      if (result.success === false) {
        setError(message);
      } else {
        setSuccess(message);
      }
    } catch (err) {
      setError(getApiErrorMessage(err, "Test connection endpoint is not available or the connection failed."));
    } finally {
      setTestingConnection(false);
    }
  };

  const handleSave = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");
    setTestResult("");
    setSaving(true);

    try {
      const saved = await saveWhatsAppSettings({
        phoneNumberId: form.phoneNumberId.trim(),
        whatsAppBusinessAccountId: form.whatsAppBusinessAccountId.trim(),
        accessToken: form.accessToken.trim(),
        verifyToken: form.verifyToken.trim(),
        webhookUrl: activeWebhookUrl,
        isConnected: form.isConnected,
      });
      setSettings(saved);
      setForm((current) => ({ ...current, accessToken: "", isConnected: Boolean(saved.isConnected) }));
      setSuccess("Saved successfully ✅");
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to save WhatsApp settings."));
    } finally {
      setSaving(false);
    }
  };

  const handleSendTest = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");
    setTestResult("");
    setSending(true);

    try {
      const result = await sendTestWhatsAppMessage({ toPhoneNumber: testForm.toPhoneNumber.trim(), message: testForm.message.trim() });
      setTestResult(result.success ? `Test message sent ✅ Status ${result.statusCode}.` : `Test message failed. Status ${result.statusCode}. ${result.responseBody}`);
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to send test WhatsApp message."));
    } finally {
      setSending(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading WhatsApp settings" />;

  const inputClass = "mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4";

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label="WhatsApp Business Cloud API" tone={form.isConnected ? "success" : "warning"} />
          <h2 className="mt-4 text-3xl font-black text-white">WhatsApp Settings</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">Save the Cloud API credentials your AI assistant needs to send and receive real WhatsApp Business messages.</p>
        </div>
        <div className="flex flex-col gap-3 sm:flex-row">
          <button type="button" onClick={handleCopyWebhook} className="rounded-xl border border-white/12 px-4 py-3 text-sm font-black text-slate-100 hover:bg-white/[0.06]">Copy Webhook URL</button>
          <button type="button" onClick={handleTestConnection} disabled={testingConnection} className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15 disabled:opacity-60">{testingConnection ? "Testing..." : "Test Connection"}</button>
        </div>
      </div>

      <AlertMessage type="success" message={success} />
      <AlertMessage type="error" message={error} />
      <AlertMessage type="info" message={testResult} />

      <GlassCard className="border-amber-400/20 bg-amber-400/10 p-5">
        <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h3 className="text-lg font-black text-amber-100">Readiness warning</h3>
            <p className="mt-1 text-sm leading-6 text-amber-100/80">Connect WhatsApp only after Business Setup, Menu Options, and AI Test Chat are ready.</p>
          </div>
          <StatusBadge label="Recommended" tone="warning" />
        </div>
      </GlassCard>

      <div className="grid gap-4 lg:grid-cols-3">
        <GlassCard className="p-5 lg:col-span-2">
          <div className="flex flex-col gap-5 md:flex-row md:items-center md:justify-between">
            <div>
              <p className="text-sm font-bold uppercase tracking-wide text-slate-400">Connection status</p>
              <h3 className="mt-2 text-3xl font-black text-white">{form.isConnected ? "Connected" : "Not Connected"}</h3>
              <p className="mt-2 text-sm text-slate-400">Use the toggle below to mark this tenant as connected after Meta setup is complete.</p>
            </div>
            <button
              type="button"
              role="switch"
              aria-checked={form.isConnected}
              onClick={() => updateForm("isConnected", !form.isConnected)}
              className="flex min-w-48 items-center justify-between gap-4 rounded-2xl border border-white/10 bg-white/[0.05] p-4 text-left"
            >
              <span className="text-sm font-black text-white">Is Connected</span>
              <span className={`relative flex h-7 w-14 shrink-0 items-center rounded-full border p-1 transition ${form.isConnected ? "border-[#25D366]/60 bg-[#25D366]/25" : "border-white/15 bg-slate-950/60"}`}>
                <span className={`h-5 w-5 rounded-full shadow-lg transition ${form.isConnected ? "translate-x-7 bg-[#25D366]" : "translate-x-0 bg-slate-400"}`} />
              </span>
            </button>
          </div>
          <div className="mt-6 grid gap-3 text-sm text-slate-300 md:grid-cols-2">
            <div className="rounded-xl border border-white/10 bg-white/[0.04] p-4"><p className="font-bold text-slate-400">Phone Number ID</p><p className="mt-2 break-all text-white">{settings?.phoneNumberId || form.phoneNumberId || "Not saved"}</p></div>
            <div className="rounded-xl border border-white/10 bg-white/[0.04] p-4"><p className="font-bold text-slate-400">Webhook URL</p><p className="mt-2 break-all text-white">{activeWebhookUrl}</p></div>
          </div>
        </GlassCard>

        <GlassCard className="p-5">
          <h3 className="text-lg font-black text-white">Security note</h3>
          <p className="mt-3 text-sm leading-6 text-slate-400">Keep your WhatsApp access token private. Do not share it publicly.</p>
        </GlassCard>
      </div>

      <div className="grid gap-6 xl:grid-cols-[1.15fr_0.85fr]">
        <form onSubmit={handleSave}>
          <GlassCard className="p-5 md:p-6">
            <div className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h3 className="text-xl font-black text-white">Cloud API settings</h3>
                <p className="mt-1 text-sm text-slate-400">Use values from Meta for Developers, WhatsApp Cloud API.</p>
              </div>
              <StatusBadge label={form.isConnected ? "Connected" : "Draft setup"} tone={form.isConnected ? "success" : "muted"} />
            </div>
            <div className="grid gap-5 md:grid-cols-2">
              <label className="block"><span className="text-sm font-bold text-slate-200">Phone Number ID</span><input value={form.phoneNumberId} onChange={(event) => updateForm("phoneNumberId", event.target.value)} className={inputClass} placeholder="123456789012345" required /></label>
              <label className="block"><span className="text-sm font-bold text-slate-200">WhatsApp Business Account ID</span><input value={form.whatsAppBusinessAccountId} onChange={(event) => updateForm("whatsAppBusinessAccountId", event.target.value)} className={inputClass} placeholder="Business Account ID" /></label>
              <label className="block"><span className="text-sm font-bold text-slate-200">Access Token</span><div className="mt-2 flex gap-2"><input type={showAccessToken ? "text" : "password"} value={form.accessToken} onChange={(event) => updateForm("accessToken", event.target.value)} className="min-w-0 flex-1 rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder={hasSavedSettings ? "Leave blank to keep saved token" : "Paste Meta access token"} required={!hasSavedSettings} autoComplete="off" /><button type="button" onClick={() => setShowAccessToken((current) => !current)} className="rounded-xl border border-white/12 px-4 py-3 text-sm font-black text-slate-100 hover:bg-white/[0.06]">{showAccessToken ? "Hide" : "Show"}</button></div><span className="mt-2 block text-xs text-slate-500">Never display the full token in a demo unless needed.</span></label>
              <label className="block"><span className="text-sm font-bold text-slate-200">Verify Token</span><input value={form.verifyToken} onChange={(event) => updateForm("verifyToken", event.target.value)} className={inputClass} placeholder="Create a private verify token" required /></label>
              <div className="md:col-span-2 mt-2 rounded-2xl border border-blue-400/20 bg-blue-400/10 p-4"><h4 className="font-black text-blue-100">2. Webhook Setup</h4><p className="mt-1 text-sm text-blue-100/75">Copy this callback URL into Meta and use the same verify token.</p></div>
              <label className="block md:col-span-2"><span className="text-sm font-bold text-slate-200">Webhook URL</span><div className="mt-2 flex flex-col gap-3 sm:flex-row"><input value={form.webhookUrl} onChange={(event) => updateForm("webhookUrl", event.target.value)} className="w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder={defaultWebhookUrl} /><button type="button" onClick={handleCopyWebhook} className="rounded-xl border border-white/12 px-4 py-3 text-sm font-black text-slate-100 hover:bg-white/[0.06]">Copy</button></div></label>
            </div>
            <div className="mt-6 flex flex-col gap-3 sm:flex-row">
              <button type="submit" disabled={saving} className="rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">{saving ? "Saving Settings..." : "Save Settings"}</button>
              <button type="button" onClick={handleTestConnection} disabled={testingConnection} className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-5 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15 disabled:opacity-60">{testingConnection ? "Testing..." : "Test Connection"}</button>
            </div>
          </GlassCard>
        </form>

        <GlassCard className="p-5 md:p-6">
          <h3 className="text-xl font-black text-white">Setup checklist</h3>
          <div className="mt-5 space-y-3">
            {setupSteps.map((step, index) => (
              <div key={step} className="flex gap-3 rounded-xl border border-white/10 bg-white/[0.04] p-3">
                <span className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-[#25D366] text-xs font-black text-slate-950">{index + 1}</span>
                <p className="text-sm font-semibold leading-6 text-slate-200">{step}</p>
              </div>
            ))}
          </div>
        </GlassCard>
      </div>

      <div className="grid gap-6 xl:grid-cols-[0.8fr_1.2fr]">
        <form onSubmit={handleSendTest}>
          <GlassCard className="p-5">
            <h3 className="text-xl font-black text-white">Send test WhatsApp message</h3>
            <p className="mt-1 text-sm text-slate-400">Use this after credentials are saved and Meta webhook setup is complete.</p>
            <div className="mt-5 grid gap-5">
              <label className="block"><span className="text-sm font-bold text-slate-200">To Phone Number</span><input value={testForm.toPhoneNumber} onChange={(event) => setTestForm((current) => ({ ...current, toPhoneNumber: event.target.value }))} className={inputClass} placeholder="9477XXXXXXX" required /></label>
              <label className="block"><span className="text-sm font-bold text-slate-200">Message</span><input value={testForm.message} onChange={(event) => setTestForm((current) => ({ ...current, message: event.target.value }))} className={inputClass} placeholder="Hello from test" required /></label>
            </div>
            <button type="submit" disabled={sending} className="mt-5 rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-5 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15 disabled:opacity-70">{sending ? "Sending..." : "Send Test Message"}</button>
          </GlassCard>
        </form>

        <GlassCard className="overflow-hidden">
          <div className="flex flex-col gap-3 border-b border-white/10 px-5 py-4 sm:flex-row sm:items-center sm:justify-between">
            <div><h3 className="text-xl font-black text-white">Recent WhatsApp Messages</h3><p className="mt-1 text-sm text-slate-400">Webhook conversation activity.</p></div>
            <button type="button" onClick={loadMessages} className="rounded-xl border border-white/12 px-4 py-2 text-sm font-bold text-slate-200 hover:bg-white/[0.06]">Refresh</button>
          </div>
          {messagesLoading ? <LoadingSpinner label="Loading messages" /> : messages.length === 0 ? (
            <div className="m-5 rounded-xl border border-dashed border-white/15 p-6 text-center text-sm text-slate-400">No WhatsApp messages received yet.</div>
          ) : (
            <div className="overflow-x-auto glass-scrollbar">
              <table className="min-w-full divide-y divide-white/10 text-sm">
                <thead><tr className="text-left text-xs font-black uppercase tracking-wide text-slate-400"><th className="px-4 py-3">Customer</th><th className="px-4 py-3">Direction</th><th className="px-4 py-3">Message</th><th className="px-4 py-3">Time</th></tr></thead>
                <tbody className="divide-y divide-white/10">
                  {messages.map((message, index) => (
                    <tr key={`${message.createdAt}-${index}`} className="align-top hover:bg-white/[0.03]">
                      <td className="px-4 py-3 text-slate-300"><div className="font-black text-white">{message.profileName || message.customerPhoneNumber}</div><div className="text-xs text-slate-500">{message.customerPhoneNumber}</div></td>
                      <td className="px-4 py-3"><StatusBadge label={message.direction} tone={message.direction === "Incoming" ? "info" : "success"} /></td>
                      <td className="max-w-xl px-4 py-3 text-slate-300"><div className="font-bold text-slate-500">{message.senderType}</div><div className="whitespace-pre-wrap break-words">{message.messageText}</div></td>
                      <td className="whitespace-nowrap px-4 py-3 text-slate-500">{formatMessageTime(message.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </GlassCard>
      </div>
    </div>
  );
}



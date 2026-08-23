import { useEffect, useMemo, useState } from "react";
import { getApiErrorMessage } from "../api/axiosClient";
import { getWhatsAppMessages } from "../api/whatsappMessagesApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { WhatsAppMessageLog } from "../types/whatsappMessages";

interface NormalizedMessage {
  id: string;
  customerPhone: string;
  direction: "Incoming" | "Outgoing";
  senderType: string;
  messageText: string;
  status: "Received" | "Sent" | "Failed/Pending";
  metaMessageId: string;
  createdAt: string;
}

interface MessageGroup {
  phone: string;
  messages: NormalizedMessage[];
}

function normalizeDirection(value: unknown): "Incoming" | "Outgoing" {
  const text = String(value ?? "").toLowerCase();
  return text.includes("out") || text === "sent" ? "Outgoing" : "Incoming";
}

function computedStatus(message: WhatsAppMessageLog, direction: "Incoming" | "Outgoing") {
  if (direction === "Incoming") return "Received";
  return message.metaMessageId?.trim() ? "Sent" : "Failed/Pending";
}

function normalizeMessage(message: WhatsAppMessageLog, index: number): NormalizedMessage {
  const direction = normalizeDirection(message.direction);
  const customerPhone = message.customerPhone ?? message.phoneNumber ?? (direction === "Incoming" ? message.from : message.to) ?? "Unknown";
  const messageText = message.messageText ?? message.text ?? message.message ?? "";
  const status = computedStatus(message, direction);

  return {
    id: String(message.id ?? message.metaMessageId ?? `${index}-${message.createdAt ?? Date.now()}`),
    customerPhone,
    direction,
    senderType: message.senderType ?? (direction === "Incoming" ? "Customer" : "AI"),
    messageText,
    status,
    metaMessageId: message.metaMessageId ?? "",
    createdAt: message.createdAt ?? message.timestamp ?? "",
  };
}

function formatTime(value: string) {
  if (!value) return "-";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return date.toLocaleString();
}

function statusTone(status: NormalizedMessage["status"]) {
  if (status === "Received") return "info";
  if (status === "Sent") return "success";
  return "warning";
}

function groupMessages(messages: NormalizedMessage[]): MessageGroup[] {
  const groups = messages.reduce<Record<string, NormalizedMessage[]>>((acc, message) => {
    acc[message.customerPhone] = [...(acc[message.customerPhone] ?? []), message];
    return acc;
  }, {});

  return Object.entries(groups).map(([phone, group]) => ({ phone, messages: group }));
}

export default function WhatsAppMessagesPage() {
  const [messages, setMessages] = useState<NormalizedMessage[]>([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [directionFilter, setDirectionFilter] = useState<"All" | "Incoming" | "Outgoing">("All");

  const loadMessages = async (isRefresh = false) => {
    setError("");
    if (isRefresh) setRefreshing(true);
    else setLoading(true);

    try {
      const data = await getWhatsAppMessages();
      setMessages(data.map(normalizeMessage).sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()));
    } catch (err) {
      setError(getApiErrorMessage(err, "Could not load WhatsApp messages."));
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  };

  useEffect(() => {
    void loadMessages();
  }, []);

  const filteredMessages = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();
    return messages.filter((message) => {
      const matchesDirection = directionFilter === "All" || message.direction === directionFilter;
      const matchesSearch = !normalizedSearch || message.customerPhone.toLowerCase().includes(normalizedSearch);
      return matchesDirection && matchesSearch;
    });
  }, [directionFilter, messages, search]);

  const totals = useMemo(() => {
    const incoming = messages.filter((message) => message.direction === "Incoming").length;
    const outgoing = messages.filter((message) => message.direction === "Outgoing").length;
    const failed = messages.filter((message) => message.status === "Failed/Pending").length;
    return { incoming, outgoing, failed };
  }, [messages]);

  const groupedMessages = useMemo(() => groupMessages(filteredMessages), [filteredMessages]);

  if (loading) return <LoadingSpinner label="Loading WhatsApp messages" />;

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label="Live WhatsApp logs" tone="success" />
          <h2 className="mt-4 text-3xl font-black text-white">Message Logs</h2>
          <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">
            Review incoming webhook messages and outgoing AI/staff replies from WhatsApp Cloud API, grouped by customer phone.
          </p>
        </div>
        <button
          type="button"
          onClick={() => void loadMessages(true)}
          disabled={refreshing}
          className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15 disabled:opacity-60"
        >
          {refreshing ? "Refreshing..." : "Refresh"}
        </button>
      </div>

      <AlertMessage type="error" message={error} />

      <div className="grid gap-4 sm:grid-cols-3">
        <GlassCard className="p-5"><p className="text-sm font-bold text-slate-400">Incoming</p><p className="mt-2 text-3xl font-black text-white">{totals.incoming}</p></GlassCard>
        <GlassCard className="p-5"><p className="text-sm font-bold text-slate-400">Outgoing</p><p className="mt-2 text-3xl font-black text-white">{totals.outgoing}</p></GlassCard>
        <GlassCard className="p-5"><p className="text-sm font-bold text-slate-400">Failed/Pending</p><p className="mt-2 text-3xl font-black text-white">{totals.failed}</p></GlassCard>
      </div>

      <GlassCard className="p-4">
        <div className="grid gap-3 md:grid-cols-[1fr_auto] md:items-center">
          <input value={search} onChange={(event) => setSearch(event.target.value)} className="rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder="Search by customer phone..." />
          <div className="flex flex-wrap gap-2">
            {["All", "Incoming", "Outgoing"].map((filter) => (
              <button key={filter} type="button" onClick={() => setDirectionFilter(filter as "All" | "Incoming" | "Outgoing")} className={`rounded-xl border px-4 py-3 text-sm font-black ${directionFilter === filter ? "border-cyan-400/30 bg-cyan-400/10 text-cyan-100" : "border-white/12 text-slate-300 hover:bg-white/[0.06]"}`}>{filter}</button>
            ))}
          </div>
        </div>
      </GlassCard>

      {messages.length === 0 ? (
        <GlassCard className="p-8 text-center"><h3 className="text-lg font-black text-white">No WhatsApp messages yet.</h3><p className="mt-2 text-sm text-slate-400">Send a live WhatsApp message to start testing.</p></GlassCard>
      ) : (
        filteredMessages.length === 0 ? (
        <GlassCard className="p-8 text-center text-slate-400">No messages match the current search or filter.</GlassCard>
      ) : (
        <GlassCard className="overflow-hidden">
          <div className="hidden overflow-x-auto lg:block">
            <table className="min-w-full divide-y divide-white/10 text-left text-sm">
              <thead className="bg-white/[0.04] text-xs uppercase tracking-[0.14em] text-slate-400">
                <tr>
                  <th className="px-5 py-4">Customer phone</th>
                  <th className="px-5 py-4">Direction</th>
                  <th className="px-5 py-4">Sender type</th>
                  <th className="px-5 py-4">Message text</th>
                  <th className="px-5 py-4">Status</th>
                  <th className="px-5 py-4">Meta Message ID</th>
                  <th className="px-5 py-4">Created time</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-white/10">
                {groupedMessages.map((group) => (
                  <>
                    <tr key={`${group.phone}-header`} className="bg-emerald-400/5">
                      <td colSpan={7} className="px-5 py-3 text-xs font-black uppercase tracking-[0.14em] text-emerald-100">
                        {group.phone} · {group.messages.length} message{group.messages.length === 1 ? "" : "s"}
                      </td>
                    </tr>
                    {group.messages.map((message) => (
                      <tr key={message.id} className="align-top text-slate-300">
                        <td className="px-5 py-4 font-bold text-white">{message.customerPhone}</td>
                        <td className="px-5 py-4"><StatusBadge label={message.direction} tone={message.direction === "Incoming" ? "info" : "muted"} /></td>
                        <td className="px-5 py-4">{message.senderType}</td>
                        <td className="max-w-md px-5 py-4 leading-6">{message.messageText || "-"}</td>
                        <td className="px-5 py-4"><StatusBadge label={message.status} tone={statusTone(message.status)} /></td>
                        <td className="max-w-xs break-all px-5 py-4 text-xs">{message.metaMessageId || "-"}</td>
                        <td className="px-5 py-4 whitespace-nowrap">{formatTime(message.createdAt)}</td>
                      </tr>
                    ))}
                  </>
                ))}
              </tbody>
            </table>
          </div>

          <div className="grid gap-4 p-4 lg:hidden">
            {groupedMessages.map((group) => (
              <div key={group.phone} className="rounded-2xl border border-white/10 bg-white/[0.03] p-3">
                <p className="px-1 pb-3 text-xs font-black uppercase tracking-[0.14em] text-emerald-100">{group.phone} · {group.messages.length} message{group.messages.length === 1 ? "" : "s"}</p>
                <div className="grid gap-3">
                  {group.messages.map((message) => (
                    <div key={message.id} className="rounded-2xl border border-white/10 bg-slate-950/30 p-4">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <p className="font-black text-white">{message.customerPhone}</p>
                        <StatusBadge label={message.status} tone={statusTone(message.status)} />
                      </div>
                      <div className="mt-3 flex flex-wrap gap-2"><StatusBadge label={message.direction} tone={message.direction === "Incoming" ? "info" : "muted"} /><StatusBadge label={message.senderType} tone="muted" /></div>
                      <p className="mt-4 text-sm leading-6 text-slate-300">{message.messageText || "-"}</p>
                      <p className="mt-4 break-all text-xs text-slate-500">Meta ID: {message.metaMessageId || "-"}</p>
                      <p className="mt-2 text-xs text-slate-500">{formatTime(message.createdAt)}</p>
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </GlassCard>
      ))}
    </div>
  );
}


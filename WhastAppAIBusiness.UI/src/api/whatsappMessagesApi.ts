import axiosClient from "./axiosClient";
import type { WhatsAppMessageLog } from "../types/whatsappMessages";

function extractMessages(data: unknown): WhatsAppMessageLog[] {
  if (Array.isArray(data)) return data as WhatsAppMessageLog[];
  if (data && typeof data === "object") {
    const record = data as Record<string, unknown>;
    const list = record.messages ?? record.items ?? record.data ?? record.logs;
    if (Array.isArray(list)) return list as WhatsAppMessageLog[];
  }
  return [];
}

export async function getWhatsAppMessages() {
  const response = await axiosClient.get<unknown>("/api/whatsapp/messages");
  return extractMessages(response.data);
}

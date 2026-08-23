import axiosClient from "./axiosClient";
import type { DashboardSetupStatus, SetupStatusKey } from "../types/dashboard";

const defaultItems: Record<SetupStatusKey, boolean> = {
  businessSetup: false,
  businessProfile: false,
  aiTraining: false,
  menuOptions: false,
  actionHandoff: false,
  aiTestChat: false,
  whatsAppSettings: false,
  liveWhatsAppTest: false,
};

const aliases: Record<SetupStatusKey, string[]> = {
  businessSetup: ["businessSetup", "businessSetupCompleted", "isBusinessSetupCompleted", "business", "businessCompleted"],
  businessProfile: ["businessProfile", "businessProfileCompleted", "isBusinessProfileCompleted", "profile", "profileCompleted"],
  aiTraining: ["aiTraining", "aiTrainingCompleted", "training", "trainingCompleted", "knowledge", "knowledgeCompleted"],
  menuOptions: ["menuOptions", "menuOptionsCompleted", "menu", "menuCompleted"],
  actionHandoff: ["actionHandoff", "actionHandoffCompleted", "handoff", "handoffCompleted"],
  aiTestChat: ["aiTestChat", "aiTestChatCompleted", "testChat", "testChatCompleted", "chatTested"],
  whatsAppSettings: ["whatsAppSettings", "whatsappSettings", "whatsAppConnected", "whatsappConnected", "whatsAppConnection"],
  liveWhatsAppTest: ["liveWhatsAppTest", "liveWhatsappTest", "whatsAppLiveTest", "whatsappLiveTest", "liveTest"],
};

function normalizeKey(value: string) {
  return value.toLowerCase().replace(/[^a-z0-9]/g, "");
}

function readCompleted(value: unknown): boolean | undefined {
  if (typeof value === "boolean") return value;
  if (typeof value === "string") {
    const normalized = value.trim().toLowerCase();
    if (["completed", "complete", "ready", "connected", "true", "done", "success"].includes(normalized)) return true;
    if (["pending", "false", "incomplete", "missing", "disconnected"].includes(normalized)) return false;
  }
  if (value && typeof value === "object") {
    const record = value as Record<string, unknown>;
    return readCompleted(record.completed ?? record.isCompleted ?? record.done ?? record.ready ?? record.connected ?? record.status);
  }
  return undefined;
}

function fromArray(data: Record<string, unknown>, key: SetupStatusKey) {
  const lists = [data.items, data.steps, data.checklist, data.statuses].filter(Array.isArray) as Array<Array<Record<string, unknown>>>;
  const normalizedAliases = aliases[key].map(normalizeKey);

  for (const list of lists) {
    const match = list.find((item) => {
      const name = String(item.key ?? item.name ?? item.title ?? item.label ?? "");
      return normalizedAliases.includes(normalizeKey(name));
    });
    const completed = readCompleted(match);
    if (completed !== undefined) return completed;
  }

  return undefined;
}

function fromObject(data: Record<string, unknown>, key: SetupStatusKey) {
  const entries = Object.entries(data).map(([entryKey, value]) => [normalizeKey(entryKey), value] as const);
  const normalizedAliases = aliases[key].map(normalizeKey);

  for (const alias of normalizedAliases) {
    const direct = entries.find(([entryKey]) => entryKey === alias || entryKey === `${alias}completed` || entryKey === `is${alias}completed`);
    const completed = direct ? readCompleted(direct[1]) : undefined;
    if (completed !== undefined) return completed;
  }

  return undefined;
}

export function normalizeSetupStatus(data: unknown, fallback: Record<SetupStatusKey, boolean> = defaultItems): DashboardSetupStatus {
  const source = data && typeof data === "object" ? (data as Record<string, unknown>) : {};
  const items = { ...fallback };

  (Object.keys(items) as SetupStatusKey[]).forEach((key) => {
    const completed = fromObject(source, key) ?? fromArray(source, key);
    if (completed !== undefined) items[key] = completed;
  });

  const explicitCompleted = Number(source.completedCount ?? source.completedSteps ?? source.completed);
  const totalCount = Number(source.totalCount ?? source.totalSteps ?? 8) || 8;
  const completedCount = Number.isFinite(explicitCompleted) ? explicitCompleted : Object.values(items).filter(Boolean).length;

  return { items, completedCount, totalCount };
}

export async function getDashboardSetupStatus(fallback?: Record<SetupStatusKey, boolean>) {
  const response = await axiosClient.get<unknown>("/api/dashboard/setup-status");
  return normalizeSetupStatus(response.data, fallback);
}


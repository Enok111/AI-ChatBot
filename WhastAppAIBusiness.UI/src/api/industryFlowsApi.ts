import axiosClient from "./axiosClient";
import type { FlowCustomizationPayload, IndustryFlowDefinition, TenantFlowCustomization } from "../types/industryFlows";

const fallbackFlows: IndustryFlowDefinition[] = [
  { businessType: "Custom", menuOption: "1", title: "Services", whatBotAsks: "What service or requirement do you need?", customerReply: "Requirement details", finalSummary: "The bot summarizes the requested service and next step." },
  { businessType: "Custom", menuOption: "2", title: "Prices", whatBotAsks: "Which product or service price do you want?", customerReply: "Price request", finalSummary: "The bot summarizes the price request and offers staff confirmation." },
  { businessType: "Custom", menuOption: "3", title: "Opening Hours", whatBotAsks: "Do you mean today, weekend, or another day?", customerReply: "Timing question", finalSummary: "The bot answers timing based on saved business details." },
  { businessType: "Custom", menuOption: "4", title: "Location", whatBotAsks: "Do you need directions or service area details?", customerReply: "Directions or area", finalSummary: "The bot shares location or area guidance." },
  { businessType: "Custom", menuOption: "5", title: "Contact Staff", whatBotAsks: "What issue do you need help with and what is your contact number?", customerReply: "Issue + contact number", finalSummary: "The bot summarizes and prepares staff handoff." },
];

function asRecord(value: unknown) {
  return value && typeof value === "object" ? (value as Record<string, unknown>) : {};
}

function readString(record: Record<string, unknown>, ...keys: string[]) {
  for (const key of keys) {
    const value = record[key];
    if (value !== undefined && value !== null) return String(value);
  }
  return "";
}

function normalizeFlow(value: unknown): IndustryFlowDefinition {
  const record = asRecord(value);
  return {
    businessType: readString(record, "businessType", "BusinessType") || "Custom",
    menuOption: readString(record, "menuOption", "MenuOption", "optionNumber", "OptionNumber") || "1",
    title: readString(record, "title", "Title", "optionTitle", "OptionTitle") || "Services",
    whatBotAsks: readString(record, "whatBotAsks", "WhatBotAsks", "botQuestion", "BotQuestion", "firstFollowUpQuestion", "FirstFollowUpQuestion") || "Bot asks a follow-up question.",
    customerReply: readString(record, "customerReply", "CustomerReply", "expectedCustomerReply", "ExpectedCustomerReply") || "Customer gives details.",
    finalSummary: readString(record, "finalSummary", "FinalSummary", "finalSummaryMessage", "FinalSummaryMessage") || "Bot summarizes the request.",
  };
}

function normalizeCustomization(value: unknown): TenantFlowCustomization {
  const record = asRecord(value);
  return {
    businessType: readString(record, "businessType", "BusinessType") || "Custom",
    menuOption: readString(record, "menuOption", "MenuOption", "optionNumber", "OptionNumber") || "1",
    firstFollowUpQuestion: readString(record, "firstFollowUpQuestion", "FirstFollowUpQuestion") || "",
    finalSummaryMessage: readString(record, "finalSummaryMessage", "FinalSummaryMessage") || "",
    staffHandoffText: readString(record, "staffHandoffText", "StaffHandoffText") || "",
  };
}

function extractList(data: unknown) {
  if (Array.isArray(data)) return data;
  const record = asRecord(data);
  const list = record.flows ?? record.items ?? record.data ?? record.customizations;
  return Array.isArray(list) ? list : [];
}

export async function getIndustryFlows() {
  const response = await axiosClient.get<unknown>("/api/industry-flows");
  const flows = extractList(response.data).map(normalizeFlow);
  return flows.length ? flows : fallbackFlows;
}

export async function getTenantFlowCustomizations() {
  const response = await axiosClient.get<unknown>("/api/tenant-flow-customizations");
  return extractList(response.data).map(normalizeCustomization);
}

export async function saveTenantFlowCustomizations(customizations: TenantFlowCustomization[]) {
  const payload: FlowCustomizationPayload = { customizations };
  const response = await axiosClient.put<unknown>("/api/tenant-flow-customizations", payload);
  const list = extractList(response.data);
  return list.length ? list.map(normalizeCustomization) : customizations;
}

export async function resetTenantFlowCustomizations() {
  const response = await axiosClient.post<unknown>("/api/tenant-flow-customizations/reset-default");
  return extractList(response.data).map(normalizeCustomization);
}

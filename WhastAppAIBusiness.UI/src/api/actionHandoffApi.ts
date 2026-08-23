import axiosClient from "./axiosClient";
import type { ActionHandoffDto } from "../types/business";

export const defaultActionHandoff: ActionHandoffDto = {
  isEnabled: false,
  actionType: "Custom",
  label: "Contact Staff",
  serviceName: "Customer Support Handoff",
  actionUrl: "",
  triggerKeywords: "help,contact,support,staff",
};

export async function getActionHandoff() {
  const response = await axiosClient.get<Partial<ActionHandoffDto>>("/api/action-handoff");
  return { ...defaultActionHandoff, ...response.data };
}

export async function saveActionHandoff(payload: ActionHandoffDto) {
  const response = await axiosClient.put<ActionHandoffDto>("/api/action-handoff", payload);
  return response.data;
}

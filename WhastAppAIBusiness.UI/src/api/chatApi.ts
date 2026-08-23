import axiosClient from "./axiosClient";
import type { AiMenuOptionsDto, AskChatRequest, ChatMessage, TestChatResponse } from "../types/chat";

export async function askTestChat(payload: AskChatRequest) {
  const res = await axiosClient.post<TestChatResponse>("/api/test-chat/ask", payload);
  return res.data;
}

export const askChat = askTestChat;

export async function getChatHistory() {
  const response = await axiosClient.get<ChatMessage[]>("/api/test-chat/history");
  return response.data;
}

export async function getAiMenuOptions() {
  const response = await axiosClient.get<AiMenuOptionsDto>("/api/tenant/ai-menu-options");
  return response.data;
}

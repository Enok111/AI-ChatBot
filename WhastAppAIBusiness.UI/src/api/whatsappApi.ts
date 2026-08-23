import axiosClient from "./axiosClient";
import type {
  SaveWhatsAppSettingsRequest,
  SendTestWhatsAppMessageRequest,
  WhatsAppConnectionTestResult,
  WhatsAppMessage,
  WhatsAppSendResult,
  WhatsAppSettings,
} from "../types/whatsapp";

export async function getWhatsAppSettings() {
  const response = await axiosClient.get<WhatsAppSettings>("/api/whatsapp-settings");
  return response.data;
}

export async function saveWhatsAppSettings(payload: SaveWhatsAppSettingsRequest) {
  const response = await axiosClient.post<WhatsAppSettings>("/api/whatsapp-settings", payload);
  return response.data;
}

export async function testWhatsAppConnection() {
  const response = await axiosClient.post<WhatsAppConnectionTestResult>("/api/whatsapp-settings/test-connection");
  return response.data;
}

export async function sendTestWhatsAppMessage(payload: SendTestWhatsAppMessageRequest) {
  const response = await axiosClient.post<WhatsAppSendResult>(
    "/api/whatsapp-settings/send-test-message",
    payload,
  );
  return response.data;
}

export async function getWhatsAppMessages() {
  const response = await axiosClient.get<WhatsAppMessage[]>("/api/whatsapp-settings/messages");
  return response.data;
}

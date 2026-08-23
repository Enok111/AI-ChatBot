export interface WhatsAppSettings {
  phoneNumberId: string;
  whatsAppBusinessAccountId?: string | null;
  accessToken?: string;
  verifyToken: string;
  webhookUrl?: string | null;
  isConnected: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export interface SaveWhatsAppSettingsRequest {
  phoneNumberId: string;
  whatsAppBusinessAccountId?: string;
  accessToken: string;
  verifyToken: string;
  webhookUrl?: string;
  isConnected: boolean;
}

export interface SendTestWhatsAppMessageRequest {
  toPhoneNumber: string;
  message: string;
}

export interface WhatsAppSendResult {
  success: boolean;
  statusCode: number;
  responseBody: string;
}

export interface WhatsAppConnectionTestResult {
  success?: boolean;
  message?: string;
  statusCode?: number;
  responseBody?: string;
}

export interface WhatsAppMessage {
  customerPhoneNumber: string;
  profileName?: string | null;
  direction: string;
  senderType: string;
  messageText: string;
  createdAt: string;
}

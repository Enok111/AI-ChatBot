export interface ChatMessage {
  id?: string | number;
  message?: string;
  question?: string;
  response?: string;
  aiReply?: string;
  reply?: string;
  answer?: string;
  sender?: "customer" | "ai";
  createdAt?: string;
}

export interface AskChatRequest {
  message: string;
}

export interface TestChatResponse {
  response: string;
  createdAt: string;
}

export interface AiMenuOptionsDto {
  businessName?: string;
  businessType?: string;
  options: string[];
  badge?: string;
}

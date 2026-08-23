export interface WhatsAppMessageLog {
  id?: string | number;
  customerPhone?: string;
  phoneNumber?: string;
  from?: string;
  to?: string;
  direction?: string;
  senderType?: string;
  messageText?: string;
  text?: string;
  message?: string;
  status?: string;
  metaMessageId?: string;
  createdAt?: string;
  timestamp?: string;
}

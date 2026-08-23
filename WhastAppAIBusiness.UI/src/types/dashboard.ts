export type SetupStatusKey =
  | "businessSetup"
  | "businessProfile"
  | "aiTraining"
  | "menuOptions"
  | "actionHandoff"
  | "aiTestChat"
  | "whatsAppSettings"
  | "liveWhatsAppTest";

export interface DashboardSetupStatus {
  items: Record<SetupStatusKey, boolean>;
  completedCount: number;
  totalCount: number;
}

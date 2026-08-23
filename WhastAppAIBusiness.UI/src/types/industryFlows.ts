export type IndustryType = "Retail" | "Salon" | "Restaurant" | "Hotel" | "Tuition" | "Playzone" | "Healthcare" | "Custom" | string;

export interface IndustryFlowDefinition {
  businessType: IndustryType;
  menuOption: string;
  title: string;
  whatBotAsks: string;
  customerReply: string;
  finalSummary: string;
}

export interface TenantFlowCustomization {
  businessType: IndustryType;
  menuOption: string;
  firstFollowUpQuestion: string;
  finalSummaryMessage: string;
  staffHandoffText: string;
}

export interface FlowCustomizationPayload {
  customizations: TenantFlowCustomization[];
}

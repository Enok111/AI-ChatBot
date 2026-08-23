export type BusinessType = "Playzone" | "Salon" | "Restaurant" | "Hotel" | "Tuition" | "Retail" | "Healthcare" | "Custom";

export interface BusinessSetupDto {
  businessType: BusinessType | string;
  industry: string;
  businessDescription: string;
}

export type ActionType = "Booking" | "Order" | "Appointment" | "Contact" | "ContactStaff" | "Custom";

export interface ActionHandoffDto {
  isEnabled: boolean;
  actionType: ActionType | string;
  label: string;
  serviceName: string;
  actionUrl: string;
  triggerKeywords: string;
}


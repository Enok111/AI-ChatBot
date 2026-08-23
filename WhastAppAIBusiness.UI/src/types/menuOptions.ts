export type MenuOptionActionType = "Info" | "ActionLink" | "ContactStaff" | "Custom";

export interface MenuOptionDto {
  id?: string | number;
  optionNumber: string | number;
  optionTitle: string;
  emoji: string;
  keywords: string;
  replyMessage: string;
  actionType: MenuOptionActionType | string;
  actionUrl: string;
  isEnabled: boolean;
}

export interface MenuOptionsResponseDto {
  businessName?: string;
  businessType?: string;
  options?: MenuOptionDto[];
  menuOptions?: MenuOptionDto[];
}

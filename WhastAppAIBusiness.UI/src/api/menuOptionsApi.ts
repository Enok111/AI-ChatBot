import axiosClient from "./axiosClient";
import type { MenuOptionDto, MenuOptionsResponseDto } from "../types/menuOptions";

const defaultOptions: MenuOptionDto[] = [
  { optionNumber: "1", optionTitle: "Services", emoji: "\uD83D\uDED2", keywords: "services,service,products,1", replyMessage: "", actionType: "Info", actionUrl: "", isEnabled: true },
  { optionNumber: "2", optionTitle: "Prices", emoji: "\uD83D\uDCB0", keywords: "prices,price,cost,2", replyMessage: "", actionType: "Info", actionUrl: "", isEnabled: true },
  { optionNumber: "3", optionTitle: "Opening Hours", emoji: "\u23F0", keywords: "hours,open,time,3", replyMessage: "", actionType: "Info", actionUrl: "", isEnabled: true },
  { optionNumber: "4", optionTitle: "Location", emoji: "\uD83D\uDCCD", keywords: "location,address,map,4", replyMessage: "", actionType: "Info", actionUrl: "", isEnabled: true },
  { optionNumber: "5", optionTitle: "Contact Staff", emoji: "\uD83D\uDC69\u200D\uD83D\uDCBC", keywords: "contact,staff,help,5", replyMessage: "", actionType: "ContactStaff", actionUrl: "", isEnabled: true },
];

export function normalizeMenuOptionsResponse(data: MenuOptionDto[] | MenuOptionsResponseDto): MenuOptionsResponseDto {
  if (Array.isArray(data)) return { options: data };
  return data;
}

export function getDefaultMenuOptions() {
  return defaultOptions.map((option) => ({ ...option }));
}

export async function getMenuOptions() {
  const response = await axiosClient.get<MenuOptionDto[] | MenuOptionsResponseDto>("/api/menu-options");
  const data = normalizeMenuOptionsResponse(response.data);
  return {
    ...data,
    options: data.options ?? data.menuOptions ?? getDefaultMenuOptions(),
  };
}

export async function saveMenuOptions(menuOptions: MenuOptionDto[]) {
  const response = await axiosClient.put<MenuOptionDto[] | MenuOptionsResponseDto>("/api/menu-options", menuOptions);
  const data = normalizeMenuOptionsResponse(response.data);
  return {
    ...data,
    options: data.options ?? data.menuOptions ?? menuOptions,
  };
}

export async function resetMenuOptionsToDefault() {
  const response = await axiosClient.post<MenuOptionDto[] | MenuOptionsResponseDto>("/api/menu-options/reset-default");
  const data = normalizeMenuOptionsResponse(response.data);
  return {
    ...data,
    options: data.options ?? data.menuOptions ?? getDefaultMenuOptions(),
  };
}

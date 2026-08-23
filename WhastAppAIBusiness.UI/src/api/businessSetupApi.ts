import axiosClient from "./axiosClient";
import type { BusinessSetupDto } from "../types/business";

export const defaultBusinessSetup: BusinessSetupDto = {
  businessType: "Custom",
  industry: "",
  businessDescription: "",
};

export async function getBusinessSetup() {
  const response = await axiosClient.get<Partial<BusinessSetupDto>>("/api/tenant/business-setup");
  return { ...defaultBusinessSetup, ...response.data };
}

export async function saveBusinessSetup(payload: BusinessSetupDto) {
  const response = await axiosClient.put<BusinessSetupDto>("/api/tenant/business-setup", payload);
  return response.data;
}

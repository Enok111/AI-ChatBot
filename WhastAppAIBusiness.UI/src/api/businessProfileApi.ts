import axiosClient from "./axiosClient";
import type { BusinessProfileDto } from "../types/businessProfile";

export const emptyBusinessProfile: BusinessProfileDto = {
  logoUrl: "",
  coverImageUrl: "",
  businessDisplayName: "",
  tagline: "",
  category: "",
  brandTone: "Friendly",
  shortDescription: "",
  fullDescription: "",
  location: "",
  address: "",
  openingHours: "",
  contactNumber: "",
  whatsAppNumber: "",
  email: "",
  staffContactUrl: "",
  googleMapUrl: "",
  productsOrServices: "",
  deliveryInfo: "",
  paymentMethods: "",
  warrantyInfo: "",
  returnPolicy: "",
  repairSupportInfo: "",
  facebookUrl: "",
  instagramUrl: "",
  websiteUrl: "",
};

function readString(data: Record<string, unknown>, camel: keyof BusinessProfileDto, pascal: string) {
  return String(data[camel] ?? data[pascal] ?? "");
}

export function normalizeBusinessProfile(data: unknown): BusinessProfileDto {
  const source = data && typeof data === "object" ? (data as Record<string, unknown>) : {};
  return {
    logoUrl: readString(source, "logoUrl", "LogoUrl"),
    coverImageUrl: readString(source, "coverImageUrl", "CoverImageUrl"),
    businessDisplayName: readString(source, "businessDisplayName", "BusinessDisplayName"),
    tagline: readString(source, "tagline", "Tagline"),
    category: readString(source, "category", "Category"),
    brandTone: readString(source, "brandTone", "BrandTone") || "Friendly",
    shortDescription: readString(source, "shortDescription", "ShortDescription"),
    fullDescription: readString(source, "fullDescription", "FullDescription"),
    location: readString(source, "location", "Location"),
    address: readString(source, "address", "Address"),
    openingHours: readString(source, "openingHours", "OpeningHours"),
    contactNumber: readString(source, "contactNumber", "ContactNumber"),
    whatsAppNumber: readString(source, "whatsAppNumber", "WhatsAppNumber"),
    email: readString(source, "email", "Email"),
    staffContactUrl: readString(source, "staffContactUrl", "StaffContactUrl"),
    googleMapUrl: readString(source, "googleMapUrl", "GoogleMapUrl"),
    productsOrServices: readString(source, "productsOrServices", "ProductsOrServices"),
    deliveryInfo: readString(source, "deliveryInfo", "DeliveryInfo"),
    paymentMethods: readString(source, "paymentMethods", "PaymentMethods"),
    warrantyInfo: readString(source, "warrantyInfo", "WarrantyInfo"),
    returnPolicy: readString(source, "returnPolicy", "ReturnPolicy"),
    repairSupportInfo: readString(source, "repairSupportInfo", "RepairSupportInfo"),
    facebookUrl: readString(source, "facebookUrl", "FacebookUrl"),
    instagramUrl: readString(source, "instagramUrl", "InstagramUrl"),
    websiteUrl: readString(source, "websiteUrl", "WebsiteUrl"),
  };
}

export function isBusinessProfileComplete(profile: BusinessProfileDto) {
  return Boolean(
    profile.businessDisplayName.trim() &&
      profile.category.trim() &&
      profile.shortDescription.trim() &&
      (profile.location.trim() || profile.address.trim()) &&
      (profile.contactNumber.trim() || profile.whatsAppNumber.trim()) &&
      profile.openingHours.trim() &&
      profile.productsOrServices.trim(),
  );
}

export async function getBusinessProfile() {
  const response = await axiosClient.get<unknown>("/api/business-profile");
  return normalizeBusinessProfile(response.data);
}

export async function saveBusinessProfile(profile: BusinessProfileDto) {
  const response = await axiosClient.put<unknown>("/api/business-profile", profile);
  return normalizeBusinessProfile(response.data);
}

export async function resetBusinessProfileDemo() {
  const response = await axiosClient.post<unknown>("/api/business-profile/reset-demo");
  return normalizeBusinessProfile(response.data);
}

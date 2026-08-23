export type BrandTone = "Friendly" | "Professional" | "Premium" | "Casual";

export interface BusinessProfileDto {
  logoUrl: string;
  coverImageUrl: string;
  businessDisplayName: string;
  tagline: string;
  category: string;
  brandTone: BrandTone | string;
  shortDescription: string;
  fullDescription: string;
  location: string;
  address: string;
  openingHours: string;
  contactNumber: string;
  whatsAppNumber: string;
  email: string;
  staffContactUrl: string;
  googleMapUrl: string;
  productsOrServices: string;
  deliveryInfo: string;
  paymentMethods: string;
  warrantyInfo: string;
  returnPolicy: string;
  repairSupportInfo: string;
  facebookUrl: string;
  instagramUrl: string;
  websiteUrl: string;
}

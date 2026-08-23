export interface Tenant {
  tenantId?: string | number;
  id?: string | number;
  fullName?: string;
  ownerName?: string;
  email: string;
  businessName: string;
  businessType: string;
  contactNumber?: string;
  address?: string;
  status?: string | boolean;
  createdDate?: string;
  createdAt?: string;
}

export interface CreateTenantRequest {
  fullName: string;
  email: string;
  password: string;
  businessName: string;
  businessType: string;
  contactNumber: string;
  address: string;
}

import axiosClient from "./axiosClient";
import type { CreateTenantRequest, Tenant } from "../types/tenant";

export async function createTenant(payload: CreateTenantRequest) {
  const response = await axiosClient.post<Tenant>("/api/Tenants", payload);
  return response.data;
}

export async function getTenants() {
  const response = await axiosClient.get<Tenant[]>("/api/Tenants");
  return response.data;
}

export async function getTenant(tenantId: string | number) {
  const response = await axiosClient.get<Tenant>(`/api/Tenants/${tenantId}`);
  return response.data;
}

export async function updateTenantStatus(tenantId: string | number, status: string) {
  const response = await axiosClient.put(`/api/Tenants/${tenantId}/status`, { status });
  return response.data;
}

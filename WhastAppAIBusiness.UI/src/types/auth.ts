export type RoleName = "SuperAdmin" | "Tenant";

export interface AuthUser {
  userId: string;
  fullName: string;
  email: string;
  roleName: RoleName;
  tenantId?: string | number | null;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse extends AuthUser {
  token: string;
}

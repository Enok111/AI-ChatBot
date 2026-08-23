import type { RoleName } from "../types/auth";

export function dashboardPathForRole(roleName?: RoleName | string | null) {
  if (roleName === "SuperAdmin") return "/admin/dashboard";
  if (roleName === "Tenant") return "/tenant/dashboard";
  return "/admin/login";
}

export function loginPathForRole(roleName?: RoleName | string | null) {
  if (roleName === "Tenant") return "/tenant/login";
  return "/admin/login";
}

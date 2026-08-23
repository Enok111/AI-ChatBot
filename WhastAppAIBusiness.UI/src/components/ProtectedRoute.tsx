import { Navigate, Outlet, useLocation } from "react-router-dom";
import type { RoleName } from "../types/auth";
import { getAuthUser, isAuthenticated } from "../utils/authStorage";
import { dashboardPathForRole, loginPathForRole } from "../utils/roleRedirect";

interface ProtectedRouteProps {
  role: RoleName;
}

export default function ProtectedRoute({ role }: ProtectedRouteProps) {
  const location = useLocation();
  const user = getAuthUser();

  if (!isAuthenticated()) {
    return <Navigate to={loginPathForRole(role)} replace state={{ from: location }} />;
  }

  if (user?.roleName !== role) {
    return <Navigate to={dashboardPathForRole(user?.roleName)} replace />;
  }

  return <Outlet />;
}

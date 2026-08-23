import { Navigate, Route, Routes } from "react-router-dom";
import ProtectedRoute from "../components/ProtectedRoute";
import DashboardLayout from "../layouts/DashboardLayout";
import AITestChat from "../pages/AITestChat";
import BookingHandoffPage from "../pages/BookingHandoffPage";
import BusinessProfilePage from "../pages/BusinessProfilePage";
import BusinessQuestionsForm from "../pages/BusinessQuestionsForm";
import BusinessSetupPage from "../pages/BusinessSetupPage";
import CreateTenant from "../pages/CreateTenant";
import IndustryFlowsPage from "../pages/IndustryFlowsPage";
import LandingPage from "../pages/LandingPage";
import MenuOptionsPage from "../pages/MenuOptionsPage";
import SuperAdminDashboard from "../pages/SuperAdminDashboard";
import SuperAdminLogin from "../pages/SuperAdminLogin";
import TenantDashboard from "../pages/TenantDashboard";
import TenantLogin from "../pages/TenantLogin";
import WhatsAppMessagesPage from "../pages/WhatsAppMessagesPage";
import WhatsAppSettings from "../pages/WhatsAppSettings";
import { getAuthUser } from "../utils/authStorage";
import { dashboardPathForRole } from "../utils/roleRedirect";

function RootRedirect() {
  const user = getAuthUser();
  return <Navigate to={dashboardPathForRole(user?.roleName)} replace />;
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<LandingPage />} />
      <Route path="/app" element={<RootRedirect />} />
      <Route path="/admin/login" element={<SuperAdminLogin />} />
      <Route path="/tenant/login" element={<TenantLogin />} />

      <Route element={<ProtectedRoute role="SuperAdmin" />}>
        <Route element={<DashboardLayout role="SuperAdmin" />}>
          <Route path="/admin/dashboard" element={<SuperAdminDashboard />} />
          <Route path="/admin/create-tenant" element={<CreateTenant />} />
          <Route path="/admin/tenants" element={<SuperAdminDashboard />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoute role="Tenant" />}>
        <Route element={<DashboardLayout role="Tenant" />}>
          <Route path="/tenant/dashboard" element={<TenantDashboard />} />
          <Route path="/business-setup" element={<BusinessSetupPage />} />
          <Route path="/tenant/business-setup" element={<BusinessSetupPage />} />
          <Route path="/business-profile" element={<BusinessProfilePage />} />
          <Route path="/tenant/business-profile" element={<BusinessProfilePage />} />
          <Route path="/tenant/questions" element={<BusinessQuestionsForm />} />
          <Route path="/conversation-training" element={<IndustryFlowsPage />} />
          <Route path="/tenant/conversation-training" element={<IndustryFlowsPage />} />
          <Route path="/menu-options" element={<MenuOptionsPage />} />
          <Route path="/tenant/menu-options" element={<MenuOptionsPage />} />
          <Route path="/ai-test-chat" element={<AITestChat />} />
          <Route path="/tenant/ai-chat" element={<AITestChat />} />
          <Route path="/tenant/whatsapp-settings" element={<WhatsAppSettings />} />
          <Route path="/whatsapp-messages" element={<WhatsAppMessagesPage />} />
          <Route path="/tenant/whatsapp-messages" element={<WhatsAppMessagesPage />} />
          <Route path="/action-handoff" element={<BookingHandoffPage />} />
          <Route path="/tenant/booking-handoff" element={<BookingHandoffPage />} />
        </Route>
      </Route>

      <Route path="*" element={<RootRedirect />} />
    </Routes>
  );
}




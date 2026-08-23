import { NavLink, useNavigate } from "react-router-dom";
import type { RoleName } from "../types/auth";
import { clearAuthSession, getAuthUser } from "../utils/authStorage";

interface SidebarProps {
  role: RoleName;
  isOpen: boolean;
  onClose: () => void;
}

const adminLinks = [
  { label: "Dashboard", to: "/admin/dashboard", icon: "D", description: "Platform overview" },
  { label: "Create Tenant", to: "/admin/create-tenant", icon: "+", description: "Add a business" },
  { label: "Tenants", to: "/admin/tenants", icon: "T", description: "Manage tenants" },
];

const tenantLinks = [
  { label: "Dashboard", to: "/tenant/dashboard", icon: "D", description: "Setup overview" },
  { label: "Business Setup", to: "/business-setup", icon: "B", description: "Business profile" },
  { label: "Business Profile", to: "/business-profile", icon: "P", description: "Logo, contact, details" },
  { label: "AI Training", to: "/tenant/questions", icon: "AI", description: "Custom knowledge" },
  { label: "Menu Options", to: "/menu-options", icon: "M", description: "Replies for 1-5" },
  { label: "Conversation Training", to: "/conversation-training", icon: "F", description: "Industry flow engine" },
  { label: "Action Handoff", to: "/action-handoff", icon: "A", description: "Staff or booking links" },
  { label: "AI Test Chat", to: "/tenant/ai-chat", icon: "C", description: "Test WhatsApp flow" },
  { label: "WhatsApp Settings", to: "/tenant/whatsapp-settings", icon: "WA", description: "Cloud API setup" },
  { label: "Message Logs", to: "/whatsapp-messages", icon: "L", description: "Live message activity" },
];

export default function Sidebar({ role, isOpen, onClose }: SidebarProps) {
  const navigate = useNavigate();
  const user = getAuthUser();
  const links = role === "SuperAdmin" ? adminLinks : tenantLinks;

  const logout = () => {
    clearAuthSession();
    navigate(role === "Tenant" ? "/tenant/login" : "/admin/login", { replace: true });
  };

  return (
    <>
      <div className={`fixed inset-0 z-30 bg-slate-950/75 backdrop-blur-sm transition md:hidden ${isOpen ? "block" : "hidden"}`} onClick={onClose} />
      <aside className={`fixed inset-y-0 left-0 z-40 flex w-72 transform flex-col border-r border-white/10 bg-[#050d19]/95 px-4 py-5 shadow-2xl shadow-slate-950/60 backdrop-blur-2xl transition md:translate-x-0 ${isOpen ? "translate-x-0" : "-translate-x-full"}`}>
        <div className="mb-5 rounded-3xl border border-white/10 bg-gradient-to-br from-white/[0.09] to-white/[0.03] p-4 shadow-2xl shadow-slate-950/30">
          <div className="flex items-center gap-3">
            <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-gradient-to-br from-cyan-400 via-blue-500 to-purple-500 text-sm font-black text-white shadow-lg shadow-cyan-950/30">WA</div>
            <div>
              <h1 className="text-lg font-black leading-tight text-white">WhatsAI Business</h1>
              <p className="text-xs font-semibold text-cyan-100/80">AI WhatsApp Assistant</p>
            </div>
          </div>
        </div>

        <nav className="flex flex-1 flex-col gap-1.5 overflow-y-auto pr-1 glass-scrollbar">
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              title={link.description}
              onClick={onClose}
              className={({ isActive }) =>
                `group relative flex items-center gap-3 rounded-2xl px-3 py-3 text-sm font-bold transition ${
                  isActive
                    ? "border border-cyan-300/20 bg-gradient-to-r from-cyan-400/18 via-blue-500/14 to-purple-500/18 text-white shadow-lg shadow-cyan-950/20 before:absolute before:left-0 before:top-3 before:h-8 before:w-1 before:rounded-full before:bg-cyan-300"
                    : "text-slate-400 hover:bg-white/[0.06] hover:text-white"
                }`
              }
            >
              {({ isActive }) => (
                <>
                  <span className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-xl border text-sm ${isActive ? "border-cyan-300/30 bg-cyan-300/15 text-cyan-100 shadow-lg shadow-cyan-950/20" : "border-white/10 bg-white/[0.05] text-slate-300"}`}>{link.icon}</span>
                  <span className="min-w-0">
                    <span className="block truncate">{link.label}</span>
                    <span className="block truncate text-[11px] font-semibold text-slate-500 group-hover:text-slate-400">{link.description}</span>
                  </span>
                </>
              )}
            </NavLink>
          ))}
        </nav>

        <div className="mt-4 rounded-2xl border border-white/10 bg-white/[0.04] p-3">
          <p className="truncate text-sm font-black text-white">{user?.fullName ?? role}</p>
          <p className="truncate text-xs text-slate-400">{user?.email ?? "Workspace"}</p>
          <button type="button" onClick={logout} className="mt-3 w-full rounded-xl border border-red-400/20 bg-red-400/10 px-4 py-3 text-left text-sm font-black text-red-100 transition hover:bg-red-400/15">Logout</button>
        </div>
      </aside>
    </>
  );
}




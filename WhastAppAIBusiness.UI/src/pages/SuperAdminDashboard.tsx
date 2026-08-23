import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../api/axiosClient";
import { getTenants } from "../api/tenantApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import StatCard from "../components/StatCard";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { Tenant } from "../types/tenant";

function getTenantStatus(tenant: Tenant) {
  if (typeof tenant.status === "boolean") return tenant.status ? "Active" : "Suspended";
  return tenant.status || "Active";
}

function getTenantId(tenant: Tenant) {
  return tenant.tenantId ?? tenant.id ?? tenant.email;
}

function formatDate(value?: string) {
  if (!value) return "-";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString();
}

export default function SuperAdminDashboard() {
  const [tenants, setTenants] = useState<Tenant[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadTenants() {
      try {
        setTenants(await getTenants());
      } catch (err) {
        setError(getApiErrorMessage(err, "Unable to load tenants."));
      } finally {
        setLoading(false);
      }
    }

    loadTenants();
  }, []);

  const stats = useMemo(() => {
    const active = tenants.filter((tenant) => getTenantStatus(tenant).toLowerCase() === "active").length;
    const suspended = tenants.filter((tenant) =>
      ["suspended", "inactive", "disabled"].includes(getTenantStatus(tenant).toLowerCase()),
    ).length;

    return { total: tenants.length, active, suspended };
  }, [tenants]);

  return (
    <div className="space-y-6">
      <div className="grid gap-5 lg:grid-cols-[1fr_auto] lg:items-end">
        <div>
          <StatusBadge label="Super Admin Control Center" tone="info" />
          <h2 className="mt-4 text-3xl font-black tracking-tight text-white">Tenant automation dashboard</h2>
          <p className="mt-2 max-w-2xl text-sm leading-6 text-slate-400">Monitor every business workspace, WhatsApp connection, and AI readiness signal from one premium command center.</p>
        </div>
        <Link to="/admin/create-tenant" className="inline-flex rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-center text-sm font-black text-white shadow-2xl shadow-indigo-950/30">Create New Tenant</Link>
      </div>

      <AlertMessage type="error" message={error} />

      {loading ? (
        <LoadingSpinner label="Loading tenant dashboard" />
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <StatCard title="Total Tenants" value={stats.total} caption="All registered businesses" />
            <StatCard title="Active Tenants" value={stats.active} caption="Ready to automate" />
            <StatCard title="WhatsApp Connected" value={stats.active} caption="Connection-ready tenants" />
            <StatCard title="AI Ready" value={`${stats.total ? Math.round((stats.active / stats.total) * 100) : 0}%`} caption={`${stats.suspended} suspended`} />
          </div>

          <GlassCard className="overflow-hidden">
            <div className="flex flex-col gap-3 border-b border-white/10 px-5 py-5 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h3 className="text-xl font-black text-white">Recent tenants</h3>
                <p className="mt-1 text-sm text-slate-400">Premium overview of business workspaces.</p>
              </div>
              <StatusBadge label="Platform online" tone="success" />
            </div>
            <div className="overflow-x-auto glass-scrollbar">
              <table className="min-w-full divide-y divide-white/10 text-left text-sm">
                <thead className="bg-white/[0.03] text-xs uppercase text-slate-400">
                  <tr>
                    <th className="px-5 py-3 font-black">Business</th>
                    <th className="px-5 py-3 font-black">Owner</th>
                    <th className="px-5 py-3 font-black">Email</th>
                    <th className="px-5 py-3 font-black">Type</th>
                    <th className="px-5 py-3 font-black">Status</th>
                    <th className="px-5 py-3 font-black">Created</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-white/10">
                  {tenants.length === 0 ? (
                    <tr><td className="px-5 py-10 text-center text-slate-400" colSpan={6}>No tenants found.</td></tr>
                  ) : (
                    tenants.slice(0, 8).map((tenant) => {
                      const status = getTenantStatus(tenant);
                      return (
                        <tr key={getTenantId(tenant)} className="hover:bg-white/[0.03]">
                          <td className="px-5 py-4 font-black text-white">{tenant.businessName}</td>
                          <td className="px-5 py-4 text-slate-300">{tenant.ownerName ?? tenant.fullName ?? "-"}</td>
                          <td className="px-5 py-4 text-slate-400">{tenant.email}</td>
                          <td className="px-5 py-4 text-slate-300">{tenant.businessType}</td>
                          <td className="px-5 py-4"><StatusBadge label={status} tone={status.toLowerCase() === "active" ? "success" : "warning"} /></td>
                          <td className="px-5 py-4 text-slate-400">{formatDate(tenant.createdDate ?? tenant.createdAt)}</td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>
          </GlassCard>
        </>
      )}
    </div>
  );
}

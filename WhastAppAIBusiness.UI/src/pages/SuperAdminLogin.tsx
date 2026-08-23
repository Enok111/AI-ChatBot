import { FormEvent, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { login } from "../api/authApi";
import { getApiErrorMessage } from "../api/axiosClient";
import AlertMessage from "../components/AlertMessage";
import AuthLayout from "../layouts/AuthLayout";
import { saveAuthSession } from "../utils/authStorage";
import { dashboardPathForRole } from "../utils/roleRedirect";

export default function SuperAdminLogin() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setError("");

    if (!email.trim() || !password.trim()) {
      setError("Email and password are required.");
      return;
    }

    setLoading(true);
    try {
      const response = await login({ email, password });
      saveAuthSession(response);
      navigate(dashboardPathForRole(response.roleName), { replace: true });
    } catch (err) {
      setError(getApiErrorMessage(err, "Login failed. Please check your credentials."));
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthLayout tone="admin">
      <section className="grid w-full max-w-6xl overflow-hidden rounded-3xl border border-white/12 bg-white/[0.06] shadow-2xl shadow-slate-950/40 backdrop-blur-xl lg:grid-cols-[1.05fr_0.95fr]">
        <div className="hidden bg-gradient-to-br from-blue-500/20 via-purple-500/15 to-[#25D366]/15 p-10 lg:block">
          <Link to="/" className="text-sm font-bold text-emerald-200">WhatsAI Business</Link>
          <h1 className="mt-12 text-5xl font-black leading-tight">Control every tenant from one AI command center.</h1>
          <p className="mt-5 text-lg leading-8 text-slate-300">Create business tenants, monitor readiness, and launch WhatsApp AI assistants with premium visibility.</p>
          <div className="mt-10 space-y-4 rounded-2xl border border-white/10 bg-slate-950/35 p-5">
            <div className="rounded-2xl bg-white px-4 py-3 text-sm text-slate-800">New tenant created: Ocean View Hotel</div>
            <div className="ml-auto rounded-2xl bg-[#25D366] px-4 py-3 text-sm font-bold text-slate-950">Knowledge training ready for review.</div>
          </div>
        </div>

        <div className="p-6 sm:p-10">
          <div className="mb-8 lg:hidden">
            <Link to="/" className="text-sm font-bold text-emerald-200">WhatsAI Business</Link>
          </div>
          <p className="text-sm font-bold uppercase tracking-[0.22em] text-blue-200">Super Admin</p>
          <h2 className="mt-3 text-3xl font-black text-white">Sign in to your platform</h2>
          <p className="mt-3 text-sm leading-6 text-slate-400">Manage tenants, platform access, and AI readiness.</p>

          <form onSubmit={handleSubmit} className="mt-8 space-y-5">
            <AlertMessage type="error" message={error} />
            <label className="block">
              <span className="text-sm font-bold text-slate-200">Email</span>
              <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} className="mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 transition placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder="admin@example.com" />
            </label>
            <label className="block">
              <span className="text-sm font-bold text-slate-200">Password</span>
              <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} className="mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 transition placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder="Enter password" />
            </label>
            <button type="submit" disabled={loading} className="w-full rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">
              {loading ? "Signing in..." : "Sign in"}
            </button>
          </form>
          <p className="mt-6 text-center text-sm text-slate-400">Tenant owner? <Link to="/tenant/login" className="font-bold text-emerald-200">Use tenant login</Link></p>
        </div>
      </section>
    </AuthLayout>
  );
}

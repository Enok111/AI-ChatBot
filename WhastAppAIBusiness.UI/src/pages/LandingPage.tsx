import { Link } from "react-router-dom";
import GlassCard from "../components/ui/GlassCard";

const features = [
  "AI Customer Replies",
  "WhatsApp Cloud API Integration",
  "Business Knowledge Training",
  "Multi-Tenant Dashboard",
  "AI Auto Answer Generator",
  "Real-Time Conversation Support",
];

const steps = [
  "Super Admin creates tenant",
  "Tenant trains business answers",
  "Connect WhatsApp Business API",
  "AI replies to customers automatically",
];

export default function LandingPage() {
  return (
    <main className="min-h-screen overflow-hidden bg-[#07111F] text-white">
      <div className="fixed inset-0 -z-10 bg-[radial-gradient(circle_at_18%_0%,rgba(37,211,102,0.18),transparent_30rem),radial-gradient(circle_at_80%_10%,rgba(99,102,241,0.28),transparent_34rem),linear-gradient(135deg,#07111F,#0B1220_55%,#050816)]" />
      <header className="mx-auto flex max-w-7xl items-center justify-between px-5 py-6">
        <div className="flex items-center gap-3">
          <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-gradient-to-br from-[#25D366] via-blue-500 to-purple-500 text-sm font-black">WA</div>
          <div>
            <p className="text-lg font-black">WhatsAI Business</p>
            <p className="text-xs text-slate-400">AI WhatsApp automation</p>
          </div>
        </div>
        <div className="hidden items-center gap-3 sm:flex">
          <Link to="/admin/login" className="rounded-xl border border-white/10 px-4 py-2 text-sm font-bold text-slate-200 hover:bg-white/[0.06]">Admin</Link>
          <Link to="/tenant/login" className="rounded-xl bg-white px-4 py-2 text-sm font-bold text-slate-950 hover:bg-slate-100">Tenant</Link>
        </div>
      </header>

      <section className="mx-auto grid max-w-7xl items-center gap-10 px-5 py-14 lg:grid-cols-[1.05fr_0.95fr] lg:py-20">
        <div>
          <span className="rounded-full border border-[#25D366]/30 bg-[#25D366]/10 px-4 py-2 text-xs font-bold uppercase tracking-[0.2em] text-emerald-200">Premium AI chatbot SaaS</span>
          <h1 className="mt-6 max-w-4xl text-4xl font-black leading-tight tracking-tight sm:text-6xl lg:text-7xl">Turn WhatsApp into an AI Business Assistant</h1>
          <p className="mt-6 max-w-2xl text-lg leading-8 text-slate-300">Train your business once. Let AI answer customer questions instantly on WhatsApp.</p>
          <div className="mt-8 flex flex-col gap-3 sm:flex-row">
            <Link to="/admin/login" className="rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-6 py-4 text-center text-sm font-black text-white shadow-2xl shadow-indigo-950/40">Super Admin Login</Link>
            <Link to="/tenant/login" className="rounded-xl border border-white/12 bg-white/[0.06] px-6 py-4 text-center text-sm font-black text-white backdrop-blur hover:bg-white/[0.1]">Tenant Login</Link>
          </div>
        </div>

        <GlassCard className="p-5 sm:p-6">
          <div className="mb-5 flex items-center justify-between border-b border-white/10 pb-4">
            <div>
              <p className="text-sm font-bold text-white">Live AI conversation</p>
              <p className="text-xs text-slate-400">WhatsApp customer preview</p>
            </div>
            <span className="rounded-full border border-emerald-400/30 bg-emerald-400/10 px-3 py-1 text-xs font-bold text-emerald-200">Online</span>
          </div>
          <div className="space-y-4 rounded-2xl bg-slate-950/40 p-4">
            <div className="max-w-[82%] rounded-2xl rounded-bl-sm bg-white px-4 py-3 text-sm text-slate-800 shadow-xl">Hi, what are your opening hours?</div>
            <div className="ml-auto max-w-[82%] rounded-2xl rounded-br-sm bg-[#25D366] px-4 py-3 text-sm font-semibold text-slate-950 shadow-xl">We are open from 9 AM to 10 PM.</div>
            <div className="rounded-2xl border border-white/10 bg-white/[0.04] p-4">
              <div className="mb-3 flex items-center justify-between text-xs text-slate-400"><span>AI confidence</span><span>98%</span></div>
              <div className="h-2 overflow-hidden rounded-full bg-white/10"><div className="h-full w-[98%] rounded-full bg-gradient-to-r from-[#25D366] to-blue-400" /></div>
            </div>
          </div>
        </GlassCard>
      </section>

      <section className="mx-auto max-w-7xl px-5 py-10">
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {features.map((feature) => (
            <GlassCard key={feature} className="p-5">
              <div className="mb-4 flex h-10 w-10 items-center justify-center rounded-xl bg-gradient-to-br from-blue-500/30 to-purple-500/30 text-xs font-black text-blue-100">AI</div>
              <h3 className="text-lg font-black text-white">{feature}</h3>
              <p className="mt-2 text-sm leading-6 text-slate-400">Automate faster customer answers with trained business knowledge and a clean operator dashboard.</p>
            </GlassCard>
          ))}
        </div>
      </section>

      <section className="mx-auto grid max-w-7xl gap-6 px-5 py-12 lg:grid-cols-2">
        <GlassCard className="p-6">
          <h2 className="text-2xl font-black">How it works</h2>
          <div className="mt-6 space-y-4">
            {steps.map((step, index) => (
              <div key={step} className="flex gap-4 rounded-2xl border border-white/10 bg-white/[0.04] p-4">
                <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-[#25D366] text-sm font-black text-slate-950">{index + 1}</span>
                <p className="font-bold text-slate-100">{step}</p>
              </div>
            ))}
          </div>
        </GlassCard>
        <GlassCard className="p-6">
          <h2 className="text-2xl font-black">Dashboard preview</h2>
          <div className="mt-6 rounded-2xl border border-white/10 bg-slate-950/50 p-4">
            <div className="grid gap-3 sm:grid-cols-3">
              {['Tenants', 'AI Ready', 'Connected'].map((item, index) => (
                <div key={item} className="rounded-xl bg-white/[0.06] p-4">
                  <p className="text-xs text-slate-400">{item}</p>
                  <p className="mt-2 text-2xl font-black">{index === 0 ? '128' : index === 1 ? '94%' : 'Online'}</p>
                </div>
              ))}
            </div>
            <div className="mt-4 h-36 rounded-xl bg-gradient-to-br from-blue-500/20 via-purple-500/20 to-[#25D366]/20" />
          </div>
        </GlassCard>
      </section>

      <section className="mx-auto max-w-4xl px-5 py-14 text-center">
        <GlassCard className="p-8">
          <p className="text-sm font-bold uppercase tracking-[0.2em] text-emerald-200">Simple CTA</p>
          <h2 className="mt-3 text-3xl font-black">Launch your AI WhatsApp assistant today</h2>
          <p className="mt-3 text-slate-300">Start with tenant setup, train answers, connect WhatsApp, and let the assistant respond.</p>
          <Link to="/tenant/login" className="mt-6 inline-flex rounded-xl bg-gradient-to-r from-[#25D366] to-blue-400 px-6 py-4 text-sm font-black text-slate-950">Open Tenant Portal</Link>
        </GlassCard>
      </section>

      <footer className="border-t border-white/10 px-5 py-8 text-center text-sm text-slate-500">WhatsAI Business. AI-powered WhatsApp assistant for modern businesses.</footer>
    </main>
  );
}

import type { ReactNode } from "react";

interface GlassCardProps {
  children: ReactNode;
  className?: string;
}

export default function GlassCard({ children, className = "" }: GlassCardProps) {
  return (
    <section className={`rounded-2xl border border-white/12 bg-white/[0.06] shadow-2xl shadow-slate-950/20 backdrop-blur-xl ${className}`}>
      {children}
    </section>
  );
}

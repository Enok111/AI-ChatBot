interface StatusBadgeProps {
  label: string;
  tone?: "success" | "warning" | "info" | "muted" | "danger";
}

const tones = {
  success: "border-emerald-400/35 bg-emerald-400/10 text-emerald-100 shadow-emerald-950/20",
  warning: "border-amber-400/35 bg-amber-400/10 text-amber-100 shadow-amber-950/20",
  info: "border-cyan-400/35 bg-cyan-400/10 text-cyan-100 shadow-cyan-950/20",
  muted: "border-white/12 bg-white/[0.06] text-slate-300 shadow-slate-950/20",
  danger: "border-red-400/35 bg-red-400/10 text-red-100 shadow-red-950/20",
};

export default function StatusBadge({ label, tone = "muted" }: StatusBadgeProps) {
  return <span className={`inline-flex items-center rounded-full border px-3 py-1 text-xs font-black shadow-lg backdrop-blur ${tones[tone]}`}>{label}</span>;
}

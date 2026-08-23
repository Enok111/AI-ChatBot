interface StatCardProps {
  title: string;
  value: string | number;
  caption?: string;
}

export default function StatCard({ title, value, caption }: StatCardProps) {
  return (
    <div className="rounded-2xl border border-white/12 bg-white/[0.06] p-5 shadow-2xl shadow-slate-950/20 backdrop-blur-xl">
      <p className="text-sm font-semibold text-slate-400">{title}</p>
      <p className="mt-3 text-3xl font-black tracking-tight text-white">{value}</p>
      {caption ? <p className="mt-2 text-sm text-slate-400">{caption}</p> : null}
    </div>
  );
}

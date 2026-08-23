import { getAuthUser } from "../utils/authStorage";

interface TopbarProps {
  onMenuClick: () => void;
}

export default function Topbar({ onMenuClick }: TopbarProps) {
  const user = getAuthUser();

  return (
    <header className="sticky top-0 z-20 flex h-16 items-center justify-between border-b border-white/10 bg-[#06101d]/82 px-4 shadow-2xl shadow-slate-950/20 backdrop-blur-xl md:px-8">
      <button
        type="button"
        onClick={onMenuClick}
        className="rounded-xl border border-cyan-400/20 bg-cyan-400/10 px-3 py-2 text-sm font-black text-cyan-100 md:hidden"
      >
        Menu
      </button>
      <div className="hidden md:block">
        <p className="text-sm font-black text-white">WhatsAI Business</p>
        <p className="text-xs text-slate-400">Premium WhatsApp AI dashboard</p>
      </div>
      <div className="flex items-center gap-3 text-right">
        <div>
          <p className="text-sm font-black text-white">{user?.fullName ?? "User"}</p>
          <p className="max-w-48 truncate text-xs text-slate-400">{user?.email}</p>
        </div>
        <div className="flex h-10 w-10 items-center justify-center rounded-2xl border border-cyan-400/25 bg-gradient-to-br from-cyan-400/20 to-purple-500/20 text-xs font-black text-cyan-100 shadow-lg shadow-cyan-950/20">
          AI
        </div>
      </div>
    </header>
  );
}

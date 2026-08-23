import type { ButtonHTMLAttributes, ReactNode } from "react";

interface GradientButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  children: ReactNode;
  variant?: "primary" | "secondary" | "whatsapp";
}

const variants = {
  primary: "bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 text-white shadow-lg shadow-indigo-950/30 hover:from-blue-400 hover:to-purple-400",
  secondary: "border border-white/12 bg-white/[0.06] text-slate-100 hover:bg-white/[0.1]",
  whatsapp: "bg-gradient-to-r from-emerald-400 to-[#25D366] text-slate-950 shadow-lg shadow-emerald-950/30 hover:from-emerald-300 hover:to-[#25D366]",
};

export default function GradientButton({ children, variant = "primary", className = "", ...props }: GradientButtonProps) {
  return (
    <button
      className={`inline-flex items-center justify-center rounded-xl px-5 py-3 text-sm font-bold transition disabled:opacity-60 ${variants[variant]} ${className}`}
      {...props}
    >
      {children}
    </button>
  );
}

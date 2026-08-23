import type { ReactNode } from "react";

interface AuthLayoutProps {
  children: ReactNode;
  tone: "admin" | "tenant";
}

export default function AuthLayout({ children }: AuthLayoutProps) {
  return (
    <main className="min-h-screen bg-[#07111F] px-4 py-8 text-white">
      <div className="fixed inset-0 -z-10 bg-[radial-gradient(circle_at_20%_10%,rgba(37,211,102,0.18),transparent_28rem),radial-gradient(circle_at_85%_5%,rgba(99,102,241,0.24),transparent_30rem),linear-gradient(135deg,#07111F,#0B1220_55%,#050816)]" />
      <div className="mx-auto flex min-h-[calc(100vh-4rem)] max-w-6xl items-center justify-center">
        {children}
      </div>
    </main>
  );
}

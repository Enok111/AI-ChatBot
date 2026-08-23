interface LoadingSpinnerProps {
  label?: string;
}

export default function LoadingSpinner({ label = "Loading" }: LoadingSpinnerProps) {
  return (
    <div className="flex items-center justify-center gap-3 py-12 text-sm font-semibold text-slate-300">
      <span className="h-5 w-5 animate-spin rounded-full border-2 border-white/20 border-t-[#25D366]" />
      {label}
    </div>
  );
}

interface AlertMessageProps {
  type: "success" | "error" | "info";
  message: string;
}

const styles = {
  success: "border-emerald-400/30 bg-emerald-400/10 text-emerald-100",
  error: "border-red-400/30 bg-red-400/10 text-red-100",
  info: "border-blue-400/30 bg-blue-400/10 text-blue-100",
};

export default function AlertMessage({ type, message }: AlertMessageProps) {
  if (!message) return null;

  return (
    <div className={`rounded-xl border px-4 py-3 text-sm font-medium shadow-lg shadow-slate-950/10 backdrop-blur ${styles[type]}`}>
      {message}
    </div>
  );
}

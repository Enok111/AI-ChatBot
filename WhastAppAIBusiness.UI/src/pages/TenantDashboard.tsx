import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { getActionHandoff } from "../api/actionHandoffApi";
import { getApiErrorMessage } from "../api/axiosClient";
import { getBusinessProfile, isBusinessProfileComplete } from "../api/businessProfileApi";
import { getBusinessSetup } from "../api/businessSetupApi";
import { getDashboardSetupStatus } from "../api/dashboardApi";
import { fallbackRetailSuggestions } from "../api/demoApi";
import { getProgress } from "../api/knowledgeApi";
import { getMenuOptions } from "../api/menuOptionsApi";
import { getWhatsAppSettings } from "../api/whatsappApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { ActionHandoffDto, BusinessSetupDto } from "../types/business";
import type { BusinessProfileDto } from "../types/businessProfile";
import type { DashboardSetupStatus, SetupStatusKey } from "../types/dashboard";
import type { KnowledgeProgress } from "../types/knowledge";
import type { MenuOptionDto } from "../types/menuOptions";
import type { WhatsAppSettings } from "../types/whatsapp";

interface ChecklistItem {
  key: SetupStatusKey;
  title: string;
  description: string;
  cta: string;
  to: string;
  icon: string;
}

const checklistConfig: ChecklistItem[] = [
  { key: "businessSetup", title: "Business Setup", description: "Add basic business details.", cta: "Setup", to: "/business-setup", icon: "◈" },
  { key: "businessProfile", title: "Business Profile", description: "Add logo, description, contact, and business details.", cta: "Review Profile", to: "/business-profile", icon: "▣" },
  { key: "aiTraining", title: "AI Training", description: "Add extra knowledge for custom questions.", cta: "Continue", to: "/tenant/questions", icon: "✦" },
  { key: "menuOptions", title: "Menu Options", description: "Set exact replies for 1, 2, 3, 4, 5.", cta: "Review", to: "/menu-options", icon: "☰" },
  { key: "actionHandoff", title: "Action Handoff", description: "Add staff, booking, order, or support links.", cta: "Setup", to: "/action-handoff", icon: "↗" },
  { key: "aiTestChat", title: "AI Test Chat", description: "Test the same reply engine used by WhatsApp.", cta: "Test", to: "/tenant/ai-chat", icon: "◌" },
  { key: "whatsAppSettings", title: "WhatsApp Settings", description: "Connect WhatsApp Cloud API.", cta: "Connect", to: "/tenant/whatsapp-settings", icon: "◍" },
  { key: "liveWhatsAppTest", title: "Live WhatsApp Test", description: "Send real WhatsApp messages and inspect logs.", cta: "View Logs", to: "/whatsapp-messages", icon: "▤" },
];

const statusEmoji = {
  completed: "\u2705",
  pending: "\u26A0\uFE0F",
};

function isMenuOptionReady(option: MenuOptionDto) {
  return Boolean(option.isEnabled && option.replyMessage?.trim());
}

function fallbackSetupItems(params: {
  progress: KnowledgeProgress | null;
  businessSetup: BusinessSetupDto | null;
  businessProfile: BusinessProfileDto | null;
  menuOptions: MenuOptionDto[];
  actionHandoff: ActionHandoffDto | null;
  whatsAppSettings: WhatsAppSettings | null;
}): Record<SetupStatusKey, boolean> {
  const total = params.progress?.totalQuestions ?? 0;
  const answered = params.progress?.answeredQuestions ?? 0;
  const businessSetupComplete = Boolean(params.businessSetup?.businessType && params.businessSetup.industry?.trim() && params.businessSetup.businessDescription?.trim());
  const businessProfileComplete = params.businessProfile ? isBusinessProfileComplete(params.businessProfile) : false;
  const trainingComplete = total > 0 && answered >= total;
  const trainingStarted = answered > 0;
  const menuOptionsComplete = params.menuOptions.filter(isMenuOptionReady).length >= 5;
  const actionComplete = Boolean(params.actionHandoff?.isEnabled && params.actionHandoff.actionUrl?.trim());
  const whatsAppConnected = Boolean(params.whatsAppSettings?.isConnected);

  return {
    businessSetup: businessSetupComplete,
    businessProfile: businessProfileComplete,
    aiTraining: trainingComplete,
    menuOptions: menuOptionsComplete,
    actionHandoff: actionComplete,
    aiTestChat: trainingStarted || menuOptionsComplete,
    whatsAppSettings: whatsAppConnected,
    liveWhatsAppTest: whatsAppConnected && menuOptionsComplete,
  };
}

function countCompleted(items: Record<SetupStatusKey, boolean>) {
  return Object.values(items).filter(Boolean).length;
}

export default function TenantDashboard() {
  const [progress, setProgress] = useState<KnowledgeProgress | null>(null);
  const [businessSetup, setBusinessSetup] = useState<BusinessSetupDto | null>(null);
  const [businessProfile, setBusinessProfile] = useState<BusinessProfileDto | null>(null);
  const [actionHandoff, setActionHandoff] = useState<ActionHandoffDto | null>(null);
  const [menuOptions, setMenuOptions] = useState<MenuOptionDto[]>([]);
  const [whatsAppSettings, setWhatsAppSettings] = useState<WhatsAppSettings | null>(null);
  const [setupStatus, setSetupStatus] = useState<DashboardSetupStatus | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadDashboard() {
      try {
        const [progressResult, businessResult, profileResult, menuResult, actionResult, whatsAppResult] = await Promise.allSettled([
          getProgress(),
          getBusinessSetup(),
          getBusinessProfile(),
          getMenuOptions(),
          getActionHandoff(),
          getWhatsAppSettings(),
        ]);

        const nextProgress = progressResult.status === "fulfilled" ? progressResult.value : null;
        const nextBusiness = businessResult.status === "fulfilled" ? businessResult.value : null;
        const nextProfile = profileResult.status === "fulfilled" ? profileResult.value : null;
        const nextMenuOptions = menuResult.status === "fulfilled" ? menuResult.value.options ?? [] : [];
        const nextAction = actionResult.status === "fulfilled" ? actionResult.value : null;
        const nextWhatsApp = whatsAppResult.status === "fulfilled" ? whatsAppResult.value : null;

        setProgress(nextProgress);
        setBusinessSetup(nextBusiness);
        setBusinessProfile(nextProfile);
        setMenuOptions(nextMenuOptions);
        setActionHandoff(nextAction);
        setWhatsAppSettings(nextWhatsApp);

        const fallbackItems = fallbackSetupItems({
          progress: nextProgress,
          businessSetup: nextBusiness,
          businessProfile: nextProfile,
          menuOptions: nextMenuOptions,
          actionHandoff: nextAction,
          whatsAppSettings: nextWhatsApp,
        });

        try {
          setSetupStatus(await getDashboardSetupStatus(fallbackItems));
        } catch (err) {
          setSetupStatus({ items: fallbackItems, completedCount: countCompleted(fallbackItems), totalCount: 8 });
          setError(getApiErrorMessage(err, "Could not load setup status. Showing local status."));
        }
      } finally {
        setLoading(false);
      }
    }

    loadDashboard();
  }, []);

  const total = progress?.totalQuestions ?? 0;
  const answered = progress?.answeredQuestions ?? 0;
  const unanswered = Math.max(total - answered, 0);
  const percent = progress?.completionPercentage ?? progress?.knowledgeCompletionPercentage ?? (total > 0 ? Math.round((answered / total) * 100) : 0);
  const statusItems = setupStatus?.items ?? fallbackSetupItems({ progress, businessSetup, businessProfile, menuOptions, actionHandoff, whatsAppSettings });
  const completedCount = setupStatus?.completedCount ?? countCompleted(statusItems);
  const totalCount = setupStatus?.totalCount ?? 8;
  const progressPercent = totalCount > 0 ? Math.round((completedCount / totalCount) * 100) : 0;
  const nextStep = checklistConfig.find((item) => !statusItems[item.key]);

  const checklist = useMemo(
    () => checklistConfig.map((item) => ({ ...item, completed: statusItems[item.key] })),
    [statusItems],
  );

  if (loading) return <LoadingSpinner label="Loading dashboard" />;

  return (
    <div className="space-y-6">
      <GlassCard className="overflow-hidden p-6 md:p-8">
        <div className="grid gap-6 lg:grid-cols-[1fr_21rem] lg:items-center">
          <div>
            <StatusBadge label="Premium setup cockpit" tone="info" />
            <h2 className="mt-4 max-w-4xl text-3xl font-black tracking-tight text-white md:text-4xl">Build a WhatsApp AI assistant for any business.</h2>
            <p className="mt-3 max-w-3xl text-sm leading-6 text-slate-300">Setup your business, create menu replies, test conversations, and connect WhatsApp Cloud API.</p>
            {nextStep ? <Link to={nextStep.to} className="mt-5 inline-flex rounded-xl border border-cyan-400/30 bg-cyan-400/10 px-4 py-3 text-sm font-black text-cyan-100 hover:bg-cyan-400/15">Next step: {nextStep.title}</Link> : null}
          </div>
          <div className="rounded-3xl border border-cyan-400/20 bg-gradient-to-br from-cyan-400/10 via-blue-500/10 to-purple-500/10 p-5 shadow-2xl shadow-cyan-950/20">
            <div className="flex items-center justify-between gap-4"><p className="text-sm font-black text-slate-300">Setup Progress</p><StatusBadge label={`${completedCount} / ${totalCount} Completed`} tone={completedCount === totalCount ? "success" : "info"} /></div>
            <div className="mt-5 h-3 overflow-hidden rounded-full bg-white/10"><div className="h-full rounded-full bg-gradient-to-r from-cyan-400 via-blue-400 to-purple-400" style={{ width: `${Math.min(progressPercent, 100)}%` }} /></div>
            <p className="mt-5 text-center text-5xl font-black text-white">{progressPercent}%</p>
          </div>
        </div>
      </GlassCard>

      <AlertMessage type="error" message={error} />

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
        {checklist.map((item) => (
          <GlassCard key={item.key} className={`p-4 ${item.completed ? "border-emerald-400/20" : "border-amber-400/20"}`}>
            <div className="flex items-start justify-between gap-3"><span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-2xl border border-white/10 bg-white/[0.06] text-lg text-cyan-100">{item.icon}</span><StatusBadge label={item.completed ? `Completed ${statusEmoji.completed}` : `Pending ${statusEmoji.pending}`} tone={item.completed ? "success" : "warning"} /></div>
            <h3 className="mt-4 text-sm font-black text-white">{item.title}</h3>
            <p className="mt-2 min-h-10 text-xs leading-5 text-slate-400">{item.description}</p>
            <Link to={item.to} className="mt-4 inline-flex rounded-xl border border-white/12 px-3 py-2 text-xs font-black text-slate-100 hover:bg-white/[0.06]">{item.completed ? "Review" : item.cta}</Link>
          </GlassCard>
        ))}
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <GlassCard className="p-5"><p className="text-sm font-bold text-slate-400">Knowledge Score</p><p className="mt-2 text-3xl font-black text-white">{percent}%</p></GlassCard>
        <GlassCard className="p-5"><p className="text-sm font-bold text-slate-400">Answered</p><p className="mt-2 text-3xl font-black text-white">{answered}/{total}</p></GlassCard>
        <GlassCard className="p-5"><p className="text-sm font-bold text-slate-400">Unanswered</p><p className="mt-2 text-3xl font-black text-white">{unanswered}</p></GlassCard>
      </div>

      <GlassCard className="p-5 md:p-6">
        <div className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between"><div><h3 className="text-2xl font-black text-white">Setup Flow</h3><p className="mt-1 text-sm text-slate-400">A clear path from business profile to live WhatsApp conversations.</p></div><StatusBadge label="Human-like flow enabled" tone="success" /></div>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
          {checklist.map((step, index) => (
            <div key={step.title} className="rounded-2xl border border-white/10 bg-white/[0.04] p-4">
              <span className="flex h-9 w-9 items-center justify-center rounded-full bg-cyan-400/15 text-sm font-black text-cyan-100">{index + 1}</span>
              <p className="mt-3 text-lg text-cyan-100">{step.icon}</p>
              <h4 className="mt-2 text-sm font-black text-white">{step.title}</h4>
              <p className="mt-2 min-h-14 text-xs leading-5 text-slate-400">{step.description}</p>
              <Link to={step.to} className="mt-3 inline-flex rounded-lg border border-white/10 px-3 py-2 text-xs font-bold text-slate-200 hover:bg-white/[0.06]">{step.completed ? "Review" : step.cta}</Link>
            </div>
          ))}
        </div>
      </GlassCard>

      <GlassCard className="p-5 md:p-6">
        <div className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between"><div><h3 className="text-2xl font-black text-white">Conversation Engine</h3><p className="mt-1 text-sm text-slate-400">The bot feels more natural because each menu choice starts a remembered flow.</p></div><StatusBadge label="Human-like flow enabled" tone="success" /></div>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-5">
          {["Menu Options show the first reply.", "Conversation Context remembers the customer's selected option.", "The bot asks follow-up questions.", "The bot summarizes the request.", "Staff handoff happens when needed."].map((item, index) => (
            <div key={item} className="rounded-2xl border border-white/10 bg-white/[0.04] p-4"><span className="flex h-8 w-8 items-center justify-center rounded-full bg-emerald-400/15 text-xs font-black text-emerald-100">{index + 1}</span><p className="mt-4 text-sm font-bold leading-6 text-slate-200">{item}</p></div>
          ))}
        </div>
      </GlassCard>

      <GlassCard className="p-5 md:p-6">
        <div className="mb-5"><h3 className="text-2xl font-black text-white">Retail Demo Suggestions</h3><p className="mt-1 text-sm text-slate-400">Quick copy examples for retail training answers.</p></div>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-5">
          {fallbackRetailSuggestions.map((suggestion) => <div key={suggestion.title} className="rounded-2xl border border-white/10 bg-white/[0.04] p-4"><h4 className="text-sm font-black text-white">{suggestion.title}</h4><p className="mt-2 text-xs leading-5 text-slate-400">{suggestion.answer}</p></div>)}
        </div>
      </GlassCard>
    </div>
  );
}

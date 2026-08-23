import { FormEvent, useEffect, useMemo, useState } from "react";
import { getApiErrorMessage } from "../api/axiosClient";
import { fallbackRetailSuggestions, getRetailSuggestions } from "../api/demoApi";
import { getAnswers, getQuestions, saveAnswers } from "../api/knowledgeApi";
import {
  generateDraftAnswers,
  type DraftAnswer,
  type GenerateDraftAnswersPayload,
  type GenerateDraftAnswersResult,
} from "../api/tenantAnswersApi";
import AlertMessage from "../components/AlertMessage";
import LoadingSpinner from "../components/LoadingSpinner";
import GlassCard from "../components/ui/GlassCard";
import StatusBadge from "../components/ui/StatusBadge";
import type { RetailSuggestion } from "../types/demo";
import type { KnowledgeAnswer, KnowledgeQuestion } from "../types/knowledge";

const categoryOrder = ["Business Basic Details", "Working Hours", "Products and Services", "Pricing", "Booking and Orders", "Payment", "Delivery or Service Area", "Customer Support", "Business Policies", "AI Reply Style"];

const initialGenerateForm: GenerateDraftAnswersPayload = {
  businessName: "",
  businessType: "",
  location: "",
  contactNumber: "",
  openingHours: "",
  mainProductsOrServices: "",
  deliveryInfo: "",
  paymentMethods: "",
  extraNotes: "",
  overwriteExisting: false,
};

const generateFields: Array<{ name: keyof Omit<GenerateDraftAnswersPayload, "overwriteExisting">; label: string; placeholder: string; multiline?: boolean }> = [
  { name: "businessName", label: "Business Name", placeholder: "ABC Business" },
  { name: "businessType", label: "Business Type", placeholder: "Restaurant, hotel, salon..." },
  { name: "location", label: "Location", placeholder: "Jaffna" },
  { name: "contactNumber", label: "Contact Number", placeholder: "0787745465" },
  { name: "openingHours", label: "Opening Hours", placeholder: "Monday to Saturday, 9 AM to 6 PM" },
  { name: "mainProductsOrServices", label: "Main Products or Services", placeholder: "List your main offers, packages, or services", multiline: true },
  { name: "deliveryInfo", label: "Delivery Info", placeholder: "Delivery areas, fees, timing", multiline: true },
  { name: "paymentMethods", label: "Payment Methods", placeholder: "Cash, bank transfer, card..." },
  { name: "extraNotes", label: "Extra Notes", placeholder: "Anything important the AI should know", multiline: true },
];

function questionId(question: KnowledgeQuestion) {
  return question.questionId ?? question.id ?? 0;
}

function extractDraftMessage(result: GenerateDraftAnswersResult) {
  return Array.isArray(result) ? "" : result.message ?? "";
}

function dedupeQuestions(questions: KnowledgeQuestion[]) {
  const seen = new Set<string>();
  return questions.filter((question) => {
    const key = question.questionText.trim().toLowerCase();
    if (!key || seen.has(key)) return false;
    seen.add(key);
    return true;
  });
}

function extractDraftAnswers(result: GenerateDraftAnswersResult): DraftAnswer[] {
  const answers = Array.isArray(result) ? result : result.answers ?? result.draftAnswers ?? result.generatedAnswers ?? [];
  return answers
    .map((answer) => ({ questionId: Number(answer.questionId), answerText: answer.answerText ?? answer.answer ?? answer.response ?? "" }))
    .filter((answer) => Number.isFinite(answer.questionId) && answer.questionId > 0 && answer.answerText.trim());
}

export default function BusinessQuestionsForm() {
  const [questions, setQuestions] = useState<KnowledgeQuestion[]>([]);
  const [retailSuggestions, setRetailSuggestions] = useState<RetailSuggestion[]>(fallbackRetailSuggestions);
  const [answers, setAnswers] = useState<Record<number, string>>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [search, setSearch] = useState("");
  const [generateModalOpen, setGenerateModalOpen] = useState(false);
  const [generateForm, setGenerateForm] = useState<GenerateDraftAnswersPayload>(initialGenerateForm);
  const [generating, setGenerating] = useState(false);
  const [generateError, setGenerateError] = useState("");
  const [generationSlow, setGenerationSlow] = useState(false);

  useEffect(() => {
    async function loadKnowledge() {
      try {
        const [questionData, answerData, suggestionData] = await Promise.all([
          getQuestions(),
          getAnswers(),
          getRetailSuggestions().catch(() => fallbackRetailSuggestions),
        ]);
        const existingAnswers = answerData.reduce<Record<number, string>>((acc, answer) => {
          acc[answer.questionId] = answer.answerText ?? "";
          return acc;
        }, {});
        setQuestions(dedupeQuestions(questionData));
        setAnswers(existingAnswers);
        setRetailSuggestions(suggestionData);
      } catch (err) {
        setError(getApiErrorMessage(err, "Unable to load business questions."));
      } finally {
        setLoading(false);
      }
    }

    loadKnowledge();
  }, []);

  const answeredCount = useMemo(() => questions.filter((question) => answers[questionId(question)]?.trim()).length, [answers, questions]);
  const percent = questions.length > 0 ? Math.round((answeredCount / questions.length) * 100) : 0;

  const groupedQuestions = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();
    const groups = new Map<string, KnowledgeQuestion[]>();
    questions
      .filter((question) => !normalizedSearch || question.questionText.toLowerCase().includes(normalizedSearch) || question.category.toLowerCase().includes(normalizedSearch))
      .forEach((question) => {
        const category = question.category || "Business Basic Details";
        groups.set(category, [...(groups.get(category) ?? []), question]);
      });

    return [...groups.entries()].sort(([a], [b]) => {
      const aIndex = categoryOrder.indexOf(a);
      const bIndex = categoryOrder.indexOf(b);
      return (aIndex === -1 ? 999 : aIndex) - (bIndex === -1 ? 999 : bIndex);
    });
  }, [questions, search]);

  const updateGenerateField = <Field extends keyof GenerateDraftAnswersPayload>(field: Field, value: GenerateDraftAnswersPayload[Field]) => {
    setGenerateForm((current) => ({ ...current, [field]: value }));
  };

  const openGenerateModal = () => {
    setGenerateError("");
    setGenerationSlow(false);
    setGenerateModalOpen(true);
  };

  const closeGenerateModal = () => {
    if (generating) return;
    setGenerateModalOpen(false);
    setGenerateError("");
    setGenerationSlow(false);
  };

  const handleGenerateAnswers = async (event: FormEvent) => {
    event.preventDefault();
    setGenerateError("");
    setGenerationSlow(false);
    setError("");
    setSuccess("");
    setGenerating(true);
    const slowGenerationTimer = window.setTimeout(() => setGenerationSlow(true), 30000);

    try {
      const result = await generateDraftAnswers(generateForm);
      const draftAnswers = extractDraftAnswers(result);
      setAnswers((current) => {
        const next = { ...current };
        draftAnswers.forEach((answer) => {
          const existingAnswer = next[answer.questionId]?.trim();
          if (generateForm.overwriteExisting || !existingAnswer) next[answer.questionId] = answer.answerText;
        });
        return next;
      });
      setGenerateModalOpen(false);
      setSuccess(extractDraftMessage(result) || "Draft answers filled. Please review and save.");
    } catch (err) {
      setGenerateError(getApiErrorMessage(err, "AI generation failed. Please try again."));
    } finally {
      window.clearTimeout(slowGenerationTimer);
      setGenerationSlow(false);
      setGenerating(false);
    }
  };

  const copySuggestion = async (suggestion: RetailSuggestion) => {
    setError("");
    setSuccess("");
    try {
      await navigator.clipboard.writeText(suggestion.answer);
      setSuccess(`${suggestion.title} copied. Paste it into the matching answer field and save.`);
    } catch {
      setError("Could not copy suggestion. Please select the text manually.");
    }
  };

  const handleSave = async () => {
    setError("");
    setSuccess("");
    const payload: KnowledgeAnswer[] = questions
      .map((question) => ({ questionId: questionId(question), answerText: answers[questionId(question)]?.trim() ?? "" }))
      .filter((answer) => answer.questionId > 0 && answer.answerText.length > 0);

    if (payload.length === 0) {
      setError("Please answer at least one question before saving.");
      return;
    }

    setSaving(true);
    try {
      await saveAnswers(payload);
      setSuccess("Saved successfully ✅");
    } catch (err) {
      setError(getApiErrorMessage(err, "Unable to save answers."));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading business questions" />;

  return (
    <div className="space-y-6">
      <div>
        <StatusBadge label="AI training" tone="success" />
        <h2 className="mt-4 text-3xl font-black text-white">Train your AI assistant</h2>
        <p className="mt-2 max-w-3xl text-sm leading-6 text-slate-400">Answer business questions so AI can reply to customers correctly.</p>
      </div>

      <AlertMessage type="success" message={success} />
      <AlertMessage type="error" message={error} />

      <GlassCard className="sticky top-20 z-10 p-4">
        <div className="grid gap-4 lg:grid-cols-[1fr_auto_auto] lg:items-center">
          <div>
            <div className="mb-2 flex items-center justify-between text-sm font-black text-slate-200"><span>{answeredCount}/{questions.length} answered</span><span>{percent}%</span></div>
            <div className="h-3 overflow-hidden rounded-full bg-white/10"><div className="h-full rounded-full bg-gradient-to-r from-[#25D366] to-blue-400" style={{ width: `${percent}%` }} /></div>
          </div>
          <input value={search} onChange={(event) => setSearch(event.target.value)} className="rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder="Search questions..." />
          <div className="flex flex-col gap-3 sm:flex-row">
            <button type="button" onClick={openGenerateModal} className="rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-4 py-3 text-sm font-black text-emerald-100 hover:bg-emerald-400/15">AI Auto Generate Answers</button>
            <button type="button" onClick={handleSave} disabled={saving} className="rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">{saving ? "Saving answers..." : "Save Answers"}</button>
          </div>
        </div>
      </GlassCard>

      <GlassCard className="p-5 md:p-6">
        <div className="mb-5 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <h3 className="text-2xl font-black text-white">Retail Demo Suggestions</h3>
            <p className="mt-1 text-sm text-slate-400">Copy a ready-made retail answer, paste it into the matching question, then save.</p>
          </div>
          <StatusBadge label="Retail shop examples" tone="info" />
        </div>
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-5">
          {retailSuggestions.map((suggestion) => (
            <div key={suggestion.title} className="flex flex-col rounded-2xl border border-white/10 bg-slate-950/30 p-4">
              <h4 className="text-sm font-black text-white">{suggestion.title}</h4>
              <p className="mt-2 flex-1 text-xs leading-5 text-slate-400">{suggestion.answer}</p>
              <button
                type="button"
                onClick={() => void copySuggestion(suggestion)}
                className="mt-4 rounded-xl border border-emerald-400/30 bg-emerald-400/10 px-3 py-2 text-xs font-black text-emerald-100 hover:bg-emerald-400/15"
              >
                Copy Answer
              </button>
            </div>
          ))}
        </div>
      </GlassCard>

      {questions.length === 0 ? (
        <GlassCard className="p-8 text-center"><h3 className="text-lg font-black text-white">Start training your AI by answering common business questions.</h3><p className="mt-2 text-sm text-slate-400">No questions found yet.</p></GlassCard>
      ) : groupedQuestions.length === 0 ? (
        <GlassCard className="p-8 text-center text-slate-400">No questions match your search.</GlassCard>
      ) : (
        groupedQuestions.map(([category, items]) => (
          <GlassCard key={category} className="overflow-hidden">
            <div className="border-b border-white/10 px-5 py-4"><h3 className="text-xl font-black text-white">{category}</h3></div>
            <div className="grid gap-4 p-5">
              {items.sort((a, b) => (a.displayOrder ?? questionId(a)) - (b.displayOrder ?? questionId(b))).map((question) => {
                const id = questionId(question);
                return (
                  <label key={id} className="rounded-2xl border border-white/10 bg-slate-950/30 p-4">
                    <span className="text-sm font-bold text-slate-200">{question.questionText}</span>
                    <textarea value={answers[id] ?? ""} onChange={(event) => setAnswers((current) => ({ ...current, [id]: event.target.value }))} className="mt-3 min-h-24 w-full rounded-xl border border-white/12 bg-white/[0.05] px-4 py-3 text-white outline-none ring-blue-400/20 transition placeholder:text-slate-500 focus:border-blue-400 focus:ring-4" placeholder="Type your answer..." />
                  </label>
                );
              })}
            </div>
          </GlassCard>
        ))
      )}

      {generateModalOpen ? (
        <div className="fixed inset-0 z-50 flex items-end justify-center bg-slate-950/75 px-4 py-4 backdrop-blur-sm sm:items-center">
          <div className="max-h-[92vh] w-full max-w-3xl overflow-y-auto rounded-3xl border border-white/12 bg-[#07111F]/95 shadow-2xl shadow-slate-950/60 glass-scrollbar">
            <form onSubmit={handleGenerateAnswers}>
              <div className="border-b border-white/10 px-5 py-5 sm:px-6">
                <h3 className="text-2xl font-black text-white">AI Auto Generate Answers</h3>
                <p className="mt-1 text-sm text-slate-400">Add business details to draft answers. You can edit everything before saving.</p>
              </div>
              <div className="space-y-5 px-5 py-5 sm:px-6">
                <AlertMessage type="error" message={generateError} />
                {generating ? <div className="rounded-xl border border-indigo-400/30 bg-indigo-400/10 px-4 py-3 text-sm font-bold text-indigo-100"><p>Generating answers... This may take up to 60 seconds.</p>{generationSlow ? <p className="mt-1 text-amber-100">Still generating... please wait.</p> : null}</div> : null}
                <div className="grid gap-4 md:grid-cols-2">
                  {generateFields.map((field) => (
                    <label key={field.name} className={field.multiline ? "block md:col-span-2" : "block"}>
                      <span className="text-sm font-bold text-slate-200">{field.label}</span>
                      {field.multiline ? <textarea value={generateForm[field.name]} onChange={(event) => updateGenerateField(field.name, event.target.value)} disabled={generating} className="mt-2 min-h-24 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4 disabled:opacity-60" placeholder={field.placeholder} /> : <input type="text" value={generateForm[field.name]} onChange={(event) => updateGenerateField(field.name, event.target.value)} disabled={generating} className="mt-2 w-full rounded-xl border border-white/12 bg-slate-950/40 px-4 py-3 text-white outline-none ring-blue-400/20 placeholder:text-slate-500 focus:border-blue-400 focus:ring-4 disabled:opacity-60" placeholder={field.placeholder} />}
                    </label>
                  ))}
                </div>
                <button
                  type="button"
                  role="switch"
                  aria-checked={generateForm.overwriteExisting}
                  disabled={generating}
                  onClick={() => updateGenerateField("overwriteExisting", !generateForm.overwriteExisting)}
                  className="flex w-full items-center justify-between gap-4 rounded-xl border border-white/10 bg-white/[0.04] p-4 text-left transition hover:bg-white/[0.07] disabled:opacity-60"
                >
                  <span>
                    <span className="block text-sm font-black text-white">Overwrite existing answers</span>
                    <span className="mt-1 block text-sm text-slate-400">Leave off to fill only empty answer fields.</span>
                  </span>
                  <span
                    className={`relative flex h-7 w-14 shrink-0 items-center rounded-full border p-1 transition ${
                      generateForm.overwriteExisting
                        ? "border-[#25D366]/60 bg-[#25D366]/25"
                        : "border-white/15 bg-slate-950/60"
                    }`}
                  >
                    <span
                      className={`h-5 w-5 rounded-full shadow-lg transition ${
                        generateForm.overwriteExisting
                          ? "translate-x-7 bg-[#25D366] shadow-emerald-950/40"
                          : "translate-x-0 bg-slate-400 shadow-slate-950/40"
                      }`}
                    />
                  </span>
                </button>
              </div>
              <div className="flex flex-col-reverse gap-3 border-t border-white/10 px-5 py-4 sm:flex-row sm:justify-end sm:px-6">
                <button type="button" onClick={closeGenerateModal} disabled={generating} className="rounded-xl border border-white/12 px-5 py-3 text-sm font-black text-slate-200 hover:bg-white/[0.06] disabled:opacity-60">Cancel</button>
                <button type="submit" disabled={generating} className="rounded-xl bg-gradient-to-r from-blue-500 via-indigo-500 to-purple-500 px-5 py-3 text-sm font-black text-white shadow-2xl shadow-indigo-950/30 disabled:opacity-70">{generating ? "Generating answers..." : "Generate Answers"}</button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}








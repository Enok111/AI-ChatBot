import axiosClient from "./axiosClient";
import type { RetailSuggestion } from "../types/demo";

export const fallbackRetailSuggestions: RetailSuggestion[] = [
  {
    title: "Warranty Info",
    answer: "Most products come with brand or shop warranty depending on the item. Please ask staff to confirm warranty before purchase.",
  },
  {
    title: "Delivery Info",
    answer: "Delivery is available within the local area. Delivery fee depends on customer location. Store pickup is also available.",
  },
  {
    title: "Payment Methods",
    answer: "We accept cash, bank transfer, and card payments.",
  },
  {
    title: "Repair Support",
    answer: "We provide basic mobile repair support and can guide customers based on the issue.",
  },
  {
    title: "Stock Availability",
    answer: "Stock changes daily. Please tell us the product model and our staff will confirm availability.",
  },
];

function normalizeSuggestions(data: unknown) {
  const list = Array.isArray(data)
    ? data
    : data && typeof data === "object"
      ? ((data as Record<string, unknown>).suggestions ?? (data as Record<string, unknown>).items ?? (data as Record<string, unknown>).data)
      : [];

  if (!Array.isArray(list)) return fallbackRetailSuggestions;

  const suggestions = list
    .map((item) => {
      if (typeof item === "string") return { title: "Retail Suggestion", answer: item };
      const record = item as Record<string, unknown>;
      return {
        title: String(record.title ?? record.name ?? record.category ?? "Retail Suggestion"),
        answer: String(record.answer ?? record.text ?? record.value ?? record.message ?? ""),
      };
    })
    .filter((item) => item.answer.trim());

  return suggestions.length ? suggestions : fallbackRetailSuggestions;
}

export async function getRetailSuggestions() {
  const response = await axiosClient.get<unknown>("/api/demo/retail-suggestions");
  return normalizeSuggestions(response.data);
}

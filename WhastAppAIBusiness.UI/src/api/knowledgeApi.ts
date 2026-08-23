import axiosClient from "./axiosClient";
import type { KnowledgeAnswer, KnowledgeProgress, KnowledgeQuestion } from "../types/knowledge";

export async function getQuestions() {
  const response = await axiosClient.get<KnowledgeQuestion[]>("/api/business-knowledge/questions");
  return response.data;
}

export async function saveAnswers(payload: KnowledgeAnswer[]) {
  const response = await axiosClient.post("/api/business-knowledge/answers", payload);
  return response.data;
}

export async function getAnswers() {
  const response = await axiosClient.get<KnowledgeAnswer[]>("/api/business-knowledge/answers");
  return response.data;
}

export async function getProgress() {
  const response = await axiosClient.get<KnowledgeProgress>("/api/business-knowledge/progress");
  return response.data;
}

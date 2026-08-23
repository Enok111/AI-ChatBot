import axiosClient from "./axiosClient";

export interface GenerateDraftAnswersPayload {
  businessName: string;
  businessType: string;
  location: string;
  contactNumber: string;
  openingHours: string;
  mainProductsOrServices: string;
  deliveryInfo: string;
  paymentMethods: string;
  extraNotes: string;
  overwriteExisting: boolean;
}

export interface DraftAnswer {
  questionId: number;
  answerText: string;
  answer?: string;
  response?: string;
}

export interface GenerateDraftAnswersResponse {
  message?: string;
  answers?: DraftAnswer[];
  draftAnswers?: DraftAnswer[];
  generatedAnswers?: DraftAnswer[];
}

export type GenerateDraftAnswersResult = DraftAnswer[] | GenerateDraftAnswersResponse;

export async function generateDraftAnswers(payload: GenerateDraftAnswersPayload) {
  const response = await axiosClient.post<GenerateDraftAnswersResult>(
    "/api/tenant-answers/generate-draft",
    payload,
  );
  return response.data;
}


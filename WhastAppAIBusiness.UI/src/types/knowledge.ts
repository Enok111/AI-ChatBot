export interface BusinessQuestionDto {
  questionId: number;
  id?: number;
  questionText: string;
  category: string;
  displayOrder?: number;
}

export interface BusinessAnswerDto {
  questionId: number;
  answerText: string;
}

export type KnowledgeQuestion = BusinessQuestionDto;
export type KnowledgeAnswer = BusinessAnswerDto;

export interface KnowledgeProgress {
  totalQuestions: number;
  answeredQuestions: number;
  completionPercentage?: number;
  knowledgeCompletionPercentage?: number;
}

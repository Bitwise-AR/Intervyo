import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

export interface Topic {
  id: string;
  name: string;
  description: string;
  isActive?: boolean;
  createdAt?: string;
  questionCount?: number;
  questions?: number;
}

export interface TopicStats {
  topicId: string;
  topicName: string;
  totalQuestions: number;
  totalAttempts: number;
  completedAttempts: number;
  averagePercentage: number;
  lastAttemptAt?: string;
}

export interface Question {
  id: string;
  topicId: string;
  text: string;
  difficultyLevel: number;
  options: { id?: string; text: string; isCorrect?: boolean }[];
}

@Injectable({ providedIn: 'root' })
export class AssessmentService {
  private http = inject(HttpClient);

  getTopics() {
    return this.http.get<Topic[]>(`${environment.apiBaseUrl}/assessments/topics`);
  }

  getTopic(topicId: string) {
    return this.http.get<Topic>(`${environment.apiBaseUrl}/assessments/topics/${topicId}`);
  }

  createTopic(data: any) {
    return this.http.post(`${environment.apiBaseUrl}/assessments/topics`, data);
  }

  updateTopic(topicId: string, data: any) {
    return this.http.put<Topic>(`${environment.apiBaseUrl}/assessments/topics/${topicId}`, data);
  }

  getTopicStats(topicId: string) {
    return this.http.get<TopicStats>(`${environment.apiBaseUrl}/assessments/topics/${topicId}/stats`);
  }

  getQuestionsByTopic(topicId: string) {
    return this.http.get<Question[]>(`${environment.apiBaseUrl}/assessments/topics/${topicId}/questions`);
  }

  createQuestion(data: any) {
    return this.http.post(`${environment.apiBaseUrl}/assessments/questions`, data);
  }

  updateQuestion(questionId: string, data: any) {
    return this.http.put<Question>(`${environment.apiBaseUrl}/assessments/questions/${questionId}`, data);
  }

  deleteQuestion(questionId: string) {
    return this.http.delete(`${environment.apiBaseUrl}/assessments/questions/${questionId}`);
  }

  deactivateTopic(topicId: string) {
    return this.http.post<Topic>(`${environment.apiBaseUrl}/assessments/topics/${topicId}/deactivate`, {});
  }

  activateTopic(topicId: string) {
    return this.http.post<Topic>(`${environment.apiBaseUrl}/assessments/topics/${topicId}/activate`, {});
  }

  deleteTopic(topicId: string) {
    return this.http.delete(`${environment.apiBaseUrl}/assessments/topics/${topicId}`);
  }

  startAttempt(userId: string, topicId: string) {
    return this.http.post<{ attemptId: string }>(`${environment.apiBaseUrl}/assessments/attempts`, { userId, topicId });
  }

  submitAttempt(attemptId: string, payload: any) {
    return this.http.post(`${environment.apiBaseUrl}/assessments/attempts/${attemptId}/submit`, payload);
  }

  getResult(attemptId: string) {
    return this.http.get(`${environment.apiBaseUrl}/assessments/attempts/${attemptId}/result`);
  }

  getUserResults(userId: string) {
    return this.http.get<any[]>(`${environment.apiBaseUrl}/assessments/attempts/user/${userId}/results`);
  }

  generateCustomAssessment(payload: { targetRole: string; skills: string; numberOfQuestions: number; userId: string }) {
    return this.http.post<{ attemptId: string; questions: Question[] }>(`${environment.apiBaseUrl}/assessments/custom-test`, payload);
  }
}

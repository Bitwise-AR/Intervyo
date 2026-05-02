import { CommonModule } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { AssessmentService } from '../../core/services/assessment.service';
import { AuthService } from '../../core/services/auth.service';

type HistoryItem = {
  id: string;
  kind: 'assessment' | 'interview';
  userId?: string;
  title: string;
  date: string;
  score: number;
  summary: string;
  details: string[];
  proctorWarnings?: number;
  autoSubmittedByProctor?: boolean;
};

@Component({
  selector: 'app-history',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './history.component.html',
  styleUrls: ['./history.component.css']
})
export class HistoryComponent implements OnInit {
  private assessmentService = inject(AssessmentService);
  private authService = inject(AuthService);

  activeTab: 'all' | 'assessment' | 'interview' = 'all';
  items: HistoryItem[] = [];
  loading = false;

  ngOnInit() {
    const saved = this.readSavedHistory();
    this.items = this.sortItems(saved);
    this.loadAssessmentResults();
  }

  get filteredItems() {
    return this.activeTab === 'all'
      ? this.items
      : this.items.filter(item => item.kind === this.activeTab);
  }

  setTab(tab: 'all' | 'assessment' | 'interview') {
    this.activeTab = tab;
  }

  private readSavedHistory(): HistoryItem[] {
    const userId = this.authService.getCurrentUserSnapshot()?.id;
    if (!userId) {
      return [];
    }

    try {
      const scoped = JSON.parse(localStorage.getItem(this.historyKey(userId)) || '[]');
      return scoped.filter((item: HistoryItem) => !item.userId || item.userId === userId);
    } catch {
      return [];
    }
  }

  private loadAssessmentResults() {
    const user = this.authService.getCurrentUserSnapshot();
    if (!user?.id) {
      return;
    }

    this.loading = true;
    this.assessmentService.getUserResults(user.id).subscribe({
      next: (results) => {
        const assessmentItems = (results || []).map(result => this.mapAssessmentResult(result));
        const localInterviewItems = this.items.filter(item => item.kind === 'interview');
        const localAssessmentItems = this.items.filter(item =>
          item.kind === 'assessment' && !assessmentItems.some(remote => remote.id === item.id)
        );
        this.items = this.sortItems([...assessmentItems, ...localAssessmentItems, ...localInterviewItems]);
        this.persistHistory(this.items);
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });
  }

  private mapAssessmentResult(result: any): HistoryItem {
    const percentage = Math.round(Number(result.percentage || 0));
    const score = Number(result.score || 0);
    const totalQuestions = Number(result.totalQuestions || 0);
    return {
      id: `assessment-${result.attemptId}`,
      kind: 'assessment',
      userId: result.userId,
      title: result.topicName || 'Assessment',
      date: result.completedAt || result.startedAt || new Date().toISOString(),
      score: percentage,
      summary: this.assessmentSummary(result, score, totalQuestions, percentage),
      details: [
        `${totalQuestions} questions attempted`,
        `${score} correct answers`,
        ...(Number(result.proctorWarnings || 0) > 0 ? [`${result.proctorWarnings} proctor warning${Number(result.proctorWarnings) === 1 ? '' : 's'} recorded`] : []),
        result.autoSubmittedByProctor ? 'Automatically submitted after repeated focus violations.' : '',
        percentage >= 70 ? 'Strong result. Keep practicing for consistency.' : 'Review the topic and try another attempt.'
      ].filter(Boolean),
      proctorWarnings: Number(result.proctorWarnings || 0),
      autoSubmittedByProctor: !!result.autoSubmittedByProctor
    };
  }

  private sortItems(items: HistoryItem[]) {
    return items.sort((a, b) => new Date(b.date).getTime() - new Date(a.date).getTime());
  }

  private persistHistory(items: HistoryItem[]) {
    const userId = this.authService.getCurrentUserSnapshot()?.id;
    if (!userId) {
      return;
    }

    try {
      localStorage.setItem(this.historyKey(userId), JSON.stringify(items.slice(0, 50)));
    } catch {
      undefined;
    }
  }

  private historyKey(userId: string) {
    return `mockmasterHistory:${userId}`;
  }

  private assessmentSummary(result: any, score: number, totalQuestions: number, percentage: number) {
    const base = `${score} of ${totalQuestions} correct (${percentage}%).`;
    if (result.autoSubmittedByProctor) {
      return `${base} Auto-submitted after ${result.proctorWarnings || 3} proctor warnings.`;
    }
    if (Number(result.proctorWarnings || 0) > 0) {
      return `${base} ${result.proctorWarnings} proctor warning${Number(result.proctorWarnings) === 1 ? '' : 's'} recorded.`;
    }
    return base;
  }
}

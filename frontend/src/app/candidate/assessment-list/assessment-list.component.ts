import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink, Router } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AssessmentService } from '../../core/services/assessment.service';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-assessment-list',
  standalone: true,
  imports: [CommonModule, RouterLink, FormsModule],
  templateUrl: './assessment-list.component.html',
  styleUrls: ['./assessment-list.component.css']
})
export class AssessmentListComponent implements OnInit {
  assessmentService = inject(AssessmentService);
  authService = inject(AuthService);
  router = inject(Router);

  topics: any[] = [];
  loading = true;
  searchTerm = '';
  difficultyFilter: 'all' | 'easy' | 'medium' | 'hard' = 'all';

  ngOnInit() {
    this.fetchTopics();
  }

  fetchTopics() {
    this.assessmentService.getTopics().subscribe({
      next: (data) => {
        const requests = data.map((topic, index) =>
          this.assessmentService.getQuestionsByTopic(topic.id).pipe(
            map(questions => ({
              ...topic,
              difficulty: this.getDifficultyFromQuestions(questions),
              questions: topic.questionCount || questions.length || 0,
              theme: ['lavender', 'pink', 'sand'][index % 3],
              icon: this.getIcon(topic.name)
            })),
            catchError(() => of({
              ...topic,
              difficulty: 'Easy',
              questions: topic.questionCount || 0,
              theme: ['lavender', 'pink', 'sand'][index % 3],
              icon: this.getIcon(topic.name)
            }))
          )
        );

        forkJoin(requests.length ? requests : [of(null)]).subscribe({
          next: topics => {
            this.topics = topics.filter(Boolean);
            this.loading = false;
          },
          error: () => {
            this.topics = [];
            this.loading = false;
          }
        });
      },
      error: () => this.loading = false
    });
  }

  get filteredTopics() {
    const term = this.searchTerm.trim().toLowerCase();
    return this.topics.filter(topic => {
      const matchesDifficulty = this.difficultyFilter === 'all' || topic.difficulty.toLowerCase() === this.difficultyFilter;
      const matchesSearch = !term ||
        topic.name.toLowerCase().includes(term) ||
        topic.description.toLowerCase().includes(term) ||
        topic.difficulty.toLowerCase().includes(term);

      return matchesDifficulty && matchesSearch;
    });
  }

  startAssessment(topicId: string) {
    const user = this.authService.getCurrentUserSnapshot();
    if (!user?.id) {
      this.router.navigate(['/auth/login']);
      return;
    }

    document.documentElement.requestFullscreen?.().catch(() => undefined);
    this.assessmentService.startAttempt(user.id, topicId).subscribe(res => {
      this.router.navigate(['/candidate/assessments', res.attemptId], { queryParams: { topic: topicId } });
    });
  }

  private getIcon(name: string) {
    return (name || 'AS')
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map(part => part[0]?.toUpperCase())
      .join('') || 'AS';
  }

  private getDifficultyFromQuestions(questions: any[]) {
    if (!questions?.length) {
      return 'Easy';
    }

    const average = questions.reduce((sum, question) => sum + Number(question.difficultyLevel || 1), 0) / questions.length;
    if (average >= 2.5) {
      return 'Hard';
    }
    if (average >= 1.5) {
      return 'Medium';
    }
    return 'Easy';
  }
}

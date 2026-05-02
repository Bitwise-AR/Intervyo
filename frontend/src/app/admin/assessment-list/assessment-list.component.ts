import { CommonModule } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AssessmentService, Topic, TopicStats } from '../../core/services/assessment.service';

@Component({
  selector: 'app-admin-assessment-list',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './assessment-list.component.html',
  styleUrls: ['./assessment-list.component.css']
})
export class AdminAssessmentListComponent implements OnInit {
  private assessmentService = inject(AssessmentService);

  topics: Topic[] = [];
  filteredTopics: Topic[] = [];
  selectedStats: TopicStats | null = null;
  selectedStatsTopicId = '';
  searchTerm = '';
  loading = true;
  error = '';
  statsLoading = false;
  workingTopicId = '';

  ngOnInit() {
    this.loadTopics();
  }

  loadTopics() {
    this.loading = true;
    this.error = '';
    this.assessmentService.getTopics().subscribe({
      next: topics => {
        this.topics = topics;
        this.applyFilter();
        this.loading = false;
      },
      error: () => {
        this.error = 'Assessments could not be loaded. Please make sure the backend services are running.';
        this.loading = false;
      }
    });
  }

  applyFilter() {
    const term = this.searchTerm.trim().toLowerCase();
    this.filteredTopics = term
      ? this.topics.filter(topic =>
          topic.name.toLowerCase().includes(term) ||
          topic.description?.toLowerCase().includes(term)
        )
      : [...this.topics];
  }

  showStats(topic: Topic) {
    this.selectedStatsTopicId = topic.id;
    this.statsLoading = true;
    this.selectedStats = null;
    this.assessmentService.getTopicStats(topic.id).subscribe({
      next: stats => {
        this.selectedStats = stats;
        this.statsLoading = false;
      },
      error: () => {
        this.error = 'Assessment stats could not be loaded.';
        this.statsLoading = false;
      }
    });
  }

  getQuestionCount(topic: Topic) {
    return topic.questionCount ?? topic.questions ?? 0;
  }

  getDuration(topic: Topic) {
    return Math.max(15, this.getQuestionCount(topic) * 5);
  }

  toggleActive(topic: Topic) {
    const action = topic.isActive === false
      ? this.assessmentService.activateTopic(topic.id)
      : this.assessmentService.deactivateTopic(topic.id);

    this.workingTopicId = topic.id;
    action.subscribe({
      next: updated => {
        this.recordAdminActivity(
          updated.isActive === false ? 'Assessment deactivated' : 'Assessment activated',
          updated.name,
          'assessment'
        );
        this.topics = this.topics.map(item => item.id === updated.id ? updated : item);
        this.applyFilter();
        this.workingTopicId = '';
      },
      error: () => {
        this.error = 'Assessment status could not be changed.';
        this.workingTopicId = '';
      }
    });
  }

  deleteTopic(topic: Topic) {
    if (!confirm(`Delete "${topic.name}"? This permanently removes the assessment and its questions.`)) {
      return;
    }

    this.workingTopicId = topic.id;
    this.assessmentService.deleteTopic(topic.id).subscribe({
      next: () => {
        this.recordAdminActivity('Assessment deleted', topic.name, 'assessment');
        this.topics = this.topics.filter(item => item.id !== topic.id);
        this.applyFilter();
        this.workingTopicId = '';
      },
      error: () => {
        this.error = 'Assessment could not be deleted.';
        this.workingTopicId = '';
      }
    });
  }

  private recordAdminActivity(title: string, description: string, type: string) {
    const key = 'adminActivityLog';
    const current = JSON.parse(localStorage.getItem(key) || '[]');
    localStorage.setItem(key, JSON.stringify([
      { id: `${Date.now()}-${Math.random()}`, title, description, type, timestamp: new Date().toISOString() },
      ...current
    ].slice(0, 50)));
  }
}

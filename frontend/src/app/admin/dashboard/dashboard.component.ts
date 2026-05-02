import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink, Router } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AuthService } from '../../core/services/auth.service';
import { AdminService, AdminUser } from '../../core/services/admin.service';
import { AssessmentService, Topic } from '../../core/services/assessment.service';
import { AnalyticsService } from '../../core/services/analytics.service';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {
  authService = inject(AuthService);
  adminService = inject(AdminService);
  assessmentService = inject(AssessmentService);
  analyticsService = inject(AnalyticsService);
  route = inject(ActivatedRoute);
  router = inject(Router);

  stats = {
    totalUsers: 0,
    activeAssessments: 0,
    admins: 0,
    deactivated: 0
  };

  topics: Topic[] = [];
  filteredTopics: Topic[] = [];
  users: AdminUser[] = [];
  recentActivity: any[] = [];
  loading = true;
  error = '';
  searchTerm = '';

  ngOnInit() {
    this.fetchDashboard();
    this.route.queryParamMap.subscribe(params => {
      this.searchTerm = params.get('q') || '';
      this.applyFilter();
    });
  }

  fetchDashboard() {
    this.loading = true;
    this.error = '';

    forkJoin({
      users: this.adminService.getUsers(),
      topics: this.assessmentService.getTopics(),
      activity: this.analyticsService.getRecentActivityLogs().pipe(catchError(() => of([])))
    }).subscribe({
      next: ({ users, topics, activity }: { users: AdminUser[]; topics: Topic[]; activity: any[] }) => {
        this.users = users;
        this.topics = topics;
        this.recentActivity = Array.isArray(activity) ? activity.slice(0, 6) : [];
        this.stats = {
          totalUsers: users.length,
          activeAssessments: topics.filter(topic => topic.isActive !== false).length,
          admins: users.filter(user => this.isAdmin(user)).length,
          deactivated: users.filter(user => user.status === 'Deactivated').length
        };
        this.applyFilter();
        this.loading = false;
      },
      error: () => {
        this.error = 'Dashboard data could not be loaded. Please make sure the backend services are running.';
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

  get recentUsers() {
    return [...this.users]
      .sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
      .slice(0, 4);
  }

  getQuestionCount(topic: Topic) {
    return topic.questionCount ?? topic.questions ?? 0;
  }

  getDuration(topic: Topic) {
    return Math.max(15, this.getQuestionCount(topic) * 5);
  }

  isAdmin(user: AdminUser) {
    return user.role === 'Admin' || user.roles?.includes('Admin');
  }

  getActivityUser(log: any) {
    const user = this.users.find(item => item.id === log.userId);
    return user?.fullName || user?.email || 'User';
  }

  isProctorActivity(log: any) {
    return String(log.activityType || '').toLowerCase().includes('proctor');
  }

  formatActivityType(activityType: string) {
    return (activityType || 'Activity')
      .replace(/([a-z])([A-Z])/g, '$1 $2')
      .replace(/[_-]+/g, ' ');
  }

  logout() {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}

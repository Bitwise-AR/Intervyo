import { Component, inject, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { AnalyticsService } from '../../core/services/analytics.service';
import { SubscriptionService } from '../../core/services/subscription.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardComponent implements OnInit {
  authService = inject(AuthService);
  analyticsService = inject(AnalyticsService);
  subscriptionService = inject(SubscriptionService);
  router = inject(Router);

  user: any = null;
  activityLogs: any[] = [];
  performance: any = null;

  sidebarOpen = false;
  avatarDropdownOpen = false;

  aiInsight = {
    quote: 'Your technical explanations have improved by 15% this week. Focus more on \'Why\' over \'How\' during your behavioral answers to hit that 95% target!',
    goal: 'Strategic Thinking'
  };

  quotes = [
    { text: "First, solve the problem. Then, write the code.", author: "John Johnson" },
    { text: "Code is like humor. When you have to explain it, it’s bad.", author: "Cory House" },
    { text: "The only way to learn a new programming language is by writing programs in it.", author: "Dennis Ritchie" },
    { text: "Interviewer: 'Where do you see yourself in 5 years?' Me: 'I hope to satisfy the first condition of my while loop by then.'", author: "Dev Humor" },
    { text: "An interview is not a test of your knowledge, but a test of your ability to handle the unknown.", author: "Anonymous" },
    { text: "Senior dev: 'How did you fix that bug?' Junior dev: 'I deleted the failing test.'", author: "Architect" },
    { text: "The best way to prepare for an interview is to build something you're proud of.", author: "Tech Lead" }
  ];
  currentQuote = this.quotes[0];

  ngOnInit() {
    this.authService.getProfile().subscribe();
    this.authService.currentUser$.subscribe(user => {
      this.user = user;
      if (this.user?.id) {
        this.loadDashboardData();
        this.newQuote();
      }
    });
  }

  loadDashboardData() {
    this.performance = {
      totalTests: 0,
      averageScore: 0,
      premiumStatus: false,
      renewalDate: null
    };

    this.analyticsService.getPerformance(this.user.id).subscribe({
      next: (perf: any) => {
        this.performance = {
          ...this.performance,
          totalTests: perf.totalAttempts || 0,
          averageScore: Math.round(perf.averageScore || 0)
        };
      },
      error: () => undefined
    });

    this.analyticsService.getActivityLogs(this.user.id).subscribe({
      next: (logs: any) => {
        this.activityLogs = (logs || []).map((log: any) => this.mapActivity(log));
      },
      error: () => {
        this.activityLogs = [];
      }
    });

    this.subscriptionService.getCurrentSubscription(this.user.id).subscribe({
      next: (subscription: any) => {
        const isPremium = !!subscription?.isActive && subscription?.plan?.price > 0;
        this.performance = {
          ...this.performance,
          premiumStatus: isPremium,
          renewalDate: isPremium ? subscription.endDate : null
        };
      },
      error: () => undefined
    });
  }

  get planRenewalText() {
    if (!this.performance?.premiumStatus) {
      return 'Upgrade for unlimited tests';
    }

    const renewal = this.performance.renewalDate ? new Date(this.performance.renewalDate) : null;
    if (!renewal || Number.isNaN(renewal.getTime())) {
      return 'Premium active';
    }

    const days = Math.max(0, Math.ceil((renewal.getTime() - Date.now()) / 86400000));
    return `Renews in ${days} day${days === 1 ? '' : 's'}`;
  }

  toggleSidebar() {
    this.sidebarOpen = !this.sidebarOpen;
  }

  toggleAvatarDropdown() {
    this.avatarDropdownOpen = !this.avatarDropdownOpen;
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event) {
    const target = event.target as HTMLElement;
    if (!target.closest('.user-avatar-wrapper')) {
      this.avatarDropdownOpen = false;
    }
  }

  newQuote() {
    const idx = Math.floor(Math.random() * this.quotes.length);
    this.currentQuote = this.quotes[idx];
  }

  logout() {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }

  private mapActivity(log: any) {
    const description = log.description || '';
    const scoreMatch = description.match(/(\d+)%/);
    const hasScore = !!scoreMatch;
    const score = hasScore ? Number(scoreMatch[1]) : 0;

    const negativeKeywords = ['warning', 'restricted', 'not allowed', 'auto-submitted', 'proctor'];
    const isNegative = negativeKeywords.some(keyword => description.toLowerCase().includes(keyword));

    const dots = (isNegative || (hasScore && score < 50)) ? ['red', 'red', 'red'] : ['green', 'green', 'green'];

    return {
      type: description || log.activityType || 'Activity',
      timeAgo: this.formatActivityTime(log.timestamp),
      duration: 'Assessment',
      score,
      scoreClass: score >= 80 ? 'high' : score >= 50 ? 'medium' : 'low',
      iconClass: 'tech',
      dots
    };
  }

  private formatActivityTime(timestamp: string) {
    const date = new Date(timestamp);
    if (Number.isNaN(date.getTime())) {
      return 'Recently';
    }

    const diffMinutes = Math.floor((Date.now() - date.getTime()) / 60000);
    if (diffMinutes < 1) return 'Just now';
    if (diffMinutes < 60) return `${diffMinutes} min ago`;
    const diffHours = Math.floor(diffMinutes / 60);
    if (diffHours < 24) return `${diffHours} hour${diffHours === 1 ? '' : 's'} ago`;
    return date.toLocaleDateString();
  }
}

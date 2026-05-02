import { CommonModule } from '@angular/common';
import { Component, HostListener, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { forkJoin } from 'rxjs';
import { AdminService } from '../../core/services/admin.service';
import { AssessmentService } from '../../core/services/assessment.service';
import { SubscriptionService } from '../../core/services/subscription.service';

interface AdminNotification {
  id: string;
  title: string;
  description: string;
  time: string;
  timestamp: number;
  type: 'user' | 'billing' | 'assessment' | 'system';
}

@Component({
  selector: 'app-admin-shell',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './admin-shell.component.html',
  styleUrls: ['./admin-shell.component.css']
})
export class AdminShellComponent {
  authService = inject(AuthService);
  adminService = inject(AdminService);
  assessmentService = inject(AssessmentService);
  subscriptionService = inject(SubscriptionService);
  router = inject(Router);
  sidebarOpen = false;
  avatarDropdownOpen = false;
  notificationPanelOpen = false;
  notificationsLoading = false;
  notifications: AdminNotification[] = [];

  navItems = [
    {
      label: 'Dashboard',
      route: '/admin/dashboard',
      icon: 'M3 13h8V3H3v10zm0 8h8v-6H3v6zm10 0h8V11h-8v10zm0-18v6h8V3h-8z'
    },
    {
      label: 'Assessments',
      route: '/admin/assessments',
      icon: 'M19 3H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm-5 14H7v-2h7v2zm3-4H7v-2h10v2zm0-4H7V7h10v2z'
    },
    {
      label: 'Users',
      route: '/admin/users',
      icon: 'M16 11c1.66 0 2.99-1.34 2.99-3S17.66 5 16 5s-3 1.34-3 3 1.34 3 3 3zm-8 0c1.66 0 2.99-1.34 2.99-3S9.66 5 8 5 5 6.34 5 8s1.34 3 3 3zm0 2c-2.33 0-7 1.17-7 3.5V19h14v-2.5C15 14.17 10.33 13 8 13zm8 0c-.29 0-.62.02-.97.05 1.16.84 1.97 1.97 1.97 3.45V19h6v-2.5C23 14.17 18.33 13 16 13z'
    },
    {
      label: 'Payments',
      route: '/admin/payments',
      icon: 'M20 4H4c-1.11 0-2 .89-2 2v12c0 1.11.89 2 2 2h16c1.11 0 2-.89 2-2V6c0-1.11-.89-2-2-2zm0 4H4V6h16v2zm0 10H4v-6h16v6z'
    }
  ];

  get user() {
    return this.authService.getCurrentUserSnapshot();
  }

  get initials() {
    const user = this.authService.getCurrentUserSnapshot();
    return (user?.fullName || 'Admin Master')
      .split(/\s+|@/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part: string) => part[0])
      .join('')
      .toUpperCase() || 'A';
  }

  toggleSidebar() {
    this.sidebarOpen = !this.sidebarOpen;
  }

  toggleAvatarDropdown() {
    this.avatarDropdownOpen = !this.avatarDropdownOpen;
    this.notificationPanelOpen = false;
  }

  toggleNotifications() {
    this.notificationPanelOpen = !this.notificationPanelOpen;
    this.avatarDropdownOpen = false;

    if (this.notificationPanelOpen) {
      this.loadNotifications();
    }
  }

  clearNotifications() {
    const clearedIds = this.getClearedNotificationIds();
    this.notifications.forEach(notification => clearedIds.add(notification.id));
    localStorage.setItem(this.clearedNotificationsKey(), JSON.stringify([...clearedIds]));
    this.notifications = [];
  }

  openCandidateView() {
    this.sidebarOpen = false;
    this.avatarDropdownOpen = false;
    localStorage.setItem('adminCandidatePreview', 'true');
    window.open('/candidate/dashboard?adminPreview=true', '_blank', 'noopener');
  }

  logout() {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }

  @HostListener('document:click', ['$event'])
  closeFloatingPanels(event: MouseEvent) {
    const target = event.target as HTMLElement;
    if (!target.closest('.notification-wrapper')) {
      this.notificationPanelOpen = false;
    }
    if (!target.closest('.user-avatar-wrapper')) {
      this.avatarDropdownOpen = false;
    }
  }

  private loadNotifications() {
    this.notificationsLoading = true;
    forkJoin({
      users: this.adminService.getUsers(),
      topics: this.assessmentService.getTopics(),
      payments: this.subscriptionService.getAdminPaymentSummary()
    }).subscribe({
      next: ({ users, topics, payments }) => {
        const userMap = new Map(users.map(user => [user.id, user]));
        const userEvents = users.map(user => ({
          id: `user-${user.id}`,
          title: user.status === 'Deactivated' ? 'User deactivated' : 'New user registered',
          description: `${user.fullName || user.email} (${user.email})`,
          time: this.formatTime(user.createdAt),
          timestamp: new Date(user.createdAt).getTime(),
          type: 'user' as const
        }));

        const assessmentEvents = topics.map(topic => ({
          id: `topic-${topic.id}`,
          title: topic.isActive === false ? 'Assessment deactivated' : 'Assessment available',
          description: topic.name,
          time: this.formatTime(topic.createdAt || ''),
          timestamp: new Date(topic.createdAt || '').getTime() || 0,
          type: 'assessment' as const
        }));

        const paymentEvents = (payments?.payments || []).map((payment: any) => {
          const user = userMap.get(payment.userId);
          const status = (payment.status || '').toLowerCase();
          return {
            id: `payment-${payment.paymentId}`,
            title: status === 'cancelled'
              ? 'Subscription cancelled'
              : payment.amount > 0 ? 'User subscribed' : 'Free plan activated',
            description: `${user?.fullName || user?.email || payment.userId} - ${payment.planName} - ${payment.amount}`,
            time: this.formatTime(payment.paymentDate),
            timestamp: new Date(payment.paymentDate).getTime(),
            type: 'billing' as const
          };
        });

        const clearedIds = this.getClearedNotificationIds();
        this.notifications = [...this.getLocalAdminActivity(), ...userEvents, ...paymentEvents, ...assessmentEvents]
          .filter(notification => !clearedIds.has(notification.id))
          .sort((a, b) => b.timestamp - a.timestamp)
          .slice(0, 12);
        this.notificationsLoading = false;
      },
      error: () => {
        this.notifications = [];
        this.notificationsLoading = false;
      }
    });
  }

  private formatTime(value: string) {
    const timestamp = this.parseTimestamp(value);
    if (!timestamp) {
      return 'Recently';
    }

    const diffMs = Date.now() - timestamp;
    const minutes = Math.max(0, Math.floor(diffMs / 60000));
    if (minutes < 1) return 'Just now';
    if (minutes < 60) return `${minutes}m ago`;

    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `${hours}h ago`;

    const days = Math.floor(hours / 24);
    if (days === 1) return 'Yesterday';
    return `${days}d ago`;
  }

  private getLocalAdminActivity(): AdminNotification[] {
    try {
      return JSON.parse(localStorage.getItem('adminActivityLog') || '[]').map((item: any) => ({
        id: item.id,
        title: item.title,
        description: item.description,
        time: this.formatTime(item.timestamp),
        timestamp: new Date(item.timestamp).getTime(),
        type: (item.type || 'system') as AdminNotification['type']
      }));
    } catch {
      return [];
    }
  }

  private parseTimestamp(value: string | undefined | null) {
    const timestamp = value ? new Date(value).getTime() : 0;
    return Number.isNaN(timestamp) ? 0 : timestamp;
  }

  private clearedNotificationsKey() {
    return 'mockmasterAdminClearedNotifications';
  }

  private getClearedNotificationIds() {
    try {
      return new Set<string>(JSON.parse(localStorage.getItem(this.clearedNotificationsKey()) || '[]'));
    } catch {
      return new Set<string>();
    }
  }
}

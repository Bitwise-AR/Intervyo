import { CommonModule } from '@angular/common';
import { Component, HostListener, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AnalyticsService } from '../../core/services/analytics.service';
import { AuthService } from '../../core/services/auth.service';
import { SubscriptionService } from '../../core/services/subscription.service';

interface ActivityNotification {
  id: string;
  title: string;
  description: string;
  time: string;
  type: 'auth' | 'security' | 'billing' | 'subscription' | 'system';
  unread?: boolean;
}

@Component({
  selector: 'app-dashboard-shell',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './dashboard-shell.component.html',
  styleUrls: ['./dashboard-shell.component.css']
})
export class DashboardShellComponent {
  authService = inject(AuthService);
  analyticsService = inject(AnalyticsService);
  subscriptionService = inject(SubscriptionService);
  router = inject(Router);

  sidebarOpen = false;
  avatarDropdownOpen = false;
  settingsPanelOpen = false;
  notificationPanelOpen = false;
  notificationsLoading = false;
  settingsMessage = '';
  passwordMessage = '';
  profileSaving = false;
  passwordSaving = false;
  showOldPassword = false;
  showNewPassword = false;
  showConfirmPassword = false;
  user: any = null;
  isPremium = false;
  profileForm = {
    fullName: '',
    email: ''
  };
  passwordForm = {
    currentPassword: '',
    newPassword: '',
    confirmPassword: ''
  };
  notifications: ActivityNotification[] = [];

  navItems = [
    {
      label: 'Dashboard',
      route: '/candidate/dashboard',
      icon: 'M3 13h8V3H3v10zm0 8h8v-6H3v6zm10 0h8V11h-8v10zm0-18v6h8V3h-8z'
    },
    {
      label: 'Assessments',
      route: '/candidate/assessments',
      icon: 'M19 3H5c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h14c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm-5 14H7v-2h7v2zm3-4H7v-2h10v2zm0-4H7V7h10v2z'
    },
    {
      label: 'Mock AI',
      route: '/candidate/ai-interview',
      icon: 'M21 10.12h-6.78l2.74-2.82c-2.73-2.7-7.15-2.8-9.88-.1-2.73 2.71-2.73 7.08 0 9.79s7.15 2.71 9.88 0C18.32 15.65 19 14.08 19 12.1h2c0 1.98-.88 4.55-2.64 6.29-3.51 3.48-9.21 3.48-12.72 0-3.5-3.47-3.5-9.11 0-12.58 3.51-3.47 9.14-3.49 12.65 0L21 3v7.12z'
    },
    {
      label: 'History',
      route: '/candidate/history',
      icon: 'M13 3c-4.97 0-9 4.03-9 9H1l3.89 3.89.07.14L9 12H6c0-3.87 3.13-7 7-7s7 3.13 7 7-3.13 7-7 7c-1.93 0-3.68-.79-4.94-2.06l-1.42 1.42C8.27 19.99 10.51 21 13 21c4.97 0 9-4.03 9-9s-4.03-9-9-9zm-1 5v5l4.28 2.54.72-1.21-3.5-2.08V8H12z'
    },
    {
      label: 'Billing',
      route: '/candidate/payment-history',
      icon: 'M20 4H4c-1.11 0-1.99.89-1.99 2L2 18c0 1.11.89 2 2 2h16c1.11 0 2-.89 2-2V6c0-1.11-.89-2-2-2zm0 14H4v-6h16v6zm0-10H4V6h16v2z'
    }
  ];

  constructor() {
    this.authService.currentUser$.subscribe(user => {
      this.user = user;
      this.loadSubscriptionStatus();
    });
  }

  get initials() {
    const name = this.user?.fullName || this.user?.email || 'U';
    return name
      .split(/\s+|@/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part: string) => part[0]?.toUpperCase())
      .join('') || 'U';
  }

  get hasUnreadNotifications() {
    return this.notifications.some(notification => notification.unread);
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

  openSettingsPanel() {
    this.avatarDropdownOpen = false;
    this.notificationPanelOpen = false;
    this.settingsPanelOpen = true;
    this.settingsMessage = '';
    this.passwordMessage = '';
    this.profileForm = {
      fullName: this.user?.fullName || '',
      email: this.user?.email || ''
    };
  }

  closeSettingsPanel() {
    this.settingsPanelOpen = false;
  }

  saveProfile() {
    const fullName = this.profileForm.fullName.trim();
    const email = this.profileForm.email.trim();

    if (!fullName || !email) {
      this.settingsMessage = 'Name and email are required.';
      return;
    }

    this.profileSaving = true;
    this.settingsMessage = '';
    this.authService.updateProfile({ fullName, email }).subscribe({
      next: (profile) => {
        this.user = profile;
        this.profileSaving = false;
        this.settingsMessage = 'Profile updated.';
        this.addLocalNotification('Profile updated', 'Your name or contact details were changed.', 'auth');
        this.logActivity('ProfileUpdated', 'Profile details were updated.');
      },
      error: (error) => {
        this.profileSaving = false;
        this.settingsMessage = error?.error?.message || 'Unable to update profile right now.';
      }
    });
  }

  changePassword() {
    const { currentPassword, newPassword, confirmPassword } = this.passwordForm;

    if (!currentPassword || !newPassword || !confirmPassword) {
      this.passwordMessage = 'Fill all password fields.';
      return;
    }

    if (newPassword.length < 8) {
      this.passwordMessage = 'New password must be at least 8 characters.';
      return;
    }

    if (newPassword !== confirmPassword) {
      this.passwordMessage = 'New password and confirmation do not match.';
      return;
    }

    this.passwordSaving = true;
    this.passwordMessage = '';
    this.authService.changePassword({ currentPassword, newPassword }).subscribe({
      next: () => {
        this.passwordForm = {
          currentPassword: '',
          newPassword: '',
          confirmPassword: ''
        };
        this.passwordSaving = false;
        this.passwordMessage = 'Password changed.';
        this.addLocalNotification('Password changed', 'Your account password was updated.', 'security');
        this.logActivity('PasswordChanged', 'Password was changed from profile settings.');
      },
      error: (error) => {
        this.passwordSaving = false;
        this.passwordMessage = error?.error?.message || 'Unable to change password right now.';
      }
    });
  }

  resetPasswordFromSettings() {
    if (!this.user?.email) {
      this.passwordMessage = 'Your account email is required to reset password.';
      return;
    }

    this.passwordSaving = true;
    this.passwordMessage = '';
    this.authService.forgotPassword(this.user.email).subscribe({
      next: () => {
        this.passwordSaving = false;
        this.settingsPanelOpen = false;
        this.router.navigate(['/auth/reset-password'], { queryParams: { email: this.user.email } });
      },
      error: (error) => {
        this.passwordSaving = false;
        this.passwordMessage = error?.error?.message || 'Unable to send reset OTP right now.';
      }
    });
  }

  markAllNotificationsRead() {
    this.notifications = this.notifications.map(notification => ({ ...notification, unread: false }));
  }

  clearNotifications() {
    if (!this.user?.id) {
      this.notifications = [];
      return;
    }

    const clearedIds = this.getClearedNotificationIds();
    this.notifications.forEach(notification => clearedIds.add(notification.id));
    localStorage.setItem(this.clearedNotificationsKey(), JSON.stringify([...clearedIds]));
    this.notifications = [];
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: Event) {
    const target = event.target as HTMLElement;
    if (!target.closest('.user-avatar-wrapper')) {
      this.avatarDropdownOpen = false;
    }
    if (!target.closest('.notification-wrapper')) {
      this.notificationPanelOpen = false;
    }
  }

  logout() {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }

  deleteAccount() {
    if (!confirm('Are you sure you want to PERMANENTLY delete your account? This action cannot be undone and all your data (interviews, assessments, credits) will be removed.')) {
      return;
    }

    this.profileSaving = true;
    this.settingsMessage = '';
    this.authService.deleteAccount().subscribe({
      next: () => {
        this.profileSaving = false;
        this.authService.logout();
        this.router.navigate(['/auth/login']);
      },
      error: (error) => {
        this.profileSaving = false;
        this.settingsMessage = error?.error?.message || 'Unable to delete account right now.';
      }
    });
  }

  private loadSubscriptionStatus() {
    if (!this.user?.id) {
      this.isPremium = false;
      return;
    }

    this.subscriptionService.getCurrentSubscription(this.user.id).subscribe({
      next: (subscription: any) => {
        this.isPremium = !!subscription?.isActive && subscription?.plan?.price > 0;
      },
      error: () => {
        this.isPremium = false;
      }
    });
  }

  private loadNotifications() {
    if (!this.user?.id) {
      this.notifications = [];
      return;
    }

    this.notificationsLoading = true;
    forkJoin({
      logs: this.analyticsService.getActivityLogs(this.user.id).pipe(catchError(() => of([]))),
      subscriptions: this.subscriptionService.getSubscriptionHistory(this.user.id).pipe(catchError(() => of([])))
    }).subscribe({
      next: ({ logs, subscriptions }: any) => {
        const activityItems = (Array.isArray(logs) ? logs : []).map((log: any) => this.mapActivityLog(log));
        const subscriptionItems = (Array.isArray(subscriptions) ? subscriptions : []).map((subscription: any) => this.mapSubscriptionNotification(subscription));
        const clearedIds = this.getClearedNotificationIds();
        this.notifications = [...activityItems, ...subscriptionItems]
          .filter((notification): notification is ActivityNotification & { timestamp: number } => !!notification)
          .filter(notification => !clearedIds.has(notification.id))
          .sort((a, b) => b.timestamp - a.timestamp)
          .slice(0, 12)
          .map(({ timestamp, ...notification }) => notification);
        this.notificationsLoading = false;
      },
      error: () => {
        this.notifications = [];
        this.notificationsLoading = false;
      }
    });
  }

  private mapActivityLog(log: any): ActivityNotification & { timestamp: number } {
    const title = this.humanizeActivityType(log.activityType || 'Activity');
    const timestamp = this.parseTimestamp(log.timestamp);
    return {
      id: log.id || `${log.activityType}-${log.timestamp}`,
      title,
      description: log.description || 'Recent account activity recorded.',
      time: this.formatRelativeTime(timestamp),
      type: this.getNotificationType(log.activityType),
      unread: true,
      timestamp
    };
  }

  private addLocalNotification(title: string, description: string, type: ActivityNotification['type']) {
    this.notifications = [
      {
        id: `${Date.now()}`,
        title,
        description,
        time: 'Just now',
        type,
        unread: true
      },
      ...this.notifications
    ].slice(0, 8);
  }

  private logActivity(activityType: string, description: string) {
    if (!this.user?.id) {
      return;
    }

    this.analyticsService.logActivity({
      userId: this.user.id,
      activityType,
      description
    }).subscribe({ error: () => undefined });
  }

  private mapSubscriptionNotification(subscription: any): (ActivityNotification & { timestamp: number }) | null {
    const payment = subscription?.payment;
    if (!payment && !subscription?.cancelledAt) {
      return null;
    }

    const cancelled = !!subscription?.cancelledAt || payment?.status === 'Cancelled';
    const timestamp = this.parseTimestamp(subscription?.cancelledAt || payment?.paymentDate || subscription?.startDate);
    const planName = subscription?.plan?.name || 'subscription';
    return {
      id: `subscription-${subscription.id}-${cancelled ? 'cancelled' : payment?.status || 'confirmed'}`,
      title: cancelled ? 'Subscription cancelled' : 'Subscription confirmed',
      description: cancelled
        ? `${planName} was cancelled.`
        : `${planName} is active on your account.`,
      time: this.formatRelativeTime(timestamp),
      type: 'subscription',
      unread: true,
      timestamp
    };
  }

  private getNotificationType(activityType = ''): ActivityNotification['type'] {
    const normalized = activityType.toLowerCase();
    if (normalized.includes('password')) {
      return 'security';
    }
    if (normalized.includes('payment')) {
      return 'billing';
    }
    if (normalized.includes('subscription') || normalized.includes('plan')) {
      return 'subscription';
    }
    if (normalized.includes('login') || normalized.includes('profile')) {
      return 'auth';
    }
    return 'system';
  }

  private humanizeActivityType(activityType: string) {
    return activityType
      .replace(/([a-z])([A-Z])/g, '$1 $2')
      .replace(/[_-]+/g, ' ')
      .replace(/\b\w/g, letter => letter.toUpperCase());
  }

  private formatRelativeTime(timestamp: string | number) {
    const time = typeof timestamp === 'number' ? timestamp : this.parseTimestamp(timestamp);
    if (!time) {
      return 'Recently';
    }

    const diffMs = Date.now() - time;
    const minutes = Math.max(0, Math.floor(diffMs / 60000));
    if (minutes < 1) {
      return 'Just now';
    }
    if (minutes < 60) {
      return `${minutes}m ago`;
    }

    const hours = Math.floor(minutes / 60);
    if (hours < 24) {
      return `${hours}h ago`;
    }

    const days = Math.floor(hours / 24);
    if (days === 1) {
      return 'Yesterday';
    }
    return `${days}d ago`;
  }

  private parseTimestamp(value: string | number | undefined | null) {
    if (typeof value === 'number') {
      return value;
    }

    const time = value ? new Date(value).getTime() : 0;
    return Number.isNaN(time) ? 0 : time;
  }

  private clearedNotificationsKey() {
    return `IntervyoClearedNotifications:${this.user?.id || 'anonymous'}`;
  }

  private getClearedNotificationIds() {
    try {
      return new Set<string>(JSON.parse(localStorage.getItem(this.clearedNotificationsKey()) || '[]'));
    } catch {
      return new Set<string>();
    }
  }
}

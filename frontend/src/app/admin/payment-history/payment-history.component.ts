import { CommonModule } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { forkJoin } from 'rxjs';
import { AdminService, AdminUser } from '../../core/services/admin.service';
import { SubscriptionService } from '../../core/services/subscription.service';

@Component({
  selector: 'app-admin-payment-history',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './payment-history.component.html',
  styleUrls: ['./payment-history.component.css']
})
export class AdminPaymentHistoryComponent implements OnInit {
  private subscriptionService = inject(SubscriptionService);
  private adminService = inject(AdminService);

  payments: any[] = [];
  usersById = new Map<string, AdminUser>();
  totalAmountGenerated = 0;
  premiumUsersCount = 0;
  loading = true;
  error = '';

  ngOnInit() {
    forkJoin({
      summary: this.subscriptionService.getAdminPaymentSummary(),
      users: this.adminService.getUsers()
    }).subscribe({
      next: ({ summary, users }) => {
        this.usersById = new Map(users.map(user => [user.id, user]));
        this.payments = summary?.payments || [];
        this.totalAmountGenerated = summary?.totalAmountGenerated || 0;
        this.premiumUsersCount = summary?.premiumUsersCount || 0;
        this.loading = false;
      },
      error: () => {
        this.error = 'Payment history could not be loaded. Please make sure subscription and identity services are running.';
        this.loading = false;
      }
    });
  }

  getUser(payment: any) {
    return this.usersById.get(payment.userId);
  }
}

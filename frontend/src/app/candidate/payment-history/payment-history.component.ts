import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SubscriptionService } from '../../core/services/subscription.service';
import { AuthService } from '../../core/services/auth.service';
import { AnalyticsService } from '../../core/services/analytics.service';

@Component({
  selector: 'app-payment-history',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './payment-history.component.html',
  styleUrls: ['./payment-history.component.css']
})
export class PaymentHistoryComponent implements OnInit {
  subscriptionService = inject(SubscriptionService);
  authService = inject(AuthService);
  analyticsService = inject(AnalyticsService);

  history: any[] = [];
  loading: boolean = true;
  user: any = null;
  currentSubscription: any = null;
  monthlyPlanId = '44444444-4444-4444-4444-444444444444';
  yearlyPlanId = '55555555-5555-5555-5555-555555555555';

  ngOnInit() {
    this.authService.currentUser$.subscribe(user => {
       this.user = user;
       if (this.user?.id) {
         this.loadData();
       }
    });
  }

  loadData() {
    this.loading = true;
    this.subscriptionService.getCurrentSubscription(this.user.id).subscribe({
      next: (subscription) => {
        this.currentSubscription = subscription;
        this.loadHistory();
      },
      error: () => {
        this.currentSubscription = null;
        this.loadHistory();
      }
    });
  }

  get isPremium() {
    return !!this.currentSubscription?.isActive && this.currentSubscription?.plan?.price > 0;
  }

  isCurrentPlan(planId: string) {
    return this.isPremium && this.currentSubscription?.plan?.id?.toLowerCase() === planId.toLowerCase();
  }

  upgrade(planId: string, amount: number, planName: string) {
    const request = {
      userId: this.user.id,
      planId,
      email: this.user.email,
      fullName: this.user.fullName || 'Subscriber'
    };

    this.subscriptionService.createOrder(request).subscribe({
      next: (res) => {
        const orderId = res.url; // Backend returns { Url: orderId }
        this.subscriptionService.openCheckout(
          amount,
          orderId,
          this.user.email,
          (response) => {
             const record = { id: response.razorpay_payment_id, date: new Date().toISOString(), amount, status: 'Success', plan: planName };
             this.subscriptionService.subscribe(request).subscribe({
               next: (subscription) => {
                 this.currentSubscription = subscription;
                 this.history = [this.toHistoryRecord(subscription, response.razorpay_payment_id, record), ...this.history].slice(0, 20);
                 this.logSubscriptionActivity('SubscriptionConfirmed', `${planName} confirmed.`);
                 this.authService.getProfile().subscribe();
                 alert('Payment Successful! Payment ID: ' + response.razorpay_payment_id);
               },
               error: () => alert('Payment was captured, but premium activation failed. Please contact support.')
             });
          },
          () => {
             console.log('Payment checkout closed before completion.');
          }
        );
      },
      error: (err) => {
        console.error('Failed to create Razorpay order', err);
        alert('Could not initiate payment. Please try again later.');
      }
    });
  }

  cancelSubscription() {
    if (!this.user?.id || !confirm('Cancel premium and return to the free plan?')) {
      return;
    }

    this.loading = true;
    this.subscriptionService.cancelSubscription({
      userId: this.user.id,
      email: this.user.email,
      fullName: this.user.fullName
    }).subscribe({
      next: () => {
        this.logSubscriptionActivity('SubscriptionCancelled', 'Premium subscription cancelled.');
        this.currentSubscription = null;
        this.loadHistory();
      },
      error: () => {
        this.loading = false;
        alert('Could not cancel subscription. Please try again.');
      }
    });
  }

  private loadHistory() {
    this.subscriptionService.getSubscriptionHistory(this.user.id).subscribe({
      next: (subscriptions) => {
        this.history = (subscriptions || [])
          .filter(subscription => subscription?.payment)
          .map(subscription => this.toHistoryRecord(subscription));
        this.loading = false;
      },
      error: () => {
        this.history = [];
        this.loading = false;
      }
    });
  }

  private toHistoryRecord(subscription: any, paymentId?: string, fallback?: any) {
    return {
      id: paymentId || subscription?.payment?.id || fallback?.id,
      date: subscription?.payment?.paymentDate || fallback?.date || subscription?.startDate,
      amount: subscription?.payment?.amount || fallback?.amount || subscription?.plan?.price,
      status: subscription?.cancelledAt ? 'Cancelled' : subscription?.payment?.status || fallback?.status || 'Confirmed',
      plan: subscription?.plan?.name || fallback?.plan || 'Premium'
    };
  }

  private logSubscriptionActivity(activityType: string, description: string) {
    if (!this.user?.id) {
      return;
    }

    this.analyticsService.logActivity({
      userId: this.user.id,
      activityType,
      description
    }).subscribe({ error: () => undefined });
  }
}

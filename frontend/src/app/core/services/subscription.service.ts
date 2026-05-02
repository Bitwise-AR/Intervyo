import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Observable } from 'rxjs';

declare var Razorpay: any;

@Injectable({ providedIn: 'root' })
export class SubscriptionService {
  private http = inject(HttpClient);
  private sdkReady: Promise<boolean> | null = null;

  constructor() {
    this.loadRazorpay();
  }

  private loadRazorpay() {
    if (document.getElementById('razorpay-checkout-js')) {
      this.sdkReady = Promise.resolve(typeof Razorpay !== 'undefined');
      return;
    }
    this.sdkReady = new Promise(resolve => {
      const script = document.createElement('script');
      script.id = 'razorpay-checkout-js';
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.onload = () => resolve(true);
      script.onerror = () => resolve(false);
      document.body.appendChild(script);
    });
  }

  ensureRazorpayReady(): Promise<boolean> {
    if (typeof Razorpay !== 'undefined') {
      return Promise.resolve(true);
    }

    if (!this.sdkReady) {
      this.loadRazorpay();
    }

    return this.sdkReady || Promise.resolve(false);
  }

  getPlans(): Observable<any[]> {
    return this.http.get<any[]>(`${environment.apiBaseUrl}/subscriptions/plans`);
  }

  getPaymentHistory(userId: string): Observable<any> {
    return this.http.get<any>(`${environment.apiBaseUrl}/subscriptions/my/${userId}`);
  }

  getCurrentSubscription(userId: string): Observable<any> {
    return this.http.get<any>(`${environment.apiBaseUrl}/subscriptions/my/${userId}`);
  }

  getSubscriptionHistory(userId: string): Observable<any[]> {
    return this.http.get<any[]>(`${environment.apiBaseUrl}/subscriptions/history/${userId}`);
  }

  getAdminPaymentSummary(): Observable<any> {
    return this.http.get<any>(`${environment.apiBaseUrl}/subscriptions/admin/payments`);
  }

  subscribe(request: any): Observable<any> {
    return this.http.post<any>(`${environment.apiBaseUrl}/subscriptions/subscribe`, request);
  }

  createOrder(request: any): Observable<any> {
    return this.http.post<any>(`${environment.apiBaseUrl}/subscriptions/checkout`, request);
  }

  async openCheckout(amount: number, orderId: string, email: string, callerCallback: (response: any) => void, failureCallback?: () => void) {
    const safeAmount = Number.isFinite(amount) && amount > 0 ? amount : 999;
    const sdkLoaded = await this.ensureRazorpayReady();

    const options = {
      key: environment.razorpayKey,
      amount: safeAmount * 100,
      currency: "INR",
      name: "MockMaster Premium",
      description: "Unlock Unlimited Tests & Premium AI Integrations",
      order_id: orderId && orderId !== 'mock_order_id' ? orderId : undefined, // If backend wasn't mocked we would pass the actual order string
      handler: (response: any) => {
        // Payment captured
        callerCallback(response);
      },
      prefill: {
        email: email
      },
      theme: {
        color: "#6b38d4"
      },
      modal: {
        ondismiss: () => failureCallback?.()
      }
    };

    if (sdkLoaded && typeof Razorpay !== 'undefined') {
      const rzp = new Razorpay(options);
      rzp.open();
    } else {
      failureCallback?.();
      alert('Razorpay checkout could not load. Please check your internet connection and try again.');
    }
  }

  confirmPayment(payload: any) {
    return this.http.post(`${environment.apiBaseUrl}/subscriptions/webhook`, payload);
  }

  cancelSubscription(payload: any) {
    return this.http.post(`${environment.apiBaseUrl}/subscriptions/cancel`, payload);
  }
}

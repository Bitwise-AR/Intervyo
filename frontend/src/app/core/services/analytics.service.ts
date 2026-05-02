import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class AnalyticsService {
  private http = inject(HttpClient);

  getPerformance(userId: string) {
    return this.http.get(`${environment.apiBaseUrl}/analytics/performance/${userId}`);
  }

  getActivityLogs(userId: string) {
    return this.http.get(`${environment.apiBaseUrl}/analytics/activity/${userId}`);
  }

  getRecentActivityLogs() {
    return this.http.get<any[]>(`${environment.apiBaseUrl}/analytics/activity`);
  }

  recordAttempt(payload: any) {
    return this.http.post(`${environment.apiBaseUrl}/analytics/record-attempt`, payload);
  }

  logActivity(payload: any) {
    return this.http.post(`${environment.apiBaseUrl}/analytics/log`, payload);
  }
}

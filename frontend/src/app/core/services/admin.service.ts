import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Observable } from 'rxjs';

export interface AdminUser {
  id: string;
  fullName: string;
  email: string;
  roles: string[];
  role: string;
  status: 'Active' | 'Deactivated';
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class AdminService {
  private http = inject(HttpClient);

  getDashboardData() {
    return this.http.get(`${environment.apiBaseUrl}/admin/auth/dashboard`);
  }

  getUsers(): Observable<AdminUser[]> {
    return this.http.get<AdminUser[]>(`${environment.apiBaseUrl}/admin/users`);
  }

  deactivateUser(userId: string) {
    return this.http.post(`${environment.apiBaseUrl}/admin/users/${userId}/deactivate`, {});
  }

  activateUser(userId: string) {
    return this.http.post(`${environment.apiBaseUrl}/admin/users/${userId}/activate`, {});
  }

  promoteUser(userId: string) {
    return this.http.post(`${environment.apiBaseUrl}/admin/users/${userId}/promote`, {});
  }

  deleteUser(userId: string) {
    return this.http.delete(`${environment.apiBaseUrl}/admin/users/${userId}`);
  }
}

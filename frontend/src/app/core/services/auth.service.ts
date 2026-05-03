import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, tap, Observable, interval, Subscription } from 'rxjs';
import { map, switchMap, catchError } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

export interface AuthResponse {
  token: string;
  user: any;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private http = inject(HttpClient);
  private tokenKey = 'intervyo_auth_token';
  private roleKey = 'intervyo_auth_role';
  private userKey = 'intervyo_auth_user';

  private currentUserSubject = new BehaviorSubject<any>(null);
  public currentUser$ = this.currentUserSubject.asObservable();
  private statusSubscription?: Subscription;

  constructor() {
    this.loadUserFromStorage();
  }

  private loadUserFromStorage() {
    if (this.getToken()) {
      const savedUser = this.getStoredUser();
      if (savedUser) {
        this.currentUserSubject.next(savedUser);
      }

      this.getProfile().subscribe({
        next: (user) => {
          const profile = user?.user || user;
          this.setStoredUser(profile);
          this.currentUserSubject.next(profile);
          this.startStatusCheck();
        },
        error: () => {
          if (!savedUser) {
            const fallbackUser = this.buildFallbackUser();
            this.setStoredUser(fallbackUser);
            this.currentUserSubject.next(fallbackUser);
          }
        }
      });
    }
  }

  private startStatusCheck() {
    this.stopStatusCheck();
    if (this.isLoggedIn()) {
      // Check status every 60 seconds
      this.statusSubscription = interval(60000).pipe(
        switchMap(() => this.getProfile()),
        catchError((err) => {
          // If 401/403, the interceptor will handle logout
          // We just catch to keep the stream alive if it's a transient error
          return [];
        })
      ).subscribe();
    }
  }

  private stopStatusCheck() {
    if (this.statusSubscription) {
      this.statusSubscription.unsubscribe();
      this.statusSubscription = undefined;
    }
  }

  login(credentials: any, isAdmin: boolean = false): Observable<AuthResponse> {
    const endpoint = `${environment.apiBaseUrl}/auth/login`;
    return this.http.post<AuthResponse>(endpoint, credentials).pipe(
      tap(res => {
        if (res && res.token) {
          const user = this.normalizeAuthUser(res, credentials.email);
          this.setToken(res.token, this.userIsAdmin(user) ? 'admin' : 'candidate', user);
          this.currentUserSubject.next(user);
          this.startStatusCheck();
        }
      })
    );
  }

  register(data: any): Observable<any> {
    return this.http.post(`${environment.apiBaseUrl}/auth/register`, data);
  }

  getProfile(): Observable<any> {
    const role = localStorage.getItem(this.roleKey);
    return this.http.get(`${environment.apiBaseUrl}/auth/profile`).pipe(
      map((profile: any) => this.normalizeProfileUser(profile)),
      tap(profile => {
        this.setStoredUser(profile);
        this.currentUserSubject.next(profile);
      })
    );
  }

  updateProfile(payload: { fullName: string; email: string }): Observable<any> {
    return this.http.patch(`${environment.apiBaseUrl}/auth/profile`, payload).pipe(
      map((profile: any) => this.normalizeProfileUser(profile)),
      tap(profile => this.updateCurrentUser(profile))
    );
  }

  changePassword(payload: { currentPassword: string; newPassword: string }): Observable<any> {
    return this.http.post(`${environment.apiBaseUrl}/auth/change-password`, payload);
  }

  forgotPassword(email: string): Observable<any> {
    return this.http.post(`${environment.apiBaseUrl}/auth/forgot-password`, { email });
  }

  verifyOtp(email: string, otpCode: string): Observable<any> {
    return this.http.post(`${environment.apiBaseUrl}/auth/verify-otp`, { email, otpCode });
  }

  resetPassword(payload: { email: string; otpCode: string; newPassword: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiBaseUrl}/auth/reset-password`, payload).pipe(
      tap(res => {
        if (res?.token) {
          const user = this.normalizeAuthUser(res, payload.email);
          this.setToken(res.token, this.userIsAdmin(user) ? 'admin' : 'candidate', user);
          this.currentUserSubject.next(user);
          this.startStatusCheck();
        }
      })
    );
  }

  deleteAccount(): Observable<any> {
    return this.http.delete<any>(`${environment.apiBaseUrl}/auth/delete-account`);
  }

  logout() {
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.roleKey);
    localStorage.removeItem(this.userKey);
    this.currentUserSubject.next(null);
    this.stopStatusCheck();
  }

  getToken(): string | null {
    return localStorage.getItem(this.tokenKey);
  }

  setToken(token: string, role: string, user?: any) {
    localStorage.setItem(this.tokenKey, token);
    localStorage.setItem(this.roleKey, role);
    const storedUser = user || this.buildFallbackUser(undefined, role === 'admin');
    this.setStoredUser(storedUser);
    this.currentUserSubject.next(storedUser);
  }

  isLoggedIn(): boolean {
    return !!this.getToken();
  }

  isAdmin(): boolean {
    return localStorage.getItem(this.roleKey) === 'admin' || this.userIsAdmin(this.getCurrentUserSnapshot());
  }

  getCurrentUserSnapshot() {
    return this.currentUserSubject.value || this.getStoredUser();
  }

  updateCurrentUser(patch: any) {
    const currentUser = this.getCurrentUserSnapshot() || {};
    const nextUser = this.normalizeProfileUser({ ...currentUser, ...patch });
    this.setStoredUser(nextUser);
    this.currentUserSubject.next(nextUser);
    return nextUser;
  }

  private getStoredUser() {
    try {
      return JSON.parse(localStorage.getItem(this.userKey) || 'null');
    } catch {
      return null;
    }
  }

  private setStoredUser(user: any) {
    localStorage.setItem(this.userKey, JSON.stringify(user));
  }

  private normalizeAuthUser(response: any, fallbackEmail = 'candidate@test.com') {
    const source = response?.user || response || {};
    return this.normalizeProfileUser({
      id: source.id || source.userId,
      fullName: source.fullName,
      email: source.email || fallbackEmail,
      roles: source.roles,
      role: source.role,
      credits: source.credits
    });
  }

  private normalizeProfileUser(source: any) {
    const roles = Array.isArray(source?.roles)
      ? source.roles
      : source?.role
        ? [source.role]
        : [];

    return {
      id: source?.id || source?.userId,
      fullName: source?.fullName || source?.email || 'Candidate',
      email: source?.email,
      roles,
      role: roles[0] || source?.role || 'Candidate',
      credits: source?.credits ?? 0,
      createdAt: source?.createdAt
    };
  }

  private userIsAdmin(user: any): boolean {
    const roles = Array.isArray(user?.roles) ? user.roles : user?.role ? [user.role] : [];
    return roles.some((role: string) => role?.toLowerCase() === 'admin');
  }

  private buildFallbackUser(email = 'candidate@test.com', isAdmin = false) {
    return {
      id: isAdmin ? '22222222-2222-2222-2222-222222222222' : '11111111-1111-1111-1111-111111111111',
      fullName: email?.split('@')[0] || (isAdmin ? 'Admin User' : 'Candidate'),
      email,
      roles: [isAdmin ? 'Admin' : 'Candidate'],
      role: isAdmin ? 'Admin' : 'Candidate',
      credits: isAdmin ? 999999 : 30
    };
  }
}

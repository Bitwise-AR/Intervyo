import { Routes } from '@angular/router';
import { LoginComponent } from './auth/login/login.component';
import { RegisterComponent } from './auth/register/register.component';
import { ResetPasswordComponent } from './auth/reset-password/reset-password.component';
import { DashboardComponent as CandidateDashboard } from './candidate/dashboard/dashboard.component';
import { AssessmentListComponent } from './candidate/assessment-list/assessment-list.component';
import { AssessmentRunnerComponent } from './candidate/assessment-runner/assessment-runner.component';
import { AiInterviewComponent } from './candidate/ai-interview/ai-interview.component';
import { PaymentHistoryComponent } from './candidate/payment-history/payment-history.component';
import { HistoryComponent } from './candidate/history/history.component';
import { DashboardComponent as AdminDashboard } from './admin/dashboard/dashboard.component';
import { UserListComponent } from './admin/user-list/user-list.component';
import { AssessmentCreatorComponent } from './admin/assessment-creator/assessment-creator.component';
import { AdminAssessmentListComponent } from './admin/assessment-list/assessment-list.component';
import { AdminPaymentHistoryComponent } from './admin/payment-history/payment-history.component';
import { authGuard } from './core/guards/auth.guard';
import { adminGuard } from './core/guards/admin.guard';
import { DashboardShellComponent } from './shared/dashboard-shell/dashboard-shell.component';
import { AdminShellComponent } from './shared/admin-shell/admin-shell.component';
import { LandingComponent } from './shared/landing/landing.component';

export const routes: Routes = [
  { path: '', component: LandingComponent },
  { path: 'auth/login', component: LoginComponent },
  { path: 'auth/register', component: RegisterComponent },
  { path: 'auth/reset-password', component: ResetPasswordComponent },
  
  // Assessment runner renders fullscreen (no shell)
  { path: 'candidate/assessments/:id', component: AssessmentRunnerComponent, canActivate: [authGuard] },

  { 
    path: 'candidate', 
    canActivate: [authGuard],
    component: DashboardShellComponent,
    children: [
      { path: 'dashboard', component: CandidateDashboard },
      { path: 'assessments', component: AssessmentListComponent },
      { path: 'ai-interview', component: AiInterviewComponent },
      { path: 'history', component: HistoryComponent },
      { path: 'payment-history', component: PaymentHistoryComponent },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },

  {
    path: 'admin',
    canActivate: [adminGuard],
    component: AdminShellComponent,
    children: [
      { path: 'dashboard', component: AdminDashboard },
      { path: 'assessments', component: AdminAssessmentListComponent },
      { path: 'assessments/:id/edit', component: AssessmentCreatorComponent },
      { path: 'users', component: UserListComponent },
      { path: 'payments', component: AdminPaymentHistoryComponent },
      { path: 'create-assessment', component: AssessmentCreatorComponent },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },
  
  { path: '**', redirectTo: 'auth/login' }
];

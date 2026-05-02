import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent {
  authService = inject(AuthService);
  router = inject(Router);

  email = '';
  password = '';
  error = '';
  loading = false;
  showPassword = false;
  forgotOpen = false;
  forgotEmail = '';
  forgotMessage = '';
  forgotLoading = false;

  login() {
    if (!this.email || !this.password) {
      this.error = 'Please enter both email and password';
      return;
    }
    
    this.loading = true;
    this.error = '';

    this.authService.login({ email: this.email, password: this.password })
      .subscribe({
        next: () => {
          this.loading = false;
          if (this.authService.isAdmin()) {
            this.router.navigate(['/admin/dashboard']);
          } else {
            this.router.navigate(['/candidate/dashboard']);
          }
        },
        error: (err) => {
          this.loading = false;
          this.error = 'Invalid credentials or login failed.';
          console.error(err);
        }
      });
  }

  loginWithOAuth(provider: string) {
    console.log(`Starting OAuth with ${provider}...`);
    this.authService.setToken('mock_oauth_jwt_token_candidate', 'candidate');
    this.router.navigate(['/candidate/dashboard']);
  }

  forgotPassword() {
    this.forgotEmail = this.email;
    this.forgotMessage = '';
    this.error = '';
    this.forgotOpen = true;
  }

  closeForgotPassword() {
    this.forgotOpen = false;
    this.forgotLoading = false;
    this.forgotMessage = '';
  }

  sendResetOtp() {
    const email = this.forgotEmail.trim();
    if (!email) {
      this.forgotMessage = 'Enter your account email.';
      return;
    }

    this.forgotLoading = true;
    this.forgotMessage = '';
    this.authService.forgotPassword(email).subscribe({
      next: () => {
        this.forgotLoading = false;
        this.router.navigate(['/auth/reset-password'], { queryParams: { email } });
      },
      error: (error) => {
        this.forgotLoading = false;
        this.forgotMessage = error?.error?.message || 'Could not send OTP. Please try again.';
      }
    });
  }
}

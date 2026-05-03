import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './reset-password.component.html',
  styleUrls: ['./reset-password.component.css']
})
export class ResetPasswordComponent {
  private authService = inject(AuthService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  email = this.route.snapshot.queryParamMap.get('email') || '';
  otpCode = '';
  newPassword = '';
  confirmPassword = '';
  loading = false;
  showPassword = false;
  showConfirmPassword = false;
  error = '';
  message = '';
  step: 'email' | 'otp' | 'password' = this.email ? 'otp' : 'email';

  sendOtp() {
    const email = this.email.trim();
    if (!email) {
      this.error = 'Enter your account email first.';
      return;
    }

    this.loading = true;
    this.error = '';
    this.message = '';
    this.authService.forgotPassword(email).subscribe({
      next: () => {
        this.loading = false;
        this.message = 'An OTP was sent to your email.';
        this.step = 'otp';
      },
      error: (error) => {
        this.loading = false;
        this.error = error?.error?.message || 'Could not send OTP. Please try again.';
      }
    });
  }

  resendOtp() {
    this.sendOtp();
  }

  verifyOtp() {
    const email = this.email.trim();
    const otpCode = this.otpCode.trim();

    if (!email || !otpCode) {
      this.error = 'Email and OTP are required.';
      return;
    }

    this.loading = true;
    this.error = '';
    this.message = '';
    this.authService.verifyOtp(email, otpCode).subscribe({
      next: () => {
        this.loading = false;
        this.message = 'OTP verified. Now set your new password.';
        this.step = 'password';
      },
      error: (error) => {
        this.loading = false;
        this.error = error?.error?.message || 'Invalid or expired OTP.';
      }
    });
  }

  resetPassword() {
    const email = this.email.trim();
    const otpCode = this.otpCode.trim();

    if (!email || !otpCode || !this.newPassword || !this.confirmPassword) {
      this.error = 'Email, OTP, and new password are required.';
      return;
    }

    if (this.newPassword.length < 8) {
      this.error = 'New password must be at least 8 characters.';
      return;
    }

    if (this.newPassword !== this.confirmPassword) {
      this.error = 'New password and confirmation do not match.';
      return;
    }

    this.loading = true;
    this.error = '';
    this.message = '';
    this.authService.resetPassword({ email, otpCode, newPassword: this.newPassword }).subscribe({
      next: () => {
        this.loading = false;
        this.message = 'Password changed. Taking you to your dashboard...';
        const target = this.authService.isAdmin() ? '/admin/dashboard' : '/candidate/dashboard';
        setTimeout(() => this.router.navigate([target]), 500);
      },
      error: (error) => {
        this.loading = false;
        this.error = error?.error?.message || 'Something went wrong. Please try again.';
      }
    });
  }
}

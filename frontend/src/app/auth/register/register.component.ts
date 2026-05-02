import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.css']
})
export class RegisterComponent {
  authService = inject(AuthService);
  router = inject(Router);

  fullName = '';
  email = '';
  password = '';
  
  error = '';
  loading = false;
  showPassword = false;

  register() {
    if (!this.fullName || !this.email || !this.password) {
      this.error = 'Please fill in all fields';
      return;
    }

    this.loading = true;
    this.error = '';

    this.authService.register({ fullName: this.fullName, email: this.email, password: this.password })
      .subscribe({
        next: () => {
          this.loading = false;
          // Auto-login after registration or redirect to login. We will redirect to login.
          this.router.navigate(['/auth/login']);
        },
        error: (err) => {
          this.loading = false;
          this.error = 'Registration failed. Try again.';
          console.error(err);
        }
      });
  }

  registerWithOAuth(provider: string) {
    this.authService.setToken('mock_oauth_jwt_token_candidate', 'candidate');
    this.router.navigate(['/candidate/dashboard']);
  }
}

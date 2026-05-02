import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const authGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isLoggedIn()) {
    const isAdminCandidatePreview = authService.isAdmin() &&
      state.url.startsWith('/candidate') &&
      (state.url.includes('adminPreview=true') || localStorage.getItem('adminCandidatePreview') === 'true');

    if (authService.isAdmin() && state.url.startsWith('/candidate') && !isAdminCandidatePreview) {
       return router.createUrlTree(['/admin/dashboard']);
    }
    return true;
  }
  return router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
};

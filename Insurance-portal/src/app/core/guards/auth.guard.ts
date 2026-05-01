import { inject } from '@angular/core';
import { CanActivateFn, Router, ActivatedRouteSnapshot } from '@angular/router';
import { AuthService } from '../../features/auth/services/auth.service';

export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn()) {
    return router.createUrlTree(['/login']);
  }

  // Check if token is expired
  const token = auth.getToken();
  if (token) {
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const expiry = payload.exp * 1000; // convert to ms
      if (Date.now() > expiry) {
        auth.clearSession(); // token expired, clear and redirect
        return router.createUrlTree(['/login']);
      }
    } catch {
      auth.clearSession();
      return router.createUrlTree(['/login']);
    }
  }

  return true;
};

export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const requiredRole = route.data['requiredRole'];
  const userRole = auth.getRole();

  if (!requiredRole) {
    return true; // No role requirement
  }

  if (userRole !== requiredRole) {
    // Redirect to appropriate dashboard based on user's actual role
    if (userRole === 'Admin') {
      return router.createUrlTree(['/admin/dashboard']);
    } else if (userRole === 'Customer') {
      return router.createUrlTree(['/customer/dashboard']);
    } else {
      auth.clearSession();
      return router.createUrlTree(['/login']);
    }
  }

  return true;
};

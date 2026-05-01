import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../../features/auth/services/auth.service';

let isRefreshing = false;

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = sessionStorage.getItem('token');
  const router = inject(Router);
  const authService = inject(AuthService);

  // Attach token to every request
  if (token) {
    req = req.clone({
      setHeaders: { Authorization: `Bearer ${token}` },
    });
  }

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // 401 on a non-auth endpoint — try to refresh token
      if (error.status === 401 && !req.url.includes('/login') && !req.url.includes('/refresh-token')) {
        if (!isRefreshing) {
          isRefreshing = true;
          return authService.refreshToken().pipe(
            switchMap((res) => {
              isRefreshing = false;
              // Retry original request with new token
              const retryReq = req.clone({
                setHeaders: { Authorization: `Bearer ${res.Data.AccessToken}` }
              });
              return next(retryReq);
            }),
            catchError((refreshError) => {
              isRefreshing = false;
              // Refresh failed — clear session and go to login
              authService.clearSession();
              return throwError(() => refreshError);
            })
          );
        } else {
          // Already refreshing — just clear and redirect
          authService.clearSession();
        }
      }
      return throwError(() => error);
    })
  );
};

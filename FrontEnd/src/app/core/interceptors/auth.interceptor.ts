import { HttpInterceptorFn, HttpErrorResponse, HttpRequest, HttpHandlerFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, catchError, filter, switchMap, take, throwError } from 'rxjs';
import { AuthService } from '../../features/auth/services/auth.service';

let isRefreshing = false;
// Holds the new access token once refresh completes — queued requests subscribe to this
const refreshTokenSubject = new BehaviorSubject<string | null>(null);

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const authService = inject(AuthService);

  const token = sessionStorage.getItem('token');

  // Attach token to every request
  if (token) {
    req = addToken(req, token);
  }

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Only handle 401 on non-auth endpoints
      if (
        error.status === 401 &&
        !req.url.includes('/login') &&
        !req.url.includes('/refresh-token') &&
        !req.url.includes('/register') &&
        !req.url.includes('/verify-email')
      ) {
        return handle401(req, next, authService);
      }
      return throwError(() => error);
    })
  );
};

function addToken(req: HttpRequest<any>, token: string): HttpRequest<any> {
  return req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}

function handle401(
  req: HttpRequest<any>,
  next: HttpHandlerFn,
  authService: AuthService
) {
  const refreshToken = sessionStorage.getItem('refreshToken');
  
  // If no refresh token, clear session and redirect
  if (!refreshToken) {
    authService.clearSession();
    return throwError(() => new Error('No refresh token available'));
  }

  if (!isRefreshing) {
    // First request to get a 401 — start the refresh
    isRefreshing = true;
    refreshTokenSubject.next(null); // block queued requests until refresh completes

    return authService.refreshToken().pipe(
      switchMap((res) => {
        isRefreshing = false;
        const newToken = res.Data.AccessToken;
        refreshTokenSubject.next(newToken); // unblock all queued requests
        // Retry the original request with the new token
        return next(addToken(req, newToken));
      }),
      catchError((refreshError) => {
        isRefreshing = false;
        refreshTokenSubject.next(null);
        // Refresh token itself expired — force login
        console.error('Token refresh failed:', refreshError);
        authService.clearSession();
        return throwError(() => refreshError);
      })
    );
  } else {
    // Another request already triggered a refresh — wait for it to complete
    return refreshTokenSubject.pipe(
      filter(token => token !== null),   // wait until refresh completes
      take(1),                           // take the first emitted token
      switchMap(token => next(addToken(req, token!))) // retry with new token
    );
  }
}

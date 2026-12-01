import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import { ApiResponse, AuthResponse, LoginRequest, UserProfile } from '../../../shared/models/auth.model';
import { environment } from '../../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private baseUrl = `${environment.gatewayApiUrl}/gateway/auth`;

  constructor(private http: HttpClient, private router: Router) {}

  // POST /api/user/login
  login(credentials: LoginRequest) {
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}/login`, credentials)
      .pipe(
        tap((res) => {
          // store token and role in sessionStorage on success
          sessionStorage.setItem('token', res.Data.AccessToken);
          sessionStorage.setItem('refreshToken', res.Data.RefreshToken);
          sessionStorage.setItem('role', res.Data.Role);
          sessionStorage.setItem('email', res.Data.Email);
        })
      );
  }

  // POST /api/user/register
  register(dto: { FullName: string; UserName: string; Email: string; PhoneNumber: string; Password: string; Role: string }) {
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}/register`, dto)
      .pipe(
        tap((res) => {
          sessionStorage.setItem('token', res.Data.AccessToken);
          sessionStorage.setItem('refreshToken', res.Data.RefreshToken);
          sessionStorage.setItem('role', res.Data.Role);
          sessionStorage.setItem('email', res.Data.Email);
        })
      );
  }

  // POST /api/user/logout
  // Fire-and-forget: clears session immediately, revokes token in background.
  logout(refreshToken: string) {
    // Best-effort server-side revocation — subscribe to actually send the request
    this.http.post<ApiResponse<string>>(
      `${this.baseUrl}/logout?confirm=true`,
      { ConfirmLogout: 'true', RefreshToken: refreshToken }
    ).subscribe({ error: () => {} });

    // Always clear session regardless of server response
    this.clearSession();
  }

  // POST /api/user/refresh-token
  refreshToken() {
    const token = sessionStorage.getItem('refreshToken');
    if (!token) {
      throw new Error('No refresh token available');
    }
    
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}/refresh-token`, `"${token}"`, {
        headers: { 'Content-Type': 'application/json' },
      })
      .pipe(
        tap((res) => {
          sessionStorage.setItem('token', res.Data.AccessToken);
          sessionStorage.setItem('refreshToken', res.Data.RefreshToken);
        })
      );
  }

  // POST /api/user/verify-email
  verifyEmail(email: string, otp: string) {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/verify-email`, { Email: email, Otp: otp });
  }

  // POST /api/user/send-email-confirmation (resend OTP — no auth needed)
  resendEmailOtp(email: string) {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/send-email-confirmation`, { Email: email });
  }

  // POST /api/user/forgot-password
  forgotPassword(email: string) {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/forgot-password`, { Email: email });
  }

  // POST /api/user/reset-password
  resetPassword(email: string, otp: string, newPassword: string) {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/reset-password`, {
      Email: email,
      Otp: otp,
      NewPassword: newPassword
    });
  }

  // GET /api/user/profile
  getProfile() {
    return this.http.get<ApiResponse<UserProfile>>(`${this.baseUrl}/profile`);
  }

  // PATCH /api/user/profile
  updateProfile(dto: { fullName: string; phoneNumber: string }) {
    return this.http.patch<ApiResponse<UserProfile>>(`${this.baseUrl}/profile`, dto);
  }

  // POST /api/user/change-password
  changePassword(oldPassword: string, newPassword: string) {
    return this.http.post<ApiResponse<string>>(`${this.baseUrl}/change-password`, {
      oldpassword: oldPassword,
      newpassword: newPassword
    });
  }

  isLoggedIn(): boolean {
    return !!sessionStorage.getItem('token');
  }

  getRole(): string | null {
    return sessionStorage.getItem('role');
  }

  getToken(): string | null {
    return sessionStorage.getItem('token');
  }

  clearSession() {
    sessionStorage.clear();
    this.router.navigate(['/login']);
  }
}

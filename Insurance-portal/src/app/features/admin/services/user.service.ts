import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { tap } from 'rxjs/operators';
import { environment } from '../../../../environments/environment';
import { AdminApiResponse } from '../../../shared/models/auth.model';
import { AdminUser, AdminUserDetail } from '../../../shared/models/user.model';

@Injectable({ providedIn: 'root' })
export class UserService {
  private baseUrl = `${environment.gatewayApiUrl}/gateway/admin/users`;

  // Cache
  private _users: AdminUser[] | null = null;

  constructor(private http: HttpClient) {}

  getAllUsers(): Observable<AdminApiResponse<AdminUser[]>> {
    if (this._users) {
      return of({ success: true, data: this._users, message: '', errors: null });
    }
    return this.http.get<AdminApiResponse<AdminUser[]>>(this.baseUrl).pipe(
      tap(res => this._users = res.data)
    );
  }

  getUserById(id: string) {
    return this.http.get<AdminApiResponse<AdminUserDetail>>(`${this.baseUrl}/${id}`);
  }

  deactivateUser(id: string) {
    return this.http.patch<AdminApiResponse<string>>(`${this.baseUrl}/${id}/deactivate`, {}).pipe(
      tap(() => this._users = null) // clear cache so list refreshes
    );
  }

  activateUser(id: string) {
    return this.http.patch<AdminApiResponse<string>>(`${this.baseUrl}/${id}/activate`, {}).pipe(
      tap(() => this._users = null) // clear cache so list refreshes
    );
  }

  clearCache() {
    this._users = null;
  }
}

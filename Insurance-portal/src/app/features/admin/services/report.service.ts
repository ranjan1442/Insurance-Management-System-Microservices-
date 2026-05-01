import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { tap } from 'rxjs/operators';
import { environment } from '../../../../environments/environment';
import { AdminApiResponse } from '../../../shared/models/auth.model';
import { ClaimStats, Dashboard, PolicyStats } from '../../../shared/models/report.model';

@Injectable({ providedIn: 'root' })
export class ReportService {
  private baseUrl = `${environment.gatewayApiUrl}/gateway/admin/reports`;

  // Cache
  private _dashboard: Dashboard | null = null;

  constructor(private http: HttpClient) {}

  getDashboard(): Observable<AdminApiResponse<Dashboard>> {
    if (this._dashboard) {
      return of({ success: true, data: this._dashboard, message: '', errors: null });
    }
    return this.http.get<AdminApiResponse<Dashboard>>(`${this.baseUrl}/dashboard`).pipe(
      tap(res => this._dashboard = res.data)
    );
  }

  getClaimStats() {
    return this.http.get<AdminApiResponse<ClaimStats>>(`${this.baseUrl}/claims`);
  }

  getPolicyStats() {
    return this.http.get<AdminApiResponse<PolicyStats>>(`${this.baseUrl}/policies`);
  }

  // Call this on logout to clear cache
  clearCache() {
    this._dashboard = null;
  }
}

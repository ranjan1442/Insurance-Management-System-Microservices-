import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { tap } from 'rxjs/operators';
import { environment } from '../../../../environments/environment';
import { AdminApiResponse } from '../../../shared/models/auth.model';
import { PagedResult, PolicyDetail, PolicyFilter, PolicyList } from '../../../shared/models/policy.model';

@Injectable({ providedIn: 'root' })
export class PolicyService {
  private baseUrl = `${environment.gatewayApiUrl}/gateway/admin/policies`;

  private _policies: PagedResult<PolicyList> | null = null;
  private _lastFilter: string = '';

  constructor(private http: HttpClient) {}

  getAllPolicies(filter: PolicyFilter): Observable<AdminApiResponse<PagedResult<PolicyList>>> {
    const filterKey = JSON.stringify(filter);
    if (this._policies && this._lastFilter === filterKey) {
      return of({ success: true, data: this._policies, message: '', errors: null });
    }

    let params = new HttpParams()
      .set('page', filter.page.toString())
      .set('pageSize', filter.pageSize.toString());

    if (filter.status) params = params.set('status', filter.status);
    if (filter.policyType) params = params.set('policyType', filter.policyType);
    if (filter.userId) params = params.set('userId', filter.userId);
    if (filter.userId) params = params.set('userId', filter.userId);

    return this.http.get<AdminApiResponse<PagedResult<PolicyList>>>(this.baseUrl, { params }).pipe(
      tap(res => {
        this._policies = res.data;
        this._lastFilter = filterKey;
      })
    );
  }

  getPolicyById(id: string): Observable<AdminApiResponse<PolicyDetail>> {
    return this.http.get<AdminApiResponse<PolicyDetail>>(`${this.baseUrl}/${id}`);
  }

  cancelPolicy(id: string): Observable<AdminApiResponse<string>> {
    return this.http.post<AdminApiResponse<string>>(`${this.baseUrl}/${id}/cancel`, {}).pipe(
      tap(() => this._policies = null)
    );
  }

  updatePolicyStatus(id: string, status: string): Observable<AdminApiResponse<any>> {
    return this.http.patch<AdminApiResponse<any>>(`${this.baseUrl}/${id}/status`, { status }).pipe(
      tap(() => this._policies = null) // clear cache after status change
    );
  }

  clearCache() {
    this._policies = null;
    this._lastFilter = '';
  }
}

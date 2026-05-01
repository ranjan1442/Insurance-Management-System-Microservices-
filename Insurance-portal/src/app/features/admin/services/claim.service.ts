import { Injectable } from '@angular/core';
import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { tap } from 'rxjs/operators';
import { environment } from '../../../../environments/environment';
import { AdminApiResponse } from '../../../shared/models/auth.model';
import { ClaimDetail, ClaimDocument, ClaimFilter, ClaimList, PagedResult } from '../../../shared/models/claim.model';

@Injectable({ providedIn: 'root' })
export class ClaimService {
  private baseUrl = `${environment.gatewayApiUrl}/gateway/admin/claims`;

  private _claims: PagedResult<ClaimList> | null = null;
  private _lastFilter = '';

  constructor(private http: HttpClient) {}

  getAllClaims(filter: ClaimFilter): Observable<AdminApiResponse<PagedResult<ClaimList>>> {
    const filterKey = JSON.stringify(filter);
    if (this._claims && this._lastFilter === filterKey) {
      return of({ success: true, data: this._claims, message: '', errors: null });
    }

    let params = new HttpParams()
      .set('page', filter.page.toString())
      .set('pageSize', filter.pageSize.toString());

    if (filter.status) params = params.set('status', filter.status);
    if (filter.fromDate) params = params.set('fromDate', filter.fromDate);
    if (filter.toDate) params = params.set('toDate', filter.toDate);
    if ((filter as any).userId) params = params.set('userId', (filter as any).userId);
    if (filter.userId) params = params.set('userId', filter.userId);

    return this.http.get<AdminApiResponse<PagedResult<ClaimList>>>(this.baseUrl, { params }).pipe(
      tap(res => {
        this._claims = res.data;
        this._lastFilter = filterKey;
      })
    );
  }

  getClaimById(id: string): Observable<AdminApiResponse<ClaimDetail>> {
    return this.http.get<AdminApiResponse<ClaimDetail>>(`${this.baseUrl}/${id}`);
  }

  getDocuments(id: string): Observable<AdminApiResponse<ClaimDocument[]>> {
    return this.http.get<AdminApiResponse<ClaimDocument[]>>(`${this.baseUrl}/${id}/documents`);
  }

  downloadAllDocuments(id: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/${id}/documents/download`, {
      responseType: 'blob',
      observe: 'response'
    });
  }

  viewSingleDocument(claimId: string, documentId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/${claimId}/documents/${documentId}/view`, {
      responseType: 'blob',
      observe: 'response'
    });
  }

  startReview(id: string): Observable<AdminApiResponse<any>> {
    return this.http.post<AdminApiResponse<any>>(`${this.baseUrl}/${id}/review`, {}).pipe(
      tap(() => this._claims = null)
    );
  }

  approveClaim(id: string): Observable<AdminApiResponse<any>> {
    return this.http.post<AdminApiResponse<any>>(`${this.baseUrl}/${id}/approve`, {}).pipe(
      tap(() => this._claims = null)
    );
  }

  rejectClaim(id: string, rejectionReason: string): Observable<AdminApiResponse<any>> {
    return this.http.post<AdminApiResponse<any>>(`${this.baseUrl}/${id}/reject`, { rejectionReason }).pipe(
      tap(() => this._claims = null)
    );
  }

  closeClaim(id: string): Observable<AdminApiResponse<any>> {
    return this.http.post<AdminApiResponse<any>>(`${this.baseUrl}/${id}/close`, {}).pipe(
      tap(() => this._claims = null)
    );
  }

  clearCache() {
    this._claims = null;
    this._lastFilter = '';
  }
}

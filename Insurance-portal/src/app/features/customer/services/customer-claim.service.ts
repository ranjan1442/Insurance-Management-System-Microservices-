import { Injectable } from '@angular/core';
import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ClaimList, ClaimDetail } from '../../../shared/models/claim.model';

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

@Injectable({ providedIn: 'root' })
export class CustomerClaimService {
  private base = `${environment.gatewayApiUrl}/gateway`;

  constructor(private http: HttpClient) {}

  // GET /gateway/claims — backend returns flat list wrapped in { success, data: ClaimListDTO[] }
  getMyClaims(page = 1, pageSize = 50): Observable<ClaimList[]> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<any>(`${this.base}/claims`, { params }).pipe(
      map(res => {
        const raw: any[] = res?.data ?? res ?? [];
        return raw.map(c => this.mapClaimList(c));
      })
    );
  }

  // GET /gateway/claims/:id
  getClaimById(id: string): Observable<ClaimDetail> {
    return this.http.get<any>(`${this.base}/claims/${id}`).pipe(
      map(res => this.mapClaimDetail(res?.data ?? res))
    );
  }

  // POST /gateway/claims
  initiateClaim(dto: { policyId: string; claimAmount: number; reason: string; description?: string }): Observable<any> {
    return this.http.post<any>(`${this.base}/claims`, dto);
  }

  // POST /gateway/claims/:id/submit
  submitClaim(id: string): Observable<any> {
    return this.http.post<any>(`${this.base}/claims/${id}/submit`, {});
  }

  // POST /gateway/claims/:id/documents
  uploadDocument(id: string, file: File): Observable<any> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<any>(`${this.base}/claims/${id}/documents`, formData);
  }

  // DELETE /gateway/claims/:id/documents/:documentId
  deleteDocument(claimId: string, documentId: string): Observable<any> {
    return this.http.delete<any>(`${this.base}/claims/${claimId}/documents/${documentId}`);
  }

  // GET /gateway/claims/:id/documents
  getDocuments(id: string): Observable<any> {
    return this.http.get<any>(`${this.base}/claims/${id}/documents`).pipe(
      map(res => res?.data ?? res ?? [])
    );
  }

  // GET /gateway/claims/:id/documents/download
  downloadDocuments(id: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.base}/claims/${id}/documents/download`, {
      responseType: 'blob',
      observe: 'response'
    });
  }

  // GET /gateway/claims/:claimId/documents/:documentId — fetch single doc blob for inline viewing
  viewDocument(claimId: string, documentId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.base}/claims/${claimId}/documents/${documentId}`, {
      responseType: 'blob',
      observe: 'response'
    });
  }

  // ── Mappers ──────────────────────────────────────────────────────────────

  private mapClaimList(c: any): ClaimList {
    return {
      claimId:     c.ClaimId     ?? c.claimId,
      policyId:    c.PolicyId    ?? c.policyId,
      userId:      c.UserId      ?? c.userId      ?? '',
      claimAmount: c.ClaimAmount ?? c.claimAmount ?? 0,
      reason:      c.Reason      ?? c.reason      ?? '',
      status:      c.Status      ?? c.status      ?? '',
      createdAt:   c.CreatedAt   ?? c.createdAt   ?? '',
      submittedAt: c.SubmittedAt ?? c.submittedAt ?? null,
      updatedAt:   c.UpdatedAt   ?? c.updatedAt   ?? null,
    };
  }

  private mapClaimDetail(c: any): ClaimDetail {
    return {
      ...this.mapClaimList(c),
      description:     c.Description     ?? c.description     ?? null,
      approvedAt:      c.ApprovedAt      ?? c.approvedAt      ?? null,
      rejectedAt:      c.RejectedAt      ?? c.rejectedAt      ?? null,
      approvedBy:      c.ApprovedBy      ?? c.approvedBy      ?? null,
      rejectionReason: c.RejectionReason ?? c.rejectionReason ?? null,
      documents: (c.Documents ?? c.documents ?? []).map((d: any) => ({
        documentId:    d.DocumentId    ?? d.documentId,
        fileName:      d.FileName      ?? d.fileName,
        contentType:   d.ContentType   ?? d.contentType,
        fileSizeBytes: d.FileSizeBytes ?? d.fileSizeBytes,
        uploadedAt:    d.UploadedAt    ?? d.uploadedAt,
      }))
    };
  }
}

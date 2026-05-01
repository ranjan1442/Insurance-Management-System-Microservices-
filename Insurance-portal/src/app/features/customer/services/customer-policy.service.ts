import { Injectable } from '@angular/core';
import { HttpClient, HttpResponse } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PolicyList, PolicyDetail } from '../../../shared/models/policy.model';
import {
  PremiumResponse,
  HealthPremiumRequest,
  CarPremiumRequest,
  HomePremiumRequest,
  CreatePolicyResponse
} from '../../../shared/models/customer.model';

@Injectable({ providedIn: 'root' })
export class CustomerPolicyService {
  private base = `${environment.gatewayApiUrl}/gateway`;

  constructor(private http: HttpClient) {}

  // GET /gateway/policies → /api/policy/my-policies
  // PolicyService returns PascalCase — map to camelCase
  getMyPolicies(): Observable<PolicyList[]> {
    return this.http.get<any[]>(`${this.base}/policies`).pipe(
      map(items => (items ?? []).map(p => this.mapPolicyList(p)))
    );
  }

  // GET /gateway/policies/:id → /api/policy/{id}
  getPolicyById(id: string): Observable<PolicyDetail> {
    return this.http.get<any>(`${this.base}/policies/${id}`).pipe(
      map(p => this.mapPolicyDetail(p))
    );
  }

  // POST /gateway/policies/:id/cancel
  cancelPolicy(id: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.base}/policies/${id}/cancel`, {});
  }

  // POST /gateway/policies/:id/renew
  renewPolicy(id: string): Observable<any> {
    return this.http.post<any>(`${this.base}/policies/${id}/renew`, {});
  }

  // POST /gateway/policies/:policyId/create-order  → Razorpay order
  createRazorpayOrder(policyId: string): Observable<any> {
    return this.http.post<any>(`${this.base}/policies/${policyId}/create-order`, {});
  }

  // POST /gateway/policies/:policyId/verify-payment → signature verification
  verifyPayment(policyId: string, dto: {
    razorpayOrderId: string;
    razorpayPaymentId: string;
    razorpaySignature: string;
    paymentRecordId: string;
  }): Observable<any> {
    return this.http.post<any>(`${this.base}/policies/${policyId}/verify-payment`, dto);
  }

  // GET /gateway/policies/:policyId/payment-history
  getPaymentHistory(policyId: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/policies/${policyId}/payment-history`).pipe(
      map(items => (items ?? []).map(p => ({
        paymentId:     p.PaymentId     ?? p.paymentId,
        amount:        p.Amount        ?? p.amount,
        paymentDate:        p.PaymentDate        ?? p.paymentDate,
        status:             p.Status             ?? p.status,
        transactionId:      p.RazorpayPaymentId  ?? p.razorpayPaymentId ?? p.TransactionId ?? p.transactionId ?? ''
      })))
    );
  }

  // GET /gateway/policies/:policyId/download
  downloadPolicyDocument(policyId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.base}/policies/${policyId}/download`, {
      responseType: 'blob',
      observe: 'response'
    });
  }

  // ── Premium Calculators ──────────────────────────────────────────────────

  calculateHealthPremium(dto: HealthPremiumRequest): Observable<PremiumResponse> {
    return this.http.post<any>(`${this.base}/policies/premium/health`, dto).pipe(
      map(r => this.mapPremiumResponse(r))
    );
  }

  calculateCarPremium(dto: CarPremiumRequest): Observable<PremiumResponse> {
    return this.http.post<any>(`${this.base}/policies/premium/car`, dto).pipe(
      map(r => this.mapPremiumResponse(r))
    );
  }

  calculateHomePremium(dto: HomePremiumRequest): Observable<PremiumResponse> {
    return this.http.post<any>(`${this.base}/policies/premium/home`, dto).pipe(
      map(r => this.mapPremiumResponse(r))
    );
  }

  // ── Create Policies ──────────────────────────────────────────────────────

  createHealthPolicy(dto: any): Observable<CreatePolicyResponse> {
    return this.http.post<CreatePolicyResponse>(`${this.base}/policies/health`, dto);
  }

  createCarPolicy(dto: any): Observable<CreatePolicyResponse> {
    return this.http.post<CreatePolicyResponse>(`${this.base}/policies/car`, dto);
  }

  createHomePolicy(dto: any): Observable<CreatePolicyResponse> {
    return this.http.post<CreatePolicyResponse>(`${this.base}/policies/home`, dto);
  }

  // ── Mappers (PascalCase → camelCase) ────────────────────────────────────

  private mapPolicyList(p: any): PolicyList {
    return {
      policyId:         p.PolicyId         ?? p.policyId,
      userId:           p.UserId           ?? p.userId           ?? '',
      policyType:       p.PolicyType       ?? p.policyType,
      status:           p.Status           ?? p.status,
      totalPremium:     p.TotalPremium     ?? p.totalPremium     ?? 0,
      paidAmount:       p.PaidAmount       ?? p.paidAmount       ?? 0,
      remainingAmount:  p.RemainingAmount  ?? p.remainingAmount  ?? 0,
      premiumFrequency: p.PremiumFrequency ?? p.premiumFrequency ?? '',
      createdAt:        p.CreatedAt        ?? p.createdAt        ?? '',
      startDate:        p.StartDate        ?? p.startDate        ?? null,
      endDate:          p.EndDate          ?? p.endDate          ?? null
    };
  }

  private mapPolicyDetail(p: any): PolicyDetail {
    const base = this.mapPolicyList(p);
    const car  = p.CarDetails  ?? p.carDetails;
    const home = p.HomeDetails ?? p.homeDetails;
    const hlth = p.HealthDetails ?? p.healthDetails;

    return {
      ...base,
      carDetails: car ? {
        carModel: car.CarModel ?? car.carModel,
        color:    car.Color    ?? car.color,
        vin:      car.VIN      ?? car.vin,
        year:     car.Year     ?? car.year
      } : null,
      homeDetails: home ? {
        houseCost: home.HouseCost ?? home.houseCost,
        floors:    home.Floors    ?? home.floors,
        address:   home.Address   ?? home.address
      } : null,
      healthDetails: hlth ? {
        age:               hlth.Age               ?? hlth.age,
        heightCm:          hlth.HeightCm          ?? hlth.heightCm,
        weightKg:          hlth.WeightKg          ?? hlth.weightKg,
        isSmoker:          hlth.IsSmoker          ?? hlth.isSmoker,
        hasChronicDisease: hlth.HasChronicDisease ?? hlth.hasChronicDisease,
        coverageAmount:    hlth.CoverageAmount    ?? hlth.coverageAmount
      } : null
    };
  }

  private mapPremiumResponse(r: any): PremiumResponse {
    return {
      annualPremium:        r.AnnualPremium        ?? r.annualPremium        ?? 0,
      monthlyPremium:       r.MonthlyPremium       ?? r.monthlyPremium       ?? 0,
      quarterlyPremium:     r.QuarterlyPremium     ?? r.quarterlyPremium     ?? 0,
      coverageAmount:       r.CoverageAmount       ?? r.coverageAmount       ?? 0,
      policyDurationMonths: r.PolicyDurationMonths ?? r.policyDurationMonths ?? 12,
      waitingPeriodDays:    r.WaitingPeriodDays    ?? r.waitingPeriodDays    ?? 0,
      message:              r.Message              ?? r.message              ?? ''
    };
  }
}

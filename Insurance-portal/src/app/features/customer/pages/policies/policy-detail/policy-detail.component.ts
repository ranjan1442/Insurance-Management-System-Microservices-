import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe, SlicePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../../services/customer-policy.service';
import { ToastService } from '../../../../../shared/components/toast/toast.service';
import { ConfirmDialogService } from '../../../../../shared/components/confirm-dialog/confirm-dialog.service';
import { HistoryDrawerService } from '../../../../../shared/components/history-drawer/history-drawer.service';
import { PolicyDetail } from '../../../../../shared/models/policy.model';

export interface PaymentRecord {
  paymentId: string;
  amount: number;
  paymentDate: string;
  status: string;
  transactionId: string;
}

@Component({
  selector: 'app-customer-policy-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, CurrencyPipe, DatePipe, SlicePipe],
  templateUrl: './policy-detail.component.html',
  styleUrl: './policy-detail.component.scss'
})
export class CustomerPolicyDetailComponent implements OnInit {
  policy: PolicyDetail | null = null;
  payments: PaymentRecord[] = [];
  isLoading = true;
  loadingPayments = true;  // true from the start — skeleton shows until data arrives
  paymentsError = false;
  errorMessage = '';
  paying = false;
  cancelling = false;
  renewing = false;
  downloading = false;
  copiedId: string | null = null;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private confirm: ConfirmDialogService,
    private historyDrawer: HistoryDrawerService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.loadPolicy(id);
  }

  private loadPolicy(id: string) {
    this.isLoading = true;
    this.policyService.getPolicyById(id).subscribe({
      next: (policy) => {
        this.policy = policy;
        this.isLoading = false;
        this.cdr.detectChanges();
        this.loadPaymentHistory(id);
      },
      error: () => {
        this.errorMessage = 'Failed to load policy details.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  private loadPaymentHistory(id: string) {
    this.loadingPayments = true;
    this.paymentsError = false;
    this.policyService.getPaymentHistory(id).subscribe({
      next: (records) => {
        this.payments = records ?? [];
        this.loadingPayments = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.paymentsError = true;
        this.loadingPayments = false;
        this.cdr.detectChanges();
      }
    });
  }

  async payPremium() {
    if (!this.policy) return;
    
    try {
      const confirmed = await this.confirm.confirm({
        title: 'Pay Premium',
        message: `Pay ${this.getInstallmentAmount().toLocaleString('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 })} for your ${this.policy.policyType} policy?`,
        confirmText: 'Pay Now',
        type: 'info'
      });
      
      if (!confirmed) return;

      // Navigate to the dedicated payment page which handles Razorpay
      this.router.navigate(['/customer/policies', this.policy.policyId, 'pay']);
    } catch (error) {
      console.error('Payment confirmation error:', error);
    }
  }

  async cancelPolicy() {
    if (!this.policy) return;
    
    try {
      const confirmed = await this.confirm.confirm({
        title: 'Cancel Policy',
        message: `Are you sure you want to cancel your ${this.policy.policyType} policy? This action cannot be undone.`,
        confirmText: 'Yes, Cancel Policy',
        type: 'danger'
      });
      
      if (!confirmed) return;

      this.cancelling = true;
      this.cdr.detectChanges();
      
      this.policyService.cancelPolicy(this.policy.policyId).subscribe({
        next: (res) => {
          this.toast.success(res?.message || 'Policy cancelled.');
          this.policy!.status = 'Cancelled';
          this.cancelling = false;
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || 'Failed to cancel policy.');
          this.cancelling = false;
          this.cdr.detectChanges();
        }
      });
    } catch (error) {
      console.error('Cancel confirmation error:', error);
      this.cancelling = false;
      this.cdr.detectChanges();
    }
  }

  copyToClipboard(text: string, id: string) {
    navigator.clipboard.writeText(text).then(() => {
      this.copiedId = id;
      this.cdr.detectChanges();
      setTimeout(() => { this.copiedId = null; this.cdr.detectChanges(); }, 2000);
    });
  }

  openHistoryDrawer() {
    if (!this.policy) return;
    this.historyDrawer.open({
      policyId:         this.policy.policyId,
      userId:           this.policy.userId,
      policyType:       this.policy.policyType,
      status:           this.policy.status,
      totalPremium:     this.policy.totalPremium,
      paidAmount:       this.policy.paidAmount,
      remainingAmount:  this.policy.remainingAmount,
      premiumFrequency: this.policy.premiumFrequency,
      createdAt:        this.policy.createdAt,
      startDate:        this.policy.startDate,
      endDate:          this.policy.endDate,
    });
    this.historyDrawer.setRecords(this.payments);
  }

  // ── Feature: File a Claim shortcut ────────────────────────────────────────
  fileClaim(): void {
    if (!this.policy) return;
    this.router.navigate(['/customer/claims/new'], {
      queryParams: { policyId: this.policy.policyId }
    });
  }

  // ── Feature: Renew Policy ─────────────────────────────────────────────────
  async renewPolicy(): Promise<void> {
    if (!this.policy) return;
    try {
      const confirmed = await this.confirm.confirm({
        title: 'Renew Policy',
        message: `Renew your ${this.policy.policyType} policy? A new policy will be created in Draft status. You'll need to make a payment to activate it.`,
        confirmText: 'Renew',
        type: 'info'
      });
      if (!confirmed) return;

      this.renewing = true;
      this.cdr.detectChanges();

      this.policyService.renewPolicy(this.policy.policyId).subscribe({
        next: (res) => {
          const newId = res?.policyId ?? res?.PolicyId;
          this.toast.success(res?.message || 'Policy renewed. Proceed to payment to activate.');
          this.renewing = false;
          // Navigate to the new policy's payment page
          if (newId) {
            this.router.navigate(['/customer/policies', newId, 'pay']);
          } else {
            this.router.navigate(['/customer/policies']);
          }
        },
        error: (err) => {
          this.toast.error(err?.error?.message || 'Failed to renew policy.');
          this.renewing = false;
          this.cdr.detectChanges();
        }
      });
    } catch (err) {
      this.renewing = false;
      this.cdr.detectChanges();
    }
  }

  // ── Feature: Next payment due date ────────────────────────────────────────
  /**
   * Computes the next installment due date from startDate + (installmentsPaid * period).
   * Returns null if the policy is fully paid or has no start date.
   */
  getNextPaymentDue(): Date | null {
    if (!this.policy?.startDate) return null;
    if (!this.canPay()) return null;

    const start = new Date(this.policy.startDate);
    const paid  = this.getInstallmentsPaid();
    const freq  = this.policy.premiumFrequency;

    const next = new Date(start);
    if (freq === 'Monthly')   next.setMonth(next.getMonth() + paid);
    else if (freq === 'Quarterly') next.setMonth(next.getMonth() + paid * 3);
    else next.setFullYear(next.getFullYear() + paid);

    return next;
  }

  async downloadPolicy() {
    if (!this.policy) return;
    
    try {
      const confirmed = await this.confirm.confirm({
        title: 'Download Policy Document',
        message: `Download the policy document for your ${this.policy.policyType} policy?`,
        confirmText: 'Download',
        type: 'info'
      });
      
      if (!confirmed) return;

      this.downloading = true;
      this.cdr.detectChanges();
      
      this.policyService.downloadPolicyDocument(this.policy.policyId).subscribe({
        next: (response) => {
          // Extract filename from response headers or use default
          const contentDisposition = response.headers.get('content-disposition');
          let fileName = `policy_${this.policy!.policyId}.pdf`;
          
          if (contentDisposition) {
            const fileNameMatch = contentDisposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
            if (fileNameMatch && fileNameMatch[1]) {
              fileName = fileNameMatch[1].replace(/['"]/g, '');
            }
          }

          // Create blob and download
          const blob = response.body!;
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = fileName;
          document.body.appendChild(a);
          a.click();
          document.body.removeChild(a);
          window.URL.revokeObjectURL(url);
          
          this.toast.success('Policy document downloaded successfully!');
          this.downloading = false;
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || 'Failed to download policy document.');
          this.downloading = false;
          this.cdr.detectChanges();
        }
      });
    } catch (error) {
      console.error('Download confirmation error:', error);
      this.downloading = false;
      this.cdr.detectChanges();
    }
  }

  // ── Coverage period ───────────────────────────────────────────────────────

  getCoverageDaysTotal(): number {
    if (!this.policy?.startDate || !this.policy?.endDate) return 365;
    const start = new Date(this.policy.startDate).getTime();
    const end   = new Date(this.policy.endDate).getTime();
    return Math.round((end - start) / (1000 * 60 * 60 * 24));
  }

  getCoverageDaysRemaining(): number {
    if (!this.policy?.endDate) return 0;
    const now = Date.now();
    const end = new Date(this.policy.endDate).getTime();
    return Math.max(0, Math.round((end - now) / (1000 * 60 * 60 * 24)));
  }

  getCoverageElapsedPercent(): number {
    if (!this.policy?.startDate || !this.policy?.endDate) return 0;
    const start   = new Date(this.policy.startDate).getTime();
    const end     = new Date(this.policy.endDate).getTime();
    const now     = Date.now();
    const elapsed = Math.max(0, now - start);
    const total   = end - start;
    return Math.min(100, Math.round((elapsed / total) * 100));
  }

  getCoverageUrgency(): 'safe' | 'warning' | 'critical' {
    const days = this.getCoverageDaysRemaining();
    if (days > 60)  return 'safe';
    if (days > 30)  return 'warning';
    return 'critical';
  }

  // ── Payment helpers ───────────────────────────────────────────────────────

  /** Maps frequency string → number of installments per year. */
  private readonly INSTALLMENT_COUNT: Record<string, number> = {
    Monthly:   12,
    Quarterly:  4,
    Yearly:     1,
  };

  /**
   * Returns the exact per-installment amount.
   * Uses floor-then-distribute logic so the sum of all installments
   * never exceeds totalPremium due to rounding.
   * e.g. ₹10,000 / 12 = ₹833.33 → stored as ₹833 (last installment absorbs ₹4 remainder).
   */
  getInstallmentAmount(): number {
    if (!this.policy) return 0;
    const count = this.INSTALLMENT_COUNT[this.policy.premiumFrequency] ?? 1;
    // Math.floor keeps each installment ≤ true share; the last payment covers any remainder.
    return Math.floor(this.policy.totalPremium / count);
  }

  /**
   * Returns how many full installments have been paid.
   * Uses floor so a partial payment never inflates the count.
   */
  getInstallmentsPaid(): number {
    if (!this.policy?.paidAmount) return 0;
    const inst = this.getInstallmentAmount();
    if (inst <= 0) return 0;
    // floor: only count installments that are fully covered by paidAmount.
    return Math.min(
      Math.floor(this.policy.paidAmount / inst),
      this.getInstallmentsTotal()
    );
  }

  getInstallmentsTotal(): number {
    return this.INSTALLMENT_COUNT[this.policy?.premiumFrequency ?? ''] ?? 1;
  }

  getPaidPercent(): number {
    if (!this.policy?.totalPremium) return 0;
    // Clamp to 100 — paidAmount should never exceed totalPremium but guard anyway.
    return Math.min(100, Math.round((this.policy.paidAmount / this.policy.totalPremium) * 100));
  }

  getPaymentsTotal(): number {
    return this.payments.reduce((sum, p) => sum + p.amount, 0);
  }

  // ── BMI ───────────────────────────────────────────────────────────────────

  getBMI(): number {
    const h = this.policy?.healthDetails;
    if (!h?.heightCm || !h?.weightKg) return 0;
    const heightM = h.heightCm / 100;
    return Math.round((h.weightKg / (heightM * heightM)) * 10) / 10;
  }

  getBMICategory(): { label: string; color: string } {
    const bmi = this.getBMI();
    if (bmi < 18.5) return { label: 'Underweight', color: '#60a5fa' };
    if (bmi < 25)   return { label: 'Normal',      color: '#4ade80' };
    if (bmi < 30)   return { label: 'Overweight',  color: '#facc15' };
    return             { label: 'Obese',         color: '#f87171' };
  }

  // ── Status helpers ────────────────────────────────────────────────────────

  getStatusBanner(): { icon: string; message: string; type: 'info' | 'success' | 'warning' | 'error' } | null {
    if (!this.policy) return null;
    switch (this.policy.status) {
      case 'Draft':
        return { icon: 'payments', message: 'Your policy is not active yet. Make your first payment to activate coverage.', type: 'warning' };
      case 'PendingPayment':
        return { icon: 'pending_actions', message: 'Payment is pending. Complete your payment to activate this policy.', type: 'warning' };
      case 'Active':
        if (this.getCoverageDaysRemaining() <= 30) {
          return { icon: 'schedule', message: `Your policy expires in ${this.getCoverageDaysRemaining()} days. Consider renewing soon.`, type: 'warning' };
        }
        return { icon: 'verified', message: `Coverage is active until ${new Date(this.policy.endDate!).toLocaleDateString('en-IN', { day: 'numeric', month: 'long', year: 'numeric' })}.`, type: 'success' };
      case 'Expired':
        return { icon: 'event_busy', message: `This policy expired on ${new Date(this.policy.endDate!).toLocaleDateString('en-IN', { day: 'numeric', month: 'long', year: 'numeric' })}.`, type: 'error' };
      case 'Cancelled':
        return { icon: 'cancel', message: 'This policy has been cancelled and is no longer active.', type: 'error' };
      default:
        return null;
    }
  }

  getPolicyIcon(type: string): string {
    const map: Record<string, string> = { 'Health': 'health_and_safety', 'Car': 'directions_car', 'Home': 'home' };
    return map[type] ?? 'policy';
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      'Active': 'badge-green', 'PendingPayment': 'badge-yellow',
      'Draft': 'badge-blue', 'Cancelled': 'badge-red', 'Expired': 'badge-gray'
    };
    return map[status] ?? 'badge-gray';
  }

  getStatusLabel(status: string): string {
    return status === 'PendingPayment' ? 'Pending Payment' : status;
  }

  canPay(): boolean {
    return !!this.policy &&
      (this.policy.status === 'Draft' || this.policy.status === 'PendingPayment' || this.policy.status === 'Active') &&
      this.policy.remainingAmount > 0;
  }

  canCancel(): boolean {
    return this.policy?.status === 'Active' || this.policy?.status === 'PendingPayment';
  }

  canRenew(): boolean {
    return this.policy?.status === 'Expired' || this.policy?.status === 'Cancelled';
  }

  canFileClaim(): boolean {
    return this.policy?.status === 'Active' || this.policy?.status === 'PendingPayment';
  }

  shortId(id: string): string {
    return 'POL-' + id.substring(0, 8).toUpperCase();
  }
}

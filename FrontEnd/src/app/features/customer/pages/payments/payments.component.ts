import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe, SlicePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../services/customer-policy.service';
import { ToastService } from '../../../../shared/components/toast/toast.service';
import { PolicyList } from '../../../../shared/models/policy.model';

export interface PaymentRecord {
  paymentId: string;
  amount: number;
  paymentDate: string;
  status: string;
  transactionId: string;
}

interface PolicyPaymentState {
  policy: PolicyList;
  expanded: boolean;
  loading: boolean;
  error: boolean;
  payments: PaymentRecord[];
  loaded: boolean;
}

@Component({
  selector: 'app-payments',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe, SlicePipe, RouterLink],
  templateUrl: './payments.component.html',
  styleUrl: './payments.component.scss'
})
export class PaymentsComponent implements OnInit {
  states: PolicyPaymentState[] = [];
  loadingPolicies = true;
  errorMessage = '';
  copiedId: string | null = null;

  constructor(
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.policyService.getMyPolicies().subscribe({
      next: (policies) => {
        this.states = policies.map(p => ({
          policy: p,
          expanded: false,
          loading: false,
          error: false,
          payments: [],
          loaded: false
        }));
        this.loadingPolicies = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load policies.';
        this.loadingPolicies = false;
        this.cdr.detectChanges();
      }
    });
  }

  toggle(state: PolicyPaymentState): void {
    state.expanded = !state.expanded;
    if (state.expanded && !state.loaded) {
      this.loadPayments(state);
    }
    this.cdr.detectChanges();
  }

  private loadPayments(state: PolicyPaymentState): void {
    state.loading = true;
    state.error = false;
    this.cdr.detectChanges();

    this.policyService.getPaymentHistory(state.policy.policyId).subscribe({
      next: (records) => {
        state.payments = records ?? [];
        state.loading = false;
        state.loaded = true;
        this.cdr.detectChanges();
      },
      error: () => {
        state.error = true;
        state.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  copyToClipboard(text: string, id: string): void {
    navigator.clipboard.writeText(text).then(() => {
      this.copiedId = id;
      this.cdr.detectChanges();
      setTimeout(() => { this.copiedId = null; this.cdr.detectChanges(); }, 2000);
    });
  }

  getPolicyIcon(type: string): string {
    const map: Record<string, string> = { Health: 'health_and_safety', Car: 'directions_car', Home: 'home' };
    return map[type] ?? 'policy';
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      Active: 'badge-green', PendingPayment: 'badge-yellow',
      Draft: 'badge-blue', Cancelled: 'badge-red', Expired: 'badge-gray'
    };
    return map[status] ?? 'badge-gray';
  }

  getStatusLabel(status: string): string {
    return status === 'PendingPayment' ? 'Pending Payment' : status;
  }

  shortId(id: string): string {
    return 'POL-' + id.substring(0, 8).toUpperCase();
  }

  getPaidPercent(p: PolicyList): number {
    if (!p.totalPremium) return 0;
    return Math.min(100, Math.round((p.paidAmount / p.totalPremium) * 100));
  }

  getInstallmentAmount(p: PolicyList): number {
    const map: Record<string, number> = { Monthly: 12, Quarterly: 4, Yearly: 1 };
    const count = map[p.premiumFrequency] ?? 1;
    return Math.floor(p.totalPremium / count);
  }

  getInstallmentsTotal(p: PolicyList): number {
    const map: Record<string, number> = { Monthly: 12, Quarterly: 4, Yearly: 1 };
    return map[p.premiumFrequency] ?? 1;
  }

  getInstallmentsPaid(p: PolicyList): number {
    const inst = this.getInstallmentAmount(p);
    if (inst <= 0) return 0;
    return Math.min(Math.floor(p.paidAmount / inst), this.getInstallmentsTotal(p));
  }

  getPaymentsTotal(payments: PaymentRecord[]): number {
    return payments.reduce((sum, p) => sum + p.amount, 0);
  }
}

import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CustomerPolicyService } from '../../../services/customer-policy.service';
import { ToastService } from '../../../../../shared/components/toast/toast.service';
import { PolicyList } from '../../../../../shared/models/policy.model';

@Component({
  selector: 'app-policy-list',
  standalone: true,
  imports: [CommonModule, RouterLink, FormsModule, CurrencyPipe, DatePipe],
  templateUrl: './policy-list.component.html',
  styleUrl: './policy-list.component.scss'
})
export class PolicyListComponent implements OnInit {
  allPolicies: PolicyList[] = [];
  filtered:    PolicyList[] = [];
  isLoading    = true;
  errorMessage = '';

  selectedType   = '';
  selectedStatus = '';
  searchTerm     = '';

  typeOptions   = ['', 'Health', 'Car', 'Home'];
  statusOptions = ['', 'Active', 'PendingPayment', 'Draft', 'Cancelled', 'Expired'];

  constructor(
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() { this.load(); }

  load() {
    this.isLoading = true;
    this.policyService.getMyPolicies().subscribe({
      next: (policies) => {
        this.allPolicies = policies;
        this.applyFilters();
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load policies.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  applyFilters() {
    let result = [...this.allPolicies];
    if (this.selectedType)   result = result.filter(p => p.policyType === this.selectedType);
    if (this.selectedStatus) result = result.filter(p => p.status     === this.selectedStatus);
    if (this.searchTerm.trim()) {
      const term = this.searchTerm.toLowerCase();
      result = result.filter(p =>
        p.policyId.toLowerCase().includes(term) ||
        p.policyType.toLowerCase().includes(term)
      );
    }
    this.filtered = result;
  }

  onFilterChange() { this.applyFilters(); }

  // ── Pay Now — always goes through Razorpay checkout page ────────────────
  payNow(policy: PolicyList, event: Event) {
    event.stopPropagation();
    this.router.navigate(['/customer/policies', policy.policyId, 'pay']);
  }

  // ── Helpers ──────────────────────────────────────────────────────────────

  getPolicyIcon(type: string): string {
    const map: Record<string, string> = {
      'Health': 'health_and_safety',
      'Car':    'directions_car',
      'Home':   'home'
    };
    return map[type] ?? 'policy';
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      'Active':         'badge-green',
      'PendingPayment': 'badge-yellow',
      'Draft':          'badge-blue',
      'Cancelled':      'badge-red',
      'Expired':        'badge-gray'
    };
    return map[status] ?? 'badge-gray';
  }

  getStatusLabel(status: string): string {
    return status === 'PendingPayment' ? 'Pending Payment' : status;
  }

  getPaidPercent(p: PolicyList): number {
    if (!p.totalPremium) return 0;
    return Math.min(100, Math.round((p.paidAmount / p.totalPremium) * 100));
  }

  shortId(id: string): string {
    return id.substring(0, 8).toUpperCase();
  }
}

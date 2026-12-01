import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../services/customer-policy.service';
import { CustomerClaimService } from '../../services/customer-claim.service';
import { PolicyList } from '../../../../shared/models/policy.model';
import { ClaimList } from '../../../../shared/models/claim.model';
import {
  PremiumResponse,
  CustomerDashboardStats
} from '../../../../shared/models/customer.model';

type PolicyTab = 'health' | 'car' | 'home';

@Component({
  selector: 'app-customer-dashboard',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, FormsModule, CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './customer-dashboard.component.html',
  styleUrl: './customer-dashboard.component.scss'
})
export class CustomerDashboardComponent implements OnInit {
  userEmail: string | null = null;
  userInitials = '';
  selectedPolicyOption = 'Option 1';

  // Stats
  stats: CustomerDashboardStats = {
    activePolicies: 0,
    pendingClaims: 0,
    totalPremiumPaid: 0,
    amountDue: 0
  };

  // Recent data
  recentPolicies: PolicyList[] = [];
  recentClaims: ClaimList[] = [];

  // Quick actions
  pendingPaymentPolicies: PolicyList[] = [];
  draftClaims: ClaimList[] = [];

  // Loading states
  loadingPolicies = true;
  loadingClaims = true;
  loadingCalculator = false;

  // Premium calculator
  activeTab: PolicyTab = 'health';
  premiumResult: PremiumResponse | null = null;
  calcError = '';

  healthForm!: FormGroup;
  carForm!: FormGroup;
  homeForm!: FormGroup;

  // Fuel tyoer is gaining lot of fuel by electric vechiles in demand type & city tier options (match backend enums)
  fuelTypes = [
    { label: 'Petrol', value: 0 },
    { label: 'Diesel', value: 1 },
    { label: 'Electric', value: 2 }
  ];
  cityTiers = [
    { label: 'Tier 1 (Metro)', value: 0 },
    { label: 'Tier 2 (City)', value: 1 },
    { label: 'Tier 3 (Town)', value: 2 }
  ];

  constructor(
    private fb: FormBuilder,
    private policyService: CustomerPolicyService,
    private claimService: CustomerClaimService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    this.userEmail = sessionStorage.getItem('email');
    this.userInitials = this.getInitials(this.userEmail);
    this.buildForms();
    this.loadPolicies();
    this.loadClaims();
  }

  private getInitials(email: string | null): string {
    if (!email) return 'U';
    const name = email.split('@')[0];
    const parts = name.split(/[._-]/);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : name.substring(0, 2).toUpperCase();
  }

  private buildForms() {
    this.healthForm = this.fb.group({
      age: [30, [Validators.required, Validators.min(1), Validators.max(120)]],
      heightCm: [170, [Validators.required, Validators.min(50), Validators.max(300)]],
      weightKg: [70, [Validators.required, Validators.min(10), Validators.max(500)]],
      coverageAmount: [500000, [Validators.required, Validators.min(1)]],
      isSmoker: [false],
      hasChronicDisease: [false]
    });

    this.carForm = this.fb.group({
      carValue: [800000, [Validators.required, Validators.min(1)]],
      carAge: [2, [Validators.required, Validators.min(0)]],
      fuelType: [0, Validators.required],
      cityTier: [0, Validators.required],
      noClaimBonusPercentage: [0, [Validators.required, Validators.min(0), Validators.max(50)]],
      hasZeroDepCover: [false]
    });

    this.homeForm = this.fb.group({
      houseCost: [5000000, [Validators.required, Validators.min(1)]],
      floors: [2, [Validators.required, Validators.min(1)]],
      location: ['Mumbai', Validators.required],
      hasFireSafety: [false],
      hasSecuritySystem: [false]
    });
  }

  private loadPolicies() {
    this.loadingPolicies = true;
    this.policyService.getMyPolicies().subscribe({
      next: (policies) => {
        const list = policies ?? [];
        this.recentPolicies = list.slice(0, 3);
        this.stats.activePolicies = list.filter(p => p.status === 'Active').length;
        this.stats.totalPremiumPaid = list.reduce((sum, p) => sum + (p.paidAmount ?? 0), 0);
        this.stats.amountDue = list.reduce((sum, p) => sum + (p.remainingAmount ?? 0), 0);
        this.pendingPaymentPolicies = list.filter(p =>
          (p.status === 'Draft' || p.status === 'PendingPayment') && p.remainingAmount > 0
        );
        this.loadingPolicies = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.recentPolicies = [];
        this.loadingPolicies = false;
        this.cdr.detectChanges();
      }
    });
  }

  private loadClaims() {
    this.loadingClaims = true;
    this.claimService.getMyClaims(1, 3).subscribe({
      next: (claims) => {
        const items = claims ?? [];
        this.recentClaims = items.slice(0, 3);
        this.stats.pendingClaims = items.filter(
          (c: any) => c.status === 'Submitted' || c.status === 'UnderReview'
        ).length;
        this.draftClaims = items.filter((c: any) => c.status === 'Draft');
        this.loadingClaims = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.recentClaims = [];
        this.loadingClaims = false;
        this.cdr.detectChanges();
      }
    });
  }

  setTab(tab: PolicyTab) {
    this.activeTab = tab;
    this.premiumResult = null;
    this.calcError = '';
  }

  calculatePremium() {
    this.premiumResult = null;
    this.calcError = '';

    const activeForm = this.getActiveForm();
    if (activeForm.invalid) {
      activeForm.markAllAsTouched();
      return;
    }

    this.loadingCalculator = true;

    const call$ = this.activeTab === 'health'
      ? this.policyService.calculateHealthPremium(this.healthForm.value)
      : this.activeTab === 'car'
        ? this.policyService.calculateCarPremium(this.carForm.value)
        : this.policyService.calculateHomePremium(this.homeForm.value);

    call$.subscribe({
      next: (res) => {
        this.premiumResult = res;
        this.loadingCalculator = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.calcError = err?.error?.message || 'Failed to calculate premium. Please try again.';
        this.loadingCalculator = false;
        this.cdr.detectChanges();
      }
    });
  }

  getActiveForm(): FormGroup {
    return this.activeTab === 'health'
      ? this.healthForm
      : this.activeTab === 'car'
        ? this.carForm
        : this.homeForm;
  }

  // ── Status helpers ───────────────────────────────────────────────────────

  getPolicyStatusClass(status: string): string {
    const map: Record<string, string> = {
      'Active': 'badge-green',
      'PendingPayment': 'badge-yellow',
      'Draft': 'badge-blue',
      'Cancelled': 'badge-red',
      'Expired': 'badge-gray'
    };
    return map[status] ?? 'badge-gray';
  }

  getClaimStatusClass(status: string): string {
    const map: Record<string, string> = {
      'Draft': 'badge-gray',
      'Submitted': 'badge-blue',
      'UnderReview': 'badge-yellow',
      'Approved': 'badge-green',
      'Rejected': 'badge-red',
      'Closed': 'badge-purple'
    };
    return map[status] ?? 'badge-gray';
  }

  getPolicyIcon(type: string): string {
    const map: Record<string, string> = {
      'Health': 'health_and_safety',
      'Car': 'directions_car',
      'Home': 'home'
    };
    return map[type] ?? 'policy';
  }

  formatClaimId(id: string): string {
    return '#CLM-' + id.substring(0, 6).toUpperCase();
  }
}

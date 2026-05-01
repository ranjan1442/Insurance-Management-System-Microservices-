import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { UserService } from '../../services/user.service';
import { PolicyService } from '../../services/policy.service';
import { ClaimService } from '../../services/claim.service';
import { ToastService } from '../../../../shared/components/toast/toast.service';
import { ConfirmDialogService } from '../../../../shared/components/confirm-dialog/confirm-dialog.service';
import { AdminUserDetail } from '../../../../shared/models/user.model';
import { PolicyList } from '../../../../shared/models/policy.model';
import { ClaimList } from '../../../../shared/models/claim.model';

@Component({
  selector: 'app-user-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, CurrencyPipe, DatePipe],
  templateUrl: './user-detail.component.html',
  styleUrl: './user-detail.component.scss'
})
export class UserDetailComponent implements OnInit {
  user: AdminUserDetail | null = null;
  isLoading = true;
  errorMessage = '';
  actionLoading = false;

  activeTab: 'profile' | 'policies' | 'claims' = 'profile';
  policies: PolicyList[] = [];
  claims: ClaimList[] = [];
  policiesLoading = false;
  claimsLoading = false;

  constructor(
    private route: ActivatedRoute,
    private userService: UserService,
    private policyService: PolicyService,
    private claimService: ClaimService,
    private toast: ToastService,
    private confirm: ConfirmDialogService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.userService.getUserById(id).subscribe({
      next: (res) => {
        this.user = res.data;
        this.isLoading = false;
        this.loadPolicies();
        this.loadClaims();
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load user profile.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  loadPolicies() {
    if (!this.user) return;
    this.policiesLoading = true;
    this.policyService.getAllPolicies({ page: 1, pageSize: 100, userId: this.user.userId }).subscribe({
      next: (res) => {
        this.policies = res.data.items;
        this.policiesLoading = false;
        this.cdr.detectChanges();
      },
      error: () => { this.policiesLoading = false; this.cdr.detectChanges(); }
    });
  }

  loadClaims() {
    if (!this.user) return;
    this.claimsLoading = true;
    this.claimService.getAllClaims({ page: 1, pageSize: 100, userId: this.user.userId } as any).subscribe({
      next: (res) => {
        this.claims = res.data.items;
        this.claimsLoading = false;
        this.cdr.detectChanges();
      },
      error: () => { this.claimsLoading = false; this.cdr.detectChanges(); }
    });
  }

  async toggleStatus() {
    if (!this.user) return;
    const action = this.user.isActive ? 'deactivate' : 'activate';
    const confirmed = await this.confirm.confirm({
      title: `${this.user.isActive ? 'Deactivate' : 'Activate'} Account`,
      message: `Are you sure you want to ${action} ${this.user.name}'s account?`,
      confirmText: this.user.isActive ? 'Deactivate' : 'Activate',
      type: this.user.isActive ? 'danger' : 'info'
    });

    if (!confirmed) return;

    this.actionLoading = true;
    const obs = this.user.isActive
      ? this.userService.deactivateUser(this.user.userId)
      : this.userService.activateUser(this.user.userId);

    obs.subscribe({
      next: () => {
        this.user!.isActive = !this.user!.isActive;
        this.actionLoading = false;
        this.toast.success(`User ${this.user!.isActive ? 'activated' : 'deactivated'} successfully.`);
        this.cdr.detectChanges();
      },
      error: () => {
        this.actionLoading = false;
        this.toast.error('Action failed. Please try again.');
        this.cdr.detectChanges();
      }
    });
  }

  getStatusClass(status: string): string {
    switch (status?.toLowerCase()) {
      case 'active': return 'active';
      case 'draft': return 'draft';
      case 'expired': return 'expired';
      case 'cancelled': return 'cancelled';
      default: return '';
    }
  }

  getClaimStatusClass(status: string): string {
    switch (status?.toLowerCase()) {
      case 'submitted': return 'submitted';
      case 'underreview': return 'review';
      case 'approved': return 'approved';
      case 'rejected': return 'rejected';
      case 'closed': return 'closed';
      default: return 'draft';
    }
  }
}

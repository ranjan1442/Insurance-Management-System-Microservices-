import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { PolicyService } from '../../services/policy.service';
import { PolicyDetail } from '../../../../shared/models/policy.model';
import { ToastService } from '../../../../shared/components/toast/toast.service';
import { ConfirmDialogService } from '../../../../shared/components/confirm-dialog/confirm-dialog.service';

@Component({
  selector: 'app-policy-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, CurrencyPipe, DatePipe, FormsModule],
  templateUrl: './policy-detail.component.html',
  styleUrl: './policy-detail.component.scss'
})
export class PolicyDetailComponent implements OnInit {
  policy: PolicyDetail | null = null;
  isLoading = true;
  errorMessage = '';
  actionLoading = false;
  actionMessage = '';
  actionError = false;

  statusOptions = ['Draft', 'PendingPayment', 'Active', 'Cancelled', 'Expired'];
  selectedStatus = '';

  constructor(
    private route: ActivatedRoute,
    private policyService: PolicyService,
    private toast: ToastService,
    private confirm: ConfirmDialogService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.policyService.getPolicyById(id).subscribe({
      next: (res) => {
        this.policy = res.data;
        this.selectedStatus = res.data.status;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load policy.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  async updateStatus() {
    if (!this.policy || this.selectedStatus === this.policy.status) return;

    const confirmed = await this.confirm.confirm({
      title: 'Update Policy Status',
      message: `Change status from "${this.policy.status}" to "${this.selectedStatus}"?`,
      confirmText: 'Update',
      type: 'warning'
    });
    if (!confirmed) return;

    this.actionLoading = true;
    this.actionMessage = '';
    this.actionError = false;

    this.policyService.updatePolicyStatus(this.policy.policyId, this.selectedStatus).subscribe({
      next: () => {
        this.policy!.status = this.selectedStatus;
        this.actionLoading = false;
        this.toast.success(`Status updated to ${this.selectedStatus}.`);
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.actionLoading = false;
        this.actionError = true;
        this.actionMessage = err.error?.message || 'Failed to update status.';
        this.toast.error(this.actionMessage);
        this.cdr.detectChanges();
      }
    });
  }

  async cancelPolicy() {
    if (!this.policy) return;
    this.selectedStatus = 'Cancelled';
    await this.updateStatus();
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
}

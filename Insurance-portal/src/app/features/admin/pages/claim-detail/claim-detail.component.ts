import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ClaimService } from '../../services/claim.service';
import { ClaimDetail } from '../../../../shared/models/claim.model';
import { ToastService } from '../../../../shared/components/toast/toast.service';
import { ConfirmDialogService } from '../../../../shared/components/confirm-dialog/confirm-dialog.service';

@Component({
  selector: 'app-claim-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, CurrencyPipe, DatePipe, FormsModule],
  templateUrl: './claim-detail.component.html',
  styleUrl: './claim-detail.component.scss'
})
export class ClaimDetailComponent implements OnInit {
  claim: ClaimDetail | null = null;
  isLoading = true;
  errorMessage = '';
  actionLoading = false;
  actionMessage = '';
  actionError = false;
  rejectionReason = '';
  showRejectForm = false;

  constructor(
    private route: ActivatedRoute,
    private claimService: ClaimService,
    private toast: ToastService,
    private confirm: ConfirmDialogService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.claimService.getClaimById(id).subscribe({
      next: (res) => {
        this.claim = res.data;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load claim.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  async startReview() {
    const confirmed = await this.confirm.confirm({
      title: 'Start Review',
      message: 'Move this claim to Under Review status?',
      confirmText: 'Start Review',
      type: 'info'
    });
    if (confirmed) this.performAction(() => this.claimService.startReview(this.claim!.claimId), 'UnderReview');
  }

  async approve() {
    const confirmed = await this.confirm.confirm({
      title: 'Approve Claim',
      message: 'Are you sure you want to approve this claim?',
      confirmText: 'Approve',
      type: 'info'
    });
    if (confirmed) this.performAction(() => this.claimService.approveClaim(this.claim!.claimId), 'Approved');
  }

  reject() {
    if (!this.rejectionReason.trim()) return;
    this.showRejectForm = false;
    this.performAction(
      () => this.claimService.rejectClaim(this.claim!.claimId, this.rejectionReason),
      'Rejected'
    );
  }

  async close() {
    const confirmed = await this.confirm.confirm({
      title: 'Close Claim',
      message: 'Close this claim? This action marks it as complete.',
      confirmText: 'Close',
      type: 'warning'
    });
    if (confirmed) this.performAction(() => this.claimService.closeClaim(this.claim!.claimId), 'Closed');
  }

  private performAction(action: () => any, newStatus: string) {
    this.actionLoading = true;
    this.actionMessage = '';
    this.actionError = false;

    action().subscribe({
      next: (res: any) => {
        this.claim!.status = newStatus;
        this.actionLoading = false;
        const msg = res.message || `Claim ${newStatus.toLowerCase()} successfully.`;
        this.actionMessage = msg;
        this.toast.success(msg);
        this.cdr.detectChanges();
      },
      error: (err: any) => {
        this.actionLoading = false;
        this.actionError = true;
        this.actionMessage = err.error?.message || 'Action failed. Please try again.';
        this.toast.error(this.actionMessage);
        this.cdr.detectChanges();
      }
    });
  }

  downloadDocuments() {
    this.claimService.downloadAllDocuments(this.claim!.claimId).subscribe({
      next: (response) => {
        const blob = response.body!;
        const contentType = response.headers.get('content-type') || 'application/octet-stream';
        const disposition = response.headers.get('content-disposition') || '';
        const fileNameMatch = disposition.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
        const fileName = fileNameMatch
          ? fileNameMatch[1].replace(/['"]/g, '')
          : `claim_${this.claim!.claimId}_documents`;

        // Always force download — never open in browser
        const url = window.URL.createObjectURL(new Blob([blob], { type: contentType }));
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        setTimeout(() => window.URL.revokeObjectURL(url), 1000);
      },
      error: () => {
        this.actionError = true;
        this.actionMessage = 'Failed to download documents.';
        this.cdr.detectChanges();
      }
    });
  }

  viewDocument(doc: any) {
    this.claimService.viewSingleDocument(this.claim!.claimId, doc.documentId).subscribe({
      next: (response) => {
        const blob = response.body!;
        const contentType = doc.contentType || response.headers.get('content-type') || 'application/octet-stream';
        const url = window.URL.createObjectURL(new Blob([blob], { type: contentType }));
        window.open(url, '_blank');
        setTimeout(() => window.URL.revokeObjectURL(url), 5000);
      },
      error: () => {
        this.actionError = true;
        this.actionMessage = 'Failed to open document.';
        this.cdr.detectChanges();
      }
    });
  }

  getStatusClass(status: string): string {
    switch (status?.toLowerCase()) {
      case 'submitted': return 'submitted';
      case 'underreview': return 'review';
      case 'approved': return 'approved';
      case 'rejected': return 'rejected';
      case 'closed': return 'closed';
      case 'draft': return 'draft';
      default: return '';
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }
}

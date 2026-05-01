import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CustomerClaimService } from '../../../services/customer-claim.service';
import { ToastService } from '../../../../../shared/components/toast/toast.service';
import { ConfirmDialogService } from '../../../../../shared/components/confirm-dialog/confirm-dialog.service';
import { ClaimDetail, ClaimDocument } from '../../../../../shared/models/claim.model';

@Component({
  selector: 'app-claim-detail',
  standalone: true,
  imports: [CommonModule, RouterLink, CurrencyPipe, DatePipe],
  templateUrl: './claim-detail.component.html',
  styleUrl: './claim-detail.component.scss'
})
export class ClaimDetailComponent implements OnInit {
  claim: ClaimDetail | null = null;
  isLoading = true;
  errorMessage = '';

  uploading = false;
  submitting = false;
  downloading = false;
  loadingDocuments = true; // stays true until the separate documents fetch completes

  constructor(
    private route: ActivatedRoute,
    private claimService: CustomerClaimService,
    private toast: ToastService,
    private confirm: ConfirmDialogService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id')!;
    // Defer to avoid ExpressionChangedAfterItHasBeenCheckedError —
    // isLoading starts true at field init; calling detectChanges() synchronously
    // inside ngOnInit triggers a second check before Angular finishes the first.
    Promise.resolve().then(() => this.loadClaim(id));
  }

  private loadClaim(id: string): void {
    this.isLoading = true;
    this.claimService.getClaimById(id).subscribe({
      next: (claim) => {
        this.claim = claim;
        this.isLoading = false;
        // Fetch documents separately — ClaimDetailDTO doesn't include them
        this.claimService.getDocuments(id).subscribe({
          next: (docs) => {
            if (this.claim) {
              this.claim = { ...this.claim, documents: docs ?? [] };
            }
            this.loadingDocuments = false;
            this.cdr.detectChanges();
          },
          error: () => {
            this.loadingDocuments = false;
            this.cdr.detectChanges();
          }
        });
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.errorMessage = err?.error?.message || 'Failed to load claim details.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }    });
  }

  // ── Document upload ──────────────────────────────────────────────────────

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files?.length || !this.claim) return;

    const file = input.files[0];
    const maxSize = 5 * 1024 * 1024; // 5 MB
    const allowed = ['application/pdf', 'image/jpeg', 'image/png', 'image/jpg'];

    if (file.size > maxSize) {
      this.toast.error('File size exceeds 5 MB limit.');
      input.value = '';
      return;
    }

    if (!allowed.includes(file.type)) {
      this.toast.error('Only PDF, JPG, and PNG files are allowed.');
      input.value = '';
      return;
    }

    this.uploading = true;
    this.cdr.detectChanges();

    this.claimService.uploadDocument(this.claim.claimId, file).subscribe({
      next: () => {
        this.toast.success('Document uploaded successfully.');
        this.uploading = false;
        input.value = '';
        this.loadClaim(this.claim!.claimId);
      },
      error: (err) => {
        this.toast.error(err?.error?.message || 'Upload failed.');
        this.uploading = false;
        input.value = '';
        this.cdr.detectChanges();
      }
    });
  }

  // ── Remove document ──────────────────────────────────────────────────────

  async removeDocument(documentId: string, fileName: string): Promise<void> {
    if (!this.claim) return;

    try {
      const confirmed = await this.confirm.confirm({
        title: 'Remove Document',
        message: `Remove "${fileName}" from this claim? This cannot be undone.`,
        confirmText: 'Remove',
        type: 'danger'
      });
      if (!confirmed) return;

      this.claimService.deleteDocument(this.claim.claimId, documentId).subscribe({
        next: () => {
          this.toast.success('Document removed.');
          // Remove from local list immediately — no need for a full reload
          if (this.claim) {
            this.claim = {
              ...this.claim,
              documents: this.claim.documents.filter(d => d.documentId !== documentId)
            };
          }
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || 'Failed to remove document.');
          this.cdr.detectChanges();
        }
      });
    } catch {
      this.cdr.detectChanges();
    }
  }

  // ── Submit claim ─────────────────────────────────────────────────────────

  async submitClaim(): Promise<void> {
    if (!this.claim) return;

    try {
      const confirmed = await this.confirm.confirm({
        title: 'Submit Claim',
        message: `Submit this claim for review? Once submitted, you cannot upload more documents or edit the claim.`,
        confirmText: 'Submit',
        type: 'warning'
      });
      if (!confirmed) return;

      this.submitting = true;
      this.cdr.detectChanges();

      this.claimService.submitClaim(this.claim.claimId).subscribe({
        next: (res) => {
          this.toast.success(res?.message || 'Claim submitted successfully.');
          this.submitting = false;
          this.loadClaim(this.claim!.claimId);
        },
        error: (err) => {
          this.toast.error(err?.error?.message || 'Failed to submit claim.');
          this.submitting = false;
          this.cdr.detectChanges();
        }
      });
    } catch {
      this.submitting = false;
      this.cdr.detectChanges();
    }
  }

  // ── View single document ─────────────────────────────────────────────────

  viewDocument(documentId: string, fileName: string, contentType: string): void {
    if (!this.claim) return;

    this.claimService.viewDocument(this.claim.claimId, documentId).subscribe({
      next: (response) => {
        const blob = new Blob([response.body!], { type: contentType });
        const url = window.URL.createObjectURL(blob);
        window.open(url, '_blank');
        // Revoke after a short delay to allow the tab to load
        setTimeout(() => window.URL.revokeObjectURL(url), 10000);
      },
      error: () => {
        this.toast.error('Failed to open document.');
      }
    });
  }

  // ── Download all documents ───────────────────────────────────────────────

  async downloadDocuments(): Promise<void> {
    if (!this.claim) return;

    try {
      const confirmed = await this.confirm.confirm({
        title: 'Download Documents',
        message: `Download all ${this.claim.documents.length} document(s) for this claim?`,
        confirmText: 'Download',
        type: 'info'
      });
      if (!confirmed) return;

      this.downloading = true;
      this.cdr.detectChanges();

      this.claimService.downloadDocuments(this.claim.claimId).subscribe({
        next: (response) => {
          const cd = response.headers.get('content-disposition');
          let fileName = `claim_${this.claim!.claimId.substring(0, 8)}_documents.zip`;
          if (cd) {
            const m = cd.match(/filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/);
            if (m?.[1]) fileName = m[1].replace(/['"]/g, '');
          }
          const blob = response.body!;
          const url  = window.URL.createObjectURL(blob);
          const a    = document.createElement('a');
          a.href     = url;
          a.download = fileName;
          document.body.appendChild(a);
          a.click();
          document.body.removeChild(a);
          window.URL.revokeObjectURL(url);
          this.toast.success('Documents downloaded.');
          this.downloading = false;
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.toast.error(err?.error?.message || 'Download failed.');
          this.downloading = false;
          this.cdr.detectChanges();
        }
      });
    } catch {
      this.downloading = false;
      this.cdr.detectChanges();
    }
  }

  // ── Helpers ──────────────────────────────────────────────────────────────

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      'Draft': 'badge-gray', 'Submitted': 'badge-blue', 'UnderReview': 'badge-yellow',
      'Approved': 'badge-green', 'Rejected': 'badge-red', 'Closed': 'badge-purple'
    };
    return map[status] ?? 'badge-gray';
  }

  getStatusLabel(status: string): string {
    return status === 'UnderReview' ? 'Under Review' : status;
  }

  shortId(id: string): string {
    return '#CLM-' + id.substring(0, 6).toUpperCase();
  }

  canUpload(): boolean {
    return this.claim?.status === 'Draft';
  }

  canSubmit(): boolean {
    return this.claim?.status === 'Draft' && (this.claim?.documents?.length ?? 0) > 0;
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }
}

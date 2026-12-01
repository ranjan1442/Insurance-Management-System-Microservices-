import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CustomerClaimService } from '../../../services/customer-claim.service';
import { ClaimList } from '../../../../../shared/models/claim.model';

@Component({
  selector: 'app-claim-list',
  standalone: true,
  imports: [CommonModule, RouterLink, FormsModule, CurrencyPipe, DatePipe],
  templateUrl: './claim-list.component.html',
  styleUrl: './claim-list.component.scss'
})
export class ClaimListComponent implements OnInit {
  allClaims: ClaimList[] = [];
  filtered:  ClaimList[] = [];
  isLoading    = true;
  errorMessage = '';

  searchTerm     = '';
  selectedStatus = '';

  statusOptions = ['', 'Draft', 'Submitted', 'UnderReview', 'Approved', 'Rejected', 'Closed'];

  constructor(
    private claimService: CustomerClaimService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void { this.load(); }

  load(): void {
    this.isLoading = true;
    this.claimService.getMyClaims().subscribe({
      next: (claims) => {
        this.allClaims = claims;
        this.applyFilters();
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load claims.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  applyFilters(): void {
    let result = [...this.allClaims];
    if (this.selectedStatus) result = result.filter(c => c.status === this.selectedStatus);
    if (this.searchTerm.trim()) {
      const term = this.searchTerm.toLowerCase();
      result = result.filter(c =>
        c.claimId.toLowerCase().includes(term) ||
        c.reason.toLowerCase().includes(term)
      );
    }
    this.filtered = result;
  }

  onFilterChange(): void { this.applyFilters(); }

  // ── Helpers ──────────────────────────────────────────────────────────────

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      'Draft':       'badge-gray',
      'Submitted':   'badge-blue',
      'UnderReview': 'badge-yellow',
      'Approved':    'badge-green',
      'Rejected':    'badge-red',
      'Closed':      'badge-purple'
    };
    return map[status] ?? 'badge-gray';
  }

  getStatusLabel(status: string): string {
    return status === 'UnderReview' ? 'Under Review' : status;
  }

  getStatusIcon(status: string): string {
    const map: Record<string, string> = {
      'Draft':       'edit_note',
      'Submitted':   'send',
      'UnderReview': 'manage_search',
      'Approved':    'check_circle',
      'Rejected':    'cancel',
      'Closed':      'lock'
    };
    return map[status] ?? 'help';
  }

  shortId(id: string): string {
    return '#CLM-' + id.substring(0, 6).toUpperCase();
  }

  // Stats for the summary bar
  get totalCount()    { return this.allClaims.length; }
  get pendingCount()  { return this.allClaims.filter(c => c.status === 'Submitted' || c.status === 'UnderReview').length; }
  get approvedCount() { return this.allClaims.filter(c => c.status === 'Approved').length; }
  get draftCount()    { return this.allClaims.filter(c => c.status === 'Draft').length; }
}

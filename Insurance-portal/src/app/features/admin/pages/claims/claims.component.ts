import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ClaimService } from '../../services/claim.service';
import { ClaimList, ClaimFilter } from '../../../../shared/models/claim.model';

@Component({
  selector: 'app-claims',
  standalone: true,
  imports: [CommonModule, RouterLink, FormsModule],
  templateUrl: './claims.component.html',
  styleUrl: './claims.component.scss'
})
export class ClaimsComponent implements OnInit {
  claims: ClaimList[] = [];
  filteredClaims: ClaimList[] = [];
  totalCount = 0;
  totalPages = 0;
  isLoading = true;
  errorMessage = '';

  filter: ClaimFilter = { page: 1, pageSize: 10 };
  selectedStatus = '';
  fromDate = '';
  toDate = '';
  searchTerm = '';

  statusOptions = ['Draft', 'Submitted', 'UnderReview', 'Approved', 'Rejected', 'Closed'];

  constructor(private claimService: ClaimService, private cdr: ChangeDetectorRef) {}

  ngOnInit() { this.load(); }

  load() {
    this.isLoading = true;
    this.filter.status = this.selectedStatus || undefined;
    this.filter.fromDate = this.fromDate || undefined;
    this.filter.toDate = this.toDate || undefined;

    this.claimService.getAllClaims(this.filter).subscribe({
      next: (res) => {
        this.claims = res.data.items;
        this.totalCount = res.data.totalCount;
        this.totalPages = res.data.totalPages;
        this.isLoading = false;
        this.applySearch();
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load claims.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  applySearch() {
    const term = this.searchTerm.toLowerCase().trim();
    if (!term) {
      this.filteredClaims = this.claims;
    } else {
      this.filteredClaims = this.claims.filter(c =>
        c.claimId.toLowerCase().includes(term) ||
        c.userId.toLowerCase().includes(term) ||
        c.reason.toLowerCase().includes(term) ||
        c.status.toLowerCase().includes(term)
      );
    }
  }

  onSearch() { this.applySearch(); }

  onFilterChange() {
    this.filter.page = 1;
    this.claimService.clearCache();
    this.load();
  }

  clearFilters() {
    this.selectedStatus = '';
    this.fromDate = '';
    this.toDate = '';
    this.searchTerm = '';
    this.filter.page = 1;
    this.claimService.clearCache();
    this.load();
  }

  goToPage(page: number) {
    if (page < 1 || page > this.totalPages) return;
    this.filter.page = page;
    this.claimService.clearCache();
    this.load();
  }

  getPages(): number[] {
    return Array.from({ length: this.totalPages }, (_, i) => i + 1);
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
}

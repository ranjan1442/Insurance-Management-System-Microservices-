import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { PolicyService } from '../../services/policy.service';
import { PolicyList, PolicyFilter } from '../../../../shared/models/policy.model';

@Component({
  selector: 'app-policies',
  standalone: true,
  imports: [CommonModule, RouterLink, FormsModule],
  templateUrl: './policies.component.html',
  styleUrl: './policies.component.scss'
})
export class PoliciesComponent implements OnInit {
  policies: PolicyList[] = [];
  filteredPolicies: PolicyList[] = [];
  totalCount = 0;
  totalPages = 0;
  isLoading = true;
  errorMessage = '';

  filter: PolicyFilter = { page: 1, pageSize: 10 };
  selectedStatus = '';
  selectedType = '';
  searchTerm = '';

  statusOptions = ['', 'Active', 'Draft', 'Expired', 'Cancelled'];
  typeOptions = ['', 'Car', 'Home', 'Health'];

  constructor(private policyService: PolicyService, private cdr: ChangeDetectorRef) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.isLoading = true;
    this.filter.status = this.selectedStatus || undefined;
    this.filter.policyType = this.selectedType || undefined;

    this.policyService.getAllPolicies(this.filter).subscribe({
      next: (res) => {
        this.policies = res.data.items;
        this.totalCount = res.data.totalCount;
        this.totalPages = res.data.totalPages;
        this.isLoading = false;
        this.applySearch();
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load policies.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  applySearch() {
    const term = this.searchTerm.toLowerCase().trim();
    if (!term) {
      this.filteredPolicies = this.policies;
    } else {
      this.filteredPolicies = this.policies.filter(p =>
        p.policyId.toLowerCase().includes(term) ||
        p.userId.toLowerCase().includes(term) ||
        p.policyType.toLowerCase().includes(term) ||
        p.status.toLowerCase().includes(term)
      );
    }
  }

  onSearch() {
    this.applySearch();
  }

  onFilterChange() {
    this.filter.page = 1;
    this.policyService.clearCache();
    this.load();
  }

  goToPage(page: number) {
    if (page < 1 || page > this.totalPages) return;
    this.filter.page = page;
    this.policyService.clearCache();
    this.load();
  }

  getPages(): number[] {
    return Array.from({ length: this.totalPages }, (_, i) => i + 1);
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

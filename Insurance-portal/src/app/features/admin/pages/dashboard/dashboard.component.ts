import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ReportService } from '../../services/report.service';
import { Dashboard } from '../../../../shared/models/report.model';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, RouterLink],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit {
  dashboard: Dashboard | null = null;
  isLoading = true;
  errorMessage = '';
  collectionRate = 0;

  constructor(private reportService: ReportService, private cdr: ChangeDetectorRef) {}

  ngOnInit() {
    this.reportService.getDashboard().subscribe({
      next: (res) => {
        this.dashboard = res.data;
        this.isLoading = false;
        const total = res.data.policyStats.totalPremiumCollected + res.data.policyStats.totalOutstanding;
        this.collectionRate = total > 0
          ? Math.round((res.data.policyStats.totalPremiumCollected / total) * 100)
          : 0;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load dashboard data.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }
}

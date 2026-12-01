import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../auth/services/auth.service';
import { ReportService } from '../services/report.service';
import { UserService } from '../services/user.service';
import { PolicyService } from '../services/policy.service';
import { ClaimService } from '../services/claim.service';
import { ToastComponent } from '../../../shared/components/toast/toast.component';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { ProfilePanelComponent } from '../../../shared/components/profile-panel/profile-panel.component';

@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [CommonModule, RouterModule, RouterLink, RouterLinkActive, ToastComponent, ConfirmDialogComponent, ProfilePanelComponent],
  templateUrl: './layout.component.html',
  styleUrl: './layout.component.scss'
})
export class LayoutComponent {
  adminEmail = sessionStorage.getItem('email') || 'Admin';
  adminName = (sessionStorage.getItem('email') || 'Admin').split('@')[0].toUpperCase();
  profileOpen = false;

  constructor(
    private authService: AuthService,
    private reportService: ReportService,
    private userService: UserService,
    private policyService: PolicyService,
    private claimService: ClaimService
  ) {}

  logout() {
    this.reportService.clearCache();
    this.userService.clearCache();
    this.policyService.clearCache();
    this.claimService.clearCache();

    const refreshToken = sessionStorage.getItem('refreshToken') || '';
    this.authService.logout(refreshToken);
  }
}

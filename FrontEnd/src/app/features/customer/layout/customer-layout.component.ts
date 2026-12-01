import { Component, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../auth/services/auth.service';
import { ToastComponent } from '../../../shared/components/toast/toast.component';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { HistoryDrawerComponent } from '../../../shared/components/history-drawer/history-drawer.component';

@Component({
  selector: 'app-customer-layout',
  standalone: true,
  imports: [CommonModule, RouterModule, ToastComponent, ConfirmDialogComponent, HistoryDrawerComponent],
  templateUrl: './customer-layout.component.html',
  styleUrl: './customer-layout.component.scss'
})
export class CustomerLayoutComponent {
  sidebarOpen = true;
  profileOpen = false;
  supportOpen = false;
  userEmail: string | null = null;
  userInitials = '';

  constructor(private authService: AuthService) {
    this.userEmail = sessionStorage.getItem('email');
    this.userInitials = this.getInitials(this.userEmail);
    if (window.innerWidth < 1024) {
      this.sidebarOpen = false;
    }
  }

  @HostListener('window:resize', ['$event'])
  onResize(event: Event) {
    const w = (event.target as Window).innerWidth;
    if (w < 1024) {
      this.sidebarOpen = false;
    } else {
      this.sidebarOpen = true;
    }
  }

  private getInitials(email: string | null): string {
    if (!email) return 'U';
    const name = email.split('@')[0];
    const parts = name.split(/[._-]/);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : name.substring(0, 2).toUpperCase();
  }

  toggleSidebar() {
    this.sidebarOpen = !this.sidebarOpen;
  }
}

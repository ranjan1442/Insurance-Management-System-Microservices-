import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges, ViewEncapsulation, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../../features/auth/services/auth.service';
import { UserProfile } from '../../models/auth.model';

@Component({
  selector: 'app-profile-panel',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './profile-panel.component.html',
  styleUrl: './profile-panel.component.scss',
  encapsulation: ViewEncapsulation.None
})
export class ProfilePanelComponent implements OnChanges {
  @Input() open = false;
  @Output() close = new EventEmitter<void>();

  profile: UserProfile | null = null;
  loadingProfile = false;
  profileError = '';
  initials = '';

  constructor(
    private authService: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnChanges(changes: SimpleChanges) {
    if (changes['open']?.currentValue === true) {
      // Always reload when panel opens
      this.profile = null;
      this.loadProfile();
    }
  }

  private loadProfile() {
    this.loadingProfile = true;
    this.profileError = '';
    this.cdr.detectChanges();

    this.authService.getProfile().subscribe({
      next: (res) => {
        this.profile = res.Data;
        this.initials = this.getInitials(res.Data?.Name, res.Data?.Email);
        this.loadingProfile = false;
        this.cdr.detectChanges();
      },
      error: () => {
        const email = sessionStorage.getItem('email') ?? '';
        this.profile = { Name: '', Email: email, PhoneNo: '' };
        this.initials = this.getInitials('', email);
        this.profileError = 'Could not load full profile details.';
        this.loadingProfile = false;
        this.cdr.detectChanges();
      }
    });
  }

  private getInitials(name: string | null | undefined, email: string | null | undefined): string {
    const safeName = (name ?? '').trim();
    const safeEmail = (email ?? sessionStorage.getItem('email') ?? 'U').trim();

    if (safeName) {
      const parts = safeName.split(' ').filter(p => p.length > 0);
      return parts.length >= 2
        ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
        : safeName.substring(0, 2).toUpperCase();
    }

    const localPart = safeEmail.split('@')[0] || 'U';
    const parts = localPart.split(/[._-]/).filter(p => p.length > 0);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : localPart.substring(0, 2).toUpperCase();
  }

  goToChangePassword() {
    this.close.emit();
    const role = sessionStorage.getItem('role');
    this.router.navigate([role === 'Admin' ? '/admin/change-password' : '/customer/change-password']);
  }

  logout() {
    const refreshToken = sessionStorage.getItem('refreshToken') || '';
    this.authService.logout(refreshToken);
  }

  onOverlayClick() {
    this.close.emit();
  }
}

import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../auth/services/auth.service';
import { ToastService } from '../../../../shared/components/toast/toast.service';
import { UserProfile } from '../../../../shared/models/auth.model';
@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss'
})
export class ProfileComponent implements OnInit {
  profile: UserProfile | null = null;
  isLoading = true;
  saving = false;
  editMode = false;
  initials = '';

  form: FormGroup;

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private toast: ToastService,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      fullName:    ['', [Validators.required, Validators.minLength(2)]],
      phoneNumber: ['', [Validators.pattern(/^[0-9+\-\s()]{7,15}$/)]]
    });
  }

  ngOnInit(): void {
    this.loadProfile();
  }

  private loadProfile(): void {
    this.isLoading = true;
    this.authService.getProfile().subscribe({
      next: (res) => {
        this.profile = res.Data;
        this.initials = this.getInitials(res.Data?.Name, res.Data?.Email);
        this.patchForm(res.Data);
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        const email = sessionStorage.getItem('email') ?? '';
        this.profile = { Name: '', Email: email, PhoneNo: '' };
        this.initials = this.getInitials('', email);
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  private patchForm(p: UserProfile): void {
    this.form.patchValue({
      fullName:    p.Name    ?? '',
      phoneNumber: p.PhoneNo ?? ''
    });
  }

  enableEdit(): void {
    this.editMode = true;
    this.cdr.detectChanges();
  }

  cancelEdit(): void {
    this.editMode = false;
    if (this.profile) this.patchForm(this.profile);
    this.cdr.detectChanges();
  }

  save(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.saving = true;
    this.cdr.detectChanges();

    this.authService.updateProfile({
      fullName:    this.form.value.fullName,
      phoneNumber: this.form.value.phoneNumber
    }).subscribe({
      next: (res) => {
        this.profile = res.Data;
        this.initials = this.getInitials(res.Data?.Name, res.Data?.Email);
        this.editMode = false;
        this.saving = false;
        this.toast.success('Profile updated successfully.');
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.toast.error(err?.error?.Message || 'Failed to update profile.');
        this.saving = false;
        this.cdr.detectChanges();
      }
    });
  }

  private getInitials(name?: string | null, email?: string | null): string {
    const n = (name ?? '').trim();
    if (n) {
      const parts = n.split(' ').filter(p => p.length > 0);
      return parts.length >= 2
        ? (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
        : n.substring(0, 2).toUpperCase();
    }
    const e = (email ?? sessionStorage.getItem('email') ?? 'U').split('@')[0];
    const parts = e.split(/[._-]/).filter((p: string) => p.length > 0);
    return parts.length >= 2
      ? (parts[0][0] + parts[1][0]).toUpperCase()
      : e.substring(0, 2).toUpperCase();
  }

  get f() { return this.form.controls; }

  signOut(): void {
    const refreshToken = sessionStorage.getItem('refreshToken') || '';
    this.authService.logout(refreshToken);
  }
}

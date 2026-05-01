import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../features/auth/services/auth.service';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './change-password.component.html',
  styleUrl: './change-password.component.scss'
})
export class ChangePasswordComponent {
  form: FormGroup;
  saving = false;
  showOld = false;
  showNew = false;
  showConfirm = false;
  successMessage = '';
  errorMessage = '';

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      oldPassword:     ['', [Validators.required, Validators.minLength(8)]],
      newPassword:     ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', Validators.required]
    }, { validators: this.matchValidator });
  }

  private matchValidator(group: AbstractControl): ValidationErrors | null {
    const n = group.get('newPassword')?.value;
    const c = group.get('confirmPassword')?.value;
    return n && c && n !== c ? { mismatch: true } : null;
  }

  get f() { return this.form.controls; }

  goBack() {
    const role = sessionStorage.getItem('role');
    this.router.navigate([role === 'Admin' ? '/admin/dashboard' : '/customer/dashboard']);
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    this.errorMessage = '';
    this.successMessage = '';
    const { oldPassword, newPassword } = this.form.value;

    this.authService.changePassword(oldPassword, newPassword).subscribe({
      next: () => {
        this.saving = false;
        this.successMessage = 'Password changed successfully. Signing you out...';
        this.form.reset();
        this.cdr.detectChanges();
        // Clear session and redirect to login after 1.8s so user sees the message
        setTimeout(() => this.authService.clearSession(), 1800);
      },
      error: (err) => {
        this.saving = false;
        this.errorMessage = err?.error?.Message || err?.error?.message || 'Failed to change password. Please try again.';
        this.cdr.detectChanges();
      }
    });
  }
}

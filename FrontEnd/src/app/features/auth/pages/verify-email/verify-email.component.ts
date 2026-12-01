import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-verify-email',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './verify-email.component.html',
  styleUrl: './verify-email.component.scss'
})
export class VerifyEmailComponent implements OnInit {
  form: FormGroup;
  email = '';
  isVerifying = false;
  isResending = false;
  errorMessage = '';
  resendMessage = '';
  resendCooldown = 0;
  private cooldownTimer: any;

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      otp: ['', [Validators.required, Validators.minLength(6), Validators.maxLength(6), Validators.pattern(/^\d{6}$/)]]
    });
  }

  ngOnInit(): void {
    this.email = this.route.snapshot.queryParamMap.get('email') ?? '';
    if (!this.email) this.router.navigate(['/register']);
  }

  get f() { return this.form.controls; }

  verify(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.isVerifying = true;
    this.errorMessage = '';
    this.cdr.detectChanges();

    this.authService.verifyEmail(this.email, this.form.value.otp).subscribe({
      next: () => {
        this.isVerifying = false;
        // Token from registration is already in sessionStorage — go straight to dashboard
        // const role = sessionStorage.getItem('role');
        // if (role === 'Admin') {
        //   this.router.navigate(['/admin/dashboard']);
        // } else {
          this.router.navigate(['/customer/dashboard']);
      //  }
      },
      error: (err) => {
        this.isVerifying = false;
        this.errorMessage = err?.error?.Message || err?.error?.message || 'Invalid or expired OTP.';
        this.cdr.detectChanges();
      }
    });
  }

  resend(): void {
    if (this.resendCooldown > 0) return;

    this.isResending = true;
    this.resendMessage = '';
    this.errorMessage = '';
    this.cdr.detectChanges();

    this.authService.resendEmailOtp(this.email).subscribe({
      next: () => {
        this.isResending = false;
        this.resendMessage = 'A new OTP has been sent to your email.';
        this.startCooldown();
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.isResending = false;
        this.errorMessage = err?.error?.Message || err?.error?.message || 'Failed to resend OTP.';
        this.cdr.detectChanges();
      }
    });
  }

  private startCooldown(): void {
    this.resendCooldown = 60;
    this.cooldownTimer = setInterval(() => {
      this.resendCooldown--;
      this.cdr.detectChanges();
      if (this.resendCooldown <= 0) clearInterval(this.cooldownTimer);
    }, 1000);
  }

  ngOnDestroy(): void {
    if (this.cooldownTimer) clearInterval(this.cooldownTimer);
  }
}

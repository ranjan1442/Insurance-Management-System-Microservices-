import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, RouterLink, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent {
  loginForm: FormGroup;
  errorMessage = '';
  successMessage = '';
  isLoading = false;
  showPassword = false;

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute,
    private cdr: ChangeDetectorRef
  ) {
    this.loginForm = this.fb.group({
      emailId: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]]
    });

    // Show success message if redirected after email verification
    if (this.route.snapshot.queryParamMap.get('verified') === 'true') {
      this.successMessage = 'Email verified successfully! You can now sign in.';
    }
  }

  // shorthand getters for easy access in template
  get emailId() { return this.loginForm.get('emailId')!; }
  get password() { return this.loginForm.get('password')!; }

  togglePasswordVisibility() {
    this.showPassword = !this.showPassword;
  }

  onSubmit() {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched(); // show all errors on submit
      return;
    }

    this.errorMessage = '';
    this.isLoading = true;

    this.authService.login(this.loginForm.value).subscribe({
      next: (res) => {
        this.isLoading = false;
        const role = res.Data.Role;
        
        // Route based on role
        if (role === 'Admin') {
          this.router.navigate(['/admin/dashboard']);
        } else if (role === 'Customer') {
          this.router.navigate(['/customer/dashboard']);
        } else {
          this.errorMessage = 'Unknown role. Please contact support.';
          this.authService.clearSession();
          this.cdr.detectChanges();
        }
      },
      error: (err) => {
        this.isLoading = false;
        const msg: string = err.error?.Message || err.error?.message || '';
        // Backend sends EMAIL_NOT_VERIFIED when email is not confirmed
        if (msg === 'EMAIL_NOT_VERIFIED') {
          const email = this.loginForm.value.emailId;
          this.router.navigate(['/verify-email'], { queryParams: { email } });
        } else {
          this.errorMessage = msg || 'Something went wrong. Please try again.';
          this.cdr.detectChanges();
        }
      }
    });
  }
}

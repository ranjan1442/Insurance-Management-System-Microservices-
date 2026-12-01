import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss'
})
export class RegisterComponent {
  form: FormGroup;
  isLoading = false;
  errorMessage = '';
  isDuplicate = false;
  showPassword = false;
  showConfirm = false;

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      fullName:    ['', [Validators.required, Validators.minLength(2)]],
      userName:    ['', [Validators.required, Validators.minLength(3)]],
      email:       ['', [Validators.required, Validators.email]],
      phoneNumber: ['', [Validators.pattern(/^[0-9+\-\s()]{7,15}$/)]],
      password:    ['', [Validators.required, Validators.minLength(8)]],
      confirm:     ['', Validators.required],
    }, { validators: this.matchValidator });
  }

  private matchValidator(g: AbstractControl): ValidationErrors | null {
    return g.get('password')?.value === g.get('confirm')?.value ? null : { mismatch: true };
  }

  get f() { return this.form.controls; }

  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }

    this.isLoading = true;
    this.errorMessage = '';

    const { fullName, userName, email, phoneNumber, password } = this.form.value;

    // AuthService register expects RegisterDTO shape
    this.authService.register({
      FullName: fullName,
      UserName: userName,
      Email: email,
      PhoneNumber: phoneNumber,
      Password: password,
      Role: 'Customer'
    }).subscribe({
      next: () => {
        this.isLoading = false;
        // Redirect to email verification — do NOT go to dashboard yet
        this.router.navigate(['/verify-email'], { queryParams: { email } });
      },
      error: (err: any) => {
        this.isLoading = false;
        // Try all possible message locations — backend may use PascalCase or camelCase
        const msg: string =
          err?.error?.Message ||
          err?.error?.message ||
          err?.error?.errors?.[0] ||
          (typeof err?.error === 'string' ? err.error : '') ||
          '';
        if (msg.toLowerCase().includes('already registered') || msg.toLowerCase().includes('already exist')) {
          this.isDuplicate = true;
          this.errorMessage = '';
        } else if (msg) {
          this.isDuplicate = false;
          this.errorMessage = msg;
        } else {
          this.isDuplicate = false;
          this.errorMessage = 'Registration failed. Please check your details and try again.';
        }
        this.cdr.detectChanges();
      }
    });
  }
}

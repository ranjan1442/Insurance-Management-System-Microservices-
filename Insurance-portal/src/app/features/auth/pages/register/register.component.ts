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
        this.router.navigate(['/customer/dashboard']);
      },
      error: (err: any) => {
        this.isLoading = false;
        this.errorMessage = err?.error?.Message || err?.error?.message || 'Registration failed. Please try again.';
        this.cdr.detectChanges();
      }
    });
  }
}

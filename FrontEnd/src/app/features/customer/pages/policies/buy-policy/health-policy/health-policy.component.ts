import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../../../services/customer-policy.service';
import { ToastService } from '../../../../../../shared/components/toast/toast.service';
import { PremiumResponse } from '../../../../../../shared/models/customer.model';

type Step = 'form' | 'review';

/** Cross-field: BMI must be between 10 and 60 (extreme values the backend would reject). */
function bmiValidator(group: AbstractControl): ValidationErrors | null {
  const h = +group.get('heightCm')?.value;
  const w = +group.get('weightKg')?.value;
  if (!h || !w) return null;
  const bmi = w / Math.pow(h / 100, 2);
  if (bmi < 10) return { bmiTooLow: true };
  if (bmi > 60) return { bmiTooHigh: true };
  return null;
}

@Component({
  selector: 'app-health-policy',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe, RouterLink],
  templateUrl: './health-policy.component.html',
  styleUrl: '../buy-policy-form.scss'
})
export class HealthPolicyComponent {
  step: Step = 'form';
  form: FormGroup;
  premium: PremiumResponse | null = null;
  calculating = false;
  submitting = false;
  calcError = '';

  frequencyOptions = [
    { label: 'Monthly',   value: 0 },
    { label: 'Quarterly', value: 1 },
    { label: 'Yearly',    value: 2 }
  ];

  constructor(
    private fb: FormBuilder,
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      // Age: 18 minimum (minors can't contract), 80 maximum (standard insurable age)
      age:               [30,     [Validators.required, Validators.min(18), Validators.max(80)]],
      // Height: 50–250 cm (extreme outliers excluded)
      heightCm:          [170,    [Validators.required, Validators.min(50), Validators.max(250)]],
      // Weight: 20–300 kg
      weightKg:          [70,     [Validators.required, Validators.min(20), Validators.max(300)]],
      // Coverage: ₹1 lakh minimum, ₹5 crore maximum
      coverageAmount:    [500000, [Validators.required, Validators.min(100000), Validators.max(50000000)]],
      isSmoker:          [false],
      hasChronicDisease: [false],
      premiumFrequency:  [2]
    }, { validators: bmiValidator });
  }

  get f() { return this.form.controls; }

  /** Convenience getter so the template can read the group-level BMI error. */
  get bmiError(): string | null {
    if (this.form.hasError('bmiTooLow'))  return 'BMI is too low — check height and weight values.';
    if (this.form.hasError('bmiTooHigh')) return 'BMI is too high — check height and weight values.';
    return null;
  }

  get selectedFrequencyLabel(): string {
    return this.frequencyOptions.find(o => o.value === +this.form.value.premiumFrequency)?.label ?? '';
  }

  get selectedPremiumAmount(): number {
    if (!this.premium) return 0;
    const freq = +this.form.value.premiumFrequency;
    if (freq === 0) return this.premium.monthlyPremium;
    if (freq === 1) return this.premium.quarterlyPremium;
    return this.premium.annualPremium;
  }

  calculatePremium() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    // Guard cross-field BMI error separately so the user sees a clear message.
    if (this.bmiError) { this.calcError = this.bmiError; return; }
    this.calculating = true;
    this.calcError = '';
    this.premium = null;

    const { age, heightCm, weightKg, coverageAmount, isSmoker, hasChronicDisease } = this.form.value;
    this.policyService.calculateHealthPremium({ age, heightCm, weightKg, coverageAmount, isSmoker, hasChronicDisease })
      .subscribe({
        next: (res) => {
          this.premium = res;
          this.calculating = false;
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.calcError = err?.error?.message || 'Failed to calculate premium.';
          this.calculating = false;
          this.cdr.detectChanges();
        }
      });
  }

  goToReview() {
    if (!this.premium) { this.calculatePremium(); return; }
    this.step = 'review';
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  backToForm() {
    this.step = 'form';
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  confirmAndBuy() {
    this.submitting = true;
    this.policyService.createHealthPolicy(this.form.value).subscribe({
      next: (res) => {
        const policyId = (res as any).PolicyId ?? res.policyId;
        this.toast.success('Health policy created! Complete your payment to activate it.');
        this.submitting = false;
        this.router.navigate(['/customer/policies', policyId, 'pay']);
      },
      error: (err) => {
        this.toast.error(err?.error?.message || err?.error?.Message || 'Failed to create policy.');
        this.submitting = false;
        this.cdr.detectChanges();
      }
    });
  }
}

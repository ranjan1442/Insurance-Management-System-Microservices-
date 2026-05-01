import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../../../services/customer-policy.service';
import { ToastService } from '../../../../../../shared/components/toast/toast.service';
import { PremiumResponse } from '../../../../../../shared/models/customer.model';

type Step = 'form' | 'review';

@Component({
  selector: 'app-home-policy',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe, RouterLink],
  templateUrl: './home-policy.component.html',
  styleUrl: '../buy-policy-form.scss'
})
export class HomePolicyComponent {
  step: Step = 'form';
  form: FormGroup;
  premium: PremiumResponse | null = null;
  calculating = false;
  submitting = false;
  calcError = '';

  frequencyOptions = [{ label: 'Monthly', value: 0 }, { label: 'Quarterly', value: 1 }, { label: 'Yearly', value: 2 }];

  constructor(
    private fb: FormBuilder,
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      // House cost: ₹1 lakh minimum, ₹50 crore maximum
      houseCost:         [5000000, [Validators.required, Validators.min(100000), Validators.max(500000000)]],
      // Floors: 1 minimum, 50 maximum (skyscrapers are commercial, not residential)
      floors:            [2,       [Validators.required, Validators.min(1), Validators.max(50)]],
      // Address: require at least 10 characters to avoid "abc" submissions
      address:           ['',      [Validators.required, Validators.minLength(10)]],
      hasFireSafety:     [false],
      hasSecuritySystem: [false],
      premiumFrequency:  [2]
    });
  }

  get f() { return this.form.controls; }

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
    this.calculating = true;
    this.calcError = '';
    this.premium = null;

    const { houseCost, floors, hasFireSafety, hasSecuritySystem, address } = this.form.value;
    const location = address || 'India';
    this.policyService.calculateHomePremium({ houseCost, floors, location, hasFireSafety, hasSecuritySystem })
      .subscribe({
        next: (res) => { this.premium = res; this.calculating = false; this.cdr.detectChanges(); },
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
    const { houseCost, floors, address, hasFireSafety, hasSecuritySystem, premiumFrequency } = this.form.value;
    this.policyService.createHomePolicy({ houseCost, floors, address, hasFireSafety, hasSecuritySystem, premiumFrequency })
      .subscribe({
        next: (res) => {
          const policyId = (res as any).PolicyId ?? res.policyId;
          this.toast.success('Home policy created! Complete your payment to activate it.');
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

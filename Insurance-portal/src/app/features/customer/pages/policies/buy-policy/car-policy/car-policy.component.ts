import { Component, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../../../services/customer-policy.service';
import { ToastService } from '../../../../../../shared/components/toast/toast.service';
import { PremiumResponse } from '../../../../../../shared/models/customer.model';

type Step = 'form' | 'review';

const CURRENT_YEAR = new Date().getFullYear();

/**
 * Cross-field: year and carAge must be consistent.
 * e.g. year=2020, carAge=10 is impossible in 2026.
 * Tolerance of ±1 year to account for partial years.
 */
function yearAgeCrossValidator(group: AbstractControl): ValidationErrors | null {
  const year   = +group.get('year')?.value;
  const carAge = +group.get('carAge')?.value;
  if (!year || carAge == null) return null;
  const impliedAge = CURRENT_YEAR - year;
  if (Math.abs(impliedAge - carAge) > 1) {
    return { yearAgeMismatch: true };
  }
  return null;
}

@Component({
  selector: 'app-car-policy',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe, RouterLink],
  templateUrl: './car-policy.component.html',
  styleUrl: '../buy-policy-form.scss'
})
export class CarPolicyComponent {
  step: Step = 'form';
  form: FormGroup;
  premium: PremiumResponse | null = null;
  calculating = false;
  submitting = false;
  calcError = '';

  fuelTypes        = [{ label: 'Petrol', value: 0 }, { label: 'Diesel', value: 1 }, { label: 'Electric', value: 2 }];
  cityTiers        = [{ label: 'Tier 1 (Metro)', value: 0 }, { label: 'Tier 2 (City)', value: 1 }, { label: 'Tier 3 (Town)', value: 2 }];
  frequencyOptions = [{ label: 'Monthly', value: 0 }, { label: 'Quarterly', value: 1 }, { label: 'Yearly', value: 2 }];

  constructor(
    private fb: FormBuilder,
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    this.form = this.fb.group({
      carModel:               ['',  Validators.required],
      color:                  ['',  Validators.required],
      // VIN: standard is 17 chars; allow 5 minimum for older/non-standard vehicles
      vin:                    ['',  [Validators.required, Validators.minLength(5), Validators.maxLength(17)]],
      // Year: 1990 to current year
      year:                   [CURRENT_YEAR, [Validators.required, Validators.min(1990), Validators.max(CURRENT_YEAR)]],
      // Car value: ₹50,000 minimum (very old cars), ₹5 crore maximum
      carValue:               [800000, [Validators.required, Validators.min(50000), Validators.max(50000000)]],
      // Car age: 0 (brand new) to 30 years max (older cars typically not insurable)
      carAge:                 [2,   [Validators.required, Validators.min(0), Validators.max(30)]],
      fuelType:               [0,   Validators.required],
      cityTier:               [0,   Validators.required],
      noClaimBonusPercentage: [0,   [Validators.required, Validators.min(0), Validators.max(50)]],
      hasZeroDepCover:        [false],
      premiumFrequency:       [2]
    }, { validators: yearAgeCrossValidator });
  }

  get f() { return this.form.controls; }

  /** Convenience getter for the group-level cross-field error. */
  get yearAgeMismatch(): boolean {
    return this.form.hasError('yearAgeMismatch');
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

  getFuelLabel(v: number)  { return this.fuelTypes.find(f => f.value === +v)?.label ?? ''; }
  getCityLabel(v: number)  { return this.cityTiers.find(c => c.value === +v)?.label ?? ''; }

  calculatePremium() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    if (this.yearAgeMismatch) {
      this.calcError = 'Year of manufacture and car age are inconsistent. Please correct them.';
      return;
    }
    this.calculating = true;
    this.calcError = '';
    this.premium = null;

    const { carValue, carAge, fuelType, cityTier, noClaimBonusPercentage, hasZeroDepCover } = this.form.value;
    this.policyService.calculateCarPremium({ carValue, carAge, fuelType, cityTier, noClaimBonusPercentage, hasZeroDepCover })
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
    this.policyService.createCarPolicy(this.form.value).subscribe({
      next: (res) => {
        const policyId = (res as any).PolicyId ?? res.policyId;
        this.toast.success('Car policy created! Complete your payment to activate it.');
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

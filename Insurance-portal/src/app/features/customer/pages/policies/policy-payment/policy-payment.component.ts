import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CustomerPolicyService } from '../../../services/customer-policy.service';
import { ToastService } from '../../../../../shared/components/toast/toast.service';
import { PolicyDetail } from '../../../../../shared/models/policy.model';

// Razorpay is loaded via <script> in index.html
declare var Razorpay: any;

@Component({
  selector: 'app-policy-payment',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './policy-payment.component.html',
  styleUrl: './policy-payment.component.scss'
})
export class PolicyPaymentComponent implements OnInit {
  policy: PolicyDetail | null = null;
  isLoading = true;
  paying = false;
  paid = false;
  errorMessage = '';
  policyId = '';

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private policyService: CustomerPolicyService,
    private toast: ToastService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    this.policyId = this.route.snapshot.paramMap.get('id')!;
    this.loadPolicy();
  }

  private loadPolicy() {
    this.isLoading = true;
    this.policyService.getPolicyById(this.policyId).subscribe({
      next: (policy) => {
        this.policy = policy;
        this.isLoading = false;
        this.cdr.detectChanges();
      },
      error: () => {
        this.errorMessage = 'Failed to load policy details.';
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  pay() {
    this.paying = true;
    this.errorMessage = '';
    this.cdr.detectChanges();

    // Step 1: Create Razorpay order on backend
    this.policyService.createRazorpayOrder(this.policyId).subscribe({
      next: (res) => {
        const order = res?.data ?? res;
        this.openRazorpayCheckout(order);
      },
      error: (err) => {
        this.errorMessage = err?.error?.message || 'Failed to initiate payment.';
        this.paying = false;
        this.cdr.detectChanges();
      }
    });
  }

  private openRazorpayCheckout(order: any) {
    const options = {
      key:         order.keyId,
      amount:      order.amount * 100,   // paise
      currency:    order.currency || 'INR',
      name:        'Nexusure Insurance',
      description: `${this.policy?.policyType} Insurance Premium`,
      order_id:    order.razorpayOrderId,
      prefill: {
        email: sessionStorage.getItem('email') || ''
      },
      theme: { color: '#5b4ef8' },

      handler: (response: any) => {
        // Step 2: Verify signature on backend — never trust frontend success alone
        this.policyService.verifyPayment(this.policyId, {
          razorpayOrderId:   response.razorpay_order_id,
          razorpayPaymentId: response.razorpay_payment_id,
          razorpaySignature: response.razorpay_signature,
          paymentRecordId:   order.paymentRecordId
        }).subscribe({
          next: () => {
            this.paying = false;
            this.paid = true;
            this.cdr.detectChanges();
            setTimeout(() => {
              this.router.navigate(['/customer/policies', this.policyId]);
            }, 2500);
          },
          error: (err) => {
            this.errorMessage = err?.error?.message || 'Payment verification failed. Contact support.';
            this.paying = false;
            this.cdr.detectChanges();
          }
        });
      },

      modal: {
        ondismiss: () => {
          this.paying = false;
          this.cdr.detectChanges();
        }
      }
    };

    const rzp = new Razorpay(options);
    rzp.on('payment.failed', (response: any) => {
      this.errorMessage = response?.error?.description || 'Payment failed. Please try again.';
      this.paying = false;
      this.cdr.detectChanges();
    });
    rzp.open();
  }

  get installmentAmount(): number {
    if (!this.policy) return 0;
    const freq = this.policy.premiumFrequency;
    const total = this.policy.totalPremium;
    if (freq === 'Monthly')   return Math.round(total / 12);
    if (freq === 'Quarterly') return Math.round(total / 4);
    return total;
  }
}

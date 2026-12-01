import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './landing.component.html',
  styleUrl: './landing.component.scss'
})
export class LandingComponent {
  stats = [
    { value: '98.4%', label: 'Claim Settlement Rate' },
    { value: '2.1M+', label: 'Policies Issued' },
    { value: '₹500Cr+', label: 'Claims Settled' },
    { value: '24hrs', label: 'Avg. Claim Processing' },
  ];

  policies = [
    {
      icon: 'health_and_safety',
      type: 'Health Insurance',
      color: 'green',
      tagline: 'Comprehensive medical coverage for you and your family',
      features: ['Hospitalisation cover', 'Critical illness benefit', 'Cashless treatment', 'No waiting period for accidents'],
    },
    {
      icon: 'directions_car',
      type: 'Car Insurance',
      color: 'blue',
      tagline: 'Full protection for your vehicle on every road',
      features: ['Accident & theft cover', 'Zero depreciation add-on', 'Roadside assistance', 'No-claim bonus up to 50%'],
    },
    {
      icon: 'home',
      type: 'Home Insurance',
      color: 'yellow',
      tagline: 'Protect your home against the unexpected',
      features: ['Fire & flood damage', 'Theft & burglary', 'Structural damage', 'Contents protection'],
    },
  ];

  steps = [
    { icon: 'calculate', title: 'Get a Quote', desc: 'Use our instant premium calculator to find the right plan.' },
    { icon: 'edit_document', title: 'Buy a Policy', desc: 'Fill in your details and purchase in under 5 minutes.' },
    { icon: 'assignment_late', title: 'File a Claim', desc: 'Submit claims online with document upload — no paperwork.' },
    { icon: 'payments', title: 'Get Settled', desc: 'Fast, transparent payouts directly to your account.' },
  ];

  testimonials = [
    { name: 'Virat Kohli', location: 'Bengaluru', text: 'My car claim was settled within 24 hours. Absolutely seamless experience.', rating: 5 },
    { name: 'Rohit Sharma', location: 'Mumbai', text: 'The health policy covered my surgery completely. No hidden clauses.', rating: 5 },
    { name: 'Rahul', location: 'Delhi', text: 'Bought home insurance in minutes. The portal is incredibly easy to use.', rating: 4 },
  ];

  stars(n: number): number[] { return Array(n).fill(0); }
}

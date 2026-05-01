import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-buy-policy-select',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './buy-policy-select.component.html',
  styleUrl: './buy-policy-select.component.scss'
})
export class BuyPolicySelectComponent {}

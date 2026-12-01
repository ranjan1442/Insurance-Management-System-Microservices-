import { Routes } from '@angular/router';
import { LandingComponent } from './features/auth/pages/landing/landing.component';
import { LoginComponent } from './features/auth/pages/login/login.component';
import { RegisterComponent } from './features/auth/pages/register/register.component';
import { VerifyEmailComponent } from './features/auth/pages/verify-email/verify-email.component';
import { ForgotPasswordComponent } from './features/auth/pages/forgot-password/forgot-password.component';
import { ResetPasswordComponent } from './features/auth/pages/reset-password/reset-password.component';
import { LayoutComponent } from './features/admin/layout/layout.component';
import { DashboardComponent } from './features/admin/pages/dashboard/dashboard.component';
import { UsersComponent } from './features/admin/pages/users/users.component';
import { UserDetailComponent } from './features/admin/pages/user-detail/user-detail.component';
import { PoliciesComponent } from './features/admin/pages/policies/policies.component';
import { PolicyDetailComponent } from './features/admin/pages/policy-detail/policy-detail.component';
import { ClaimsComponent } from './features/admin/pages/claims/claims.component';
import { ClaimDetailComponent } from './features/admin/pages/claim-detail/claim-detail.component';
import { authGuard, roleGuard } from './core/guards/auth.guard';
import { CustomerLayoutComponent } from './features/customer/layout/customer-layout.component';
import { CustomerDashboardComponent } from './features/customer/pages/dashboard/customer-dashboard.component';
import { PolicyListComponent } from './features/customer/pages/policies/policy-list/policy-list.component';
import { CustomerPolicyDetailComponent } from './features/customer/pages/policies/policy-detail/policy-detail.component';
import { PolicyPaymentComponent } from './features/customer/pages/policies/policy-payment/policy-payment.component';
import { BuyPolicySelectComponent } from './features/customer/pages/policies/buy-policy/buy-policy-select/buy-policy-select.component';
import { HealthPolicyComponent } from './features/customer/pages/policies/buy-policy/health-policy/health-policy.component';
import { CarPolicyComponent } from './features/customer/pages/policies/buy-policy/car-policy/car-policy.component';
import { HomePolicyComponent } from './features/customer/pages/policies/buy-policy/home-policy/home-policy.component';
import { ChangePasswordComponent } from './shared/pages/change-password/change-password.component';
import { NewClaimComponent } from './features/customer/pages/claims/new-claim/new-claim.component';
import { ClaimListComponent } from './features/customer/pages/claims/claim-list/claim-list.component';
import { ClaimDetailComponent as CustomerClaimDetailComponent } from './features/customer/pages/claims/claim-detail/claim-detail.component';
import { PaymentsComponent } from './features/customer/pages/payments/payments.component';
import { ProfileComponent } from './features/customer/pages/profile/profile.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'verify-email', component: VerifyEmailComponent },
  { path: 'forgot-password', component: ForgotPasswordComponent },
  { path: 'reset-password', component: ResetPasswordComponent },

  // Admin routes
  {
    path: 'admin',
    component: LayoutComponent,
    canActivate: [authGuard, roleGuard],
    data: { requiredRole: 'Admin' },
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'users', component: UsersComponent },
      { path: 'users/:id', component: UserDetailComponent },
      { path: 'policies', component: PoliciesComponent },
      { path: 'policies/:id', component: PolicyDetailComponent },
      { path: 'claims', component: ClaimsComponent },
      { path: 'claims/:id', component: ClaimDetailComponent },
      { path: 'change-password', component: ChangePasswordComponent },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: '**', redirectTo: 'dashboard' }
    ]
  },

  // Customer routes
  {
    path: 'customer',
    component: CustomerLayoutComponent,
    canActivate: [authGuard, roleGuard],
    data: { requiredRole: 'Customer' },
    children: [
      { path: 'dashboard',              component: CustomerDashboardComponent },
      { path: 'policies',               component: PolicyListComponent },
      // Buy policy routes — must use 'buy' prefix to avoid conflict with 'policies/:id'
      { path: 'policies/buy',           component: BuyPolicySelectComponent },
      { path: 'policies/buy/health',    component: HealthPolicyComponent },
      { path: 'policies/buy/car',       component: CarPolicyComponent },
      { path: 'policies/buy/home',      component: HomePolicyComponent },
      { path: 'policies/:id/pay',       component: PolicyPaymentComponent },
      { path: 'policies/:id',           component: CustomerPolicyDetailComponent },
      { path: 'claims/new',             component: NewClaimComponent },
      { path: 'claims/:id',             component: CustomerClaimDetailComponent },
      { path: 'claims',                 component: ClaimListComponent },
      { path: 'payments',               component: PaymentsComponent },
      { path: 'profile',                component: ProfileComponent },
      { path: 'change-password',        component: ChangePasswordComponent },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: '**', redirectTo: 'dashboard' }
    ]
  },

  { path: '', component: LandingComponent, pathMatch: 'full' },
  { path: '**', redirectTo: '/' }
];

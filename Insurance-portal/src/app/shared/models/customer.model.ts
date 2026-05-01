// ── Premium Calculator Request DTOs ─────────────────────────────────────────

export interface HealthPremiumRequest {
  age: number;
  heightCm: number;
  weightKg: number;
  isSmoker: boolean;
  hasChronicDisease: boolean;
  coverageAmount: number;
}

export interface CarPremiumRequest {
  carValue: number;
  carAge: number;
  fuelType: number;       // 0=Petrol, 1=Diesel, 2=Electric
  cityTier: number;       // 0=Tier1, 1=Tier2, 2=Tier3
  noClaimBonusPercentage: number;
  hasZeroDepCover: boolean;
}

export interface HomePremiumRequest {
  houseCost: number;
  floors: number;
  location: string;
  hasFireSafety: boolean;
  hasSecuritySystem: boolean;
}

// ── Premium Response ─────────────────────────────────────────────────────────

export interface PremiumResponse {
  annualPremium: number;
  monthlyPremium: number;
  quarterlyPremium: number;
  coverageAmount: number;
  policyDurationMonths: number;
  waitingPeriodDays: number;
  message: string;
}

// ── Create Policy Response ───────────────────────────────────────────────────

export interface CreatePolicyResponse {
  policyId: string;
  annualPremium: number;
  status: string;
  message: string;
}

// ── Dashboard Stats (computed client-side from policies + claims) ─────────────

export interface CustomerDashboardStats {
  activePolicies: number;
  pendingClaims: number;
  totalPremiumPaid: number;
  amountDue: number;
}

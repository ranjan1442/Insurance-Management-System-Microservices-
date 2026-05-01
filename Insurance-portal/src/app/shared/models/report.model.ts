export interface ClaimStats {
  totalClaims: number;
  draftClaims: number;
  submittedClaims: number;
  underReviewClaims: number;
  approvedClaims: number;
  rejectedClaims: number;
  closedClaims: number;
  totalClaimAmount: number;
  approvedClaimAmount: number;
}

export interface PolicyStats {
  totalPolicies: number;
  activePolicies: number;
  draftPolicies: number;
  expiredPolicies: number;
  cancelledPolicies: number;
  totalPremiumCollected: number;
  totalOutstanding: number;
}

export interface Dashboard {
  totalUsers: number;
  policyStats: PolicyStats;
  claimStats: ClaimStats;
}

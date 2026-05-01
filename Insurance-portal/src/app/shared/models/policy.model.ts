export interface PolicyList {
  policyId: string;
  userId: string;
  policyType: string;
  status: string;
  totalPremium: number;
  paidAmount: number;
  remainingAmount: number;
  premiumFrequency: string;
  createdAt: string;
  startDate: string | null;
  endDate: string | null;
}

export interface CarDetail {
  carModel: string;
  color: string;
  vin: string;
  year: number;
}

export interface HomeDetail {
  houseCost: number;
  floors: number;
  address: string;
}

export interface HealthDetail {
  age: number;
  heightCm: number;
  weightKg: number;
  isSmoker: boolean;
  hasChronicDisease: boolean;
  coverageAmount: number;
}

export interface PolicyDetail {
  policyId: string;
  userId: string;
  policyType: string;
  status: string;
  totalPremium: number;
  paidAmount: number;
  remainingAmount: number;
  premiumFrequency: string;
  createdAt: string;
  startDate: string | null;
  endDate: string | null;
  carDetails: CarDetail | null;
  homeDetails: HomeDetail | null;
  healthDetails: HealthDetail | null;
}

export interface PolicyFilter {
  status?: string;
  policyType?: string;
  userId?: string;
  page: number;
  pageSize: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

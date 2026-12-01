export interface ClaimList {
  claimId: string;
  policyId: string;
  userId: string;
  claimAmount: number;
  reason: string;
  status: string;
  createdAt: string;
  submittedAt: string | null;
  updatedAt: string | null;
}

export interface ClaimDocument {
  documentId: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  uploadedAt: string;
}

export interface ClaimDetail {
  claimId: string;
  policyId: string;
  userId: string;
  claimAmount: number;
  reason: string;
  description: string | null;
  status: string;
  createdAt: string;
  submittedAt: string | null;
  updatedAt: string | null;
  approvedAt: string | null;
  rejectedAt: string | null;
  approvedBy: string | null;
  rejectionReason: string | null;
  documents: ClaimDocument[];
}

export interface ClaimFilter {
  status?: string;
  userId?: string;
  fromDate?: string;
  toDate?: string;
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

# Initiate Claim Feature - Implementation Summary

## Overview
Implemented the "Initiate Claim" feature for ClaimService, allowing customers to create new claims in Draft status.

## Components Implemented

### 1. Domain Layer

#### Updated Enums
- **ClaimStatus.cs** - Updated to match document requirements:
  - Draft → Submitted → UnderReview → Approved → Rejected → Closed

#### Updated Entities
- **Claim.cs** - Enhanced with:
  - `UserId` (Guid) - Changed from string for consistency
  - `ClaimAmount` (decimal) - Renamed from Amount
  - `Description` (string?) - Optional description
  - `SubmittedAt`, `UpdatedAt`, `ApprovedAt`, `RejectedAt` - Tracking timestamps
  - `ApprovedBy`, `RejectionReason` - Admin fields

### 2. Infrastructure Layer

#### Database Context
- **ClaimDbContext.cs** - Updated with:
  - Proper entity configuration
  - Enum conversion to string
  - Decimal precision (18,2) for ClaimAmount

#### Repository
- **IClaimRepository.cs** - Enhanced interface:
  - `AddClaimAsync()` - Add new claim
  - `GetClaimByIdAsync()` - Retrieve claim by ID
  - `GetUserClaimsAsync()` - Get user's claims with pagination
  - `GetUserClaimsCountAsync()` - Get total count for pagination
  - `UpdateClaimAsync()` - Update claim
  - `SaveChangesAsync()` - Persist changes

- **ClaimRepository.cs** - Full implementation with:
  - Proper error handling
  - Pagination support
  - Async operations

### 3. Application Layer

#### DTOs Created
- **InitiateClaimDTO** - Request model
  - PolicyId, ClaimAmount, Reason, Description

- **InitiateClaimResponseDTO** - Response model
  - ClaimId, PolicyId, ClaimAmount, Status, CreatedAt, Message

- **ClaimDetailDTO** - Full claim details
  - All claim fields including timestamps and admin notes

- **ClaimListDTO** - Claim summary for lists
  - ClaimId, PolicyId, ClaimAmount, Status, CreatedAt, SubmittedAt

- **PagedResultDTO<T>** - Generic pagination wrapper
  - Items, TotalCount, Page, PageSize, TotalPages

#### Service Interface
- **IClaimService.cs** - Defines customer operations:
  - `InitiateClaimAsync()` - Create new claim
  - `GetClaimByIdAsync()` - Get claim details
  - `GetUserClaimsAsync()` - List user's claims
  - `GetClaimStatusAsync()` - Track claim status

#### Service Implementation
- **ClaimService.cs** - Business logic:
  - Input validation (PolicyId, ClaimAmount, Reason)
  - Claim creation in Draft status
  - Ownership verification for all operations
  - Pagination support (max 100 items per page)
  - Proper error handling with meaningful messages

### 4. API Layer

#### Controller
- **ClaimsController.cs** - Customer endpoints:
  - `POST /api/claims` - Initiate claim
  - `GET /api/claims` - List user's claims (paginated)
  - `GET /api/claims/{id}` - Get claim details
  - `GET /api/claims/{id}/status` - Track claim status

#### Features
- JWT authentication on all endpoints
- User ID extraction from JWT token
- Ownership verification
- Proper HTTP status codes
- Consistent response format

### 5. Configuration
- **Program.cs** - Updated with:
  - DbContext registration
  - Repository DI
  - Service DI
  - JSON enum converter (camelCase)
  - JWT authentication setup

## API Endpoints

### Initiate Claim
```
POST /api/claims
Authorization: Bearer {token}
Content-Type: application/json

{
  "policyId": "guid",
  "claimAmount": 5000.00,
  "reason": "Accident damage",
  "description": "Car damaged in collision"
}

Response (201):
{
  "success": true,
  "data": {
    "claimId": "guid",
    "policyId": "guid",
    "claimAmount": 5000.00,
    "status": "Draft",
    "createdAt": "2024-04-06T10:30:00Z",
    "message": "Claim initiated successfully. You can now upload supporting documents."
  }
}
```

### Get User Claims
```
GET /api/claims?page=1&pageSize=10
Authorization: Bearer {token}

Response (200):
{
  "success": true,
  "data": {
    "items": [
      {
        "claimId": "guid",
        "policyId": "guid",
        "claimAmount": 5000.00,
        "status": "Draft",
        "createdAt": "2024-04-06T10:30:00Z",
        "submittedAt": null
      }
    ],
    "totalCount": 1,
    "page": 1,
    "pageSize": 10,
    "totalPages": 1
  }
}
```

### Get Claim Details
```
GET /api/claims/{claimId}
Authorization: Bearer {token}

Response (200):
{
  "success": true,
  "data": {
    "claimId": "guid",
    "policyId": "guid",
    "claimAmount": 5000.00,
    "reason": "Accident damage",
    "description": "Car damaged in collision",
    "status": "Draft",
    "createdAt": "2024-04-06T10:30:00Z",
    "submittedAt": null,
    "updatedAt": null,
    "approvedAt": null,
    "rejectedAt": null,
    "rejectionReason": null
  }
}
```

## Validation & Error Handling

### Input Validation
- PolicyId must not be empty
- ClaimAmount must be > 0
- Reason is required and non-empty
- Description is optional

### Authorization
- All endpoints require valid JWT token
- Customers can only view/manage their own claims
- Returns 403 Forbidden if unauthorized

### Error Responses
- 400 Bad Request - Invalid input
- 401 Unauthorized - Missing/invalid token
- 403 Forbidden - Insufficient permissions
- 404 Not Found - Claim not found
- 500 Internal Server Error - Server error

## Database Migration Required

Run EF Core migration to create Claims table:
```bash
dotnet ef migrations add InitialClaimMigration -p ClaimService.Infrastructure -s ClaimService.Api
dotnet ef database update -p ClaimService.Infrastructure -s ClaimService.Api
```

## Next Steps

After approval, implement:
1. Upload Claim Documents
2. Get Claim Documents
3. Submit Claim (Draft → Submitted)
4. Admin Claim Review (separate AdminClaimService)
5. Approve/Reject Claims (AdminClaimService)
6. Claim Status Tracking

## Notes

- Policy validation is marked as TODO - should be implemented via inter-service communication
- Document upload functionality will be added in next phase
- Admin operations will be in separate AdminClaimService
- All timestamps use UTC

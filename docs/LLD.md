# Low-Level Design (LLD)
## Nexusure — Insurance Management Portal

**Version:** 1.0
**Date:** May 2026
**Prepared by:** Engineering Team
**Status:** Final — BU Review

---

## 1. Purpose

This document describes the internal design of every component in the Nexusure platform. It covers class structures, method signatures, data models, database schemas, API contracts, middleware pipelines, and inter-service communication patterns. It is intended for developers and technical reviewers.

---

## 2. Frontend — Angular SPA

### 2.1 Application Bootstrap

**File:** `src/app/app.config.ts`

```typescript
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor]))
  ]
};
```

The `authInterceptor` is registered globally — every outgoing HTTP request passes through it.

---

### 2.2 Auth Interceptor

**File:** `core/interceptors/auth.interceptor.ts`

Module-level state (singleton for the app lifetime):
- `isRefreshing: boolean` — prevents concurrent refresh calls
- `refreshTokenSubject: BehaviorSubject<string | null>` — queues requests waiting for a new token

**Flow:**
```
Every outgoing request:
  1. Read token from sessionStorage
  2. If token exists → clone request with Authorization: Bearer {token}
  3. Forward request
  4. On 401 response (non-auth endpoints only):
     a. If no refresh token → clearSession() → redirect /login
     b. If not already refreshing:
        - Set isRefreshing = true
        - refreshTokenSubject.next(null)   ← blocks queued requests
        - Call authService.refreshToken()
        - On success: store new tokens, refreshTokenSubject.next(newToken), retry original request
        - On failure: clearSession() → redirect /login
     c. If already refreshing:
        - Wait on refreshTokenSubject until non-null
        - Retry original request with new token
```

---

### 2.3 Route Guards

**File:** `core/guards/auth.guard.ts`

**authGuard:**
```
1. If sessionStorage has no token → redirect /login
2. Decode JWT payload (base64 split on '.')
3. If token expired AND refresh token exists:
   → call authService.refreshToken()
   → on success: allow navigation
   → on failure: clearSession() → redirect /login
4. If token expired AND no refresh token → clearSession() → redirect /login
5. Otherwise → allow navigation
```

**roleGuard:**
```
1. Read requiredRole from route.data
2. Read userRole from sessionStorage via authService.getRole()
3. If mismatch:
   - Admin role → redirect /admin/dashboard
   - Customer role → redirect /customer/dashboard
   - Unknown → clearSession() → redirect /login
4. Match → allow navigation
```

---

### 2.4 AuthService

**File:** `features/auth/services/auth.service.ts`

Base URL: `{gatewayApiUrl}/gateway/auth`

| Method | Verb | Path | sessionStorage side-effect |
|---|---|---|---|
| `login(credentials)` | POST | `/login` | Sets token, refreshToken, role, email |
| `register(dto)` | POST | `/register` | Sets token, refreshToken, role, email |
| `logout(refreshToken)` | POST | `/logout?confirm=true` | Fire-and-forget; calls clearSession() |
| `refreshToken()` | POST | `/refresh-token` | Updates token, refreshToken |
| `verifyEmail(email, otp)` | POST | `/verify-email` | None |
| `resendEmailOtp(email)` | POST | `/send-email-confirmation` | None |
| `forgotPassword(email)` | POST | `/forgot-password` | None |
| `resetPassword(email, otp, newPassword)` | POST | `/reset-password` | None |
| `getProfile()` | GET | `/profile` | None |
| `updateProfile(dto)` | PATCH | `/profile` | None |
| `changePassword(old, new)` | POST | `/change-password` | None |
| `clearSession()` | — | — | sessionStorage.clear(); navigate /login |

---

### 2.5 Shared TypeScript Models

**`shared/models/claim.model.ts`**
```typescript
interface ClaimList {
  claimId: string; policyId: string; userId: string;
  claimAmount: number; reason: string; status: string;
  createdAt: string; submittedAt: string | null; updatedAt: string | null;
}

interface ClaimDetail extends ClaimList {
  description: string | null;
  approvedAt: string | null; rejectedAt: string | null;
  approvedBy: string | null; rejectionReason: string | null;
  documents: ClaimDocument[];
}

interface ClaimDocument {
  documentId: string; fileName: string; contentType: string;
  fileSizeBytes: number; uploadedAt: string;
}
```

---

## 3. API Gateway

### 3.1 Middleware Pipeline (in order)

```
Incoming request → :5242
  │
  ├─ UseCors("AllowAngular")
  │    Allowed origins: localhost/127.0.0.1 (any port)
  │    AllowAnyHeader, AllowAnyMethod, AllowCredentials
  │
  ├─ UseAuthentication()
  │    Scheme: JwtBearer "Bearer"
  │    Validates: signature, issuer, audience, lifetime
  │    Key: shared symmetric key (same across all services)
  │
  ├─ UseAuthorization()
  │
  ├─ UseSerilogRequestLogging()
  │
  ├─ UseSwaggerForOcelotUI()   [GET /swagger only]
  │
  └─ UseOcelot()
       Reads ocelot.json at startup
       Matches UpstreamPathTemplate → proxies to DownstreamHostAndPorts
       Passes request body and headers unchanged
```

### 3.2 Configuration

```json
// appsettings.json
{
  "Jwt": {
    "Key": "InsuranceSecretKey_SuperSecure_2024_MustBe32Chars!",
    "Issuer": "AuthMicroservices",
    "Audience": "AuthClients"
  },
  "GlobalConfiguration": { "BaseUrl": "http://localhost:5242" }
}
```

### 3.3 Route Mapping Summary

| Upstream Prefix | Downstream Service | Port |
|---|---|---|
| `/gateway/auth/*` | AuthService | 5034 |
| `/gateway/policies/*` | PolicyService | 5296 |
| `/gateway/payments/*` | PolicyService | 5296 |
| `/gateway/claims/*` | ClaimService | 5199 |
| `/gateway/admin/*` | AdminService | 5072 |

---

## 4. AuthService

### 4.1 Middleware Pipeline

```
Incoming request → :5034
  │
  ├─ GlobalExceptionMiddleware   (catches all unhandled exceptions)
  ├─ UseCors()                   (AllowAnyOrigin, AllowAnyMethod, AllowAnyHeader)
  ├─ UseHttpsRedirection()
  ├─ UseSerilogRequestLogging()
  ├─ UseAuthentication()         (JWT Bearer)
  └─ UseAuthorization()
```

### 4.2 Layer Structure

```
AuthService.Api
  Controllers/
    UserController.cs          — all user-facing endpoints
  Middleware/
    GlobalExceptionMiddleware.cs
  DTOs/
    ApiResponse<T>             — standard response wrapper

AuthService.Application
  IServices/
    IUserService.cs
    IEmailService.cs
  Services/
    UserService.cs
    EmailService.cs

AuthService.Domain
  IRepositories/
    IUserRepository.cs
  Entities/
    ApplicationUser.cs         — extends IdentityUser
    ApplicationRole.cs         — extends IdentityRole

AuthService.Infrastructure
  Identity/
    ApplicationUser.cs
    ApplicationRole.cs
  Persistance/
    UserDbContext.cs           — extends IdentityDbContext
  Repositories/
    UserRepository.cs
```

### 4.3 API Endpoints

| Method | Path | Auth | Description |
|---|---|---|---|
| POST | `/api/user/register` | None | Register new user; sends OTP email |
| POST | `/api/user/login` | None | Authenticate; returns JWT + refresh token |
| POST | `/api/user/logout` | Bearer | Revoke refresh token |
| POST | `/api/user/refresh-token` | None | Exchange refresh token for new JWT |
| POST | `/api/user/verify-email` | None | Verify OTP; activate account |
| POST | `/api/user/send-email-confirmation` | None | Resend OTP |
| POST | `/api/user/forgot-password` | None | Send password reset OTP |
| POST | `/api/user/reset-password` | None | Reset password with OTP |
| GET | `/api/user/profile` | Bearer | Get current user profile |
| PATCH | `/api/user/profile` | Bearer | Update name and phone |
| POST | `/api/user/change-password` | Bearer | Change password (requires old password) |
| POST | `/api/user/delete` | Bearer | Delete account |

### 4.4 JWT Token Structure

```
Header: { "alg": "HS256", "typ": "JWT" }

Payload:
{
  "sub":   "<UserGuid>",
  "email": "<email>",
  "role":  "Customer" | "Admin",
  "iss":   "AuthMicroservices",
  "aud":   "AuthClients",
  "exp":   <unix timestamp>,
  "iat":   <unix timestamp>
}

Signature: HMACSHA256(base64(header) + "." + base64(payload), sharedKey)
```

### 4.5 Standard API Response Wrapper

```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }

    public static ApiResponse<T> FailResponse(string message) =>
        new() { Success = false, Message = message };
}
```

All endpoints return `ApiResponse<T>`. On error, `GlobalExceptionMiddleware` returns `{ success: false, message: "..." }`.

### 4.6 Email Service

Uses MailKit with Gmail SMTP:
- Host: `smtp.gmail.com`, Port: `587`, STARTTLS
- Sends OTP emails for: registration verification, password reset
- OTP is a 6-digit numeric code with configurable expiry

### 4.7 GlobalExceptionMiddleware

```csharp
// Exception → HTTP Status mapping
KeyNotFoundException        → 404 Not Found
UnauthorizedAccessException → 401 Unauthorized
ArgumentException           → 400 Bad Request
InvalidOperationException   → 400 Bad Request
_                           → 500 Internal Server Error

// Always logs: _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message)
// Always returns: { "success": false, "message": ex.Message }
```

---

## 5. PolicyService

### 5.1 Middleware Pipeline

```
Incoming request → :5296
  │
  ├─ UseHttpsRedirection()
  ├─ GlobalExceptionMiddleware
  ├─ UseSerilogRequestLogging()
  ├─ UseAuthentication()         (JWT Bearer)
  └─ UseAuthorization()
```

### 5.2 Layer Structure

```
PolicyService.Api
  Controllers/
    PolicyController.cs        — customer policy CRUD
    PaymentController.cs       — Razorpay order/verify/webhook
    PremiumController.cs       — premium calculation
    AdminController.cs         — admin policy management
  Middleware/
    GlobalExceptionMiddleware.cs

PolicyService.Application
  Interfaces/
    IPolicyService.cs
    IPremiumCalculationService.cs
    IRazorpayService.cs
  Services/
    PolicyService.cs
    PremiumCalculationService.cs
    RazorpayService.cs
  DTOs/
    CreateHealthPolicyDTO, CreateCarPolicyDTO, CreateHomePolicyDTO
    PolicyDetailDTO, PolicyListDTO
    CreateOrderResponseDTO, VerifyPaymentDTO, PaymentResponseDTO
    RazorpayWebhookPayload

PolicyService.Domain
  Entities/
    Policy.cs
    HealthPolicy.cs, CarPolicy.cs, HomePolicy.cs
    Payment.cs
  Enums/
    PolicyStatus.cs, PolicyType.cs, PremiumFrequency.cs
  IRepositories/
    IPolicyRepository.cs

PolicyService.Infrastructure
  Persistence/
    PolicyDbContext.cs
  Repositories/
    PolicyRepository.cs
  BackgroundServices/
    PolicyExpiryService.cs
    InstallmentDueService.cs
```

### 5.3 Domain Entities

**Policy (base entity)**
```csharp
public class Policy
{
    public Guid PolicyId { get; set; }
    public Guid UserId { get; set; }
    public PolicyType PolicyType { get; set; }       // Health | Car | Home
    public PolicyStatus Status { get; set; }         // Draft | PendingPayment | Active | Expired | Cancelled
    public PremiumFrequency PremiumFrequency { get; set; }  // Monthly | Quarterly | HalfYearly | Yearly | OneTime
    public decimal PremiumAmount { get; set; }       // total premium
    public decimal PaidAmount { get; set; }          // amount paid so far
    public DateTime CreatedAt { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    // Navigation (one of these will be populated)
    public HealthPolicy? HealthPolicy { get; set; }
    public CarPolicy? CarPolicy { get; set; }
    public HomePolicy? HomePolicy { get; set; }
    public ICollection<Payment> Payments { get; set; }
}
```

**Payment entity**
```csharp
public class Payment
{
    public Guid PaymentId { get; set; }
    public Guid PolicyId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string Status { get; set; }           // Pending | Success | Failed
    public string? RazorpayOrderId { get; set; }
    public string? RazorpayPaymentId { get; set; }
    public Policy Policy { get; set; }
}
```

**PolicyStatus enum**
```
Draft → PendingPayment → Active → Expired
                                → Cancelled
Active ↔ PendingPayment  (installment cycle)
```

### 5.4 API Endpoints

**PolicyController** `[Authorize]`

| Method | Path | Description |
|---|---|---|
| POST | `/api/policy/health` | Create health policy (status: PendingPayment) |
| POST | `/api/policy/car` | Create car policy |
| POST | `/api/policy/home` | Create home policy |
| GET | `/api/policy/my-policies` | List all policies for authenticated user |
| GET | `/api/policy/{id}` | Get policy detail (ownership enforced) |
| POST | `/api/policy/{id}/cancel` | Cancel an active policy |
| POST | `/api/policy/{id}/renew` | Renew an expired policy |
| GET | `/api/policy/{id}/download` | Download policy document as text file |

**PaymentController**

| Method | Path | Auth | Description |
|---|---|---|---|
| POST | `/api/payment/{policyId}/create-order` | Bearer | Create Razorpay order; insert Pending payment record |
| POST | `/api/payment/{policyId}/verify` | Bearer | Verify HMAC signature; activate policy |
| POST | `/api/payment/webhook` | None | Handle Razorpay `payment.captured` event (idempotent) |
| GET | `/api/payment/{policyId}/history` | Bearer | Get payment history for a policy |

### 5.5 Razorpay Payment Flow (Detailed)

**Step 1 — CreateOrderAsync(policyId, userId)**
```
1. Fetch policy; verify ownership (policy.UserId == userId)
2. Verify policy status is PendingPayment
3. Calculate installment amount
4. Call Razorpay API: POST /v1/orders
   Body: { amount: amountInPaise, currency: "INR", receipt: policyId }
5. Insert Payment record: { Status="Pending", RazorpayOrderId=orderId }
6. SaveChangesAsync()
7. Return: { RazorpayOrderId, Amount (INR), Currency, KeyId, PaymentRecordId }
```

**Step 2 — VerifyAndCaptureAsync(dto, userId)**
```
1. Fetch payment record by PaymentRecordId
2. Verify ownership
3. Compute HMAC-SHA256: key=RazorpayKeySecret, data="{orderId}|{paymentId}"
4. Compare with dto.RazorpaySignature (constant-time comparison)
5. If mismatch → throw UnauthorizedAccessException
6. Update Payment: Status="Success", RazorpayPaymentId=dto.RazorpayPaymentId
7. Update Policy: PaidAmount += installmentAmount
8. If PaidAmount >= PremiumAmount → Status=Active, StartDate=now, EndDate=calculated
9. Else → Status=Active (partial payment, next installment pending)
10. SaveChangesAsync()
11. Return PaymentResponseDTO
```

**Step 3 — HandleWebhookAsync(razorpayOrderId, razorpayPaymentId)**
```
1. Find payment by RazorpayOrderId
2. If already Success → return (idempotent)
3. Update Payment: Status="Success", RazorpayPaymentId
4. Update Policy status (same logic as Step 2)
5. SaveChangesAsync()
```

### 5.6 Background Services

**PolicyExpiryService** (IHostedService)
```
Interval: 24 hours
On each tick:
  1. Query: Active policies where EndDate < DateTime.UtcNow
  2. For each: Status = Expired
  3. SaveChangesAsync()
  4. LogInformation("{Count} policies marked as Expired")
```

**InstallmentDueService** (IHostedService)
```
Interval: 24 hours (runs immediately on startup)
On each tick:
  1. Query: Active or PendingPayment policies where PaidAmount < PremiumAmount
  2. For each policy, calculate next installment due date based on PremiumFrequency
  3. If due date passed AND status=Active → Status = PendingPayment
  4. If payment received AND status=PendingPayment → Status = Active
  5. SaveChangesAsync()
  6. LogInformation("{toPending} → PendingPayment, {toActive} → Active")
```

### 5.7 Database Schema (PolicyServiceDB)

```
Policies
  PolicyId          UNIQUEIDENTIFIER PK
  UserId            UNIQUEIDENTIFIER NOT NULL
  PolicyType        NVARCHAR(50)     NOT NULL  (Health|Car|Home)
  Status            NVARCHAR(50)     NOT NULL
  PremiumFrequency  NVARCHAR(50)     NOT NULL
  PremiumAmount     DECIMAL(18,2)    NOT NULL
  PaidAmount        DECIMAL(18,2)    NOT NULL  DEFAULT 0
  CreatedAt         DATETIME2        NOT NULL
  StartDate         DATETIME2        NULL
  EndDate           DATETIME2        NULL

HealthPolicies
  Id                UNIQUEIDENTIFIER PK
  PolicyId          UNIQUEIDENTIFIER FK → Policies
  Age               INT
  HeightCm          DECIMAL
  WeightKg          DECIMAL
  IsSmoker          BIT
  HasChronicDisease BIT
  CoverageAmount    DECIMAL(18,2)

CarPolicies
  Id                UNIQUEIDENTIFIER PK
  PolicyId          UNIQUEIDENTIFIER FK → Policies
  CarModel          NVARCHAR(200)
  Color             NVARCHAR(100)
  Year              INT
  VIN               NVARCHAR(50)
  FuelType          NVARCHAR(50)

HomePolicies
  Id                UNIQUEIDENTIFIER PK
  PolicyId          UNIQUEIDENTIFIER FK → Policies
  HouseCost         DECIMAL(18,2)
  Floors            INT
  Address           NVARCHAR(500)

Payments
  PaymentId         UNIQUEIDENTIFIER PK
  PolicyId          UNIQUEIDENTIFIER FK → Policies
  Amount            DECIMAL(18,2)    NOT NULL
  PaymentDate       DATETIME2        NOT NULL
  Status            NVARCHAR(50)     NOT NULL  (Pending|Success|Failed)
  RazorpayOrderId   NVARCHAR(200)    NULL
  RazorpayPaymentId NVARCHAR(200)    NULL
```

---

## 6. ClaimService

### 6.1 Middleware Pipeline

```
Incoming request → :5199
  │
  ├─ UseHttpsRedirection()
  ├─ GlobalExceptionMiddleware
  ├─ UseSerilogRequestLogging()
  ├─ UseAuthentication()         (JWT Bearer)
  └─ UseAuthorization()
```

### 6.2 Layer Structure

```
ClaimService.Api
  Controllers/
    ClaimsController.cs        — customer-facing  [Authorize]
    AdminClaimsController.cs   — admin-facing     [Authorize(Roles="Admin")]
  Middleware/
    GlobalExceptionMiddleware.cs
  Swagger/
    InternalEndpointsFilter.cs — hides /api/admin/* from public Swagger

ClaimService.Application
  IServices/
    IClaimService.cs
  Services/
    ClaimAppService.cs
  DTOs/
    InitiateClaimDTO, InitiateClaimResponseDTO
    SubmitClaimResponseDTO
    ClaimDetailDTO, ClaimListDTO
    ClaimDocumentDTO, UploadDocumentResponseDTO
    AdminClaimFilterDTO, AdminClaimListDTO, AdminClaimDetailDTO
    ClaimActionResponseDTO, RejectClaimDTO
    ClaimStatsDTO, PagedResultDTO<T>

ClaimService.Domain
  Entities/
    Claim.cs
    ClaimDocument.cs
  Enums/
    ClaimStatus.cs
  IRepositories/
    IClaimRepository.cs

ClaimService.Infrastructure
  Persistance/
    ClaimDbContext.cs
  Repositories/
    ClaimRepository.cs
```

### 6.3 Domain Entities

**Claim**
```csharp
public class Claim
{
    public Guid Id { get; set; }
    public Guid PolicyId { get; set; }
    public Guid UserId { get; set; }
    public decimal ClaimAmount { get; set; }
    public string Reason { get; set; }
    public string? Description { get; set; }
    public ClaimStatus Status { get; set; } = ClaimStatus.Draft;
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? ApprovedBy { get; set; }      // admin UserId
    public string? RejectionReason { get; set; }
    public ICollection<ClaimDocument> Documents { get; set; }
}
```

**ClaimDocument**
```csharp
public class ClaimDocument
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public string FileName { get; set; }        // original: "invoice.pdf"
    public string StoredFileName { get; set; }  // unique: "{guid}_invoice.pdf"
    public string FilePath { get; set; }        // "uploads/claims/{claimId}/{storedFileName}"
    public string ContentType { get; set; }     // "application/pdf" | "image/jpeg" | "image/png"
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
    public Claim Claim { get; set; }
}
```

**ClaimStatus enum**
```
Draft → Submitted → UnderReview → Approved → Closed
                               → Rejected → Closed
```

### 6.4 Database Schema (ClaimServiceDB)

```
Claims
  Id               UNIQUEIDENTIFIER PK
  PolicyId         UNIQUEIDENTIFIER NOT NULL
  UserId           UNIQUEIDENTIFIER NOT NULL
  ClaimAmount      DECIMAL(18,2)    NOT NULL
  Reason           NVARCHAR(500)    NOT NULL
  Description      NVARCHAR(MAX)    NULL
  Status           NVARCHAR(50)     NOT NULL  (stored as string via EF conversion)
  CreatedAt        DATETIME2        NOT NULL
  SubmittedAt      DATETIME2        NULL
  UpdatedAt        DATETIME2        NULL
  ApprovedAt       DATETIME2        NULL
  RejectedAt       DATETIME2        NULL
  ApprovedBy       NVARCHAR(200)    NULL
  RejectionReason  NVARCHAR(1000)   NULL

ClaimDocuments
  Id               UNIQUEIDENTIFIER PK
  ClaimId          UNIQUEIDENTIFIER FK → Claims (CASCADE DELETE)
  FileName         NVARCHAR(500)    NOT NULL
  StoredFileName   NVARCHAR(500)    NOT NULL
  FilePath         NVARCHAR(1000)   NOT NULL
  ContentType      NVARCHAR(200)    NOT NULL
  FileSizeBytes    BIGINT           NOT NULL
  UploadedAt       DATETIME2        NOT NULL
```

### 6.5 IClaimService Interface

```csharp
public interface IClaimService
{
    // Customer wizard
    Task<InitiateClaimResponseDTO> InitiateClaimAsync(InitiateClaimDTO dto, Guid userId);
    Task<UploadDocumentResponseDTO> UploadDocumentAsync(Guid claimId, IFormFile file, Guid userId);
    Task<List<ClaimDocumentDTO>> GetClaimDocumentsAsync(Guid claimId, Guid userId, bool isAdmin = false);
    Task DeleteDocumentAsync(Guid claimId, Guid documentId, Guid userId);
    Task<SubmitClaimResponseDTO> SubmitClaimAsync(Guid claimId, Guid userId);

    // Customer read
    Task<ClaimDetailDTO> GetClaimByIdAsync(Guid claimId, Guid userId);
    Task<List<ClaimListDTO>> GetUserClaimsAsync(Guid userId, int page, int pageSize);

    // Document download
    Task<(Stream ZipStream, string FileName)> DownloadClaimDocumentsAsync(Guid claimId, Guid userId, bool isAdmin = false);
    Task<(Stream FileStream, string FileName, string ContentType)> DownloadSingleDocumentAsync(Guid documentId, Guid claimId);

    // Admin operations
    Task<PagedResultDTO<AdminClaimListDTO>> AdminGetAllClaimsAsync(AdminClaimFilterDTO filter);
    Task<AdminClaimDetailDTO> AdminGetClaimByIdAsync(Guid claimId);
    Task<ClaimStatsDTO> GetClaimStatsAsync();
    Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId);
    Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId);
    Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason);
    Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId);
}
```

### 6.6 ClaimAppService — Key Method Logic

**InitiateClaimAsync(dto, userId)**
```
1. Validate: PolicyId != empty, ClaimAmount > 0, Reason not blank
2. HasActiveClaimForPolicyAsync(dto.PolicyId, userId)
   → if true: throw InvalidOperationException (duplicate claim)
3. Create Claim entity: Status=Draft, CreatedAt=UtcNow
4. AddClaimAsync(claim)
5. SaveChangesAsync()
6. Return InitiateClaimResponseDTO
```

**UploadDocumentAsync(claimId, file, userId)**
```
1. GetClaimByIdAsync(claimId) → null: throw KeyNotFoundException
2. claim.UserId != userId → throw UnauthorizedAccessException
3. claim.Status != Draft → throw InvalidOperationException
4. file.Length > 5MB → throw ArgumentException
5. file.ContentType not in {pdf, jpeg, png, jpg} → throw ArgumentException
6. Build path: uploads/claims/{claimId}/
7. Directory.CreateDirectory(uploadFolder)
8. storedFileName = Guid.NewGuid() + "_" + file.FileName
9. Write file to disk via FileStream
10. Create ClaimDocument entity; AddDocumentAsync
11. Update claim.UpdatedAt; UpdateClaimAsync
12. SaveChangesAsync()
13. Return UploadDocumentResponseDTO
```

**SubmitClaimAsync(claimId, userId)**
```
1. GetClaimWithDocumentsAsync(claimId) — includes Documents in one query
2. claim.UserId != userId → throw UnauthorizedAccessException
3. claim.Status != Draft → throw InvalidOperationException
4. !claim.Documents.Any() → throw InvalidOperationException (no documents)
5. claim.Status = Submitted
6. claim.SubmittedAt = UtcNow
7. claim.UpdatedAt = UtcNow
8. UpdateClaimAsync; SaveChangesAsync()
9. Return SubmitClaimResponseDTO
```

**ApproveClaimAsync(claimId, adminId)**
```
1. GetClaimByIdAsync(claimId) → null: throw KeyNotFoundException
2. claim.Status != UnderReview → throw InvalidOperationException
3. claim.Status = Approved
4. claim.ApprovedAt = UtcNow
5. claim.ApprovedBy = adminId
6. claim.UpdatedAt = UtcNow
7. UpdateClaimAsync; SaveChangesAsync()
8. Return ClaimActionResponseDTO
```

**DownloadClaimDocumentsAsync(claimId, userId, isAdmin)**
```
1. GetClaimWithDocumentsAsync(claimId)
2. If !isAdmin AND claim.UserId != userId → throw UnauthorizedAccessException
3. If no documents → throw InvalidOperationException
4. If single document:
   → Open FileStream; return (stream, doc.FileName)
5. If multiple documents:
   → Create MemoryStream
   → ZipArchive(memoryStream, Create, leaveOpen=true)
   → For each doc: if File.Exists → add to archive (skip missing)
   → memoryStream.Position = 0
   → Return (memoryStream, "claim_{claimId}_documents.zip")
```

### 6.7 Customer API Endpoints (ClaimsController)

All endpoints: `[Authorize]` — userId extracted from JWT `sub` claim.

| Method | Path | Description |
|---|---|---|
| POST | `/api/claims` | Initiate claim (creates Draft) |
| GET | `/api/claims` | List user's claims (paginated) |
| GET | `/api/claims/{id}` | Get claim detail (ownership enforced) |
| POST | `/api/claims/{id}/submit` | Submit claim (Draft → Submitted) |
| POST | `/api/claims/{id}/documents` | Upload document (multipart/form-data) |
| GET | `/api/claims/{id}/documents` | List documents for a claim |
| GET | `/api/claims/{id}/documents/{docId}` | View single document (inline) |
| DELETE | `/api/claims/{id}/documents/{docId}` | Delete document (Draft only) |
| GET | `/api/claims/{id}/documents/download` | Download all docs (single file or ZIP) |

### 6.8 Admin API Endpoints (AdminClaimsController)

All endpoints: `[Authorize(Roles = "Admin")]` — adminId extracted from JWT `sub` claim.
These endpoints are hidden from public Swagger via `InternalEndpointsFilter`.

| Method | Path | Description |
|---|---|---|
| GET | `/api/admin/claims` | List all claims with filters (status, userId, date range, pagination) |
| GET | `/api/admin/claims/{id}` | Get full claim detail with documents |
| GET | `/api/admin/claims/stats` | Aggregate stats (counts by status, total amounts) |
| GET | `/api/admin/claims/{id}/documents` | List documents |
| GET | `/api/admin/claims/{id}/documents/download` | Download all docs |
| GET | `/api/admin/claims/{id}/documents/{docId}/view` | View single document inline |
| POST | `/api/admin/claims/{id}/review` | Submitted → UnderReview |
| POST | `/api/admin/claims/{id}/approve` | UnderReview → Approved |
| POST | `/api/admin/claims/{id}/reject` | UnderReview → Rejected (body: RejectionReason) |
| POST | `/api/admin/claims/{id}/close` | Approved/Rejected → Closed |

### 6.9 IClaimRepository Interface

```csharp
Task AddClaimAsync(Claim claim);
Task<Claim?> GetClaimByIdAsync(Guid claimId);
Task<Claim?> GetClaimWithDocumentsAsync(Guid claimId);   // .Include(c => c.Documents)
Task<List<Claim>> GetUserClaimsAsync(Guid userId, int page, int pageSize);
Task<int> GetUserClaimsCountAsync(Guid userId);
Task UpdateClaimAsync(Claim claim);
Task<bool> HasActiveClaimForPolicyAsync(Guid policyId, Guid userId);

Task AddDocumentAsync(ClaimDocument document);
Task<List<ClaimDocument>> GetDocumentsByClaimIdAsync(Guid claimId);
Task<ClaimDocument?> GetDocumentByIdAsync(Guid documentId);
Task DeleteDocumentAsync(ClaimDocument document);

Task<(List<Claim> Items, int TotalCount)> GetAllClaimsFilteredAsync(
    string? status, Guid? userId, DateTime? fromDate, DateTime? toDate,
    int page, int pageSize);

Task<(int Total, int Draft, int Submitted, int UnderReview,
      int Approved, int Rejected, int Closed,
      decimal TotalAmount, decimal ApprovedAmount)> GetClaimStatsAsync();

Task SaveChangesAsync();
```

---

## 7. AdminService

### 7.1 Middleware Pipeline

```
Incoming request → :5072
  │
  ├─ UseCors()                   (AllowAnyOrigin, exposes Content-Disposition)
  ├─ UseHttpsRedirection()
  ├─ GlobalExceptionMiddleware
  ├─ UseSerilogRequestLogging()
  ├─ UseAuthentication()         (JWT Bearer)
  └─ UseAuthorization()
```

### 7.2 Architecture — No Database

AdminService is a pure orchestration layer. It has:
- No `DbContext`
- No EF Core
- No domain entities
- No migrations

All data is fetched at runtime from downstream services via typed `HttpClient` wrappers.

### 7.3 Layer Structure

```
AdminService.Api
  Controllers/
    AdminClaimController.cs
    AdminPolicyController.cs
    AdminUserController.cs
    AdminReportController.cs
  Middleware/
    GlobalExceptionMiddleware.cs

AdminService.Application
  IServices/
    IAdminClaimService.cs
    IAdminPolicyService.cs
    IAdminUserService.cs
    IAdminReportService.cs
  IClients/
    IClaimServiceClient.cs
    IPolicyServiceClient.cs
    IAuthServiceClient.cs
  Services/
    AdminClaimService.cs      — delegates to IClaimServiceClient
    AdminPolicyService.cs     — delegates to IPolicyServiceClient
    AdminUserService.cs       — delegates to IAuthServiceClient
    AdminReportService.cs     — aggregates from multiple clients
  DTOs/
    AdminClaimDTO.cs, AdminPolicyDTO.cs, AdminUserDTO.cs, ReportDTO.cs

AdminService.Infrastructure
  Clients/
    ClaimServiceClient.cs
    PolicyServiceClient.cs
    AuthServiceClient.cs
```

### 7.4 Service Registration

```csharp
// Typed HttpClients with base addresses from appsettings
builder.Services.AddHttpClient<IClaimServiceClient, ClaimServiceClient>(client =>
    client.BaseAddress = new Uri(config["Services:ClaimService"]));  // http://localhost:5199

builder.Services.AddHttpClient<IPolicyServiceClient, PolicyServiceClient>(client =>
    client.BaseAddress = new Uri(config["Services:PolicyService"])); // http://localhost:5296

builder.Services.AddHttpClient<IAuthServiceClient, AuthServiceClient>(client =>
    client.BaseAddress = new Uri(config["Services:AuthService"]));   // http://localhost:5034

builder.Services.AddHttpContextAccessor();  // needed to forward JWT
```

### 7.5 ClaimServiceClient — JWT Forwarding Pattern

Every outgoing request from AdminService to ClaimService is built via `BuildRequest()`:

```csharp
private HttpRequestMessage BuildRequest(HttpMethod method, string url, string? adminId = null)
{
    var request = new HttpRequestMessage(method, url);

    // Forward the admin's JWT to ClaimService
    var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"]
        .ToString().Replace("Bearer ", "");

    if (!string.IsNullOrWhiteSpace(token))
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

    // Track which admin performed the action
    if (!string.IsNullOrWhiteSpace(adminId))
        request.Headers.Add("X-Admin-Id", adminId);

    return request;
}
```

**Why this matters:** ClaimService's `AdminClaimsController` has `[Authorize(Roles = "Admin")]`. Without forwarding the JWT, ClaimService would reject every AdminService request with 401.

### 7.6 Error Translation in ClaimServiceClient

```csharp
private static async Task EnsureSuccessAsync(HttpResponseMessage response)
{
    if (response.IsSuccessStatusCode) return;
    var body = await response.Content.ReadAsStringAsync();
    throw response.StatusCode switch
    {
        HttpStatusCode.NotFound    => new KeyNotFoundException(ExtractMessage(body, "Claim not found")),
        HttpStatusCode.BadRequest  => new InvalidOperationException(ExtractMessage(body, "Bad request")),
        HttpStatusCode.Forbidden or
        HttpStatusCode.Unauthorized => new UnauthorizedAccessException(ExtractMessage(body, "Access denied")),
        _                          => new HttpRequestException($"ClaimService returned {(int)response.StatusCode}: {body}")
    };
}
```

HTTP errors from ClaimService are translated to .NET exceptions, which then bubble up to AdminService's `GlobalExceptionMiddleware` and are returned to the client with the correct HTTP status code.

### 7.7 AdminClaimService (Pure Orchestrator)

```csharp
// Every method is a direct pass-through to the HTTP client
public Task<PagedResultDTO<AdminClaimListDTO>> GetAllClaimsAsync(AdminClaimFilterDTO filter)
    => _claimClient.GetAllClaimsAsync(filter);

public Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId)
    => _claimClient.ApproveClaimAsync(claimId, adminId);
// ... all other methods follow the same pattern
```

### 7.8 Admin API Endpoints

**AdminClaimController** `[Authorize(Roles = "Admin")]`

| Method | Path | Delegates to |
|---|---|---|
| GET | `/api/admin/claims` | ClaimService GET /api/admin/claims |
| GET | `/api/admin/claims/{id}` | ClaimService GET /api/admin/claims/{id} |
| GET | `/api/admin/claims/{id}/documents` | ClaimService GET /api/admin/claims/{id}/documents |
| GET | `/api/admin/claims/{id}/documents/download` | ClaimService (streamed) |
| GET | `/api/admin/claims/{id}/documents/{docId}/view` | ClaimService (streamed) |
| POST | `/api/admin/claims/{id}/review` | ClaimService POST /api/admin/claims/{id}/review |
| POST | `/api/admin/claims/{id}/approve` | ClaimService POST /api/admin/claims/{id}/approve |
| POST | `/api/admin/claims/{id}/reject` | ClaimService POST /api/admin/claims/{id}/reject |
| POST | `/api/admin/claims/{id}/close` | ClaimService POST /api/admin/claims/{id}/close |

**AdminPolicyController** `[Authorize(Roles = "Admin")]`

| Method | Path | Delegates to |
|---|---|---|
| GET | `/api/admin/policies` | PolicyService /api/admin/policies |
| GET | `/api/admin/policies/{id}` | PolicyService /api/admin/policies/{id} |
| POST | `/api/admin/policies/{id}/cancel` | PolicyService /api/admin/policies/{id}/cancel |
| PATCH | `/api/admin/policies/{id}/status` | PolicyService /api/admin/policies/{id}/status |
| GET | `/api/admin/policies/stats` | PolicyService /api/admin/policies/stats |

**AdminUserController** `[Authorize(Roles = "Admin")]`

| Method | Path | Delegates to |
|---|---|---|
| GET | `/api/admin/users` | AuthService /api/admin/users |
| GET | `/api/admin/users/{id}` | AuthService /api/admin/users/{id} |
| PATCH | `/api/admin/users/{id}/activate` | AuthService /api/admin/users/{id}/activate |
| PATCH | `/api/admin/users/{id}/deactivate` | AuthService /api/admin/users/{id}/deactivate |

**AdminReportController** `[Authorize(Roles = "Admin")]`

| Method | Path | Description |
|---|---|---|
| GET | `/api/admin/reports/dashboard` | Aggregated stats from all services |
| GET | `/api/admin/reports/claims` | Claim analytics |
| GET | `/api/admin/reports/policies` | Policy analytics |

---

## 8. Cross-Cutting Concerns

### 8.1 GlobalExceptionMiddleware (all 4 services)

Each service has its own copy with identical logic:

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try   { await _next(context); }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = ex switch
        {
            KeyNotFoundException        => 404,
            UnauthorizedAccessException => 401,
            ArgumentException           => 400,
            InvalidOperationException   => 400,
            FileNotFoundException       => 404,   // ClaimService only
            _                           => 500
        };
        await context.Response.WriteAsync(
            JsonSerializer.Serialize(new { success = false, message = ex.Message })
        );
    }
}
```

**Registration order matters.** The middleware is registered before `UseAuthentication` so that auth failures are also caught and formatted consistently.

---

### 8.2 Serilog Configuration (all 5 services)

```csharp
builder.Host.UseSerilog((ctx, config) =>
{
    var logPath = Path.Combine(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\")),
        "logs", "log-.txt");   // resolves to project folder regardless of run mode

    config
        .ReadFrom.Configuration(ctx.Configuration)   // reads Serilog section from appsettings
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", "<ServiceName>")
        .WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
        .WriteTo.File(
            path: logPath,
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 7,
            outputTemplate:
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}"
        );
});
```

**appsettings.json log level overrides:**
```json
"Serilog": {
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft": "Warning",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning",
      "System": "Warning"
    }
  }
}
```

**Log file locations:**
```
AuthService.Api/logs/log-YYYYMMDD.txt
PolicyService.Api/logs/log-YYYYMMDD.txt
ClaimService.Api/logs/log-YYYYMMDD.txt
AdminService.Api/logs/log-YYYYMMDD.txt
ApiGateWay/logs/log-YYYYMMDD.txt
```

---

### 8.3 Standard API Response Envelope

All endpoints return a consistent JSON envelope:

**Success:**
```json
{
  "success": true,
  "data": { ... },
  "message": "Optional success message"
}
```

**Error (from GlobalExceptionMiddleware):**
```json
{
  "success": false,
  "message": "Human-readable error description"
}
```

---

### 8.4 EF Core Configuration Patterns

**ClaimDbContext — key configurations:**
```csharp
entity.Property(c => c.Status).HasConversion<string>();
// Stores enum as string ("Draft", "Submitted", etc.) not integer

entity.Property(c => c.ClaimAmount).HasPrecision(18, 2);

entity.HasMany(c => c.Documents)
      .WithOne(d => d.Claim)
      .HasForeignKey(d => d.ClaimId)
      .OnDelete(DeleteBehavior.Cascade);
// Deleting a Claim cascades to all its ClaimDocuments
```

**PolicyDbContext — retry on failure:**
```csharp
options.UseSqlServer(connectionString, sqlOptions =>
    sqlOptions.EnableRetryOnFailure(
        maxRetryCount: 5,
        maxRetryDelay: TimeSpan.FromSeconds(10),
        errorNumbersToAdd: null));
```

---

## 9. Inter-Service Communication

### 9.1 Request Flow — Customer Files a Claim

```
Angular (NewClaimComponent)
  │
  │ POST /gateway/claims
  │ Authorization: Bearer {customerJWT}
  │ Body: { policyId, claimAmount, reason, description }
  ▼
API Gateway (:5242)
  │ Validates JWT
  │ Routes to ClaimService :5199
  ▼
ClaimService — ClaimsController.InitiateClaim()
  │ GetUserId() from JWT sub claim
  │ Calls ClaimAppService.InitiateClaimAsync(dto, userId)
  │   → Validates input
  │   → Checks for duplicate active claim
  │   → Creates Claim entity (Status=Draft)
  │   → SaveChangesAsync() → SQL INSERT
  ▼
Response: { success: true, data: { claimId, status: "Draft", ... } }
```

### 9.2 Request Flow — Admin Approves a Claim

```
Angular (AdminClaimDetailComponent)
  │
  │ POST /gateway/admin/claims/{id}/approve
  │ Authorization: Bearer {adminJWT}
  ▼
API Gateway (:5242)
  │ Validates JWT (role=Admin)
  │ Routes to AdminService :5072
  ▼
AdminService — AdminClaimController.ApproveClaim()
  │ GetAdminId() from JWT sub claim
  │ Calls AdminClaimService.ApproveClaimAsync(id, adminId)
  │   → Delegates to ClaimServiceClient.ApproveClaimAsync()
  │     → BuildRequest(): forwards adminJWT + X-Admin-Id header
  │     → POST http://localhost:5199/api/admin/claims/{id}/approve
  ▼
ClaimService — AdminClaimsController.ApproveClaim()
  │ [Authorize(Roles="Admin")] — validates forwarded JWT
  │ GetAdminId() from JWT
  │ Calls ClaimAppService.ApproveClaimAsync(id, adminId)
  │   → Validates Status == UnderReview
  │   → Sets Status=Approved, ApprovedAt, ApprovedBy
  │   → SaveChangesAsync() → SQL UPDATE
  ▼
ClaimService response → AdminService → API Gateway → Angular
```

### 9.3 Request Flow — Razorpay Payment

```
Angular
  │ POST /gateway/policies/{policyId}/create-order
  ▼
PolicyService — PaymentController.CreateOrder()
  │ RazorpayService.CreateOrderAsync(policyId, userId)
  │   → Validates policy ownership and status
  │   → Calls Razorpay API: POST https://api.razorpay.com/v1/orders
  │   → Inserts Payment record (Status=Pending)
  │   → Returns { RazorpayOrderId, Amount, KeyId, PaymentRecordId }
  ▼
Angular opens Razorpay checkout modal
  │ User completes payment on Razorpay
  │ Razorpay returns: { orderId, paymentId, signature }
  ▼
Angular
  │ POST /gateway/policies/{policyId}/verify-payment
  │ Body: { RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentRecordId }
  ▼
PolicyService — PaymentController.VerifyPayment()
  │ RazorpayService.VerifyAndCaptureAsync(dto, userId)
  │   → HMAC-SHA256 verify: key=secret, data="{orderId}|{paymentId}"
  │   → Update Payment: Status=Success
  │   → Update Policy: PaidAmount += installment
  │   → If fully paid: Status=Active, set StartDate/EndDate
  │   → SaveChangesAsync()
  ▼
Response: { success: true, data: { policyId, status: "Active", ... } }

[Parallel/Backup]
Razorpay → POST /gateway/payments/webhook (payment.captured)
  → PolicyService.HandleWebhookAsync() — idempotent update
```

---

## 10. File Storage Design

### 10.1 Directory Structure

```
ClaimService.Api/
  uploads/
    claims/
      {claimId-1}/
        {guid}_invoice.pdf
        {guid}_hospital_bill.jpg
      {claimId-2}/
        {guid}_damage_photo.png
```

### 10.2 File Naming

- **Original name** (`FileName`): stored in DB for display — `invoice.pdf`
- **Stored name** (`StoredFileName`): `{Guid.NewGuid()}_{originalName}` — prevents collisions and path traversal
- **Full path** (`FilePath`): `uploads/claims/{claimId}/{storedFileName}` — relative to service working directory

### 10.3 Validation Rules

| Rule | Value |
|---|---|
| Max file size | 5 MB (5 × 1024 × 1024 bytes) |
| Allowed MIME types | `application/pdf`, `image/jpeg`, `image/png`, `image/jpg` |
| Upload allowed when | Claim status is `Draft` only |
| Delete allowed when | Claim status is `Draft` only |

### 10.4 Download Behaviour

| Scenario | Response |
|---|---|
| Single document | Raw file stream with original ContentType |
| Multiple documents | In-memory ZIP archive (`claim_{id}_documents.zip`) |
| Missing file on disk | `FileNotFoundException` → 404 (single); skipped silently (ZIP) |
| Admin download | `isAdmin=true` bypasses ownership check |

---

## 11. New Claim Wizard (Frontend Detail)

The `NewClaimComponent` implements a 4-step wizard with the following state machine:

```
Step 1 — Incident Details
  Form: policyId (required), incidentDate (required), incidentType (required), description (min 20 chars)
  On load: fetch policies + existing claims in parallel (Promise.all)
  Policy filter: only Active/PendingPayment policies with no active claim

Step 2 — Claim Details
  Form: claimAmount (required, > 0)
  Conditional fields by policy type:
    Car:    damageDesc, hasPoliceReport
    Health: hospitalName, admissionDate, dischargeDate
    Home:   damageType, propertyLoss

Step 3 — Document Upload
  Drag-and-drop + file input
  Client-side validation: type (pdf/jpg/png), size (≤ 5MB), no duplicates
  On "Upload & Continue":
    1. POST /gateway/claims (creates Draft, stores claimId)
    2. For each file: POST /gateway/claims/{id}/documents
    3. Navigate to Step 4

Step 4 — Review & Submit
  Shows summary of all steps
  Guard: requires at least 1 successful upload
  On "Submit Claim": POST /gateway/claims/{id}/submit
  On "Save as Draft": navigate to /customer/claims/{id}
```

---

## 12. Claim Detail Page (Customer)

`ClaimDetailComponent` loads data in two sequential calls:

```
1. GET /gateway/claims/{id}        → ClaimDetail (no documents)
2. GET /gateway/claims/{id}/documents → ClaimDocument[]
   (separate call because ClaimDetailDTO does not embed documents)
```

**Conditional UI based on status:**

| Status | Upload button | Submit button | Remove button |
|---|---|---|---|
| Draft | Visible | Visible (if docs > 0) | Visible |
| Submitted | Hidden | Hidden | Hidden |
| UnderReview | Hidden | Hidden | Hidden |
| Approved | Hidden | Hidden | Hidden |
| Rejected | Hidden | Hidden | Hidden |
| Closed | Hidden | Hidden | Hidden |

**Document viewing:** `GET /gateway/claims/{id}/documents/{docId}` returns a blob. Frontend creates an object URL and opens it in a new tab. URL is revoked after 10 seconds.

**Document download:** `GET /gateway/claims/{id}/documents/download` returns a blob. Frontend creates a hidden `<a>` element, triggers click, then removes it and revokes the URL.

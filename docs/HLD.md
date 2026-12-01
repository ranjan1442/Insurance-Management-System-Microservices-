# High-Level Design (HLD)
## Nexusure — Insurance Management Portal

**Version:** 1.0  
**Date:** May 2026  
**Prepared by:** Engineering Team  
**Status:** Final — BU Review

---

## 1. Executive Summary

Nexusure is a full-stack insurance management platform that enables customers to purchase, manage, and claim insurance policies online. The system is built on a microservices architecture with a dedicated API Gateway, a role-based Angular frontend, and four independent backend services — each owning its own database and business domain.

The platform supports two user roles:
- **Customer** — registers, purchases policies, makes payments, and files claims
- **Admin** — manages all policies, reviews and adjudicates claims, and monitors platform analytics

---

## 2. System Context

```
┌─────────────────────────────────────────────────────────────────┐
│                        External Actors                          │
│                                                                 │
│   Customer Browser          Admin Browser                       │
│   (Angular SPA)             (Angular SPA)                       │
└──────────────┬──────────────────────┬──────────────────────────┘
               │                      │
               ▼                      ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Angular Frontend (SPA)                       │
│              Customer Portal  |  Admin Portal                   │
│         Route Guards · HTTP Interceptor · Auth Service          │
└──────────────────────────┬──────────────────────────────────────┘
                           │  HTTPS / REST
                           ▼
┌─────────────────────────────────────────────────────────────────┐
│                  API Gateway (Ocelot) :5242                     │
│         JWT Validation · CORS · Route Proxying · Swagger        │
└────┬──────────────┬──────────────┬──────────────┬──────────────┘
     │              │              │              │
     ▼              ▼              ▼              ▼
┌─────────┐  ┌──────────┐  ┌──────────┐  ┌──────────────┐
│  Auth   │  │  Policy  │  │  Claim   │  │    Admin     │
│ Service │  │ Service  │  │ Service  │  │   Service    │
│  :5034  │  │  :5296   │  │  :5199   │  │   :5072      │
└────┬────┘  └────┬─────┘  └────┬─────┘  └──────┬───────┘
     │            │             │               │
     ▼            ▼             ▼               │ HTTP calls
┌─────────┐  ┌──────────┐  ┌──────────┐        │ (JWT forwarded)
│AuthDB   │  │PolicyDB  │  │ClaimDB   │◄────────┘
│(SQL)    │  │(SQL)     │  │(SQL)     │
└─────────┘  └──────────┘  └──────────┘

                                    ┌──────────────────┐
                                    │  Razorpay (ext.) │
                                    │  Payment Gateway │
                                    └──────────────────┘
                                           ▲
                                           │ API calls + Webhook
                                    PolicyService
```

---

## 3. Architecture Style

| Concern | Decision | Rationale |
|---|---|---|
| Architecture | Microservices | Independent deployability, domain isolation |
| Communication | Synchronous REST (HTTP/JSON) | Simplicity; all operations are request-response |
| Gateway | Ocelot (ASP.NET) | Route proxying, JWT validation, Swagger aggregation |
| Frontend | Angular 17 (Standalone Components) | SPA with lazy-loaded feature modules |
| Auth | JWT Bearer + Refresh Token | Stateless, scalable, role-based |
| Database | SQL Server (per service) | Each service owns its schema — no shared DB |
| Logging | Serilog (Console + Rolling File) | Structured logs, daily rotation, 7-day retention |
| Payment | Razorpay | Indian payment gateway with HMAC webhook verification |

---

## 4. Service Inventory

### 4.1 API Gateway (:5242)

The single entry point for all client traffic. Built on **Ocelot** with **MMLib.SwaggerForOcelot** for aggregated API documentation.

**Responsibilities:**
- Validates JWT tokens before forwarding any request
- Routes `/gateway/*` paths to the correct downstream service
- Enforces CORS for Angular dev server (localhost/127.0.0.1)
- Aggregates Swagger docs from all four services at `/swagger`

**Does NOT:**
- Contain any business logic
- Maintain any database
- Transform request/response bodies

---

### 4.2 AuthService (:5034)

Owns all identity and authentication concerns.

**Responsibilities:**
- User registration with email OTP verification
- Login with JWT access token + refresh token issuance
- Token refresh and revocation (logout)
- Password management (change, forgot, reset via OTP)
- Profile read and update
- Uses **ASP.NET Core Identity** with a custom `ApplicationUser` and `ApplicationRole`

**Database:** `AuthServiceDB` — stores users, roles, refresh tokens, OTP records

**External dependency:** Gmail SMTP (smtp.gmail.com:587) for OTP emails

---

### 4.3 PolicyService (:5296)

Owns all policy and payment concerns.

**Responsibilities:**
- Create Health, Car, and Home insurance policies
- Premium calculation per policy type
- Policy lifecycle management (Active, PendingPayment, Expired, Cancelled)
- Razorpay payment integration (create order → verify signature → activate policy)
- Webhook handler for `payment.captured` events (idempotent)
- Policy document download (text-based summary)
- Two background services:
  - **PolicyExpiryService** — runs daily, marks expired Active policies
  - **InstallmentDueService** — runs daily, flips Active ↔ PendingPayment based on installment schedule

**Database:** `PolicyServiceDB` — stores policies, sub-type details (Car/Health/Home), payments

**External dependency:** Razorpay API (order creation, payment capture)

---

### 4.4 ClaimService (:5199)

Owns all claim and document concerns.

**Responsibilities:**
- Claim lifecycle: Draft → Submitted → UnderReview → Approved/Rejected → Closed
- Document upload (PDF, JPG, PNG, max 5 MB) stored on local filesystem
- Document download (single file or ZIP bundle for multiple)
- Duplicate claim prevention (one active claim per policy per user)
- Exposes two controller surfaces:
  - `/api/claims/*` — customer-facing (ownership-enforced)
  - `/api/admin/claims/*` — admin-facing (called by AdminService via HTTP)

**Database:** `ClaimServiceDB` — stores claims and claim documents (metadata only; files on disk)

**File storage:** `uploads/claims/{claimId}/` relative to service working directory

---

### 4.5 AdminService (:5072)

A pure orchestration service with **no database of its own**.

**Responsibilities:**
- Aggregates data from ClaimService, PolicyService, and AuthService via HTTP
- Exposes admin-facing endpoints for claim adjudication, policy management, user management, and reporting
- Forwards the admin's JWT to downstream services for authorization
- Adds `X-Admin-Id` header to track which admin performed an action

**Key design decision:** AdminService contains no business logic and no EF Core. All data operations are delegated to the owning service. This ensures a single source of truth and prevents logic duplication.

---

## 5. Frontend Architecture

The Angular SPA is organized into feature modules:

```
src/app/
├── core/
│   ├── interceptors/    authInterceptor — attaches JWT, handles 401 + token refresh
│   └── guards/          authGuard (token expiry + refresh), roleGuard (role-based routing)
├── features/
│   ├── auth/            landing, login, register, verify-email, forgot-password, reset-password
│   ├── customer/        dashboard, policies, claims, profile
│   └── admin/           dashboard, policies, claims, users, reports
└── shared/
    ├── models/          TypeScript interfaces (auth, policy, claim)
    └── components/      toast, confirm-dialog
```

**Session management:** JWT and refresh token stored in `sessionStorage` (cleared on tab close).

**Token refresh strategy:**
- `authGuard` — proactively refreshes expired token on route navigation
- `authInterceptor` — reactively refreshes on 401 response, queues concurrent requests

---

## 6. Security Architecture

### 6.1 Authentication Flow

```
Register → OTP Email → Verify → JWT issued → sessionStorage
Login    → Credentials → JWT issued → sessionStorage
```

### 6.2 JWT Structure

| Claim | Value |
|---|---|
| `sub` | User GUID |
| `role` | `Customer` or `Admin` |
| `iss` | `AuthMicroservices` |
| `aud` | `AuthClients` |
| `exp` | Short-lived access token |

The same signing key is shared across all services and the gateway, enabling any service to validate tokens independently.

### 6.3 Authorization Layers

| Layer | Mechanism |
|---|---|
| Gateway | JWT signature + expiry validation |
| Service controllers | `[Authorize]` / `[Authorize(Roles = "Admin")]` |
| Service business logic | UserId ownership check (e.g., `claim.UserId != userId`) |
| Frontend routes | `authGuard` + `roleGuard` |

---

## 7. Data Architecture

Each service owns an isolated SQL Server database. There are no cross-service foreign keys or shared tables.

| Service | Database | Key Tables |
|---|---|---|
| AuthService | AuthServiceDB | AspNetUsers, AspNetRoles, RefreshTokens |
| PolicyService | PolicyServiceDB | Policies, CarPolicies, HealthPolicies, HomePolicies, Payments |
| ClaimService | ClaimServiceDB | Claims, ClaimDocuments |
| AdminService | — | No database |

Inter-service data needs are resolved at runtime via HTTP calls (AdminService → ClaimService/PolicyService/AuthService).

---

## 8. Payment Architecture

```
Customer                PolicyService              Razorpay
   │                         │                        │
   │── POST create-order ────►│                        │
   │                         │── Create Order ────────►│
   │                         │◄── OrderId ─────────────│
   │◄── OrderId + KeyId ─────│                        │
   │                         │                        │
   │── Open Razorpay Checkout ──────────────────────────►│
   │◄── Payment success (orderId, paymentId, signature) ─│
   │                         │                        │
   │── POST verify ──────────►│                        │
   │                         │── HMAC verify ─────────►│
   │                         │── Mark Payment Success  │
   │                         │── Activate Policy       │
   │◄── Policy Active ────────│                        │
   │                         │                        │
   │                         │◄── Webhook (backup) ───│
   │                         │── Idempotent update     │
```

---

## 9. Claim Lifecycle

```
Customer files claim
        │
        ▼
    [Draft]  ←── Upload documents (PDF/JPG/PNG, max 5MB)
        │         Delete documents
        │
        │ Customer submits (requires ≥1 document)
        ▼
  [Submitted]
        │
        │ Admin starts review
        ▼
  [UnderReview]
        │
   ┌────┴────┐
   ▼         ▼
[Approved] [Rejected]  ← Rejection reason required
   │         │
   └────┬────┘
        │ Admin closes
        ▼
    [Closed]
```

---

## 10. Cross-Cutting Concerns

### 10.1 Logging

All five services (Gateway + 4 microservices) use **Serilog** with:
- Console sink with structured output template
- Rolling file sink: `logs/log-YYYYMMDD.txt`, 7-day retention
- Service name enrichment property for log correlation
- Framework noise suppressed (Microsoft.*, System.* at Warning level)
- HTTP request logging via `UseSerilogRequestLogging()`

### 10.2 Error Handling

Each microservice has a `GlobalExceptionMiddleware` that:
- Catches all unhandled exceptions
- Logs them via `ILogger.LogError` with full stack trace
- Returns a consistent JSON response: `{ "success": false, "message": "..." }`
- Maps exception types to HTTP status codes:
  - `KeyNotFoundException` → 404
  - `UnauthorizedAccessException` → 401
  - `ArgumentException` / `InvalidOperationException` → 400
  - All others → 500

### 10.3 CORS

- Gateway: allows any `localhost` or `127.0.0.1` origin with credentials
- AuthService: allows any origin (needed for direct OTP/email flows)
- AdminService: allows any origin, exposes `Content-Disposition` and `Content-Type` headers (for file downloads)

---

## 11. Technology Stack

| Layer | Technology | Version |
|---|---|---|
| Frontend | Angular | 17+ |
| Frontend HTTP | Angular HttpClient | — |
| Backend runtime | .NET | 10.0 |
| API Gateway | Ocelot + MMLib.SwaggerForOcelot | 23.4.2 / 5.2.1 |
| Auth framework | ASP.NET Core Identity | 10.0.5 |
| ORM | Entity Framework Core | 10.0.5 |
| Database | SQL Server Express | — |
| JWT | Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.5 |
| Logging | Serilog.AspNetCore + Sinks | 9.0.0 |
| Payment | Razorpay .NET SDK | 3.0.x |
| API Docs | Swashbuckle (Swagger) | 8.0.0 |

---

## 12. Deployment Topology (Current — Local Development)

| Component | Port | Notes |
|---|---|---|
| Angular SPA | 4200 | `ng serve` |
| API Gateway | 5242 | Single entry point for frontend |
| AuthService | 5034 | Direct SMTP access to Gmail |
| PolicyService | 5296 | Razorpay API access |
| ClaimService | 5199 | Local filesystem for documents |
| AdminService | 5072 | No DB; calls other services |
| SQL Server | 1433 | Three separate databases |

---

## 13. Known Limitations and Future Considerations

| Area | Current State | Recommended Improvement |
|---|---|---|
| File Storage | Local filesystem | Azure Blob Storage / AWS S3 |
| Policy validation in ClaimService | Not implemented (TODO comment) | HTTP call to PolicyService to verify policy is Active |
| Email notifications | Logging only (TODO comments) | Implement SMTP email on claim status changes |
| JWT key management | Shared plaintext key in appsettings | Azure Key Vault / environment secrets |
| Database per service | SQL Server Express | Managed cloud SQL (Azure SQL / RDS) |
| Background services | In-process hosted services | Azure Functions / Hangfire for reliability |

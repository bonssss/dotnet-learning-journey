# AddsEats.Api — Implementation Backlog & Issue Log

_Last updated: 2026-12-08_

This file tracks what has been fixed and what is still left. It is intentionally
kept in the API project so it travels with the capstone code.

---

## Fixed in this pass (persistence, full CRUD, auth, tests)

### Persistence
- [x] **EF Core + SQLite replaces in-memory storage.**
  - Added `Data/AppDbContext.cs`, entity configuration, indexes, and relationships.
  - Added an initial migration under `Data/Migrations/`.
  - `Program.cs` applies migrations and seeds demo data at startup.
  - Removed `Data/SeedData.cs` and all static in-memory lists/locks.
  - `addseats.db` and WAL/SHM sidecars are gitignored.

### Orders
- [x] **Multi-item orders with server-side pricing.**
  - `OrderItem` stores a name/unit-price snapshot and quantity.
  - Totals are recalculated from current menu prices; client totals are ignored.
  - Duplicate menu-item lines are merged before validation.
  - Rejects empty orders, unknown items, cross-restaurant items, unavailable items, and inactive restaurants.
- [x] **Full order lifecycle.**
  - `OrderStatus` enum serialized as a string.
  - Explicit allowed transitions; `Delivered`/`Cancelled` are terminal.
  - List/filter/pagination (`status`, `restaurantId`, `from`, `to`), owner-or-admin reads, and cancel.
  - Returns `OrderDTO`, not the raw entity.

### Restaurant & menu management
- [x] **Admin-only CRUD for restaurants and menu items.**
  - Create, replace, soft-delete; deleting a restaurant also soft-deletes its menu.
  - Menu search/filter/sort/pagination and duplicate-name `409 Conflict`.
  - `sortBy=price` casts to `double` so SQLite orders prices numerically (9.99 < 20.5 < 100), not as text.
  - Public routes use one convention: `/api/restaurants` and `/api/menuitems`.

### Authentication & authorization
- [x] **Complete auth flows.**
  - Register, login, refresh, logout, profile read/update, change password.
  - Refresh tokens stored as SHA-256 hashes and rotated on every refresh.
  - Reusing a rotated token revokes the whole token family.
  - Changing a password revokes all active refresh tokens.
  - `Order.CustomerId` is now an `int` FK to `User`.
- [x] **Admin user management.** List/search/filter users, verify/unverify, change role.
- [x] **Role constants.** `Constants/Roles.cs` removes casing drift.
- [x] **Owner-or-admin order access.** `OrderOwnerHandler` accepts Admin and compares the parsed user id.

### Files & email
- [x] **File upload ownership and lifecycle.**
  - `FileAsset` persists metadata and owner.
  - Added `GET /api/files` (own files) and `DELETE /api/files/{fileName}` (owner or admin).
  - Added `IFileStorage.DeleteAsync`.
- [x] **Server-driven order emails.**
  - Confirmation is generated from the stored order and the recipient comes from the stored user.
  - `POST /api/email/orders/{orderId}/confirmation` is owner/admin scoped.
  - The old body-trusting route and DTO were removed.

### Security & correctness (earlier P0 pass)
- [x] Secrets removed from committed configuration; Development generates ephemeral values with warnings.
- [x] `/admin` requires both `X-Api-Key` and an Admin JWT.
- [x] Diagnostics are Development-only.
- [x] Global exception middleware and a single `Error` contract, including `ValidationFailed`.
- [x] Pagination/query validation (`page >= 1`, `pageSize` 1–100), case-insensitive address filter.
- [x] File-storage path containment and bare-file-name validation.
- [x] Role default fixed to `Customer`.

### Tests & docs
- [x] **Automated integration tests.**
  - Added `AddsEats.Api.Tests` using `WebApplicationFactory<Program>`.
  - Each run uses an isolated temporary SQLite database and an in-memory file store.
  - Covers auth/token rotation, authorization, restaurant/menu CRUD, multi-item orders,
    lifecycle transitions, files, admin users, and the `/admin` branch.
- [x] **Docs refreshed.** README, `AddsEats.Api.http`, and this file now describe the
  plural routes, EF Core setup, multi-item orders, auth/refresh, admin CRUD, and file lifecycle.

### Verification performed

```text
dotnet build AddsEats.Api                      -> 0 warnings, 0 errors
dotnet build AddsEats.Api.Tests                -> 0 warnings, 0 errors
dotnet test AddsEats.Api.Tests                 -> 13 passed, 0 failed
Migration 20261208182515_InitialCreate         -> applied on a fresh SQLite database
Startup seeding                                -> 12 restaurants, 14 menu items, 3 users, 2 orders
End-to-end HTTP smoke run                      -> 61 checks passed
```

---

## Remaining P1 — functionality

- [ ] **Login hardening.**
  - Add rate limiting/lockout and audit logging for repeated failed logins.
  - Consider a self-service email-verification token flow (admin verification already exists).
  - Add a password-reset flow (request + one-time token + expiry).
- [ ] **Delivery infrastructure.**
  - `Dockerfile` / compose, health checks, structured logging, CORS policy for a future client.
  - Add a CI workflow that runs `dotnet build` and `dotnet test`.
- [ ] **Production email transport.**
  - Replace the development outbox sender with a real SMTP/provider transport behind `IEmailSender`.
  - Make retry/outbox persistence explicit so a transient email failure does not silently drop.
- [ ] **Unit tests alongside integration tests.**
  - Direct tests for `OrderServices` transition rules, validators, template rendering,
    token hashing, and file-name containment.
- [ ] **Configuration polish.**
  - Make the upload root and size limit configurable.
  - Fix the `Configurarions` folder/namespace typo (requires a rename pass).
  - Remove `AddsEats.Api.zip` from version control.
  - Decide whether to add route versioning (`/api/v1/...`) consistently.
- [ ] **Cleanup of teaching scaffolding.**
  - Remove remaining commented-out policies/attributes in `Program.cs`.
  - Decide when the Development-only diagnostics endpoints can be retired.

---

## P2 — polish

- [ ] Compare the admin API key in constant time.
- [ ] Use `TimeProvider` instead of `DateTime.UtcNow` where deterministic tests matter.
- [ ] Add `ETag` / `If-None-Match` or last-modified handling for image responses.
- [ ] Consider replacing `Result<T>.IsSuccess => Value != null` with an explicit success flag for reference-type edge cases.
- [ ] Add soft-delete query filters (`HasQueryFilter`) so every future query cannot forget `!IsDeleted`.
- [ ] Add database-level unique filtering for active menu-item names if the soft-delete model allows it.

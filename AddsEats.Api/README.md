# AddsEats API 🇪🇹🍽️

**AddsEats API** is a persisted RESTful backend built with **ASP.NET Core (.NET 10)** for an Ethiopian food delivery and restaurant discovery platform. It provides restaurant and menu CRUD, multi-item ordering with server-side pricing, JWT authentication with rotating refresh tokens, image uploads, and order-confirmation email.

---

## 🚀 Key Features

* **Persisted data (EF Core + SQLite)**:
  * `AppDbContext`, entity relationships, indexes, and a checked-in initial migration.
  * Migrations are applied and demo data is seeded automatically on startup.
  * The local database (`addseats.db`) and its WAL/SHM sidecars are gitignored.
* **Restaurant Discovery & Admin CRUD**:
  * Paginated catalog with free-text search, case-insensitive address filter, active/inactive filter, and sorting.
  * `GET /api/restaurants/{id}/menu` for a restaurant's menu.
  * Admin-only create, replace, and soft-delete (deleting a restaurant also soft-deletes its menu items).
* **Menu Management**:
  * Filter by restaurant, category, availability, or search term; sort by name, price, category, or creation date.
  * Automatic VAT calculation (`PriceWithVat = Price * 1.15m`).
  * Admin-only create, replace, and soft-delete; duplicate names in one restaurant return `409`.
* **Order Processing & Business Validation**:
  * Multi-item orders (`Items[]`) grouped by menu item; totals and line totals are always computed on the server.
  * Name and unit price are snapshotted per line so later menu edits do not rewrite history.
  * Rejects unknown restaurants, inactive restaurants, cross-restaurant menu items, unavailable items, and empty orders.
  * Full lifecycle (`Pending → Confirmed → Preparing → OutForDelivery → Delivered`, plus `Cancelled`) with explicit allowed transitions.
  * Customers see and cancel only their own orders; admins can list all orders and change status.
* **Authentication & Authorization**:
  * Register, login, refresh-token rotation, logout, profile update, and password change.
  * Refresh tokens are stored only as SHA-256 hashes; reusing a rotated token revokes the whole token family.
  * Authenticated-by-default fallback policy, `VerifiedCustomer` policy, role checks, and resource-based order ownership.
  * Admin-only user management (list, verify, change role).
  * Admin area protected by both `X-Api-Key` and an `Admin` JWT role.
* **Notifications & Uploads**:
  * Automatic order-confirmation email after a successful order, rendered from HTML + plain-text templates.
  * Owner-only email re-send endpoint; the recipient and totals always come from server data.
  * Image upload/serve/delete with extension, MIME, magic-byte, size, and path-containment checks.
  * Upload metadata and ownership are persisted; owners (or admins) can list and delete files.
* **Custom Ethiopian Validations**:
  * `[EthiopianMobile]`: Validates local phone number formats (`+2519...`, `+2517...`, `09...`, `07...`).
  * `[ETBAmount]`: Validates positive currency amount constraints.
* **Enterprise Error Handling & Architecture**:
  * **Result Pattern (`Result<T>`)**: Railway-oriented error handling returning clean `Error` models and appropriate HTTP status codes (`400`, `404`, `409`) without leaking exceptions.
  * **DTO & Mapper Separation**: Public contracts (`RestaurantDTO`, `MenuItemDTO`, `OrderDTO`, `UserProfileDTO`, …) are mapped explicitly from entities.
  * **Global exception handler**: Unhandled exceptions become the same `Error` JSON contract; details are hidden outside Development.
  * **Dependency Injection**: Scoped DbContext and services per request.

---

## 🛠️ Tech Stack

* **Framework:** ASP.NET Core Web API (.NET 10.0)
* **Language:** C# 13
* **API Documentation:** Swagger / OpenAPI via Swashbuckle
* **Data Storage:** EF Core 10 + SQLite (migrations + startup seeding)
* **Authentication:** JWT bearer access tokens + rotating refresh tokens
* **Tests:** xUnit integration tests via `Microsoft.AspNetCore.Mvc.Testing`

---

## 📁 Project Architecture

```text
AddsEats.Api/
├── Controllers/              # API Controllers handling HTTP requests
│   ├── RestaurantController.cs # Restaurant discovery + admin CRUD
│   ├── MenuItemController.cs   # Menu browsing + admin CRUD
│   ├── OrderController.cs      # Multi-item orders, ownership, lifecycle
│   ├── AuthController.cs       # Register/login/refresh/logout/profile/password
│   ├── AdminUsersController.cs # Admin user list, verification, role changes
│   ├── FileController.cs       # Upload/list/fetch/delete
│   └── EmailController.cs      # Owner-only order-confirmation re-send
├── Services/                 # Business logic layer (Dependency Injection)
│   ├── RestaurantServices/   # IRestaurantServices & RestaurantServices (EF Core)
│   ├── MenuItemServices/     # IMenuItemServices & MenuItemServices (EF Core)
│   ├── OrderServices/        # IOrderServices & OrderServices (EF Core + email)
│   ├── UserServices/         # UserService (profile + admin user management)
│   ├── FileServices/         # IFileStorage, local FileStorage, FileAssetService
│   ├── NotificationServices/ # Email sender, template renderer, order confirmation
│   ├── AuthService/          # JWT + refresh-token lifecycle
│   └── Diagnostics/          # Scoped-service concurrency demo
├── Models/                   # Domain entities
│   ├── Restaurant.cs         # Restaurant (soft delete, image, timestamps)
│   ├── MenuItem.cs           # Menu item (computed VAT, soft delete)
│   ├── Order.cs              # Order (customer, status, server total)
│   ├── OrderItem.cs          # Line item (price/name snapshot)
│   ├── OrderStatus.cs        # Lifecycle enum (serialized as strings)
│   ├── RefreshToken.cs       # Hashed, rotating refresh token
│   ├── FileAsset.cs          # Upload metadata + owner
│   ├── User.cs               # Customer/admin account
│   └── EmailMessage.cs       # Rendered email contract
├── Data/                     # EF Core persistence
│   ├── AppDbContext.cs       # DbSets, relationships, indexes
│   ├── AppDbContextFactory.cs# Design-time factory for `dotnet ef`
│   ├── DbSeeder.cs           # Idempotent demo data seeding
│   └── Migrations/           # InitialCreate + model snapshot
├── DTOs/                     # Request / response contracts
│   ├── AuthResponseDTO.cs, RegisterDTO.cs, LoginDTO.cs, RefreshTokenRequestDTO.cs
│   ├── UpdateProfileDTO.cs, ChangePasswordDTO.cs, UserProfileDTO.cs, UserQuery.cs
│   ├── RestaurantDTO.cs, RestaurantQuery.cs, CreateRestaurantDTO.cs, UpdateRestaurantDTO.cs
│   ├── MenuItemDTO.cs, MenuItemQuery.cs, CreateMenuItemDTO.cs, UpdateMenuItemDTO.cs
│   ├── OrderDTO.cs, CreateOrderDTO.cs, OrderQuery.cs, UpdateOrderStatusDTO.cs
│   ├── FileMetadataDTO.cs, UploadFileResponseDTO.cs, PaginatedResult.cs
│   └── AdminUserDTO.cs       # Verification/role payloads
├── Middleware/               # Custom pipeline middleware
│   ├── CorrelationIdMiddleware.cs        # X-Correlation-Id generation & TraceIdentifier setup
│   ├── RequestTimingMiddleware.cs        # Execution timing & slow request warning logger
│   ├── ExceptionHandlingMiddleware.cs    # Unhandled exceptions -> Error JSON
│   ├── ApiKeyMiddleware.cs               # Admin API key authentication & short-circuiting
│   └── ScopedServiceExperimentMiddleware.cs # Development-only concurrency demo
├── Filters/                  # MVC action & result filters
│   └── AuditActionFilter.cs  # Action name & bound arguments audit logger
├── Authorization/            # Resource-based authorization
│   ├── OrderOperation.cs     # Read/Create/Update/Delete requirements
│   └── OrderOwnerHandler.cs  # Owner-or-admin order access
├── Constants/                # Shared constants
│   └── Roles.cs              # Admin / Customer role names
├── Mappers/                  # Extension mappers
│   ├── RestaurantMapper.cs, MenuItemMapper.cs, OrderMapper.cs, UserMapper.cs
├── Common/                   # Cross-cutting concerns & patterns
│   └── Result.cs             # Result<T> and Error contracts
├── Validation/               # Custom validation attributes
│   ├── EthiopianMobileAttribute.cs # Ethiopian phone regex validator
│   └── ETBAmountAttribute.cs       # ETB currency validator
├── EmailTemplates/           # HTML + plain-text order-confirmation templates
├── uploads/                  # Local image storage (gitignored)
├── outbox/                   # Development .eml output (gitignored)
├── Program.cs                # Entry point, EF setup, auth, pipeline & DI
├── MIDDLEWARE_EXERCISES.md   # Middleware/filter exercises and experiments
├── MODULE_4_DAY_1_EXERCISES.md # HTTP/status-code/API-contract exercises
├── ISSUES.md                 # Fixed items and remaining implementation backlog
├── AddsEats.Api.http         # Ready-to-run HTTP test requests (login + bearer token)
└── appsettings.json          # Application configuration

AddsEats.Api.Tests/
├── AddsEatsApiFactory.cs     # WebApplicationFactory, temp SQLite DB, in-memory files
└── ApiIntegrationTests.cs    # End-to-end auth, CRUD, orders, files, admin tests
```

---

## 🧱 Middleware Pipeline Architecture & Line-by-Line Breakdown

The ASP.NET Core pipeline in [`Program.cs`](file:///home/bonsa/Documents/dotnet-backend/AddsEats.Api/Program.cs) processes requests sequentially as they travel down to the endpoint and back up through the response chain. The exact order is deliberate and critical:

```text
Incoming Request
      │
      ▼
1.  app.UseCorrelationId()            ──► Extracts/generates X-Correlation-Id & sets TraceIdentifier
      │
      ▼
2.  app.UseRequestTiming()            ──► Starts Stopwatch; logs method, path, status, and duration
      │
      ▼
3.  app.UseExceptionHandling()        ──► Catches unhandled exceptions and returns Error JSON
      │
      ▼
4.  app.UseScopedServiceExperiment()  ──► Development-only scoped-service concurrency demo
      │
      ▼
5.  app.UseSwagger() & UseSwaggerUI() ──► Serves OpenAPI JSON and interactive UI in Development
      │
      ▼
6.  app.UseHttpsRedirection()         ──► Redirects HTTP to HTTPS before reaching auth or business logic
      │
      ▼
7.  app.UseAuthentication()           ──► Validates the JWT and populates HttpContext.User
      │
      ▼
8.  app.UseAuthorization()            ──► Evaluates endpoint policies (fallback + VerifiedCustomer)
      │
      ▼
9.  app.Map("/admin", adminApp => ...)──► Branch requiring X-Api-Key + Admin JWT role
      │
      ▼
10. app.MapControllers()              ──► Executes matched controller action & AuditActionFilter
      │
      ▼
Outgoing Response (traverses back up through OnStarting headers & timing calculations)
```

### Detailed Line-by-Line Pipeline Analysis

| Pipeline Code Line | Position & Function | Reason for this Position |
| :--- | :--- | :--- |
| `1. app.UseCorrelationId();` | **Top of pipeline (1st)** | Must execute before any logging or downstream middleware so that `context.TraceIdentifier` is populated early. Sets the response header via `OnStarting()`. |
| `2. app.UseRequestTiming();` | **Directly after Correlation ID (2nd)** | Measures total request duration including all downstream execution, routing, and filters. Because it runs after `UseCorrelationId()`, its logs automatically include `TraceIdentifier`. |
| `3. app.UseExceptionHandling();` | **Error boundary (3rd)** | Sits inside timing so the timer sees the final `500` status, and converts unhandled exceptions into the same `Error` JSON used by controllers. Details are hidden outside Development. |
| `4. app.UseScopedServiceExperiment();` | **Diagnostic/Utility (4th, Development only)** | Demonstrates safe per-request scoped service resolution via `InvokeAsync` rather than constructor injection. It passes through unchanged outside Development. |
| `5. app.UseSwagger(); & app.UseSwaggerUI();` | **Development Tools (5th)** | Exposes the API schema and interactive testing UI early in development without needing database or auth processing for raw doc assets. |
| `6. app.UseHttpsRedirection();` | **Security / Transport (6th)** | Ensures all communication is encrypted over HTTPS before headers, API keys, or credentials pass into sensitive branches or controllers. |
| `7. app.UseAuthentication();` | **Identity (7th)** | Validates the bearer token and populates `HttpContext.User` for both controllers and the `/admin` branch. |
| `8. app.UseAuthorization();` | **Security Policy (8th)** | Checks endpoint policies, including the authenticated-by-default fallback policy and the `VerifiedCustomer` policy. *(Must always be placed after `UseAuthentication()`)*. |
| `9. app.Map("/admin", adminApp => ...);` | **Branching Pipeline (9th)** | Creates a branch for `/admin` where `ApiKeyMiddleware` verifies `X-Api-Key`, then the handler requires an authenticated user in the `Admin` role. |
| `10. app.MapControllers();` | **Endpoint Execution (10th)** | Matches routes to controller actions, executes Model Binding, and triggers action filters such as `AuditActionFilter`. |
| `11. app.MapGet("/api/diagnostics/slow", ...)` | **Development diagnostics** | Simulates a slow request so `RequestTimingMiddleware` can log the `(SLOW REQUEST)` warning. Only mapped in Development. |
| `12. app.Run();` | **Pipeline Terminator** | Begins listening for incoming connections and executes the compiled pipeline. |

For detailed experimental observations (including concurrency bug replication and ordering gotchas), see **[MIDDLEWARE_EXERCISES.md](file:///home/bonsa/Documents/dotnet-backend/AddsEats.Api/MIDDLEWARE_EXERCISES.md)**.

---

## 📡 API Endpoints

> **Authentication:** every endpoint requires `Authorization: Bearer <accessToken>` except `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, and `POST /api/auth/logout`. `GET /api/restaurants/active` additionally requires a `Customer` token with `IsVerified=true`. Order reads/cancels are owner-or-admin; restaurant/menu mutations, order status changes, and `/api/admin/*` are Admin-only.

All list endpoints return the same pagination envelope:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 10,
  "totalCount": 0,
  "totalPages": 0
}
```

### 1. Restaurants (`/api/restaurants`)

| Method | Endpoint | Description | Auth |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/restaurants` | Paginated, searchable catalog | Any authenticated |
| `GET` | `/api/restaurants/active` | Active restaurants only | `VerifiedCustomer` |
| `GET` | `/api/restaurants/{id}` | Get one restaurant | Any authenticated |
| `GET` | `/api/restaurants/{id}/menu` | Menu for one restaurant | Any authenticated |
| `POST` | `/api/restaurants` | Create a restaurant | Admin |
| `PUT` | `/api/restaurants/{id}` | Replace a restaurant | Admin |
| `DELETE` | `/api/restaurants/{id}` | Soft-delete a restaurant and its menu | Admin |

Query parameters for `GET /api/restaurants`:

| Parameter | Meaning |
| :--- | :--- |
| `search` | Free-text match over name, description, and address |
| `address` | Exact address filter, case-insensitive |
| `isActive` | `true` / `false` |
| `sortBy` | `name` (default), `address`, `createdAt` |
| `sortDirection` | `asc` (default), `desc` |
| `page` / `pageSize` | `page ≥ 1`, `1 ≤ pageSize ≤ 100` |

Create body: `{ "name", "description", "address", "phone", "imageUrl?", "isActive" }`.

#### Example Response: `GET /api/restaurants?page=1&pageSize=2`

```json
{
  "items": [
    {
      "id": 8,
      "name": "Abay Restaurant",
      "description": "Hearty portions and traditional coffee.",
      "address": "Megenagna",
      "phone": "555-0123",
      "imageUrl": null,
      "isActive": true,
      "createdAtUtc": "2026-12-08T18:25:15Z",
      "updatedAtUtc": "2026-12-08T18:25:15Z"
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 12,
  "totalPages": 6
}
```

---

### 2. Menu Items (`/api/menuitems`)

| Method | Endpoint | Description | Auth |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/menuitems` | Paginated, filterable menu catalog | Any authenticated |
| `GET` | `/api/menuitems/{id}` | Get one menu item | Any authenticated |
| `POST` | `/api/menuitems` | Create a menu item | Admin |
| `PUT` | `/api/menuitems/{id}` | Replace a menu item | Admin |
| `DELETE` | `/api/menuitems/{id}` | Soft-delete a menu item | Admin |

Query parameters: `restaurantId`, `category`, `search`, `isAvailable`, `sortBy` (`name`, `price`, `category`, `createdAt`), `sortDirection`, `page`, `pageSize`.

Create body: `{ "restaurantId", "name", "description", "price", "category", "isAvailable" }`. The response includes `priceWithVat` (`price * 1.15`, rounded to 2 decimals). Duplicate names within a restaurant return `409 Conflict`.

---

### 3. Orders (`/api/orders`)

| Method | Endpoint | Description | Auth |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/orders` | List orders (customer: own only; admin: all) | Any authenticated |
| `GET` | `/api/orders/{id}` | Get one order | Owner or Admin |
| `POST` | `/api/orders` | Place a multi-item order | Any authenticated |
| `PATCH` | `/api/orders/{id}/status` | Move to a new lifecycle status | Admin |
| `POST` | `/api/orders/{id}/cancel` | Cancel a cancellable order | Owner or Admin |

Query parameters: `status`, `restaurantId`, `from`, `to`, `page`, `pageSize`.

#### Example Request: `POST /api/orders`

```json
{
  "restaurantId": 1,
  "customerName": "Abebe Bikila",
  "customerPhone": "+251911223344",
  "deliveryAddress": "Bole, Addis Ababa",
  "items": [
    { "menuItemId": 1, "quantity": 2 },
    { "menuItemId": 3, "quantity": 1 }
  ]
}
```

#### Example Success Response (`201 Created`)

```json
{
  "id": 3,
  "restaurantId": 1,
  "restaurantName": "Addis Ababa Restaurant",
  "customerId": 1,
  "customerName": "Abebe Bikila",
  "customerPhone": "+251911223344",
  "deliveryAddress": "Bole, Addis Ababa",
  "status": "Pending",
  "totalAmount": 650.0,
  "orderDate": "2026-12-08T18:28:10Z",
  "updatedAtUtc": "2026-12-08T18:28:10Z",
  "items": [
    {
      "menuItemId": 1,
      "menuItemName": "Doro Wat",
      "unitPrice": 250.0,
      "quantity": 2,
      "lineTotal": 500.0
    },
    {
      "menuItemId": 3,
      "menuItemName": "Injera Firfir",
      "unitPrice": 150.0,
      "quantity": 1,
      "lineTotal": 150.0
    }
  ]
}
```

Totals are recalculated on the server from current menu prices; a client-supplied total is ignored. Status is serialized as a string.

#### Order lifecycle

```text
Pending ──► Confirmed ──► Preparing ──► OutForDelivery ──► Delivered
   │            │             │               │
   └────────────┴─────────────┴───────────────┴──────► Cancelled
```

`Delivered` and `Cancelled` are terminal. Invalid transitions return `400` with code `InvalidStatusTransition`.

#### Example Error Response (`400 Bad Request`)

```json
{
  "code": "MenuItemUnavailable",
  "message": "These menu items are currently unavailable: Fish Dullet.",
  "statusCode": 400
}
```

---

### 4. Authentication & Profile (`/api/auth`)

| Method | Endpoint | Description | Auth |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Create a customer account and receive tokens | Anonymous |
| `POST` | `/api/auth/login` | Log in with phone + password | Anonymous |
| `POST` | `/api/auth/refresh` | Rotate a refresh token | Anonymous |
| `POST` | `/api/auth/logout` | Revoke a refresh token | Anonymous |
| `GET` | `/api/auth/me` | Current user profile | Any authenticated |
| `PUT` | `/api/auth/me` | Update name, email, phone | Any authenticated |
| `POST` | `/api/auth/change-password` | Change password and revoke sessions | Any authenticated |

#### Demo accounts

| Role | Phone | Password | Verified | Email |
| :--- | :--- | :--- | :--- | :--- |
| Customer | `0911111111` | `123456` | Yes | `bonsa@example.com` |
| Customer | `0922222222` | `123456` | No | `melese@example.com` |
| Admin | `0900000000` | `123456` | Yes | `admin@addseats.local` |

#### Example Success Response (`POST /api/auth/login`)

```json
{
  "accessToken": "<jwt>",
  "refreshToken": "<opaque-token>",
  "tokenType": "Bearer",
  "accessTokenExpiresAtUtc": "2026-12-08T19:00:00Z",
  "refreshTokenExpiresAtUtc": "2027-01-07T18:30:00Z",
  "user": {
    "id": 1,
    "fullName": "Bonsa",
    "email": "bonsa@example.com",
    "phoneNumber": "0911111111",
    "role": "Customer",
    "isVerified": true,
    "createdAtUtc": "2026-12-08T18:25:15Z"
  }
}
```

Refresh-token rotation: each refresh returns a new refresh token and revokes the previous one. Reusing an already-rotated token revokes all active tokens for that user and returns `401 RefreshTokenReused`. Changing a password also revokes all active refresh tokens.

Use the access token in Swagger UI with the **Authorize** button, or send `Authorization: Bearer <accessToken>`.

---

### 5. Admin Users (`/api/admin/users`)

| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET` | `/api/admin/users` | Paginated users; filters: `search`, `role`, `isVerified`, `page`, `pageSize` |
| `GET` | `/api/admin/users/{id}` | Get one user |
| `PUT` | `/api/admin/users/{id}/verification` | Body `{ "isVerified": true }` |
| `PUT` | `/api/admin/users/{id}/role` | Body `{ "role": "Admin" }` or `{ "role": "Customer" }` |

Every action requires the `Admin` role.

---

### 6. Files (`/api/files`)

| Method | Endpoint | Description | Auth |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/files` | Upload an image (`multipart/form-data`, max 10 MB) | Any authenticated |
| `GET` | `/api/files` | List your uploads (`page`, `pageSize`) | Any authenticated |
| `GET` | `/api/files/{fileName}` | Stream a previously uploaded image | Any authenticated |
| `DELETE` | `/api/files/{fileName}` | Delete your file (Admin: any file) | Owner or Admin |

Allowed extensions: `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`. The upload checks the extension, declared content type, **and** magic bytes. Metadata and ownership are stored in `FileAssets`; bytes live under `uploads/`, and the storage layer rejects names that escape that folder.

Upload response:

```json
{
  "id": 1,
  "fileName": "0267a45cdfd74f9db2b690fadd76c168.jpg",
  "contentType": "image/jpeg",
  "sizeBytes": 48213,
  "url": "/api/files/0267a45cdfd74f9db2b690fadd76c168.jpg"
}
```

---

### 7. Email (`/api/email`)

| Method | Endpoint | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/email/orders/{orderId}/confirmation` | Re-send the confirmation for one of **your own** orders | `200 OK`, `400 Bad Request`, `403 Forbidden`, `404 Not Found` |

The recipient comes from the authenticated customer's stored email, and the order ID/total come from the stored order — never from the request body. A confirmation is also sent automatically after `POST /api/orders`. In development, `IEmailSender` writes `.eml` files to `outbox/` instead of contacting SMTP.

---

### 8. Admin branch & diagnostics

| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET` | `/admin` | Admin branch. Requires both `X-Api-Key` and an authenticated `Admin` JWT. |
| `GET` | `/api/diagnostics/slow` | **Development only.** Deliberately slow request used to demonstrate timing logs. |
| `GET` | `/api/diagnostics/concurrency-test` | **Development only.** Anonymous scoped-service/concurrency demonstration. |

#### Secrets & configuration

| Setting | Development | Production |
| :--- | :--- | :--- |
| `Jwt:SigningKey` | If missing, an ephemeral key is generated at startup and a warning is logged. Tokens become invalid after restart. | **Required.** Startup fails if missing. |
| `Admin:ApiKey` | If missing, a random key is generated at startup and logged. | **Required.** Startup fails if missing. |

Configure them with user-secrets or environment variables, for example:

```bash
dotnet user-secrets set "Jwt:SigningKey" "<at-least-32-bytes>"
dotnet user-secrets set "Admin:ApiKey" "<admin-key>"

# or
export Jwt__SigningKey="<at-least-32-bytes>"
export Admin__ApiKey="<admin-key>"
```

Database connection (defaults to a local SQLite file):

```bash
export ConnectionStrings__Default="Data Source=/var/lib/addseats/addseats.db"
```

> Swagger descriptions come from XML doc comments on controllers, DTOs, and models.

---

## 🏃 Running the Application

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download) installed on your machine.

### Start the Server
Navigate to the project root and run:

```bash
# Restore dependencies and run the API
dotnet run
```

Or run with live reload during development:

```bash
dotnet watch
```

The application will start on:
* **HTTP:** `http://localhost:5187`
* **Swagger UI:** `http://localhost:5187/swagger`

On first start the API creates `addseats.db`, applies the EF Core migration, and seeds 12 restaurants, 14 menu items, 3 users, and 2 demo orders. Seeding is idempotent and does nothing when users already exist.

### Database & migrations

The connection string lives in `appsettings.json` under `ConnectionStrings:Default` and defaults to `Data Source=addseats.db`. Override it with `ConnectionStrings__Default` (environment variable) or user-secrets.

```bash
# Install the EF tool once (if needed)
dotnet tool install --global dotnet-ef

# Add a migration after changing the model
dotnet ef migrations add <Name> --output-dir Data/Migrations

# Apply migrations manually (the app also does this at startup)
dotnet ef database update

# Reset local data
rm -f addseats.db addseats.db-shm addseats.db-wal
```

---

## 🧪 Testing

### 1. Automated integration tests

```bash
dotnet test AddsEats.Api.Tests/AddsEats.Api.Tests.csproj
```

`AddsEats.Api.Tests` boots the real API with `WebApplicationFactory<Program>` against an isolated temporary SQLite database and an in-memory file store. The suite covers:

* Anonymous rejection and role/ownership authorization.
* Login, registration, refresh rotation, reuse detection, logout.
* Restaurant pagination/filtering and admin-only CRUD (including soft delete).
* Multi-item order pricing, lifecycle transitions, and owner scoping.
* Upload/list/fetch/delete with owner enforcement.
* Admin user listing, verification, and role validation.
* `/admin` requiring both `X-Api-Key` and an Admin JWT.
* `VerifiedCustomer` policy enforcement.

### 2. Swagger UI
Open your browser and navigate to:
```
http://localhost:5187/swagger
```
Explore the interactive documentation and execute requests directly from the UI.

### 3. VS Code / JetBrains HTTP Client
Open `AddsEats.Api.http` in your editor to execute pre-configured requests covering login/refresh, restaurant and menu CRUD, multi-item orders, status transitions, cancellation, admin user management, file upload/list/delete, email re-send, and validation failures.

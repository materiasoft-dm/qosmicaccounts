# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
dotnet build
dotnet run
```

Database is SQLite (`QosmicAccounts.db`). EF Core migrations auto-apply on startup via `db.Database.Migrate()`. To add a migration:

```bash
dotnet ef migrations add <Name> --context AppDbContext --output-dir Data/Migrations
```

## Architecture

### Web + API Dual Layer

The app uses ASP.NET Core MVC with two controller layers:
- **`Controllers/`** — REST API controllers (prefix `api/`). All return JSON.
- **`Controllers/MVC/`** — MVC page controllers. Return Razor views. They are thin — they mostly just pass `ViewData["Id"]` and let the Razor view fetch data via the JS `API` client.
- **Views** are organized under `Views/` matching the MVC controller folders.

### Entity Model

```
User (app staff)
  └── RoleId → Role → RolePermission ← Permission

Employee (company org chart)
  └── ReportsToId → Employee (self-referential)

Customer
  └── FirmId → User (firm)
  └── AgentId → Employee (assigned agent)

Invoice
  └── FirmId → User
  └── CustomerId → Customer

Payment
  └── FirmId → User
  └── CustomerId → Customer
  └── InvoiceId → Invoice? (optional)
  └── RecordedByUserId → User
```

### Authentication

JWT Bearer tokens. Two storage mechanisms:
- **Web UI**: token stored in `httpOnly` cookie (`document.cookie` from JS reads it, not the cookie itself). Login sets `document.cookie = "jwt=..."`.
- **Mobile/external**: `Authorization: Bearer <token>` header.

On login, the JWT includes:
- `ClaimTypes.NameIdentifier`, `ClaimTypes.Email`, `ClaimTypes.Name`
- `ClaimTypes.Role` (the role name string, e.g. `"Admin"`)
- `"perm"` claim — one per permission key the user has (from their Role's permissions)
- `"FirmId"` — the firm's GUID
- `"EmployeeId"` — linked Employee record (if any)

User data on the client side is stored in `localStorage` as `user` and `permissions` arrays.

### Permission System (Phase 7)

Dynamic, data-driven. NOT role-string-based at the auth handler level.

- **`Permission`** entity: individual permission keys (e.g. `"customers.view"`, `"invoices.create"`)
- **`Role`** entity: named roles (Admin, CEO-GM, Secretary, HR, Employee) with many-to-many to Permissions via `RolePermission`
- **`User.RoleId`** FK → Role (replaces the old string `Role` property)
- **`PermissionHandler`**: ASP.NET Core `AuthorizationHandler<PermissionRequirement>`. Checks for `"perm"` claim matching the required key. Admin role bypasses all permission checks.
- Policies are registered in `Program.cs` — one policy per permission key (e.g. `customers.view`, `invoices.create`).
- API controllers use `[Authorize(Policy = "customers.view")]` etc.
- Web UI uses Alpine.js `x-if="can('perm.key')"` in `_Layout.cshtml` to show/hide nav items. `can()` checks localStorage permissions with Admin bypass.

### Services

Each domain has a service class (`CustomerService`, `InvoiceService`, `PaymentService`, `ReportService`, `EmployeeService`, `AuthService`). Services are the data access layer — controllers call services, services use `AppDbContext`.

### Key Patterns

**Agent scoping**: `AgentId` on `Customer`. Services like `ReportService.GetDashboardStatsAsync(firmId, agentId)` filter data by agent's clients when `agentId` is provided. `IsAgent()` check in controllers returns whether `User.Role == "Employee"`.

**Firm scoping**: All data is scoped to `FirmId` (the `User.Id` of the firm owner, or `User.ParentFirmId` for sub-accounts). Controllers always pass `FirmId` to service methods.

**Invoice auto-numbering**: `INV-{YEAR}-{SEQ:0000}` — format defined in `InvoiceService.CreateAsync`.

**Stripe flow**: `POST /api/payments/stripe/create-intent` → returns `clientSecret` → client confirms → Stripe webhook at `POST /api/payments/stripe/webhook` → `StripeService.HandleWebhookAsync` reconciles the payment.

## Stack

- ASP.NET Core 8 MVC + Razor Views
- Entity Framework Core 8 + SQLite
- JWT Bearer authentication
- Alpine.js + Bootstrap 5 (CDN) — for client-side reactivity in Razor views
- BCrypt for password hashing
- Stripe.net for payments

## Secrets

JWT key/issuer are in `appsettings.json` / `appsettings.Development.json`. Default dev key is in `Program.cs` if not configured. Never commit production secrets.
# QosmicAccounts — Complete Plan

## Overview

A full-featured web application for an accounting firm to manage employees, clients, invoices, payments, and reporting. Built as ASP.NET Core MVC (Razor views + REST API) so it can power a future mobile app.

**Stack**: ASP.NET Core 8 MVC + SQLite + Stripe + JWT Auth

---

## Architecture

```
QosmicAccounts/
├── Controllers/
│   ├── AuthController.cs             # API: login/register/me
│   ├── DashboardController.cs        # API: stats + revenue
│   ├── CustomersController.cs         # API: CRUD + filters (firm-scoped)
│   ├── InvoicesController.cs         # API: CRUD + status workflow
│   ├── PaymentsController.cs         # API: CRUD + Stripe webhook
│   ├── ReportsController.cs          # API: aging, revenue, outstanding
│   ├── EmployeesController.cs        # API: CRUD (Admin only)
│   ├── Mvc/                          # MVC page controllers
│   │   ├── DashboardMvcController.cs
│   │   ├── CustomersMvcController.cs
│   │   ├── InvoicesMvcController.cs
│   │   ├── PaymentsMvcController.cs
│   │   ├── ReportsMvcController.cs
│   │   ├── EmployeesMvcController.cs
│   │   └── SettingsMvcController.cs
│   └── HomeController.cs
├── Models/Entities/
│   ├── User.cs          # App users (firm staff: Admin, Accountant, Staff)
│   ├── Customer.cs      # Firm's clients (assigned to agents)
│   ├── Invoice.cs       # Invoices linked to customers
│   ├── Payment.cs       # Payments (manual + Stripe)
│   └── Employee.cs      # Company employees with hierarchy
├── Data/
│   ├── AppDbContext.cs
│   └── Migrations/
├── Services/
│   ├── AuthService.cs
│   ├── CustomerService.cs
│   ├── InvoiceService.cs
│   ├── PaymentService.cs
│   ├── ReportService.cs
│   ├── StripeService.cs
│   └── EmployeeService.cs
├── Views/
│   ├── Shared/_Layout.cshtml
│   ├── Home/Login.cshtml
│   ├── Dashboard/Index.cshtml
│   ├── Customers/{Index,Detail,Create,Edit}.cshtml
│   ├── Invoices/{Index,Detail,Create}.cshtml
│   ├── Payments/{Index,Create}.cshtml
│   ├── Reports/{Index,Aging,Revenue,Outstanding}.cshtml
│   ├── Employees/{Index,Detail,Create,Edit}.cshtml
│   └── Settings/Index.cshtml
└── Program.cs
```

---

## User Hierarchy & Roles

### App User Roles (System)
| Role | Description |
|---|---|
| **Admin** | Full access — users, employees, clients, invoices, payments, reports |
| **CEO/GM** | Full view + limited management — all employees, clients, invoices, payments |
| **Secretary** | View all, create/edit limited — support functions only |
| **HR** | Manage employees, view all clients and invoices |
| **Staff** | View own data only (limited use in this firm) |

### Employee Positions (Company Org Chart)
```
CEO / General Manager
    ├── Secretary
    ├── HR
    └── Employees / Agents
            └── (each agent handles ~80 clients)
```

### Permission Matrix

| Action | Admin | CEO/GM | Secretary | HR | Agent |
|---|---|---|---|---|---|
| Dashboard stats | ✅ | ✅ | ✅ | ✅ | ✅ own |
| All clients | ✅ | ✅ | ✅ | ✅ | ❌ |
| Own assigned clients | ✅ | ✅ | ✅ | ✅ | ✅ |
| All invoices | ✅ | ✅ | ✅ | ✅ | ❌ |
| Own client invoices | ✅ | ✅ | ✅ | ✅ | ✅ |
| All payments | ✅ | ✅ | ✅ | ✅ | ❌ |
| Own client payments | ✅ | ✅ | ✅ | ✅ | ✅ |
| All reports | ✅ | ✅ | ✅ | ✅ | ❌ |
| Manage employees | ✅ | ✅ (view) | ❌ | ✅ | ❌ |
| Create employees | ✅ | ❌ | ❌ | ✅ | ❌ |
| Edit employees | ✅ | ❌ | ❌ | ✅ (HR role) | ❌ |

---

## Database Schema

### Users (App Staff)
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| Email | string | Unique |
| PasswordHash | string | BCrypt |
| Name | string | |
| Role | string | Admin / CEO-GM / Secretary / HR / Staff |
| ParentFirmId | Guid? | For sub-accounts (future multi-firm) |
| CreatedAt | DateTime | |

### Employees (Company Staff)
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| Name | string | |
| Email | string | Unique |
| Phone | string? | |
| Position | string | CEO/GM, Secretary, HR, Employee |
| Department | string | Operations, Sales, Finance, etc. |
| ReportsToId | Guid? | Self-ref FK → Employee |
| Address | string? | |
| HireDate | DateTime | |
| IsActive | bool | Soft delete |
| CreatedAt | DateTime | |

### Customers (Client Accounts)
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| FirmId | Guid | FK → Users |
| Name | string | |
| Email | string | |
| Phone | string? | |
| Address | string? | |
| AgentId | Guid? | FK → Employee (assigned agent) |
| IsArchived | bool | |
| CreatedAt | DateTime | |

### Invoices
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| InvoiceNumber | string | Unique per firm (INV-2026-0001) |
| FirmId | Guid | FK → Users |
| CustomerId | Guid | FK → Customers |
| Description | string | |
| Amount | decimal | |
| Status | string | Draft / Sent / Paid / Overdue / Cancelled |
| DueDate | DateTime | |
| CreatedAt | DateTime | |
| UpdatedAt | DateTime | |
| SentAt | DateTime? | |
| PaidAt | DateTime? | |

### Payments
| Field | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| FirmId | Guid | FK → Users |
| InvoiceId | Guid? | FK → Invoices (nullable) |
| CustomerId | Guid | FK → Customers |
| Amount | decimal | |
| PaymentMethod | string | Cash / Check / Card / BankTransfer / Stripe |
| Reference | string? | Check #, transaction ref |
| StripePaymentIntentId | string? | |
| Notes | string? | |
| RecordedByUserId | Guid | FK → Users |
| CreatedAt | DateTime | |

---

## API Endpoints

### Auth
- `POST /api/auth/login` → `{ token, user }`
- `POST /api/auth/register` → Admin only
- `GET /api/auth/me` → Current user info

### Dashboard
- `GET /api/dashboard/stats` → Revenue stats + recent payments

### Customers
- `GET /api/customers?page=&search=&status=&agentId=` → Paginated list (firm-scoped or agent-scoped)
- `GET /api/customers/{id}` → Detail with invoices/payments
- `POST /api/customers` → Create (auto-assign agent)
- `PUT /api/customers/{id}` → Update
- `DELETE /api/customers/{id}` → Archive

### Invoices
- `GET /api/invoices?page=&status=&customerId=&from=&to=` → Paginated/filtered
- `GET /api/invoices/{id}` → Detail with payments
- `POST /api/invoices` → Create
- `PUT /api/invoices/{id}` → Update
- `PATCH /api/invoices/{id}/status` → Update status
- `DELETE /api/invoices/{id}` → Delete (if not paid)

### Payments
- `GET /api/payments?page=&customerId=&from=&to=&method=` → Paginated/filtered
- `POST /api/payments` → Record manual payment
- `POST /api/payments/stripe/create-intent` → Create Stripe PaymentIntent
- `POST /api/payments/stripe/webhook` → Stripe webhook
- `DELETE /api/payments/{id}` → Delete (Admin only)

### Reports
- `GET /api/reports/aging` → Aging report (Current, 1-30, 31-60, 61-90, 90+)
- `GET /api/reports/revenue?year=` → Revenue by month
- `GET /api/reports/outstanding` → All unpaid invoices

### Employees (Admin + HR)
- `GET /api/employees?page=&search=&department=&position=` → Paginated list
- `GET /api/employees/{id}` → Detail with direct reports
- `GET /api/employees/departments` → Distinct departments
- `POST /api/employees` → Create
- `PUT /api/employees/{id}` → Update
- `DELETE /api/employees/{id}` → Soft delete (deactivate)

---

## Employee–Client Assignment

- Each **Customer** has an `AgentId` field linking to an **Employee**
- Each agent handles approximately **80 clients**
- Customer list is **filtered by AgentId** for agents (they see only their own)
- Dashboard shows agent-specific stats (their revenue, their outstanding clients)
- Agents can see their assigned clients' invoices and payment history
- Only Admin/HR can reassign clients to different agents

---

## Implementation Phases

### Phase 1 — Foundation ✅
1. Scaffold ASP.NET Core MVC project
2. Add packages: EF Core SQLite, JWT, Stripe, BCrypt
3. Define entities + DbContext
4. JWT auth middleware + login/register
5. Base layout + navigation with role-based visibility

### Phase 2 — Customer & Invoice ✅
6. Customers CRUD with pagination + search
7. Invoices CRUD + status workflow + auto-numbering
8. Auto-overdue detection

### Phase 3 — Payments & Stripe ✅
9. Payments record + list with filters
10. Stripe Checkout/Payment integration
11. Webhook auto-reconcile

### Phase 4 — Dashboard & Reports ✅
12. Dashboard with stats + revenue chart
13. Aging report, Revenue report, Outstanding report

### Phase 5 — Employee Directory (Admin + HR) ✅
15. Employee CRUD (Admin only)
16. Employee detail with org chart (reports-to)
17. Soft delete (deactivate)

### Phase 6 — Agent-Client Assignment ✅
18. Add `AgentId` to Customer entity
19. Update Customer CRUD to assign agent
20. Filter customers by AgentId for non-admin users
21. Update dashboard to show agent-scoped stats
22. Employee detail shows assigned clients
23. Employee list shows client count per agent

### Phase 7 — Permission Refinement ✅
24. Refine authorization — CEO/GM, Secretary, HR roles — **data-driven permission system**
25. Navigation visibility based on role — **Alpine.js `x-if="can('perm.key')"`**
26. Settings page for user management — **full role + user CRUD UI**

**Permission System (Phase 7):**
- `Permission` entity: stores all permission keys (e.g. `customers.view`, `invoices.create`)
- `Role` entity: named roles (Admin, CEO-GM, Secretary, HR, Employee) with many-to-many to Permissions
- `RolePermission` join table
- `User.RoleId` FK → Role (replaces old string Role property)
- `PermissionHandler`: checks `perm` claim in JWT; Admin bypasses all
- Settings page: CRUD roles + assign permissions, CRUD users + assign roles
- Navigation: `x-if="can('perm.key')"` shows/hides nav items based on user's permissions

---

## Technical Decisions

- **Auth**: JWT Bearer tokens (httpOnly cookie for web, `Authorization: Bearer` header for mobile)
- **Search**: Server-side filter with pagination
- **Invoice numbers**: Auto-generated `INV-{YEAR}-{SEQ:0000}` per firm
- **Stripe**: PaymentIntent flow — server creates intent, client confirms, webhook updates
- **Database**: SQLite via EF Core 8 — portable, no install, handles 700+ clients easily
- **UI**: Razor views + Alpine.js + Bootstrap 5 + Bootstrap Icons (CDN)
- **Org chart**: Self-referential `ReportsToId` on Employee

---

## Open Questions

1. Can CEO/GM or HR create/edit employees, or only Admin?
2. Should agents be able to see ALL their clients' financial data (invoices, payments)?
3. Should Secretary have any create/edit permissions, or view-only?
4. Is there a need for client transfer between agents?
5. Should there be an onboarding/welcome flow for new employees?
6. Will there be document uploads (contracts, IDs) per client or employee?
7. Should agents have their own dashboard view showing their 80 clients' status?
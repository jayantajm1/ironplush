# IronPulse (`ironplush`)

Full-stack gym management platform and mobile-first member portal built with **ASP.NET Core 8 + Dapper + PostgreSQL** and **Angular 19 + Tailwind CSS**.

---

## Key Features

- **Staff / Admin Control Panel** (`/staff/*`)
  - **Dashboard**: Real-time KPIs (active/expiring/expired members, check-ins, attendance rate, monthly revenue), 7-day attendance trend, renewal alert previews, and quick actions.
  - **Attendance & Quick Kiosk**: Daily member check-in/check-out, streak tracking, and QR/code Kiosk modal (`GYM-1002` or phone).
  - **Members & Subscriptions**: Full member CRUD (`GET`, `POST`, `PUT`, `DELETE`), plan renewals, payment & WhatsApp history, and direct WhatsApp messaging.
  - **Automation & Alerts**: Daily motivational greetings, expiry renewal alerts, scheduled announcements/broadcasts, WhatsApp delivery logs, and member support query replies.
  - **Community Board Moderation**: Publish official coach posts and moderate community board messages (`/api/admin/community`).
  - **Settings, Plans & API Health**: Configure gym settings, manage membership plans, and inspect live backend/database health (`/api/health`).
- **Member Portal** (`/member/*`)
  - **Home & Progress**: Self check-in/check-out, streak badge, weekly workout goals, and weight/hydration progress logging.
  - **Attendance History**: Visit statistics and recent session durations.
  - **Workout & Meal Plans**: Daily exercise checklist, meal log, and macro totals.
  - **Community Board**: Share motivation/PR updates and cheer fellow members' posts.
  - **Support & Security**: Submit queries to coaches/admin and update login PIN.
- **Authentication & OAuth2**
  - JWT Bearer authentication for Staff (`email` + `password`) and Members (`memberCode`/`phone` + `PIN`).
  - Google & GitHub OAuth2 flows with a built-in OAuth2 sandbox mode when provider credentials are not configured.

---

## Repository Structure

```text
ironplush/
├── IronPulse/
│   ├── README.md                  # IronPulse workspace quick start
│   ├── backend/                   # ASP.NET Core 8 Web API & xUnit integration tests
│   │   ├── README.md
│   │   ├── IronPulse.sln
│   │   ├── IronPulse.Api/
│   │   └── IronPulse.Api.Tests/
│   ├── frontend/                  # Angular 19 standalone SPA (outputs prod build to backend wwwroot)
│   │   ├── README.md
│   │   ├── angular.json
│   │   └── src/
│   ├── db/                        # PostgreSQL DDL & full seeded dump
│   │   ├── README.md
│   │   ├── schema.sql
│   │   └── ironpulse_suite.sql
│   └── Savefiles/
│       └── swagger.json           # Exported OpenAPI 3.0 specification
└── README.md
```

Detailed component guides:
- [IronPulse Workspace Guide](./IronPulse/README.md)
- [Backend README](./IronPulse/backend/README.md)
- [Frontend README](./IronPulse/frontend/README.md)
- [Database README](./IronPulse/db/README.md)

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Frontend** | Angular 19 (standalone components, signals, lazy-loaded routes), Tailwind CSS v4, `lucide-angular`, Karma/Jasmine |
| **Backend** | ASP.NET Core 8 (`net8.0`), Dapper, `Npgsql`, `BCrypt.Net-Next`, JWT Bearer Auth, `Swashbuckle.AspNetCore` (Swagger), BackgroundService scheduler |
| **Database** | PostgreSQL (`ironpulse_suite`) |
| **Backend Tests** | xUnit, `Microsoft.AspNetCore.Mvc.Testing` |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) (LTS) & npm
- [PostgreSQL](https://www.postgresql.org/) running locally on `127.0.0.1:5432` (default database `ironpulse_suite`, user `postgres`, password `postgres`)

---

## Getting Started

### 1. Start the Backend API

```powershell
cd IronPulse\backend\IronPulse.Api
dotnet run
```

- **API Base URL**: `http://localhost:5000` (also listens on `http://localhost:4000`, and `https://localhost:7015` under the `https` launch profile)
- **Swagger UI**: `http://localhost:5000/swagger/index.html`
- **Database Initialization & Seeding**: On startup, [`DapperContext.EnsureSchemaAsync`](./IronPulse/backend/IronPulse.Api/Data/DapperContext.cs) creates all tables/indexes idempotently and [`DbSeeder.SeedAsync`](./IronPulse/backend/IronPulse.Api/Data/DbSeeder.cs) seeds default settings, plans, motivation templates, and demo records (unless `SkipAutoSeed` is `true`).

### 2. Start the Frontend Dev Server

```powershell
cd IronPulse\frontend
npm install
npm start
```

- **Dev Server**: `http://localhost:4200/`
- **Environment Configuration**: Configured in [`src/environments/environment.ts`](./IronPulse/frontend/src/environments/environment.ts) and [`src/environments/environment.development.ts`](./IronPulse/frontend/src/environments/environment.development.ts) (`serverUrl = 'http://localhost:5000'`, `apiBaseUrl = 'http://localhost:5000/api'`).

### 3. Build Frontend into Backend `wwwroot` (Single-Origin Hosting)

```powershell
cd IronPulse\frontend
npm run build
```

Production builds output directly to `IronPulse/backend/IronPulse.Api/wwwroot`, which the ASP.NET Core backend serves automatically with SPA fallback routing (`MapFallbackToFile("index.html")`).

---

## Seeded Demo Credentials

Automatically seeded by [`DbSeeder.cs`](./IronPulse/backend/IronPulse.Api/Data/DbSeeder.cs):

- **Staff / Admin**: `admin@ironpulse.fit` / `admin123`
- **Members**: `GYM-1001` through `GYM-1007` (e.g., `GYM-1002`), PIN: `1234`

---

## Running Tests

### Backend (xUnit)

```powershell
cd IronPulse\backend
dotnet test
```

### Frontend (Karma + Jasmine)

```powershell
cd IronPulse\frontend
npx ng test --watch=false --browsers=ChromeHeadless
```

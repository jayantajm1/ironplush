# IronPulse — Gym Management & Member Portal

IronPulse is a full-stack gym management platform with a Staff/Admin control panel, Member Portal, Quick Check-In Kiosk, and WhatsApp automation.

## Repository Structure

- [`backend/`](./backend/README.md): ASP.NET Core 8 Web API (`IronPulse.Api`) using Dapper, Npgsql (PostgreSQL), JWT authentication, Swagger, and xUnit integration tests (`IronPulse.Api.Tests`).
- [`frontend/`](./frontend/README.md): Angular 19 standalone SPA (`ironpulse-web`) with Tailwind CSS, lazy-loaded routes, role guards, and controller-specific API services.
- [`db/`](./db/README.md): PostgreSQL database (`ironpulse_suite`) schema (`schema.sql`) and full seed dump (`ironpulse_suite.sql`).

## Quick Start

1. **Database**: Ensure PostgreSQL is running on `127.0.0.1:5432` (default credentials `postgres` / `postgres`, database `ironpulse_suite`). See [db/README.md](./db/README.md).
2. **Backend**:
   ```powershell
   cd backend\IronPulse.Api
   dotnet run
   ```
   - API base URL: `http://localhost:5000`
   - Swagger UI: `http://localhost:5000/swagger/index.html`
   - Schema initialization and demo data seeding run automatically on startup via `DapperContext` and `DbSeeder`.
3. **Frontend**:
   ```powershell
   cd frontend
   npm install
   npm start
   ```
   - Dev server: `http://localhost:4200/`
   - Production builds (`npm run build`) output directly to `backend/IronPulse.Api/wwwroot` so the backend can serve the SPA from `http://localhost:5000/`.

## Seeded Demo Accounts

Seeded by [`backend/IronPulse.Api/Data/DbSeeder.cs`](./backend/IronPulse.Api/Data/DbSeeder.cs):
- **Staff / Admin**: `admin@ironpulse.fit` / `admin123`
- **Members**: `GYM-1001` through `GYM-1007` (e.g. `GYM-1002`), PIN: `1234`

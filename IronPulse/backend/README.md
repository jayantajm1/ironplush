# IronPulse Backend (`IronPulse.Api`)

ASP.NET Core 8 (`net8.0`) Web API powered by Dapper and PostgreSQL (`Npgsql`), with JWT Bearer authentication, BCrypt password/PIN hashing, Swagger/OpenAPI, and a background automation scheduler.

## Project Structure

- `IronPulse.Api/Program.cs`: Application startup, DI registration, JWT auth, CORS, Swagger, SPA static/fallback hosting (`wwwroot`), and automatic schema/data seeding.
- `IronPulse.Api/Controllers/`:
  - `AdminController.cs`: Staff/admin endpoints (`/api/dashboard`, `/api/plans`, `/api/members`, `/api/attendance`, `/api/motivation`, `/api/automation/*`, `/api/announcements`, `/api/whatsapp/*`, `/api/settings`, `/api/admin/queries`, `/api/admin/community`).
  - `AuthController.cs`: Staff & member login, registration, OAuth2 (`google`/`github` + sandbox), and `/api/auth/me`.
  - `MemberPortalController.cs`: Member portal endpoints (`/api/member/*`).
  - `PublicController.cs`: Public endpoints (`/api/health`, `/api/public/plans`, `/api/kiosk/check-in`).
- `IronPulse.Api/Data/`:
  - `DapperContext.cs`: Npgsql connection factory and idempotent schema creation (`EnsureSchemaAsync`).
  - `DbSeeder.cs`: Database seeder (`DbSeeder.SeedAsync`) that populates default settings, admin user, plans, motivation templates, demo members, attendance, payments, announcements, WhatsApp logs, workout/meal plan items, community posts, and sample member queries.
- `IronPulse.Api/Services/`: Business logic (`AuthService`, `MemberService`, `AttendanceService`, `AutomationService`, `AutomationBackgroundService`, `MemberPortalService`, `SettingsService`, `WhatsAppService`).
- `IronPulse.Api.Tests/`: xUnit + `Microsoft.AspNetCore.Mvc.Testing` integration test suite.

## Configuration

Settings are read from `IronPulse.Api/appsettings.json` (and environment variables):
- `ConnectionStrings:DefaultConnection` or `DATABASE_URL` env var (defaults to `Host=127.0.0.1;Port=5432;Database=ironpulse_suite;Username=postgres;Password=postgres`)
- `Jwt:Secret` or `JWT_SECRET` env var
- `SkipAutoSeed` (`bool`, default `false`): Set `true` to skip `DbSeeder.SeedAsync` on startup
- `DisableBackgroundScheduler` (`bool`, default `false`): Set `true` to disable `AutomationBackgroundService`

## Running the API

```powershell
cd backend\IronPulse.Api
dotnet run
```

Default URLs from `Properties/launchSettings.json`:
- HTTP (`http` profile): `http://localhost:5000` (and `http://localhost:4000`)
- HTTPS (`https` profile): `https://localhost:7015` (and `http://localhost:5000`, `http://localhost:4000`)
- Swagger UI (Development): `http://localhost:5000/swagger/index.html`

## Running Backend Tests

```powershell
cd backend
dotnet test
```

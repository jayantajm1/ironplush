# IronPulse Frontend (`ironpulse-web`)

Angular 19 standalone web application styled with Tailwind CSS v4 and `lucide-angular`.

## Configuration & Environments

Environment files live in `src/environments/`:
- `src/environments/environment.ts` (production build default)
- `src/environments/environment.development.ts` (development build, swapped via `fileReplacements` in `angular.json`)

Configured keys:
- `production`: `boolean`
- `serverUrl`: Backend origin (default `http://localhost:5000`)
- `apiBaseUrl`: `${serverUrl}/api`
- `tokenStorageKey`: `localStorage` JWT key (`ironpulse_token`)

`proxy.conf.json` also proxies `/api` to `http://127.0.0.1:5000` when using relative `/api` paths under `ng serve`.

## Routing & Architecture

- `src/app/app.route.ts`: Lazy-loaded standalone routes for `/login`, `/staff/*` (`dashboard`, `attendance`, `members`, `automation`, `community`, `settings`), and `/member/*` (`home`, `attendance`, `plans`, `community`, `support`), protected by `guestGuard` and `roleGuard` (`src/app/guards/auth.guard.ts`).
- `src/app/services/`:
  - `api-client.ts`: Base URL helper (`buildApiUrl`), token storage helpers, and JWT/error `authInterceptor`.
  - `admin-api.service.ts` (`AdminApiService`): Mirrors `AdminController`.
  - `auth-api.service.ts` (`AuthApiService`): Mirrors `AuthController`.
  - `member-portal-api.service.ts` (`MemberPortalApiService`): Mirrors `MemberPortalController`.
  - `public-api.service.ts` (`PublicApiService`): Mirrors `PublicController` (including `/api/health`, `/api/public/plans`, `/api/kiosk/check-in`).
  - `api.service.ts` (`ApiService`): Backward-compatible facade delegating to the 4 controller services.
  - `auth.service.ts` & `toast.service.ts`: Global auth session and toast notification state.
- `src/app/components/`: Shared UI components (`kiosk-modal`, `status-badge`, `system-health-card`).
- `src/app/pages/`: Login, staff pages (`staff/`), and member portal pages (`member/`).

## Commands

```powershell
cd frontend
npm install
npm start       # ng serve at http://localhost:4200/
```

Build (outputs directly to `../backend/IronPulse.Api/wwwroot`):
```powershell
npm run build   # production build
npx ng build --configuration development
```

Unit tests (Karma + Jasmine):
```powershell
npx ng test --watch=false --browsers=ChromeHeadless
```

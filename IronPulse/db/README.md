# IronPulse PostgreSQL Database

Database name: `ironpulse_suite`

## Files
- `schema.sql`: Schema-only DDL (`CREATE TABLE`, sequences, constraints, indexes).
- `ironpulse_suite.sql`: Full database export (schema + seeded demo records).

## Automatic Initialization & Seeding

You do not need to run SQL files manually when starting the backend locally:
- **Schema**: [`DapperContext.EnsureSchemaAsync()`](../backend/IronPulse.Api/Data/DapperContext.cs) creates all tables and indexes idempotently on startup (`CREATE TABLE IF NOT EXISTS ...`).
- **Seeder**: [`DbSeeder.SeedAsync()`](../backend/IronPulse.Api/Data/DbSeeder.cs) runs automatically from [`Program.cs`](../backend/IronPulse.Api/Program.cs) (unless `SkipAutoSeed=true`) and seeds:
  - Default `settings`
  - Admin user (`admin@ironpulse.fit` / `admin123`)
  - 4 membership `plans`
  - 5 `motivation_templates`
  - Demo data (when `seedDemoData: true`): 7 `members` (`GYM-1001`–`GYM-1007`, PIN `1234`), `payments`, `attendance`, `announcements`, `whatsapp_logs`, `workout_plan_items`, `meal_plan_items`, `community_messages`, and `member_queries`.

## Tables

`users`, `plans`, `members`, `payments`, `attendance`, `motivation_templates`, `announcements`, `whatsapp_logs`, `settings`, `workout_plan_items`, `workout_completions`, `meal_plan_items`, `meal_completions`, `community_messages`, `community_likes`, `member_queries`, `member_progress_logs`.

## Manual Restore Instructions

```powershell
psql -h 127.0.0.1 -p 5432 -U postgres -c "CREATE DATABASE ironpulse_suite;"
psql -h 127.0.0.1 -p 5432 -U postgres -d ironpulse_suite -f ironpulse_suite.sql
```

For schema-only setup (letting `DbSeeder` populate seed records on first backend run):
```powershell
psql -h 127.0.0.1 -p 5432 -U postgres -c "CREATE DATABASE ironpulse_suite;"
psql -h 127.0.0.1 -p 5432 -U postgres -d ironpulse_suite -f schema.sql
```

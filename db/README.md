# IronPulse PostgreSQL Database

Database name: `ironpulse_suite`

## Files
- `schema.sql`: Schema-only DDL (`CREATE TABLE`, sequences, constraints, indexes).
- `ironpulse_suite.sql`: Full database export (schema + seeded demo records).

## Restore Instructions
```powershell
psql -h 127.0.0.1 -p 5432 -U postgres -c "CREATE DATABASE ironpulse_suite;"
psql -h 127.0.0.1 -p 5432 -U postgres -d ironpulse_suite -f ironpulse_suite.sql
```

> Note: The ASP.NET Core backend ([DapperContext.cs](../backend/IronPulse.Api/Data/DapperContext.cs) and [DbSeeder.cs](../backend/IronPulse.Api/Data/DbSeeder.cs)) also runs idempotent schema initialization and demo seeding automatically on startup.

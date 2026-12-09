using System.Data;
using Dapper;
using Npgsql;

namespace IronPulse.Api.Data;

public interface IDapperContext
{
    IDbConnection CreateConnection();
    Task EnsureSchemaAsync();
}

public class DapperContext : IDapperContext
{
    private readonly string _connectionString;

    static DapperContext()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    public DapperContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    public IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    public async Task EnsureSchemaAsync()
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync("""
            CREATE TABLE IF NOT EXISTS users (
              id SERIAL PRIMARY KEY,
              name TEXT NOT NULL,
              email TEXT NOT NULL UNIQUE,
              password_hash TEXT NOT NULL,
              role TEXT NOT NULL DEFAULT 'admin',
              oauth_provider TEXT NOT NULL DEFAULT '',
              oauth_subject TEXT NOT NULL DEFAULT '',
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS plans (
              id SERIAL PRIMARY KEY,
              name TEXT NOT NULL UNIQUE,
              duration_days INTEGER NOT NULL,
              price DOUBLE PRECISION NOT NULL,
              description TEXT NOT NULL DEFAULT '',
              is_active INTEGER NOT NULL DEFAULT 1,
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS members (
              id SERIAL PRIMARY KEY,
              member_code TEXT NOT NULL UNIQUE,
              full_name TEXT NOT NULL,
              phone TEXT NOT NULL,
              email TEXT NOT NULL DEFAULT '',
              gender TEXT NOT NULL DEFAULT 'other',
              goal TEXT NOT NULL DEFAULT 'General Fitness',
              plan_id INTEGER REFERENCES plans(id) ON DELETE SET NULL,
              subscription_start TEXT NOT NULL,
              subscription_end TEXT NOT NULL,
              status TEXT NOT NULL DEFAULT 'active',
              whatsapp_opt_in INTEGER NOT NULL DEFAULT 1,
              notes TEXT NOT NULL DEFAULT '',
              pin_hash TEXT NOT NULL DEFAULT '',
              weekly_workout_target INTEGER NOT NULL DEFAULT 5,
              weekly_goal_note TEXT NOT NULL DEFAULT 'Train consistently 5 days this week',
              current_weight_kg DOUBLE PRECISION DEFAULT NULL,
              target_weight_kg DOUBLE PRECISION DEFAULT NULL,
              oauth_provider TEXT NOT NULL DEFAULT '',
              oauth_subject TEXT NOT NULL DEFAULT '',
              created_at TEXT NOT NULL DEFAULT '',
              updated_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS payments (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              plan_id INTEGER REFERENCES plans(id) ON DELETE SET NULL,
              amount DOUBLE PRECISION NOT NULL,
              payment_method TEXT NOT NULL DEFAULT 'upi',
              period_start TEXT NOT NULL,
              period_end TEXT NOT NULL,
              paid_at TEXT NOT NULL DEFAULT '',
              notes TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS attendance (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              attendance_date TEXT NOT NULL,
              check_in_time TEXT NOT NULL,
              check_out_time TEXT DEFAULT NULL,
              source TEXT NOT NULL DEFAULT 'mobile',
              greeting_shown TEXT NOT NULL DEFAULT '',
              created_at TEXT NOT NULL DEFAULT '',
              UNIQUE(member_id, attendance_date)
            );

            CREATE TABLE IF NOT EXISTS motivation_templates (
              id SERIAL PRIMARY KEY,
              title TEXT NOT NULL,
              category TEXT NOT NULL DEFAULT 'morning',
              message_template TEXT NOT NULL,
              is_active INTEGER NOT NULL DEFAULT 1,
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS announcements (
              id SERIAL PRIMARY KEY,
              title TEXT NOT NULL,
              message TEXT NOT NULL,
              audience TEXT NOT NULL DEFAULT 'all',
              channel TEXT NOT NULL DEFAULT 'whatsapp',
              status TEXT NOT NULL DEFAULT 'draft',
              scheduled_at TEXT DEFAULT NULL,
              sent_at TEXT DEFAULT NULL,
              total_recipients INTEGER NOT NULL DEFAULT 0,
              sent_count INTEGER NOT NULL DEFAULT 0,
              failed_count INTEGER NOT NULL DEFAULT 0,
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS whatsapp_logs (
              id SERIAL PRIMARY KEY,
              member_id INTEGER REFERENCES members(id) ON DELETE SET NULL,
              recipient_name TEXT NOT NULL,
              recipient_phone TEXT NOT NULL,
              message_type TEXT NOT NULL,
              message_body TEXT NOT NULL,
              provider TEXT NOT NULL DEFAULT 'simulator',
              status TEXT NOT NULL DEFAULT 'sent',
              external_message_id TEXT NOT NULL DEFAULT '',
              error_message TEXT NOT NULL DEFAULT '',
              dedupe_key TEXT UNIQUE DEFAULT NULL,
              announcement_id INTEGER REFERENCES announcements(id) ON DELETE SET NULL,
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS settings (
              key TEXT PRIMARY KEY,
              value TEXT NOT NULL,
              updated_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS workout_plan_items (
              id SERIAL PRIMARY KEY,
              member_id INTEGER REFERENCES members(id) ON DELETE CASCADE,
              day_label TEXT NOT NULL DEFAULT 'Daily',
              focus_title TEXT NOT NULL,
              exercise_name TEXT NOT NULL,
              sets_reps TEXT NOT NULL,
              rest_seconds INTEGER NOT NULL DEFAULT 60,
              notes TEXT NOT NULL DEFAULT '',
              sort_order INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS workout_completions (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              item_id INTEGER NOT NULL REFERENCES workout_plan_items(id) ON DELETE CASCADE,
              completed_date TEXT NOT NULL,
              created_at TEXT NOT NULL DEFAULT '',
              UNIQUE(member_id, item_id, completed_date)
            );

            CREATE TABLE IF NOT EXISTS meal_plan_items (
              id SERIAL PRIMARY KEY,
              member_id INTEGER REFERENCES members(id) ON DELETE CASCADE,
              meal_slot TEXT NOT NULL,
              title TEXT NOT NULL,
              items_description TEXT NOT NULL,
              calories INTEGER NOT NULL DEFAULT 0,
              protein_g INTEGER NOT NULL DEFAULT 0,
              carbs_g INTEGER NOT NULL DEFAULT 0,
              fats_g INTEGER NOT NULL DEFAULT 0,
              sort_order INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS meal_completions (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              item_id INTEGER NOT NULL REFERENCES meal_plan_items(id) ON DELETE CASCADE,
              completed_date TEXT NOT NULL,
              created_at TEXT NOT NULL DEFAULT '',
              UNIQUE(member_id, item_id, completed_date)
            );

            CREATE TABLE IF NOT EXISTS community_messages (
              id SERIAL PRIMARY KEY,
              member_id INTEGER REFERENCES members(id) ON DELETE SET NULL,
              author_name TEXT NOT NULL,
              author_role TEXT NOT NULL DEFAULT 'member',
              author_badge TEXT NOT NULL DEFAULT '',
              category TEXT NOT NULL DEFAULT 'general',
              message TEXT NOT NULL,
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS community_likes (
              message_id INTEGER NOT NULL REFERENCES community_messages(id) ON DELETE CASCADE,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              PRIMARY KEY (message_id, member_id)
            );

            CREATE TABLE IF NOT EXISTS member_queries (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              subject TEXT NOT NULL,
              category TEXT NOT NULL DEFAULT 'training',
              message TEXT NOT NULL,
              status TEXT NOT NULL DEFAULT 'open',
              admin_reply TEXT NOT NULL DEFAULT '',
              replied_at TEXT DEFAULT NULL,
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS member_progress_logs (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              log_date TEXT NOT NULL,
              weight_kg DOUBLE PRECISION DEFAULT NULL,
              water_liters DOUBLE PRECISION DEFAULT NULL,
              notes TEXT NOT NULL DEFAULT '',
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS workout_logs (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              log_date TEXT NOT NULL,
              exercise_name TEXT NOT NULL,
              category TEXT NOT NULL DEFAULT 'strength',
              sets_reps TEXT NOT NULL DEFAULT '',
              weight_kg DOUBLE PRECISION DEFAULT NULL,
              duration_minutes INTEGER DEFAULT NULL,
              calories_burned INTEGER DEFAULT NULL,
              notes TEXT NOT NULL DEFAULT '',
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS diet_logs (
              id SERIAL PRIMARY KEY,
              member_id INTEGER NOT NULL REFERENCES members(id) ON DELETE CASCADE,
              log_date TEXT NOT NULL,
              meal_slot TEXT NOT NULL DEFAULT 'Snack',
              food_name TEXT NOT NULL,
              calories INTEGER NOT NULL DEFAULT 0,
              protein_g INTEGER NOT NULL DEFAULT 0,
              carbs_g INTEGER NOT NULL DEFAULT 0,
              fats_g INTEGER NOT NULL DEFAULT 0,
              notes TEXT NOT NULL DEFAULT '',
              created_at TEXT NOT NULL DEFAULT ''
            );

            CREATE INDEX IF NOT EXISTS idx_members_sub_end ON members(subscription_end);
            CREATE INDEX IF NOT EXISTS idx_attendance_date ON attendance(attendance_date);
            CREATE INDEX IF NOT EXISTS idx_whatsapp_logs_created ON whatsapp_logs(created_at DESC);
            CREATE INDEX IF NOT EXISTS idx_announcements_status_sched ON announcements(status, scheduled_at);
            CREATE INDEX IF NOT EXISTS idx_workout_completions_member_date ON workout_completions(member_id, completed_date DESC);
            CREATE INDEX IF NOT EXISTS idx_meal_completions_member_date ON meal_completions(member_id, completed_date DESC);
            CREATE INDEX IF NOT EXISTS idx_workout_logs_member_date ON workout_logs(member_id, log_date DESC);
            CREATE INDEX IF NOT EXISTS idx_diet_logs_member_date ON diet_logs(member_id, log_date DESC);
            """);
    }
}

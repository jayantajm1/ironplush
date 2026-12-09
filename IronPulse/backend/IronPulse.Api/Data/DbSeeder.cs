using Dapper;
using IronPulse.Api.Models;
using IronPulse.Api.Services;
using IronPulse.Api.Utils;

namespace IronPulse.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IDapperContext ctx, bool seedDemoData = true)
    {
        await ctx.EnsureSchemaAsync();

        using var conn = ctx.CreateConnection();
        var now = DateHelper.NowIsoLocal();

        foreach (var (key, value) in SettingsService.DefaultSettings)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO settings (key, value, updated_at)
                VALUES (@Key, @Value, @Now)
                ON CONFLICT (key) DO NOTHING
                """,
                new { Key = key, Value = value, Now = now });
        }

        var userCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM users");
        if (userCount == 0)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO users (name, email, password_hash, role, created_at)
                VALUES (@Name, @Email, @PasswordHash, 'admin', @Now)
                """,
                new
                {
                    Name = "Coach Vikram",
                    Email = "admin@ironpulse.fit",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                    Now = now
                });
        }

        var planCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM plans");
        if (planCount == 0)
        {
            var plans = new[]
            {
                new { Name = "Monthly Pro", Days = 30, Price = 1500.0, Desc = "Full gym floor + cardio + daily WhatsApp coaching" },
                new { Name = "Quarterly Transformation", Days = 90, Price = 4000.0, Desc = "3-month strength & conditioning + diet check-ins" },
                new { Name = "Half-Yearly Elite", Days = 180, Price = 7500.0, Desc = "6-month unlimited access + body composition scans" },
                new { Name = "Annual Champion", Days = 365, Price = 13500.0, Desc = "Full year VIP access + 4 guest passes" },
            };
            foreach (var p in plans)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO plans (name, duration_days, price, description, is_active, created_at)
                    VALUES (@Name, @Days, @Price, @Desc, 1, @Now)
                    """,
                    new { p.Name, p.Days, p.Price, p.Desc, Now = now });
            }
        }

        var tplCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM motivation_templates");
        if (tplCount == 0)
        {
            var templates = new[]
            {
                new { Title = "Morning Ignition", Cat = "morning", Body = "Good morning {{name}}! Welcome to a brand-new day at {{gymName}}. Every rep counts toward your {{goal}} goal. Streak: {{streak}} days!" },
                new { Title = "Consistency Beats Intensity", Cat = "consistency", Body = "Hey {{name}}, champions are built on the days they almost skipped. Keep your {{streak}}-day momentum alive at {{gymName}} today!" },
                new { Title = "Heavy Day Mindset", Cat = "strength", Body = "Rise and grind, {{name}}! Your only competition today is yesterday's version of you. See you on the floor at {{gymName}}!" },
                new { Title = "Smart Recovery", Cat = "recovery", Body = "Hi {{name}}! Hydrate well, hit your protein target, and stretch after your session. {{gymName}} is rooting for your {{goal}} journey!" },
                new { Title = "Streak Milestone Push", Cat = "milestone", Body = "Unstoppable energy, {{name}}! You're at a {{streak}}-day streak. Show up today and make yourself proud at {{gymName}}!" },
            };
            foreach (var t in templates)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO motivation_templates (title, category, message_template, is_active, created_at)
                    VALUES (@Title, @Cat, @Body, 1, @Now)
                    """,
                    new { t.Title, t.Cat, t.Body, Now = now });
            }
        }

        if (!seedDemoData) return;

        var memberCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM members");
        if (memberCount == 0)
        {
            var today = DateHelper.ToDateString();
            var plans = (await conn.QueryAsync<Plan>("SELECT id, duration_days, price FROM plans ORDER BY id")).ToList();
            var p1 = plans[0];
            var p2 = plans.ElementAtOrDefault(1) ?? p1;
            var p3 = plans.ElementAtOrDefault(2) ?? p1;
            var p4 = plans.ElementAtOrDefault(3) ?? p1;
            var defaultPinHash = BCrypt.Net.BCrypt.HashPassword("1234", 8);

            var demoMembers = new[]
            {
                new { Code = "GYM-1001", Name = "Aarav Sharma", Phone = "+919876543210", Email = "aarav@example.com", Gender = "male", Goal = "Muscle Gain", Plan = p2, Start = DateHelper.AddDays(today, -50), End = DateHelper.AddDays(today, 40), Notes = "Morning 6:30 AM batch" },
                new { Code = "GYM-1002", Name = "Priya Nair", Phone = "+919820112233", Email = "priya@example.com", Gender = "female", Goal = "Fat Loss & Stamina", Plan = p1, Start = DateHelper.AddDays(today, -26), End = DateHelper.AddDays(today, 4), Notes = "Prefers HIIT + strength circuit" },
                new { Code = "GYM-1003", Name = "Rohan Verma", Phone = "+919811445566", Email = "rohan@example.com", Gender = "male", Goal = "Strength & Powerlifting", Plan = p1, Start = DateHelper.AddDays(today, -28), End = DateHelper.AddDays(today, 2), Notes = "Evening 7 PM lifter" },
                new { Code = "GYM-1004", Name = "Sneha Patel", Phone = "+919765009988", Email = "sneha@example.com", Gender = "female", Goal = "Core & Mobility", Plan = p3, Start = DateHelper.AddDays(today, -180), End = today, Notes = "Asks for annual upgrade quote" },
                new { Code = "GYM-1005", Name = "Kabir Mehta", Phone = "+919900112244", Email = "kabir@example.com", Gender = "male", Goal = "Athletic Conditioning", Plan = p4, Start = DateHelper.AddDays(today, -120), End = DateHelper.AddDays(today, 245), Notes = "Annual VIP member" },
                new { Code = "GYM-1006", Name = "Ananya Iyer", Phone = "+919845667788", Email = "ananya@example.com", Gender = "female", Goal = "General Fitness", Plan = p1, Start = DateHelper.AddDays(today, -33), End = DateHelper.AddDays(today, -3), Notes = "Follow up for renewal" },
                new { Code = "GYM-1007", Name = "Devansh Kulkarni", Phone = "+919822334455", Email = "devansh@example.com", Gender = "male", Goal = "Lean Bulk", Plan = p2, Start = DateHelper.AddDays(today, -87), End = DateHelper.AddDays(today, 3), Notes = "Consistent 5x/week attendee" },
            };

            var memberIds = new List<int>();
            foreach (var m in demoMembers)
            {
                var id = await conn.ExecuteScalarAsync<int>(
                    """
                    INSERT INTO members (
                      member_code, full_name, phone, email, gender, goal, plan_id,
                      subscription_start, subscription_end, status, whatsapp_opt_in, notes, pin_hash, created_at, updated_at
                    ) VALUES (
                      @Code, @Name, @Phone, @Email, @Gender, @Goal, @PlanId,
                      @Start, @End, 'active', 1, @Notes, @PinHash, @Now, @Now
                    ) RETURNING id
                    """,
                    new { m.Code, m.Name, m.Phone, m.Email, m.Gender, m.Goal, PlanId = m.Plan.Id, m.Start, m.End, m.Notes, PinHash = defaultPinHash, Now = now });
                memberIds.Add(id);

                await conn.ExecuteAsync(
                    """
                    INSERT INTO payments (member_id, plan_id, amount, payment_method, period_start, period_end, paid_at, notes)
                    VALUES (@MemberId, @PlanId, @Amount, 'upi', @Start, @End, @PaidAt, 'Initial membership enrollment')
                    """,
                    new { MemberId = id, PlanId = m.Plan.Id, Amount = m.Plan.Price, m.Start, m.End, PaidAt = $"{m.Start}T10:00:00" });
            }

            foreach (var offset in new[] { -3, -2, -1, 0 })
            {
                var d = DateHelper.AddDays(today, offset);
                await conn.ExecuteAsync(
                    """
                    INSERT INTO attendance (member_id, attendance_date, check_in_time, source, greeting_shown, created_at)
                    VALUES (@MemberId, @Date, @CheckIn, 'mobile', 'Morning Ignition! Streak alive!', @Now)
                    ON CONFLICT DO NOTHING
                    """,
                    new { MemberId = memberIds[0], Date = d, CheckIn = $"{d}T06:35:00", Now = now });
            }
            foreach (var offset in new[] { -2, -1 })
            {
                var d = DateHelper.AddDays(today, offset);
                await conn.ExecuteAsync(
                    """
                    INSERT INTO attendance (member_id, attendance_date, check_in_time, source, greeting_shown, created_at)
                    VALUES (@MemberId, @Date, @CheckIn, 'kiosk', 'Consistency beats intensity!', @Now)
                    ON CONFLICT DO NOTHING
                    """,
                    new { MemberId = memberIds[1], Date = d, CheckIn = $"{d}T07:15:00", Now = now });
            }
            await conn.ExecuteAsync(
                """
                INSERT INTO attendance (member_id, attendance_date, check_in_time, source, greeting_shown, created_at)
                VALUES (@MemberId, @Date, @CheckIn, 'qr', 'Rise and grind, Kabir!', @Now)
                ON CONFLICT DO NOTHING
                """,
                new { MemberId = memberIds[4], Date = today, CheckIn = $"{today}T07:05:00", Now = now });

            await conn.ExecuteAsync(
                """
                INSERT INTO announcements (title, message, audience, channel, status, scheduled_at, sent_at, total_recipients, sent_count, failed_count, created_at)
                VALUES
                ('Sunday Mobility & Recovery Workshop', 'Team IronPulse! Join Coach Vikram this Sunday at 8:00 AM for a free 45-min Mobility & Injury Prevention session. Bring a towel & water!', 'active', 'whatsapp', 'sent', NULL, @Now, 6, 6, 0, @Now),
                ('New Year Transformation Challenge', 'Registrations open for our 8-Week Strength & Fat-Loss Challenge! Early-bird 15% off for renewing members this week.', 'all', 'whatsapp', 'scheduled', @Sched, NULL, 0, 0, 0, @Now)
                """,
                new { Now = now, Sched = $"{DateHelper.AddDays(today, 1)}T08:00" });

            await conn.ExecuteAsync(
                """
                INSERT INTO whatsapp_logs (member_id, recipient_name, recipient_phone, message_type, message_body, provider, status, external_message_id, created_at)
                VALUES (@MemberId, 'Aarav Sharma', '+919876543210', 'daily_greeting', 'Good morning Aarav Sharma! Welcome to a brand-new day at IronPulse Fitness. Every rep counts toward your Muscle Gain goal. Streak: 4 days!', 'simulator', 'delivered', 'sim_seed_001', @Now)
                """,
                new { MemberId = memberIds[0], Now = now });
        }

        var workoutCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM workout_plan_items");
        if (workoutCount == 0)
        {
            var items = new[]
            {
                new { Focus = "Full Body Strength & Core", Ex = "Dynamic Mobility & Warm-Up", Sets = "8 min", Rest = 30, Notes = "Arm circles, hip openers & brisk incline walk", Order = 1 },
                new { Focus = "Full Body Strength & Core", Ex = "Barbell / Dumbbell Goblet Squat", Sets = "4 × 10 reps", Rest = 90, Notes = "Controlled 3-second eccentric, drive through heels", Order = 2 },
                new { Focus = "Full Body Strength & Core", Ex = "Incline Dumbbell Chest Press", Sets = "4 × 10–12 reps", Rest = 75, Notes = "Keep shoulder blades retracted", Order = 3 },
                new { Focus = "Full Body Strength & Core", Ex = "Lat Pulldown / Assisted Pull-Ups", Sets = "3 × 12 reps", Rest = 60, Notes = "Full stretch at top, squeeze lats at bottom", Order = 4 },
                new { Focus = "Full Body Strength & Core", Ex = "Dumbbell Romanian Deadlift", Sets = "3 × 12 reps", Rest = 75, Notes = "Hinge at hips with neutral spine", Order = 5 },
                new { Focus = "Full Body Strength & Core", Ex = "Plank Hold & Hanging Knee Raises", Sets = "3 × 45 sec", Rest = 45, Notes = "Brace core tightly", Order = 6 },
            };
            foreach (var it in items)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO workout_plan_items (member_id, day_label, focus_title, exercise_name, sets_reps, rest_seconds, notes, sort_order)
                    VALUES (NULL, 'Daily', @Focus, @Ex, @Sets, @Rest, @Notes, @Order)
                    """,
                    it);
            }
        }

        var mealCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM meal_plan_items");
        if (mealCount == 0)
        {
            var meals = new[]
            {
                new { Slot = "Breakfast", Title = "High-Protein Morning Fuel", Desc = "Oats + 3 Egg Whites / 150g Paneer + 1 Banana + Black Coffee", Cal = 450, P = 32, C = 48, F = 12, Order = 1 },
                new { Slot = "Pre-Workout", Title = "Clean Energy Boost", Desc = "1 Apple or 2 Dates + 5 Almonds (30 min before gym)", Cal = 160, P = 3, C = 28, F = 4, Order = 2 },
                new { Slot = "Lunch", Title = "Balanced Muscle Builder", Desc = "150g Grilled Chicken / Tofu + 150g Brown Rice + Mixed Salad + Dal", Cal = 580, P = 42, C = 62, F = 14, Order = 3 },
                new { Slot = "Post-Workout", Title = "Fast Recovery Shake", Desc = "1 Scoop Whey Isolate (or Soya Isolate) in Water + 100g Papaya", Cal = 190, P = 26, C = 14, F = 2, Order = 4 },
                new { Slot = "Dinner", Title = "Light Lean Repair", Desc = "150g Paneer / Fish + Sautéed Broccoli, Zucchini & 1 Multigrain Roti", Cal = 420, P = 34, C = 30, F = 14, Order = 5 },
            };
            foreach (var ml in meals)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO meal_plan_items (member_id, meal_slot, title, items_description, calories, protein_g, carbs_g, fats_g, sort_order)
                    VALUES (NULL, @Slot, @Title, @Desc, @Cal, @P, @C, @F, @Order)
                    """,
                    ml);
            }
        }

        var commCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM community_messages");
        if (commCount == 0)
        {
            var firstMember = await conn.QueryFirstOrDefaultAsync<Member>("SELECT id, full_name FROM members ORDER BY id ASC LIMIT 1");
            await conn.ExecuteAsync(
                """
                INSERT INTO community_messages (member_id, author_name, author_role, author_badge, category, message, created_at)
                VALUES (NULL, 'Coach Vikram', 'admin', 'Head Coach', 'motivation', 'Welcome to the IronPulse Community Board! Share your workout wins, daily streaks, and encouragement with the crew.', @Now)
                """,
                new { Now = now });
            if (firstMember is not null)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO community_messages (member_id, author_name, author_role, author_badge, category, message, created_at)
                    VALUES (@Id, @Name, 'member', '4d Streak', 'pr', 'Hit a new personal best on squats today! Morning batch energy was unreal.', @Now)
                    """,
                    new { firstMember.Id, Name = firstMember.FullName, Now = now });
            }
        }

        var queryCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*)::int FROM member_queries");
        if (queryCount == 0)
        {
            var firstMemberId = await conn.QueryFirstOrDefaultAsync<int?>("SELECT id FROM members ORDER BY id ASC LIMIT 1");
            if (firstMemberId.HasValue)
            {
                await conn.ExecuteAsync(
                    """
                    INSERT INTO member_queries (member_id, subject, category, message, status, admin_reply, replied_at, created_at)
                    VALUES (@MemberId, 'Post-workout protein timing', 'diet', 'Coach, should I take my whey shake immediately after lifting or with dinner?', 'replied', 'Take your shake within 30-45 minutes post-workout with water, and keep dinner high in whole-food protein!', @Now, @Now)
                    """,
                    new { MemberId = firstMemberId.Value, Now = now });
            }
        }
    }
}

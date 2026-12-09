using IronPulse.Api.Data;
using IronPulse.Api.Models;

namespace IronPulse.Api.Repositories;

public class MemberRepository : CrudRepository<Member>, IMemberRepository
{
    public MemberRepository(IDapperContext context) : base(context) { }

    protected override string TableName => "members";

    public Task<List<Member>> ListWithPlanAsync()
        => QueryListAsync<Member>(
            """
            SELECT m.*, p.name AS plan_name, p.duration_days AS plan_duration_days, p.price AS plan_price
            FROM members m
            LEFT JOIN plans p ON p.id = m.plan_id
            ORDER BY m.id DESC
            """);

    public Task<Member?> GetWithPlanByIdAsync(int id)
        => QueryFirstOrDefaultAsync<Member>(
            """
            SELECT m.*, p.name AS plan_name, p.duration_days AS plan_duration_days, p.price AS plan_price
            FROM members m
            LEFT JOIN plans p ON p.id = m.plan_id
            WHERE m.id = @Id
            """,
            new { Id = id });

    public Task<Member?> FindByIdentifierAsync(string trimmed, string normalizedPhone)
        => QueryFirstOrDefaultAsync<Member>(
            """
            SELECT * FROM members
            WHERE UPPER(member_code) = UPPER(@Trimmed) OR phone = @Trimmed OR phone = @Normalized
            """,
            new { Trimmed = trimmed, Normalized = normalizedPhone });

    public Task<int?> FindIdByCodeOrPhoneAsync(string codeOrPhone)
        => QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM members WHERE UPPER(member_code) = UPPER(@Code) OR phone = @Code",
            new { Code = codeOrPhone });

    public Task<Member?> FindByOAuthOrEmailAsync(string provider, string subject, string email)
        => QueryFirstOrDefaultAsync<Member>(
            """
            SELECT * FROM members
            WHERE (oauth_provider = @Provider AND oauth_subject = @Subject)
               OR (email != '' AND LOWER(email) = @Email)
            LIMIT 1
            """,
            new { Provider = provider, Subject = subject, Email = email });

    public async Task<bool> ExistsByPhoneAsync(string phone)
        => await ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM members WHERE phone = @Phone",
            new { Phone = phone }) > 0;

    public async Task<bool> ExistsByEmailAsync(string email)
        => await ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM members WHERE LOWER(email) = @Email",
            new { Email = email }) > 0;

    public Task<int> GetMaxMemberIdAsync()
        => ExecuteScalarAsync<int>("SELECT COALESCE(MAX(id), 0)::int FROM members");

    public Task<int> InsertAsync(
        string memberCode,
        string fullName,
        string phone,
        string email,
        string gender,
        string goal,
        int? planId,
        string subscriptionStart,
        string subscriptionEnd,
        string status,
        int whatsappOptIn,
        string notes,
        string pinHash,
        string now)
        => ExecuteScalarAsync<int>(
            """
            INSERT INTO members (
              member_code, full_name, phone, email, gender, goal, plan_id,
              subscription_start, subscription_end, status, whatsapp_opt_in, notes, pin_hash, created_at, updated_at
            ) VALUES (
              @Code, @FullName, @Phone, @Email, @Gender, @Goal, @PlanId,
              @Start, @End, @Status, @OptIn, @Notes, @PinHash, @Now, @Now
            ) RETURNING id
            """,
            new
            {
                Code = memberCode,
                FullName = fullName,
                Phone = phone,
                Email = email,
                Gender = gender,
                Goal = goal,
                PlanId = planId,
                Start = subscriptionStart,
                End = subscriptionEnd,
                Status = status,
                OptIn = whatsappOptIn,
                Notes = notes,
                PinHash = pinHash,
                Now = now
            });

    public Task UpdateAsync(
        int id,
        string fullName,
        string phone,
        string email,
        string gender,
        string goal,
        int? planId,
        string subscriptionStart,
        string subscriptionEnd,
        string status,
        int whatsappOptIn,
        string notes,
        string now)
        => ExecuteAsync(
            """
            UPDATE members SET
              full_name = @FullName,
              phone = @Phone,
              email = @Email,
              gender = @Gender,
              goal = @Goal,
              plan_id = @PlanId,
              subscription_start = @SubStart,
              subscription_end = @SubEnd,
              status = @Status,
              whatsapp_opt_in = @OptIn,
              notes = @Notes,
              updated_at = @Now
            WHERE id = @Id
            """,
            new
            {
                Id = id,
                FullName = fullName,
                Phone = phone,
                Email = email,
                Gender = gender,
                Goal = goal,
                PlanId = planId,
                SubStart = subscriptionStart,
                SubEnd = subscriptionEnd,
                Status = status,
                OptIn = whatsappOptIn,
                Notes = notes,
                Now = now
            });

    public Task UpdateSubscriptionAsync(int id, int planId, string newStart, string newEnd, string now)
        => ExecuteAsync(
            """
            UPDATE members SET
              plan_id = @PlanId,
              subscription_start = @NewStart,
              subscription_end = @NewEnd,
              status = 'active',
              updated_at = @Now
            WHERE id = @Id
            """,
            new { Id = id, PlanId = planId, NewStart = newStart, NewEnd = newEnd, Now = now });

    public Task UpdatePinAsync(int id, string pinHash, string now)
        => ExecuteAsync(
            "UPDATE members SET pin_hash = @Hash, updated_at = @Now WHERE id = @Id",
            new { Id = id, Hash = pinHash, Now = now });

    public Task UpdateWeeklyGoalAsync(
        int id,
        int weeklyWorkoutTarget,
        string weeklyGoalNote,
        double? currentWeightKg,
        double? targetWeightKg,
        string now)
        => ExecuteAsync(
            """
            UPDATE members
            SET weekly_workout_target = @Target,
                weekly_goal_note = @Note,
                current_weight_kg = @CurW,
                target_weight_kg = @TarW,
                updated_at = @Now
            WHERE id = @Id
            """,
            new
            {
                Id = id,
                Target = weeklyWorkoutTarget,
                Note = weeklyGoalNote,
                CurW = currentWeightKg,
                TarW = targetWeightKg,
                Now = now
            });

    public Task UpdateCurrentWeightAsync(int id, double weightKg)
        => ExecuteAsync(
            "UPDATE members SET current_weight_kg = @W WHERE id = @Id",
            new { Id = id, W = weightKg });

    public Task UpdateOAuthAsync(int id, string provider, string subject)
        => ExecuteAsync(
            "UPDATE members SET oauth_provider = @Provider, oauth_subject = @Subject WHERE id = @Id",
            new { Id = id, Provider = provider, Subject = subject });

    public Task InsertPaymentAsync(
        int memberId,
        int? planId,
        double amount,
        string paymentMethod,
        string periodStart,
        string periodEnd,
        string paidAt,
        string notes)
        => ExecuteAsync(
            """
            INSERT INTO payments (member_id, plan_id, amount, payment_method, period_start, period_end, paid_at, notes)
            VALUES (@MemberId, @PlanId, @Amount, @Method, @Start, @End, @PaidAt, @Notes)
            """,
            new
            {
                MemberId = memberId,
                PlanId = planId,
                Amount = amount,
                Method = paymentMethod,
                Start = periodStart,
                End = periodEnd,
                PaidAt = paidAt,
                Notes = notes
            });

    public Task<List<MemberPaymentView>> ListPaymentsByMemberAsync(int memberId, int limit = 20)
        => QueryListAsync<MemberPaymentView>(
            """
            SELECT p.id, p.amount, p.payment_method, p.period_start, p.period_end, p.paid_at, pl.name AS plan_name, p.notes
            FROM payments p
            LEFT JOIN plans pl ON pl.id = p.plan_id
            WHERE p.member_id = @Id
            ORDER BY p.paid_at DESC
            LIMIT @Limit
            """,
            new { Id = memberId, Limit = limit });

    public Task<double> GetMonthlyRevenueAsync(string monthPrefix)
        => ExecuteScalarAsync<double>(
            "SELECT COALESCE(SUM(amount), 0)::double precision FROM payments WHERE substr(paid_at, 1, 7) = @Prefix",
            new { Prefix = monthPrefix });
}

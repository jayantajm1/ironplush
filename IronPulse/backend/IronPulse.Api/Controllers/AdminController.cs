using System.Security.Claims;
using System.Text.Json.Serialization;
using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Models;
using IronPulse.Api.Services;
using IronPulse.Api.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IronPulse.Api.Controllers;

[ApiController]
[Authorize(Roles = "admin,staff")]
[Route("api")]
public class AdminController : ControllerBase
{
    private readonly IDapperContext _ctx;
    private readonly SettingsService _settings;
    private readonly MemberService _members;
    private readonly AttendanceService _attendance;
    private readonly AutomationService _automation;
    private readonly WhatsAppService _whatsapp;
    private readonly MemberPortalService _portal;

    public AdminController(
        IDapperContext ctx,
        SettingsService settings,
        MemberService members,
        AttendanceService attendance,
        AutomationService automation,
        WhatsAppService whatsapp,
        MemberPortalService portal)
    {
        _ctx = ctx;
        _settings = settings;
        _members = members;
        _attendance = attendance;
        _automation = automation;
        _whatsapp = whatsapp;
        _portal = portal;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] string? date)
    {
        var todayStr = string.IsNullOrWhiteSpace(date) ? DateHelper.ToDateString() : date;
        var cfg = await _settings.GetSettingsAsync();
        var members = await _members.ListMembersAsync(todayStr: todayStr);
        var expiring = await _automation.GetRenewalAlertCandidatesAsync(todayStr);
        var todayAttendance = await _attendance.GetAttendanceForDateAsync(todayStr);

        var activeCount = members.Count(m => m.ComputedStatus is "active" or "expiring_soon");
        var expiredCount = members.Count(m => m.ComputedStatus == "expired");

        using var conn = _ctx.CreateConnection();
        var waToday = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*)::int FROM whatsapp_logs WHERE substr(created_at, 1, 10) = @Today",
            new { Today = todayStr });

        var monthPrefix = todayStr[..7];
        var monthlyRevenue = await conn.ExecuteScalarAsync<double>(
            "SELECT COALESCE(SUM(amount), 0)::double precision FROM payments WHERE substr(paid_at, 1, 7) = @Prefix",
            new { Prefix = monthPrefix });

        var trend = new List<object>();
        for (int i = 6; i >= 0; i--)
        {
            var d = DateHelper.AddDays(todayStr, -i);
            var cnt = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*)::int FROM attendance WHERE attendance_date = @DateStr",
                new { DateStr = d });
            trend.Add(new { date = d, count = cnt });
        }

        var upcomingAnnouncements = (await conn.QueryAsync<Announcement>(
            "SELECT * FROM announcements WHERE status = 'scheduled' ORDER BY scheduled_at ASC LIMIT 5")).ToList();

        var spotlight = await _attendance.PickDailyMotivationAsync(0, "Champions", "Peak Fitness", 1, todayStr);

        return Ok(new
        {
            date = todayStr,
            settings = new
            {
                gym_name = cfg.GymName,
                currency_symbol = cfg.CurrencySymbol,
                renewal_alert_days_before = cfg.RenewalAlertDaysBefore,
                whatsapp_provider = cfg.WhatsappProvider
            },
            kpis = new
            {
                totalMembers = members.Count,
                activeMembers = activeCount,
                expiringSoonCount = expiring.Count,
                expiredCount,
                todayCheckins = todayAttendance.Count,
                attendanceRate = activeCount > 0 ? (int)Math.Round((double)todayAttendance.Count / activeCount * 100) : 0,
                whatsappSentToday = waToday,
                monthlyRevenue
            },
            expiringSoonMembers = expiring,
            todayAttendance,
            upcomingAnnouncements,
            dailyMotivationSpotlight = new { title = spotlight.Title, category = spotlight.Category, message = spotlight.Message },
            attendanceTrend = trend
        });
    }

    [HttpGet("plans")]
    public async Task<IActionResult> ListPlans()
    {
        using var conn = _ctx.CreateConnection();
        var plans = (await conn.QueryAsync<Plan>("SELECT * FROM plans ORDER BY duration_days ASC")).ToList();
        return Ok(new { plans });
    }

    public record CreatePlanRequest(string Name, [property: JsonPropertyName("duration_days")] int DurationDays, double Price, string? Description);

    [HttpPost("plans")]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || req.DurationDays <= 0 || req.Price < 0)
            return BadRequest(new { error = "Invalid plan data" });

        using var conn = _ctx.CreateConnection();
        var id = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO plans (name, duration_days, price, description, is_active, created_at)
            VALUES (@Name, @Days, @Price, @Desc, 1, @Now)
            RETURNING id
            """,
            new { Name = req.Name.Trim(), Days = req.DurationDays, req.Price, Desc = req.Description?.Trim() ?? "", Now = DateHelper.NowIsoLocal() });
        var plan = await conn.QueryFirstAsync<Plan>("SELECT * FROM plans WHERE id = @Id", new { Id = id });
        return StatusCode(201, new { plan });
    }

    public record UpdatePlanRequest(string? Name, [property: JsonPropertyName("duration_days")] int? DurationDays, double? Price, string? Description, [property: JsonPropertyName("is_active")] bool? IsActive);

    [HttpPut("plans/{id:int}")]
    public async Task<IActionResult> UpdatePlan(int id, [FromBody] UpdatePlanRequest req)
    {
        using var conn = _ctx.CreateConnection();
        var existing = await conn.QueryFirstOrDefaultAsync<Plan>("SELECT * FROM plans WHERE id = @Id", new { Id = id });
        if (existing is null) return NotFound(new { error = "Plan not found" });

        await conn.ExecuteAsync(
            """
            UPDATE plans
            SET name = @Name, duration_days = @Days, price = @Price, description = @Desc, is_active = @Active
            WHERE id = @Id
            """,
            new
            {
                Id = id,
                Name = !string.IsNullOrWhiteSpace(req.Name) ? req.Name.Trim() : existing.Name,
                Days = req.DurationDays is > 0 ? req.DurationDays.Value : existing.DurationDays,
                Price = req.Price is >= 0 ? req.Price.Value : existing.Price,
                Desc = req.Description ?? existing.Description,
                Active = req.IsActive.HasValue ? (req.IsActive.Value ? 1 : 0) : existing.IsActive
            });
        var plan = await conn.QueryFirstAsync<Plan>("SELECT * FROM plans WHERE id = @Id", new { Id = id });
        return Ok(new { plan });
    }

    [HttpGet("members")]
    public async Task<IActionResult> ListMembers([FromQuery] string? search, [FromQuery] string? status)
        => Ok(new { members = await _members.ListMembersAsync(search, status) });

    [HttpGet("members/{id:int}")]
    public async Task<IActionResult> GetMember(int id)
    {
        var member = await _members.GetMemberByIdAsync(id);
        if (member is null) return NotFound(new { error = "Member not found" });

        using var conn = _ctx.CreateConnection();
        var attendanceHistory = (await conn.QueryAsync<Attendance>(
            "SELECT * FROM attendance WHERE member_id = @Id ORDER BY attendance_date DESC LIMIT 30",
            new { Id = id })).ToList();
        var payments = (await conn.QueryAsync(
            """
            SELECT p.id, p.amount, p.payment_method, p.period_start, p.period_end, p.paid_at, pl.name AS plan_name, p.notes
            FROM payments p
            LEFT JOIN plans pl ON pl.id = p.plan_id
            WHERE p.member_id = @Id
            ORDER BY p.paid_at DESC
            LIMIT 20
            """,
            new { Id = id })).ToList();
        var whatsappLogs = (await conn.QueryAsync<WhatsAppLog>(
            "SELECT * FROM whatsapp_logs WHERE member_id = @Id ORDER BY id DESC LIMIT 20",
            new { Id = id })).ToList();

        return Ok(new { member, attendanceHistory, payments, whatsappLogs });
    }

    public record CreateMemberRequest(
        [property: JsonPropertyName("full_name")] string FullName,
        string Phone,
        string? Email,
        string? Gender,
        string? Goal,
        [property: JsonPropertyName("plan_id")] int PlanId,
        [property: JsonPropertyName("subscription_start")] string? SubscriptionStart,
        [property: JsonPropertyName("subscription_end")] string? SubscriptionEnd,
        [property: JsonPropertyName("payment_method")] string? PaymentMethod,
        [property: JsonPropertyName("amount_paid")] double? AmountPaid,
        [property: JsonPropertyName("whatsapp_opt_in")] bool? WhatsappOptIn,
        string? Notes,
        [property: JsonPropertyName("send_welcome_whatsapp")] bool? SendWelcomeWhatsapp);

    [HttpPost("members")]
    public async Task<IActionResult> CreateMember([FromBody] CreateMemberRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Phone) || req.PlanId <= 0)
            return BadRequest(new { error = "Valid full_name, phone, and plan_id are required" });

        var member = await _members.CreateMemberAsync(
            req.FullName, req.Phone, req.PlanId, req.Email, req.Gender, req.Goal,
            req.SubscriptionStart, req.SubscriptionEnd, req.PaymentMethod, req.AmountPaid,
            req.WhatsappOptIn ?? true, req.Notes);

        if (req.SendWelcomeWhatsapp != false && member.WhatsappOptIn == 1)
        {
            var cfg = await _settings.GetSettingsAsync();
            await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                member.Id, member.FullName, member.Phone, "welcome",
                $"Welcome to {cfg.GymName}, {member.FullName}! Your Member ID is {member.MemberCode} ({member.PlanName}, valid until {member.SubscriptionEnd}). Let's crush your {member.Goal} goal!"));
        }
        return StatusCode(201, new { member });
    }

    public record UpdateMemberRequest(
        [property: JsonPropertyName("full_name")] string? FullName,
        string? Phone, string? Email, string? Gender, string? Goal,
        [property: JsonPropertyName("plan_id")] int? PlanId,
        [property: JsonPropertyName("subscription_start")] string? SubscriptionStart,
        [property: JsonPropertyName("subscription_end")] string? SubscriptionEnd,
        string? Status,
        [property: JsonPropertyName("whatsapp_opt_in")] bool? WhatsappOptIn,
        string? Notes);

    [HttpPut("members/{id:int}")]
    public async Task<IActionResult> UpdateMember(int id, [FromBody] UpdateMemberRequest req)
    {
        var member = await _members.UpdateMemberAsync(id, req.FullName, req.Phone, req.Email, req.Gender,
            req.Goal, req.PlanId, req.SubscriptionStart, req.SubscriptionEnd, req.Status, req.WhatsappOptIn, req.Notes);
        return member is null ? NotFound(new { error = "Member not found" }) : Ok(new { member });
    }

    public record RenewRequest(
        [property: JsonPropertyName("plan_id")] int? PlanId,
        [property: JsonPropertyName("payment_method")] string? PaymentMethod,
        double? Amount,
        string? Notes,
        [property: JsonPropertyName("send_confirmation_whatsapp")] bool? SendConfirmationWhatsapp);

    [HttpPost("members/{id:int}/renew")]
    public async Task<IActionResult> RenewMember(int id, [FromBody] RenewRequest? req)
    {
        req ??= new RenewRequest(null, null, null, null, null);
        var (member, newStart, newEnd, amount) = await _members.RenewSubscriptionAsync(
            id, req.PlanId, req.PaymentMethod, req.Amount, req.Notes);

        if (req.SendConfirmationWhatsapp != false && member.WhatsappOptIn == 1)
        {
            var cfg = await _settings.GetSettingsAsync();
            await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                member.Id, member.FullName, member.Phone, "manual",
                $"Thank you {member.FullName}! Your {cfg.GymName} membership ({member.PlanName}) is renewed from {newStart} to {newEnd}. Keep crushing it!"));
        }
        return Ok(new { member, newStart, newEnd, amount });
    }

    [HttpDelete("members/{id:int}")]
    public async Task<IActionResult> DeleteMember(int id)
        => await _members.DeleteMemberAsync(id) ? Ok(new { deleted = true }) : NotFound(new { error = "Member not found" });

    [HttpGet("attendance")]
    public async Task<IActionResult> GetAttendance([FromQuery] string? date)
    {
        var dateStr = string.IsNullOrWhiteSpace(date) ? DateHelper.ToDateString() : date;
        var records = await _attendance.GetAttendanceForDateAsync(dateStr);
        var members = await _members.ListMembersAsync(todayStr: dateStr);
        return Ok(new { date = dateStr, records, members });
    }

    public record CheckInRequest(int MemberId, string? Source, string? DateStr);

    [HttpPost("attendance/check-in")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest req)
    {
        if (req.MemberId <= 0) return BadRequest(new { error = "Valid memberId is required" });
        return Ok(await _attendance.MarkAttendanceAsync(req.MemberId, req.Source ?? "mobile", req.DateStr));
    }

    public record CheckOutRequest(int MemberId, string? DateStr);

    [HttpPost("attendance/check-out")]
    public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest req)
    {
        if (req.MemberId <= 0) return BadRequest(new { error = "Valid memberId is required" });
        return Ok(new { checkedOut = await _attendance.MarkCheckOutAsync(req.MemberId, req.DateStr) });
    }

    [HttpGet("motivation")]
    public async Task<IActionResult> GetMotivation()
    {
        using var conn = _ctx.CreateConnection();
        var templates = (await conn.QueryAsync<MotivationTemplate>("SELECT * FROM motivation_templates ORDER BY id DESC")).ToList();
        return Ok(new { templates });
    }

    public record CreateMotivationRequest(string Title, string Category, [property: JsonPropertyName("message_template")] string MessageTemplate);

    [HttpPost("motivation")]
    public async Task<IActionResult> CreateMotivation([FromBody] CreateMotivationRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.MessageTemplate))
            return BadRequest(new { error = "Invalid template" });

        using var conn = _ctx.CreateConnection();
        var id = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO motivation_templates (title, category, message_template, is_active, created_at)
            VALUES (@Title, @Cat, @Body, 1, @Now)
            RETURNING id
            """,
            new { Title = req.Title.Trim(), Cat = req.Category, Body = req.MessageTemplate.Trim(), Now = DateHelper.NowIsoLocal() });
        var template = await conn.QueryFirstAsync<MotivationTemplate>("SELECT * FROM motivation_templates WHERE id = @Id", new { Id = id });
        return StatusCode(201, new { template });
    }

    public record UpdateMotivationRequest(string? Title, string? Category, [property: JsonPropertyName("message_template")] string? MessageTemplate, [property: JsonPropertyName("is_active")] bool? IsActive);

    [HttpPut("motivation/{id:int}")]
    public async Task<IActionResult> UpdateMotivation(int id, [FromBody] UpdateMotivationRequest req)
    {
        using var conn = _ctx.CreateConnection();
        var existing = await conn.QueryFirstOrDefaultAsync<MotivationTemplate>("SELECT * FROM motivation_templates WHERE id = @Id", new { Id = id });
        if (existing is null) return NotFound(new { error = "Template not found" });

        await conn.ExecuteAsync(
            """
            UPDATE motivation_templates
            SET title = @Title, category = @Cat, message_template = @Body, is_active = @Active
            WHERE id = @Id
            """,
            new
            {
                Id = id,
                Title = !string.IsNullOrWhiteSpace(req.Title) ? req.Title.Trim() : existing.Title,
                Cat = !string.IsNullOrWhiteSpace(req.Category) ? req.Category : existing.Category,
                Body = !string.IsNullOrWhiteSpace(req.MessageTemplate) ? req.MessageTemplate.Trim() : existing.MessageTemplate,
                Active = req.IsActive.HasValue ? (req.IsActive.Value ? 1 : 0) : existing.IsActive
            });
        var template = await conn.QueryFirstAsync<MotivationTemplate>("SELECT * FROM motivation_templates WHERE id = @Id", new { Id = id });
        return Ok(new { template });
    }

    [HttpDelete("motivation/{id:int}")]
    public async Task<IActionResult> DeleteMotivation(int id)
    {
        using var conn = _ctx.CreateConnection();
        var affected = await conn.ExecuteAsync("DELETE FROM motivation_templates WHERE id = @Id", new { Id = id });
        return affected == 0 ? NotFound(new { error = "Template not found" }) : Ok(new { deleted = true });
    }

    public record ForceRequest(bool? Force, int? MemberId);

    [HttpPost("automation/send-greetings")]
    public async Task<IActionResult> SendGreetings([FromBody] ForceRequest? req)
        => Ok(new { summary = await _automation.RunDailyGreetingJobAsync(skipDedupe: req?.Force == true) });

    [HttpGet("automation/renewal-alerts")]
    public async Task<IActionResult> RenewalAlerts([FromQuery] string? date)
        => Ok(new { candidates = await _automation.GetRenewalAlertCandidatesAsync(date) });

    [HttpPost("automation/send-renewal-alerts")]
    public async Task<IActionResult> SendRenewalAlerts([FromBody] ForceRequest? req)
    {
        var skip = req?.Force == true;
        if (req?.MemberId is > 0)
        {
            var candidates = await _automation.GetRenewalAlertCandidatesAsync();
            var target = candidates.FirstOrDefault(c => c.Id == req.MemberId.Value);
            if (target is null) return NotFound(new { error = "Member is not currently in the renewal alert window" });

            var key = skip ? null : $"renewal_alert:{target.Id}:{target.SubscriptionEnd}:{DateHelper.ToDateString()}";
            var result = await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                target.Id, target.FullName, target.Phone, "renewal_alert", target.PreviewMessage, key));
            return Ok(new { result });
        }

        return Ok(new { summary = await _automation.RunRenewalAlertsJobAsync(skipDedupe: skip) });
    }

    [HttpGet("announcements")]
    public async Task<IActionResult> ListAnnouncements()
    {
        using var conn = _ctx.CreateConnection();
        var announcements = (await conn.QueryAsync<Announcement>("SELECT * FROM announcements ORDER BY id DESC")).ToList();
        return Ok(new { announcements });
    }

    public record CreateAnnouncementRequest(string Title, string Message, string? Audience, string? Channel, string? Mode, [property: JsonPropertyName("scheduled_at")] string? ScheduledAt);

    [HttpPost("announcements")]
    public async Task<IActionResult> CreateAnnouncement([FromBody] CreateAnnouncementRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.Message))
            return BadRequest(new { error = "Title and message are required" });

        var mode = req.Mode ?? "now";
        if (mode == "schedule" && string.IsNullOrWhiteSpace(req.ScheduledAt))
            return BadRequest(new { error = "scheduled_at is required for scheduled announcements" });

        using var conn = _ctx.CreateConnection();
        var id = await conn.ExecuteScalarAsync<int>(
            """
            INSERT INTO announcements (title, message, audience, channel, status, scheduled_at, created_at)
            VALUES (@Title, @Message, @Audience, @Channel, @Status, @Sched, @Now)
            RETURNING id
            """,
            new
            {
                Title = req.Title.Trim(),
                Message = req.Message.Trim(),
                Audience = req.Audience ?? "all",
                Channel = req.Channel ?? "whatsapp",
                Status = mode == "schedule" ? "scheduled" : "draft",
                Sched = mode == "schedule" ? req.ScheduledAt : null,
                Now = DateHelper.NowIsoLocal()
            });

        if (mode == "now")
        {
            var dispatched = await _automation.DispatchAnnouncementAsync(id);
            return StatusCode(201, new { announcement = dispatched });
        }
        var ann = await conn.QueryFirstAsync<Announcement>("SELECT * FROM announcements WHERE id = @Id", new { Id = id });
        return StatusCode(201, new { announcement = ann });
    }

    [HttpPost("announcements/{id:int}/send")]
    public async Task<IActionResult> SendAnnouncement(int id)
        => Ok(new { announcement = await _automation.DispatchAnnouncementAsync(id) });

    [HttpDelete("announcements/{id:int}")]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        using var conn = _ctx.CreateConnection();
        var affected = await conn.ExecuteAsync("DELETE FROM announcements WHERE id = @Id", new { Id = id });
        return affected == 0 ? NotFound(new { error = "Announcement not found" }) : Ok(new { deleted = true });
    }

    [HttpGet("whatsapp/logs")]
    public async Task<IActionResult> WhatsAppLogs([FromQuery] string? type = "all", [FromQuery] int limit = 100)
    {
        var capped = Math.Min(limit <= 0 ? 100 : limit, 300);
        using var conn = _ctx.CreateConnection();
        var logs = !string.IsNullOrWhiteSpace(type) && type != "all"
            ? (await conn.QueryAsync<WhatsAppLog>(
                "SELECT * FROM whatsapp_logs WHERE message_type = @Type ORDER BY id DESC LIMIT @Limit",
                new { Type = type, Limit = capped })).ToList()
            : (await conn.QueryAsync<WhatsAppLog>(
                "SELECT * FROM whatsapp_logs ORDER BY id DESC LIMIT @Limit",
                new { Limit = capped })).ToList();
        return Ok(new { logs });
    }

    public record CustomWhatsAppRequest(int MemberId, string Message);

    [HttpPost("whatsapp/send-custom")]
    public async Task<IActionResult> SendCustomWhatsApp([FromBody] CustomWhatsAppRequest req)
    {
        var member = await _members.GetMemberByIdAsync(req.MemberId);
        if (member is null) return NotFound(new { error = "Member not found" });
        var result = await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
            member.Id, member.FullName, member.Phone, "manual", req.Message.Trim()));
        return Ok(new { result });
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
        => Ok(new { settings = await _settings.GetSettingsAsync() });

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] Dictionary<string, object?> payload)
    {
        var map = new Dictionary<string, string?>();
        foreach (var (k, v) in payload)
            map[k] = v is bool b ? (b ? "true" : "false") : v?.ToString();

        var settings = await _settings.UpdateSettingsAsync(map);
        return Ok(new { settings });
    }

    [HttpGet("admin/queries")]
    public async Task<IActionResult> GetAllQueries()
        => Ok(new { queries = await _portal.ListAllQueriesAdminAsync() });

    public record ReplyQueryRequest(string Reply, string? Status, [property: JsonPropertyName("notify_whatsapp")] bool? NotifyWhatsapp);

    [HttpPost("admin/queries/{id:int}/reply")]
    public async Task<IActionResult> ReplyQuery(int id, [FromBody] ReplyQueryRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Reply))
            return BadRequest(new { error = "Reply text is required" });

        var (q, member) = await _portal.ReplyMemberQueryAsync(id, req.Reply, req.Status ?? "replied");
        if (req.NotifyWhatsapp == true)
        {
            var cfg = await _settings.GetSettingsAsync();
            await _whatsapp.SendMessageAsync(new SendWhatsAppInput(
                member.Id, member.FullName, member.Phone, "manual",
                $"Hi {member.FullName}, Coach replied to \"{q.Subject}\" on {cfg.GymName}: {req.Reply}"));
        }
        return Ok(new
        {
            query = new
            {
                id = q.Id,
                member_id = q.MemberId,
                subject = q.Subject,
                category = q.Category,
                message = q.Message,
                status = q.Status,
                admin_reply = q.AdminReply,
                replied_at = q.RepliedAt,
                created_at = q.CreatedAt,
                full_name = member.FullName,
                member_code = member.MemberCode,
                phone = member.Phone
            }
        });
    }

    [HttpGet("admin/community")]
    public async Task<IActionResult> GetAdminCommunity()
        => Ok(new { messages = await _portal.ListCommunityMessagesAsync() });

    public record AdminCommunityRequest(string? Category, string Message);

    [HttpPost("admin/community")]
    public async Task<IActionResult> PostAdminCommunity([FromBody] AdminCommunityRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Message))
            return BadRequest(new { error = "Message is required" });
        var msg = await _portal.PostCommunityMessageAsync(
            null, User.FindFirstValue(ClaimTypes.Name) ?? "Head Coach", "admin", "Coach",
            req.Category ?? "motivation", req.Message);
        return StatusCode(201, new { message = msg });
    }

    [HttpDelete("admin/community/{id:int}")]
    public async Task<IActionResult> DeleteAdminCommunity(int id)
    {
        using var conn = _ctx.CreateConnection();
        var affected = await conn.ExecuteAsync("DELETE FROM community_messages WHERE id = @Id", new { Id = id });
        return affected == 0 ? NotFound(new { error = "Message not found" }) : Ok(new { deleted = true });
    }
}

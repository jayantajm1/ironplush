using System.Security.Claims;
using System.Text.Json.Serialization;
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
    private readonly IDashboardService _dashboard;
    private readonly IPlanService _plans;
    private readonly ISettingsService _settings;
    private readonly IMemberService _members;
    private readonly IAttendanceService _attendance;
    private readonly IAutomationService _automation;
    private readonly IWhatsAppService _whatsapp;
    private readonly IMemberPortalService _portal;
    private readonly IHistoryService _history;

    public AdminController(
        IDashboardService dashboard,
        IPlanService plans,
        ISettingsService settings,
        IMemberService members,
        IAttendanceService attendance,
        IAutomationService automation,
        IWhatsAppService whatsapp,
        IMemberPortalService portal,
        IHistoryService history)
    {
        _dashboard = dashboard;
        _plans = plans;
        _settings = settings;
        _members = members;
        _attendance = attendance;
        _automation = automation;
        _whatsapp = whatsapp;
        _portal = portal;
        _history = history;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] string? date)
        => Ok(await _dashboard.GetDashboardAsync(date));

    [HttpGet("plans")]
    public async Task<IActionResult> ListPlans()
        => Ok(new { plans = await _plans.ListPlansAsync() });

    public record CreatePlanRequest(string Name, [property: JsonPropertyName("duration_days")] int DurationDays, double Price, string? Description);

    [HttpPost("plans")]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || req.DurationDays <= 0 || req.Price < 0)
            return BadRequest(new { error = "Invalid plan data" });

        var plan = await _plans.CreatePlanAsync(req.Name, req.DurationDays, req.Price, req.Description);
        return StatusCode(201, new { plan });
    }

    public record UpdatePlanRequest(string? Name, [property: JsonPropertyName("duration_days")] int? DurationDays, double? Price, string? Description, [property: JsonPropertyName("is_active")] bool? IsActive);

    [HttpPut("plans/{id:int}")]
    public async Task<IActionResult> UpdatePlan(int id, [FromBody] UpdatePlanRequest req)
    {
        var plan = await _plans.UpdatePlanAsync(id, req.Name, req.DurationDays, req.Price, req.Description, req.IsActive);
        return plan is null ? NotFound(new { error = "Plan not found" }) : Ok(new { plan });
    }

    [HttpGet("members")]
    public async Task<IActionResult> ListMembers([FromQuery] string? search, [FromQuery] string? status)
        => Ok(new { members = await _members.ListMembersAsync(search, status) });

    [HttpGet("members/{id:int}")]
    public async Task<IActionResult> GetMember(int id)
    {
        var detail = await _members.GetMemberDetailAsync(id);
        return detail is null ? NotFound(new { error = "Member not found" }) : Ok(detail);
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
        => Ok(new { templates = await _automation.ListMotivationTemplatesAsync() });

    public record CreateMotivationRequest(string Title, string Category, [property: JsonPropertyName("message_template")] string MessageTemplate);

    [HttpPost("motivation")]
    public async Task<IActionResult> CreateMotivation([FromBody] CreateMotivationRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.MessageTemplate))
            return BadRequest(new { error = "Invalid template" });

        var template = await _automation.CreateMotivationTemplateAsync(req.Title, req.Category, req.MessageTemplate);
        return StatusCode(201, new { template });
    }

    public record UpdateMotivationRequest(string? Title, string? Category, [property: JsonPropertyName("message_template")] string? MessageTemplate, [property: JsonPropertyName("is_active")] bool? IsActive);

    [HttpPut("motivation/{id:int}")]
    public async Task<IActionResult> UpdateMotivation(int id, [FromBody] UpdateMotivationRequest req)
    {
        var template = await _automation.UpdateMotivationTemplateAsync(id, req.Title, req.Category, req.MessageTemplate, req.IsActive);
        return template is null ? NotFound(new { error = "Template not found" }) : Ok(new { template });
    }

    [HttpDelete("motivation/{id:int}")]
    public async Task<IActionResult> DeleteMotivation(int id)
        => await _automation.DeleteMotivationTemplateAsync(id)
            ? Ok(new { deleted = true })
            : NotFound(new { error = "Template not found" });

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
        => Ok(new { announcements = await _automation.ListAnnouncementsAsync() });

    public record CreateAnnouncementRequest(string Title, string Message, string? Audience, string? Channel, string? Mode, [property: JsonPropertyName("scheduled_at")] string? ScheduledAt);

    [HttpPost("announcements")]
    public async Task<IActionResult> CreateAnnouncement([FromBody] CreateAnnouncementRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.Message))
            return BadRequest(new { error = "Title and message are required" });

        var announcement = await _automation.CreateAnnouncementAsync(
            req.Title, req.Message, req.Audience, req.Channel, req.Mode, req.ScheduledAt);
        return StatusCode(201, new { announcement });
    }

    [HttpPost("announcements/{id:int}/send")]
    public async Task<IActionResult> SendAnnouncement(int id)
        => Ok(new { announcement = await _automation.DispatchAnnouncementAsync(id) });

    [HttpDelete("announcements/{id:int}")]
    public async Task<IActionResult> DeleteAnnouncement(int id)
        => await _automation.DeleteAnnouncementAsync(id)
            ? Ok(new { deleted = true })
            : NotFound(new { error = "Announcement not found" });

    [HttpGet("whatsapp/logs")]
    public async Task<IActionResult> WhatsAppLogs([FromQuery] string? type = "all", [FromQuery] int limit = 100)
        => Ok(new { logs = await _automation.ListWhatsAppLogsAsync(type, limit) });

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
        => await _portal.DeleteCommunityMessageAsync(id)
            ? Ok(new { deleted = true })
            : NotFound(new { error = "Message not found" });

    [HttpGet("admin/history")]
    public async Task<IActionResult> GetAllUsersHistory(
        [FromQuery] int? memberId,
        [FromQuery] string? type = "all",
        [FromQuery] string? from = null,
        [FromQuery] string? to = null,
        [FromQuery] int days = 30,
        [FromQuery] string? search = null)
        => Ok(await _history.GetAllUsersHistoryAdminAsync(memberId, type, from, to, days, search));

    [HttpGet("admin/members/{id:int}/history")]
    public async Task<IActionResult> GetSingleMemberHistory(
        int id,
        [FromQuery] string? from = null,
        [FromQuery] string? to = null,
        [FromQuery] int days = 30)
        => Ok(await _history.GetSingleMemberFullHistoryAdminAsync(id, from, to, days));
}

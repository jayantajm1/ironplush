using System.Security.Claims;
using System.Text.Json.Serialization;
using IronPulse.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IronPulse.Api.Controllers;

[ApiController]
[Authorize(Roles = "member")]
[Route("api/member")]
public class MemberPortalController : ControllerBase
{
    private readonly IMemberPortalService _portal;
    private readonly IAttendanceService _attendance;
    private readonly IMemberService _members;
    private readonly IHistoryService _history;

    public MemberPortalController(
        IMemberPortalService portal,
        IAttendanceService attendance,
        IMemberService members,
        IHistoryService history)
    {
        _portal = portal;
        _attendance = attendance;
        _members = members;
        _history = history;
    }

    private int GetMemberId()
        => int.Parse(User.FindFirstValue("memberId") ?? throw new UnauthorizedAccessException());

    [HttpGet("overview")]
    public async Task<IActionResult> Overview()
        => Ok(await _portal.GetOverviewAsync(GetMemberId()));

    [HttpPost("check-in")]
    public async Task<IActionResult> CheckIn()
        => Ok(await _attendance.MarkAttendanceAsync(GetMemberId(), "mobile"));

    [HttpPost("check-out")]
    public async Task<IActionResult> CheckOut()
        => Ok(new { checkedOut = await _attendance.MarkCheckOutAsync(GetMemberId()) });

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance()
        => Ok(await _portal.GetAttendanceStatsAsync(GetMemberId()));

    [HttpGet("plans")]
    public async Task<IActionResult> Plans([FromQuery] string? date)
    {
        var targetDate = string.IsNullOrWhiteSpace(date) ? null : HistoryService.NormalizeLogDate(date);
        var p = await _portal.GetDailyPlansAsync(GetMemberId(), targetDate);
        return Ok(new
        {
            date = p.Date,
            focusTitle = p.FocusTitle,
            workoutItems = p.WorkoutItems.Select(w => new
            {
                id = w.Id,
                day_label = w.DayLabel,
                focus_title = w.FocusTitle,
                exercise_name = w.ExerciseName,
                sets_reps = w.SetsReps,
                rest_seconds = w.RestSeconds,
                notes = w.Notes,
                completed_today = w.CompletedToday
            }),
            mealItems = p.MealItems.Select(m => new
            {
                id = m.Id,
                meal_slot = m.MealSlot,
                title = m.Title,
                items_description = m.ItemsDescription,
                calories = m.Calories,
                protein_g = m.ProteinG,
                carbs_g = m.CarbsG,
                fats_g = m.FatsG,
                completed_today = m.CompletedToday
            }),
            macroTotals = p.MacroTotals
        });
    }

    [HttpPost("workout-items/{itemId:int}/toggle")]
    public async Task<IActionResult> ToggleWorkout(int itemId, [FromQuery] string? date)
    {
        var targetDate = string.IsNullOrWhiteSpace(date) ? null : HistoryService.NormalizeLogDate(date);
        return Ok(new { completed = await _portal.ToggleWorkoutItemAsync(GetMemberId(), itemId, targetDate) });
    }

    [HttpPost("meal-items/{itemId:int}/toggle")]
    public async Task<IActionResult> ToggleMeal(int itemId, [FromQuery] string? date)
    {
        var targetDate = string.IsNullOrWhiteSpace(date) ? null : HistoryService.NormalizeLogDate(date);
        return Ok(new { completed = await _portal.ToggleMealItemAsync(GetMemberId(), itemId, targetDate) });
    }

    [HttpGet("workout-history")]
    public async Task<IActionResult> WorkoutHistory(
        [FromQuery] string? from, [FromQuery] string? to, [FromQuery] int days = 30)
        => Ok(await _history.GetMemberWorkoutHistoryAsync(GetMemberId(), from, to, days));

    public record CreateWorkoutLogRequest(
        [property: JsonPropertyName("log_date")] string? LogDate,
        [property: JsonPropertyName("exercise_name")] string ExerciseName,
        string? Category,
        [property: JsonPropertyName("sets_reps")] string? SetsReps,
        [property: JsonPropertyName("weight_kg")] double? WeightKg,
        [property: JsonPropertyName("duration_minutes")] int? DurationMinutes,
        [property: JsonPropertyName("calories_burned")] int? CaloriesBurned,
        string? Notes);

    [HttpPost("workout-logs")]
    public async Task<IActionResult> CreateWorkoutLog([FromBody] CreateWorkoutLogRequest req)
    {
        var log = await _history.LogWorkoutAsync(
            GetMemberId(), req.LogDate, req.ExerciseName, req.Category,
            req.SetsReps, req.WeightKg, req.DurationMinutes, req.CaloriesBurned, req.Notes);
        return StatusCode(201, new { log });
    }

    [HttpDelete("workout-logs/{id:int}")]
    public async Task<IActionResult> DeleteWorkoutLog(int id)
        => await _history.DeleteWorkoutLogAsync(GetMemberId(), id)
            ? Ok(new { deleted = true })
            : NotFound(new { error = "Workout log not found" });

    [HttpGet("diet-history")]
    public async Task<IActionResult> DietHistory(
        [FromQuery] string? from, [FromQuery] string? to, [FromQuery] int days = 30)
        => Ok(await _history.GetMemberDietHistoryAsync(GetMemberId(), from, to, days));

    public record CreateDietLogRequest(
        [property: JsonPropertyName("log_date")] string? LogDate,
        [property: JsonPropertyName("meal_slot")] string? MealSlot,
        [property: JsonPropertyName("food_name")] string FoodName,
        int Calories,
        [property: JsonPropertyName("protein_g")] int ProteinG,
        [property: JsonPropertyName("carbs_g")] int CarbsG,
        [property: JsonPropertyName("fats_g")] int FatsG,
        string? Notes);

    [HttpPost("diet-logs")]
    public async Task<IActionResult> CreateDietLog([FromBody] CreateDietLogRequest req)
    {
        var log = await _history.LogDietAsync(
            GetMemberId(), req.LogDate, req.MealSlot, req.FoodName,
            req.Calories, req.ProteinG, req.CarbsG, req.FatsG, req.Notes);
        return StatusCode(201, new { log });
    }

    [HttpDelete("diet-logs/{id:int}")]
    public async Task<IActionResult> DeleteDietLog(int id)
        => await _history.DeleteDietLogAsync(GetMemberId(), id)
            ? Ok(new { deleted = true })
            : NotFound(new { error = "Diet log not found" });

    public record WeeklyGoalRequest(
        [property: JsonPropertyName("weekly_workout_target")] int? WeeklyWorkoutTarget,
        [property: JsonPropertyName("weekly_goal_note")] string? WeeklyGoalNote,
        [property: JsonPropertyName("current_weight_kg")] double? CurrentWeightKg,
        [property: JsonPropertyName("target_weight_kg")] double? TargetWeightKg);

    [HttpPut("weekly-goal")]
    public async Task<IActionResult> UpdateGoal([FromBody] WeeklyGoalRequest req)
    {
        if (req.WeeklyWorkoutTarget is < 1 or > 7)
            return BadRequest(new { error = "Weekly workout target must be between 1 and 7" });

        var id = GetMemberId();
        await _portal.UpdateWeeklyGoalAsync(id, req.WeeklyWorkoutTarget, req.WeeklyGoalNote, req.CurrentWeightKg, req.TargetWeightKg);
        var weeklyGoal = await _portal.GetWeeklyGoalDtoAsync(id);
        return Ok(new { weeklyGoal });
    }

    [HttpGet("progress")]
    public async Task<IActionResult> ListProgress()
        => Ok(new { logs = await _portal.ListProgressAsync(GetMemberId()) });

    public record LogProgressRequest(
        [property: JsonPropertyName("weight_kg")] double? WeightKg,
        [property: JsonPropertyName("water_liters")] double? WaterLiters,
        string? Notes);

    [HttpPost("progress")]
    public async Task<IActionResult> LogProgress([FromBody] LogProgressRequest req)
    {
        var log = await _portal.LogProgressAsync(GetMemberId(), req.WeightKg, req.WaterLiters, req.Notes);
        return StatusCode(201, new { log });
    }

    public record ChangePinRequest(string CurrentPin, string NewPin);

    [HttpPost("pin")]
    public async Task<IActionResult> ChangePin([FromBody] ChangePinRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.NewPin) || req.NewPin.Length < 4 || req.NewPin.Length > 12)
            return BadRequest(new { error = "PIN must be 4-12 characters" });

        try
        {
            await _portal.UpdateMemberPinAsync(GetMemberId(), req.CurrentPin, req.NewPin);
            return Ok(new { updated = true });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("community")]
    public async Task<IActionResult> Community()
        => Ok(new { messages = await _portal.ListCommunityMessagesAsync(GetMemberId()) });

    public record PostCommunityRequest(string? Category, string Message);

    [HttpPost("community")]
    public async Task<IActionResult> PostCommunity([FromBody] PostCommunityRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Message) || req.Message.Trim().Length < 2)
            return BadRequest(new { error = "Message is required" });

        var memberId = GetMemberId();
        var member = await _members.GetMemberByIdAsync(memberId);
        var badge = member is not null && member.CurrentStreak > 0 ? $"{member.CurrentStreak}d Streak" : "Member";
        var msg = await _portal.PostCommunityMessageAsync(
            memberId, User.FindFirstValue(ClaimTypes.Name) ?? "Member", "member", badge,
            string.IsNullOrWhiteSpace(req.Category) ? "general" : req.Category, req.Message);
        return StatusCode(201, new { message = msg });
    }

    [HttpPost("community/{id:int}/like")]
    public async Task<IActionResult> ToggleLike(int id)
        => Ok(new { liked = await _portal.ToggleCommunityLikeAsync(id, GetMemberId()) });

    [HttpGet("queries")]
    public async Task<IActionResult> ListQueries()
        => Ok(new { queries = await _portal.ListMemberQueriesAsync(GetMemberId()) });

    public record CreateQueryRequest(string Subject, string? Category, string Message);

    [HttpPost("queries")]
    public async Task<IActionResult> CreateQuery([FromBody] CreateQueryRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Subject) || string.IsNullOrWhiteSpace(req.Message))
            return BadRequest(new { error = "Subject and message are required" });

        var query = await _portal.CreateMemberQueryAsync(
            GetMemberId(), req.Subject, string.IsNullOrWhiteSpace(req.Category) ? "training" : req.Category, req.Message);
        return StatusCode(201, new { query });
    }
}

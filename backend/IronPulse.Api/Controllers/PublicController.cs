using IronPulse.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace IronPulse.Api.Controllers;

[ApiController]
[Route("api")]
public class PublicController : ControllerBase
{
    private readonly IPlanService _plans;
    private readonly IAttendanceService _attendance;

    public PublicController(IPlanService plans, IAttendanceService attendance)
    {
        _plans = plans;
        _attendance = attendance;
    }

    [HttpGet("health")]
    public IActionResult Health()
        => Ok(new
        {
            status = "ok",
            backend = "aspnetcore-dapper",
            database = "postgres",
            timestamp = DateTime.UtcNow.ToString("O")
        });

    [HttpGet("public/plans")]
    public async Task<IActionResult> PublicPlans()
    {
        var activePlans = await _plans.ListPlansAsync(activeOnly: true);
        var plans = activePlans.Select(p => new
        {
            id = p.Id,
            name = p.Name,
            duration_days = p.DurationDays,
            price = p.Price,
            description = p.Description
        });
        return Ok(new { plans });
    }

    public record KioskCheckInRequest(string MemberCode);

    [HttpPost("kiosk/check-in")]
    public async Task<IActionResult> KioskCheckIn([FromBody] KioskCheckInRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.MemberCode))
            return BadRequest(new { error = "Member code is required" });

        return Ok(await _attendance.KioskCheckInByCodeAsync(req.MemberCode));
    }
}

using Dapper;
using IronPulse.Api.Data;
using IronPulse.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace IronPulse.Api.Controllers;

[ApiController]
[Route("api")]
public class PublicController : ControllerBase
{
    private readonly IDapperContext _ctx;
    private readonly AttendanceService _attendance;

    public PublicController(IDapperContext ctx, AttendanceService attendance)
    {
        _ctx = ctx;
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
        using var conn = _ctx.CreateConnection();
        var plans = await conn.QueryAsync(
            """
            SELECT id, name, duration_days, price, description
            FROM plans
            WHERE is_active = 1
            ORDER BY duration_days ASC
            """);
        return Ok(new { plans });
    }

    public record KioskCheckInRequest(string MemberCode);

    [HttpPost("kiosk/check-in")]
    public async Task<IActionResult> KioskCheckIn([FromBody] KioskCheckInRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.MemberCode))
            return BadRequest(new { error = "Member code is required" });

        var code = req.MemberCode.Trim();
        using var conn = _ctx.CreateConnection();
        var memberId = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT id FROM members WHERE UPPER(member_code) = UPPER(@Code) OR phone = @Code",
            new { Code = code });

        if (!memberId.HasValue)
            return NotFound(new { error = "No member found with that code or phone" });

        var result = await _attendance.MarkAttendanceAsync(memberId.Value, "qr");
        return Ok(result);
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using IronPulse.Api.Data;
using IronPulse.Api.Utils;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace IronPulse.Api.Tests;

public class GymApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestDbName = "ironpulse_dapper_test";
    private const string AdminConn = "Host=127.0.0.1;Port=5432;Database=postgres;Username=postgres;Password=postgres";
    private const string TestConn = $"Host=127.0.0.1;Port=5432;Database={TestDbName};Username=postgres;Password=postgres";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestConn);
        builder.UseSetting("DisableBackgroundScheduler", "true");
        builder.UseSetting("SkipAutoSeed", "true");
    }

    private static async Task DropTestDbAsync(NpgsqlConnection admin)
    {
        await using (var termCmd = new NpgsqlCommand(
            $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{TestDbName}' AND pid <> pg_backend_pid();",
            admin))
        {
            await termCmd.ExecuteNonQueryAsync();
        }
        await using var dropCmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS {TestDbName};", admin);
        await dropCmd.ExecuteNonQueryAsync();
    }

    public async Task InitializeAsync()
    {
        await using (var admin = new NpgsqlConnection(AdminConn))
        {
            await admin.OpenAsync();
            await DropTestDbAsync(admin);
            await using var createCmd = new NpgsqlCommand($"CREATE DATABASE {TestDbName};", admin);
            await createCmd.ExecuteNonQueryAsync();
        }

        using var scope = Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<IDapperContext>();
        await DbSeeder.SeedAsync(ctx, seedDemoData: true);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(AdminConn);
        await admin.OpenAsync();
        await DropTestDbAsync(admin);
    }
}

public class ApiTests : IClassFixture<GymApiFactory>
{
    private readonly GymApiFactory _factory;
    private readonly HttpClient _client;

    public ApiTests(GymApiFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public void ComputeDurationMinutes_MatchesDisplayedClockMinutes()
    {
        Assert.Equal(21, DateHelper.ComputeDurationMinutes("2026-12-07T22:56:55", "2026-12-07T23:17:10"));
    }

    [Fact]
    public async Task Health_ReturnsDapperPostgresOk()
    {
        var resp = await _client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("ok", json.GetProperty("status").GetString());
        Assert.Equal("aspnetcore-dapper", json.GetProperty("backend").GetString());
        Assert.Equal("postgres", json.GetProperty("database").GetString());
    }

    [Fact]
    public async Task Dashboard_RequiresAuth_AndWorksForAdmin()
    {
        var unauth = await _client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new { email = "admin@ironpulse.fit", password = "admin123" });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginJson = JsonDocument.Parse(await loginResp.Content.ReadAsStringAsync()).RootElement;
        var token = loginJson.GetProperty("token").GetString()!;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var dashResp = await _client.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
        var dashJson = JsonDocument.Parse(await dashResp.Content.ReadAsStringAsync()).RootElement;
        Assert.True(dashJson.GetProperty("kpis").GetProperty("totalMembers").GetInt32() >= 7);

        foreach (var path in new[]
        {
            "/api/public/plans",
            "/api/auth/oauth/providers",
            "/api/members",
            "/api/members/1",
            "/api/attendance",
            "/api/plans",
            "/api/settings",
            "/api/admin/queries",
            "/api/announcements",
            "/api/whatsapp/logs",
            "/api/motivation"
        })
        {
            var resp = await _client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }
    }

    [Fact]
    public async Task KioskCheckIn_AndMemberPortalJourney_WorkEndToEnd_OnPostgres()
    {
        var kioskResp = await _client.PostAsJsonAsync("/api/kiosk/check-in", new { memberCode = "GYM-1002" });
        Assert.Equal(HttpStatusCode.OK, kioskResp.StatusCode);
        var kioskJson = JsonDocument.Parse(await kioskResp.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("GYM-1002", kioskJson.GetProperty("member").GetProperty("member_code").GetString());

        var memLogin = await _client.PostAsJsonAsync("/api/auth/member-login", new { identifier = "GYM-1003", pin = "1234" });
        Assert.Equal(HttpStatusCode.OK, memLogin.StatusCode);
        var memToken = JsonDocument.Parse(await memLogin.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString()!;

        var memClient = _factory.CreateClient();
        memClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", memToken);

        var forbidden = await memClient.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await memClient.PostAsync("/api/member/check-in", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await memClient.PostAsync("/api/member/check-out", null)).StatusCode);
        var attResp = await memClient.GetAsync("/api/member/attendance");
        Assert.Equal(HttpStatusCode.OK, attResp.StatusCode);

        var plansJson = JsonDocument.Parse(await (await memClient.GetAsync("/api/member/plans")).Content.ReadAsStringAsync()).RootElement;
        var workoutId = plansJson.GetProperty("workoutItems")[0].GetProperty("id").GetInt32();
        var toggleResp = await memClient.PostAsync($"/api/member/workout-items/{workoutId}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleResp.StatusCode);

        var goalResp = await memClient.PutAsJsonAsync("/api/member/weekly-goal", new { weekly_workout_target = 6, weekly_goal_note = "Hit 6 days!" });
        Assert.Equal(HttpStatusCode.OK, goalResp.StatusCode);

        var commResp = await memClient.PostAsJsonAsync("/api/member/community", new { category = "pr", message = "Deadlift 120kg!" });
        Assert.Equal(HttpStatusCode.Created, commResp.StatusCode);

        var queryResp = await memClient.PostAsJsonAsync("/api/member/queries", new { subject = "Diet", category = "diet", message = "Protein timing?" });
        Assert.Equal(HttpStatusCode.Created, queryResp.StatusCode);
    }

    [Fact]
    public async Task SelfRegistration_And_OAuth2Sandbox_Work_OnPostgres()
    {
        var regResp = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            accountType = "member",
            full_name = "Neha Singh",
            phone = "+919911223344",
            email = "neha@example.com",
            pin = "4321",
            goal = "Flexibility"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        var dupResp = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            accountType = "member",
            full_name = "Neha Dup",
            phone = "+919911223344",
            pin = "4321"
        });
        Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);

        var oauth1 = await _client.PostAsJsonAsync("/api/auth/oauth/sandbox", new
        {
            provider = "google",
            role = "member",
            email = "oauth@example.com",
            name = "OAuth Member"
        });
        Assert.Equal(HttpStatusCode.OK, oauth1.StatusCode);
    }
}

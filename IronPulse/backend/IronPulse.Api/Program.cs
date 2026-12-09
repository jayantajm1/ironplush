using System.Text;
using IronPulse.Api.Data;
using IronPulse.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? "ironpulse-dev-secret-change-in-prod-32chars!";

var connStr = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=127.0.0.1;Port=5432;Database=ironpulse_suite;Username=postgres;Password=postgres";

builder.Services.AddSingleton<IDapperContext>(_ => new DapperContext(connStr));
builder.Services.AddHttpClient();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<WhatsAppService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<AutomationService>();
builder.Services.AddScoped<MemberPortalService>();
builder.Services.AddScoped<AuthService>();

if (!builder.Configuration.GetValue<bool>("DisableBackgroundScheduler"))
{
    builder.Services.AddHostedService<AutomationBackgroundService>();
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddCors(opt => opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler(errApp => errApp.Run(async context =>
{
    var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var status = ex switch
    {
        HttpStatusException hse => hse.StatusCode,
        KeyNotFoundException => 404,
        _ => 500
    };
    context.Response.StatusCode = status;
    await context.Response.WriteAsJsonAsync(new { error = ex?.Message ?? "Internal server error" });
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html");

if (!builder.Configuration.GetValue<bool>("SkipAutoSeed"))
{
    using var scope = app.Services.CreateScope();
    var ctx = scope.ServiceProvider.GetRequiredService<IDapperContext>();
    await DbSeeder.SeedAsync(ctx, seedDemoData: true);
}

app.Run();

public partial class Program { }

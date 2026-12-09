using System.Text;
using IronPulse.Api.Data;
using IronPulse.Api.Extensions;
using IronPulse.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret))
    throw new InvalidOperationException("Configuration 'Jwt:Secret' is required in appsettings.json.");

var connStr = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connStr))
    throw new InvalidOperationException("Configuration 'ConnectionStrings:DefaultConnection' is required in appsettings.json.");

builder.Services.AddHttpClient();
builder.Services.AddDataAccessLayer(connStr);
builder.Services.AddBusinessLogicLayer();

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

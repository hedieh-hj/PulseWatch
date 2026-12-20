using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using PulseWatch.Application;
using PulseWatch.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddPulseWatchInfrastructure(builder.Configuration);
builder.Services.AddSingleton<IAuthService, InMemoryAuthService>();
var jwtKey = Environment.GetEnvironmentVariable("PULSEWATCH_JWT_KEY") ?? builder.Configuration["Jwt:Key"] ?? "dev-only-change-this-key-to-a-long-random-secret-please";
if (!builder.Environment.IsDevelopment() && jwtKey.StartsWith("dev-only", StringComparison.Ordinal)) throw new InvalidOperationException("PULSEWATCH_JWT_KEY must be configured outside Development.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters { ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)), ValidateIssuer = false, ValidateAudience = false, ClockSkew = TimeSpan.FromSeconds(10) });
builder.Services.AddAuthorization();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHealthChecks().AddCheck("api", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());
var app = builder.Build();
app.UseExceptionHandler("/error");
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.MapHealthChecks("/api/health");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
public partial class Program { }

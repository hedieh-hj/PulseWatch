using System.Text.Json.Serialization;
using PulseWatch.Application;
using PulseWatch.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddPulseWatchInfrastructure();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHealthChecks().AddCheck("api", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());
var app = builder.Build();
app.UseExceptionHandler("/error");
app.UseHttpsRedirection();
app.MapHealthChecks("/api/health");
app.MapControllers();
app.Run();
public partial class Program { }

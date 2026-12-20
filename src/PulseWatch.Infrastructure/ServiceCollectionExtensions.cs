using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PulseWatch.Application;

namespace PulseWatch.Infrastructure;
public static class ServiceCollectionExtensions { public static IServiceCollection AddPulseWatchInfrastructure(this IServiceCollection services, IConfiguration configuration) { var useDatabase = string.Equals(configuration["PulseWatch:UseDatabase"], "true", StringComparison.OrdinalIgnoreCase) || string.Equals(Environment.GetEnvironmentVariable("PULSEWATCH_USE_DATABASE"), "true", StringComparison.OrdinalIgnoreCase); if (useDatabase) { services.AddDbContextFactory<PulseWatchDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("PulseWatch") ?? Environment.GetEnvironmentVariable("PULSEWATCH_DATABASE"))); services.AddSingleton<IMonitorStore, EfMonitorStore>(); } else services.AddSingleton<IMonitorStore, InMemoryMonitorStore>(); services.AddSingleton<IClock, SystemClock>(); services.AddSingleton<MonitorCheckService>(); services.AddHttpClient("monitor", client => { client.DefaultRequestHeaders.UserAgent.ParseAdd("PulseWatch/0.1"); client.MaxResponseContentBufferSize = 64 * 1024; }); return services; } }

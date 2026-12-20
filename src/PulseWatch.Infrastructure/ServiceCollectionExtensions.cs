using Microsoft.Extensions.DependencyInjection;
using PulseWatch.Application;

namespace PulseWatch.Infrastructure;
public static class ServiceCollectionExtensions { public static IServiceCollection AddPulseWatchInfrastructure(this IServiceCollection services) { services.AddSingleton<IMonitorStore, InMemoryMonitorStore>(); services.AddSingleton<IClock, SystemClock>(); services.AddSingleton<MonitorCheckService>(); services.AddHttpClient("monitor", client => { client.DefaultRequestHeaders.UserAgent.ParseAdd("PulseWatch/0.1"); client.MaxResponseContentBufferSize = 64 * 1024; }); return services; } }

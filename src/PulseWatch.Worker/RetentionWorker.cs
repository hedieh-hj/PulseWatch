using PulseWatch.Application;

namespace PulseWatch.Worker;
public sealed class RetentionWorker : BackgroundService
{
    private readonly IMonitorStore _store; private readonly ILogger<RetentionWorker> _logger; private readonly IConfiguration _configuration;
    public RetentionWorker(IMonitorStore store, ILogger<RetentionWorker> logger, IConfiguration configuration) { _store = store; _logger = logger; _configuration = configuration; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    { var days = int.TryParse(_configuration["PulseWatch:CheckRetentionDays"], out var configured) ? Math.Clamp(configured, 1, 3650) : 90; using var timer = new PeriodicTimer(TimeSpan.FromHours(24)); do { var removed = _store.DeleteChecksOlderThan(DateTime.UtcNow.AddDays(-days), 1000); if (removed > 0) _logger.LogInformation("Removed {Count} expired check results", removed); } while (await timer.WaitForNextTickAsync(stoppingToken)); }
}

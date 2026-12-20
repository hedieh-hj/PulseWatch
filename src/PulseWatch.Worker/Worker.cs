using PulseWatch.Application;

namespace PulseWatch.Worker;
public sealed class Worker : BackgroundService
{
    private readonly IMonitorStore _store; private readonly MonitorCheckService _checks;
    public Worker(IMonitorStore store, MonitorCheckService checks) { _store = store; _checks = checks; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    { while (!stoppingToken.IsCancellationRequested) { foreach (var monitor in _store.Monitors.Where(x => x.IsEnabled && x.NextCheckAtUtc <= DateTime.UtcNow).ToArray()) await _checks.ExecuteAsync(monitor, stoppingToken); await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } }
}

using PulseWatch.Application;

namespace PulseWatch.Worker;
public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger; private readonly IMonitorStore _store; private readonly IHttpClientFactory _http;
    public Worker(ILogger<Worker> logger, IMonitorStore store, IHttpClientFactory http) { _logger = logger; _store = store; _http = http; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    { while (!stoppingToken.IsCancellationRequested) { foreach (var monitor in _store.Monitors.Where(x => x.IsEnabled && x.NextCheckAtUtc <= DateTime.UtcNow).ToArray()) await CheckAsync(monitor, stoppingToken); await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } }
    private async Task CheckAsync(PulseWatch.Domain.Monitor monitor, CancellationToken token)
    { var started = DateTime.UtcNow; try { using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(monitor.TimeoutSeconds)); using var request = new HttpRequestMessage(new HttpMethod(monitor.HttpMethod.ToString().ToUpperInvariant()), monitor.Url); using var response = await _http.CreateClient("monitor").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token); var duration = (long)(DateTime.UtcNow - started).TotalMilliseconds; var success = monitor.ExpectedStatusCodes.Contains((int)response.StatusCode); monitor.RecordSuccess(!success && duration > (monitor.ResponseTimeThresholdMs ?? int.MaxValue), DateTime.UtcNow); _logger.LogInformation("Monitor check {MonitorId} completed in {Duration}ms with {StatusCode}", monitor.Id, duration, (int)response.StatusCode); } catch (OperationCanceledException) when (!token.IsCancellationRequested) { monitor.RecordFailure(DateTime.UtcNow); _logger.LogWarning("Monitor check {MonitorId} timed out", monitor.Id); } catch (HttpRequestException ex) { monitor.RecordFailure(DateTime.UtcNow); _logger.LogWarning(ex, "Monitor check {MonitorId} failed", monitor.Id); } finally { monitor.ScheduleNext(DateTime.UtcNow.AddSeconds(monitor.IntervalSeconds)); } }
}

using PulseWatch.Domain;
using Microsoft.Extensions.Logging;
using DomainMonitor = PulseWatch.Domain.Monitor;

namespace PulseWatch.Application;

public interface IClock { DateTime UtcNow { get; } }
public interface IRealtimePublisher { Task PublishMonitorChangedAsync(DomainMonitor monitor, CheckResult result, CancellationToken token); }
public sealed class NullRealtimePublisher : IRealtimePublisher { public Task PublishMonitorChangedAsync(DomainMonitor _, CheckResult __, CancellationToken ___) => Task.CompletedTask; }
public sealed class SystemClock : IClock { public DateTime UtcNow => DateTime.UtcNow; }
public interface IMonitorStore { IReadOnlyCollection<DomainMonitor> Monitors { get; } IReadOnlyCollection<CheckResult> Checks { get; } IReadOnlyCollection<Incident> Incidents { get; } void Add(DomainMonitor monitor); void Add(CheckResult result); void Add(Incident incident); void Save(DomainMonitor monitor); void Save(Incident incident); int DeleteChecksOlderThan(DateTime cutoffUtc, int batchSize); }
public sealed class InMemoryMonitorStore : IMonitorStore
{ private readonly List<DomainMonitor> _monitors = new(); private readonly List<CheckResult> _checks = new(); private readonly List<Incident> _incidents = new(); public IReadOnlyCollection<DomainMonitor> Monitors => _monitors; public IReadOnlyCollection<CheckResult> Checks => _checks; public IReadOnlyCollection<Incident> Incidents => _incidents; public void Add(DomainMonitor x) => _monitors.Add(x); public void Add(CheckResult x) => _checks.Add(x); public void Add(Incident x) => _incidents.Add(x); public void Save(DomainMonitor _) { } public void Save(Incident _) { } public int DeleteChecksOlderThan(DateTime cutoffUtc, int batchSize) { var old = _checks.Where(x => x.CheckedAtUtc < cutoffUtc).Take(batchSize).ToArray(); foreach (var item in old) _checks.Remove(item); return old.Length; } }

public sealed class MonitorCheckService
{
    private readonly IMonitorStore _store; private readonly IHttpClientFactory _http; private readonly IClock _clock; private readonly ILogger<MonitorCheckService> _logger; private readonly IRealtimePublisher _realtime;
    public MonitorCheckService(IMonitorStore store, IHttpClientFactory http, IClock clock, ILogger<MonitorCheckService> logger, IRealtimePublisher realtime) { _store = store; _http = http; _clock = clock; _logger = logger; _realtime = realtime; }

    public async Task<CheckResult> ExecuteAsync(DomainMonitor monitor, CancellationToken token)
    {
        var started = _clock.UtcNow; CheckResult result;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(monitor.TimeoutSeconds));
            using var request = new HttpRequestMessage(new HttpMethod(monitor.HttpMethod.ToString().ToUpperInvariant()), monitor.Url);
            using var response = await _http.CreateClient("monitor").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var body = monitor.HttpMethod == HttpMethodKind.Head ? string.Empty : await response.Content.ReadAsStringAsync(timeout.Token);
            var duration = (long)(_clock.UtcNow - started).TotalMilliseconds; var statusOk = monitor.ExpectedStatusCodes.Contains((int)response.StatusCode);
            var textOk = string.IsNullOrWhiteSpace(monitor.ExpectedResponseText) || body.Contains(monitor.ExpectedResponseText, StringComparison.Ordinal);
            var slow = monitor.ResponseTimeThresholdMs is not null && duration > monitor.ResponseTimeThresholdMs.Value;
            var success = statusOk && textOk; var reason = !statusOk ? FailureReason.InvalidStatusCode : !textOk ? FailureReason.ResponseTextMismatch : slow ? FailureReason.SlowResponse : FailureReason.None;
            if (success) monitor.RecordSuccess(slow, _clock.UtcNow); else monitor.RecordFailure(_clock.UtcNow);
            result = new CheckResult(Guid.NewGuid(), monitor.Id, started, _clock.UtcNow, (int)response.StatusCode, duration, success, reason, success ? null : reason.ToString(), null, null);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        { monitor.RecordFailure(_clock.UtcNow); result = Failure(monitor, started, FailureReason.Timeout, "The request timed out."); }
        catch (HttpRequestException ex)
        { monitor.RecordFailure(_clock.UtcNow); result = Failure(monitor, started, FailureReason.ConnectionFailure, ex.Message); }
        catch (Exception ex) when (ex is UriFormatException || ex is System.Net.Sockets.SocketException)
        { monitor.RecordFailure(_clock.UtcNow); result = Failure(monitor, started, FailureReason.DnsFailure, ex.Message); }
        _store.Add(result); UpdateIncident(monitor, result); monitor.ScheduleNext(_clock.UtcNow.AddSeconds(monitor.IntervalSeconds)); _store.Save(monitor); await _realtime.PublishMonitorChangedAsync(monitor, result, token);
        _logger.LogInformation("Monitor check {MonitorId} completed with {Result} in {Duration}ms", monitor.Id, result.IsSuccess ? "success" : result.FailureReason.ToString(), result.DurationMs);
        return result;
    }

    private CheckResult Failure(DomainMonitor monitor, DateTime started, FailureReason reason, string message) => new(Guid.NewGuid(), monitor.Id, started, _clock.UtcNow, null, (long)(_clock.UtcNow - started).TotalMilliseconds, false, reason, message.Length > 240 ? message[..240] : message, null, null);
    private void UpdateIncident(DomainMonitor monitor, CheckResult result)
    {
        var active = _store.Incidents.FirstOrDefault(x => x.MonitorId == monitor.Id && x.Status != IncidentStatus.Resolved);
        if (monitor.Status == MonitorStatus.Down && !result.IsSuccess)
        { if (active is null) _store.Add(new Incident { MonitorId = monitor.Id, FailureReason = result.FailureReason, FailureMessage = result.FailureMessage, StartedAtUtc = result.CompletedAtUtc }); else { active.AddFailure(result.CompletedAtUtc); _store.Save(active); } }
        else if (active is not null && monitor.Status is MonitorStatus.Up or MonitorStatus.Degraded) { active.Resolve(result.CompletedAtUtc); _store.Save(active); }
    }
}

namespace PulseWatch.Domain;

public enum MonitorStatus { Pending, Up, Degraded, Down, Paused }
public enum HttpMethodKind { Get, Head, Post }
public enum FailureReason { None, Timeout, ConnectionFailure, DnsFailure, InvalidStatusCode, ResponseTextMismatch, SlowResponse, SslError, Unknown }
public enum IncidentStatus { Open, Acknowledged, Resolved }
public enum NotificationChannelType { Email, Webhook }

public sealed class Monitor
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid OwnerId { get; init; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Uri Url { get; private set; } = new("https://example.com");
    public HttpMethodKind HttpMethod { get; private set; }
    public int IntervalSeconds { get; private set; } = 60;
    public int TimeoutSeconds { get; private set; } = 10;
    public IReadOnlySet<int> ExpectedStatusCodes { get; private set; } = new HashSet<int> { 200 };
    public string? ExpectedResponseText { get; private set; }
    public int? ResponseTimeThresholdMs { get; private set; }
    public bool FollowRedirects { get; private set; } = true;
    public bool IsEnabled { get; private set; } = true;
    public MonitorStatus Status { get; private set; } = MonitorStatus.Pending;
    public int FailureThreshold { get; private set; } = 3;
    public int RecoveryThreshold { get; private set; } = 2;
    public int ConsecutiveFailures { get; private set; }
    public int ConsecutiveSuccesses { get; private set; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime NextCheckAtUtc { get; private set; } = DateTime.UtcNow;

    public Monitor(Guid ownerId, string name, Uri url, HttpMethodKind method = HttpMethodKind.Get)
    {
        if (ownerId == Guid.Empty) throw new ArgumentException("Owner is required.", nameof(ownerId));
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120) throw new ArgumentException("Name is required and must be at most 120 characters.", nameof(name));
        Url = SsrfGuard.Validate(url);
        Name = name.Trim(); OwnerId = ownerId; HttpMethod = method;
    }

    public void Configure(int intervalSeconds, int timeoutSeconds, IEnumerable<int> statuses, string? responseText, int? thresholdMs, bool followRedirects, int failureThreshold = 3, int recoveryThreshold = 2)
    {
        if (!new[] { 30, 60, 120, 300, 600, 900, 1800, 3600 }.Contains(intervalSeconds)) throw new ArgumentOutOfRangeException(nameof(intervalSeconds));
        if (timeoutSeconds is < 1 or > 120) throw new ArgumentOutOfRangeException(nameof(timeoutSeconds));
        if (failureThreshold < 1 || recoveryThreshold < 1) throw new ArgumentOutOfRangeException(nameof(failureThreshold));
        var codes = statuses.ToHashSet(); if (codes.Count == 0 || codes.Any(x => x is < 100 or > 599)) throw new ArgumentException("At least one valid status code is required.", nameof(statuses));
        if (HttpMethod == HttpMethodKind.Post && string.IsNullOrWhiteSpace(responseText)) { /* JSON body is optional */ }
        IntervalSeconds = intervalSeconds; TimeoutSeconds = timeoutSeconds; ExpectedStatusCodes = codes; ExpectedResponseText = responseText;
        ResponseTimeThresholdMs = thresholdMs; FollowRedirects = followRedirects; FailureThreshold = failureThreshold; RecoveryThreshold = recoveryThreshold; Touch();
    }

    public void Pause() { IsEnabled = false; Status = MonitorStatus.Paused; Touch(); }
    public void Resume() { IsEnabled = true; Status = MonitorStatus.Pending; NextCheckAtUtc = DateTime.UtcNow; Touch(); }
    public void ScheduleNext(DateTime utc) => NextCheckAtUtc = utc;
    public void RecordSuccess(bool degraded, DateTime utc) { ConsecutiveFailures = 0; ConsecutiveSuccesses++; if (ConsecutiveSuccesses >= RecoveryThreshold || Status == MonitorStatus.Pending) Status = degraded ? MonitorStatus.Degraded : MonitorStatus.Up; Touch(utc); }
    public void RecordFailure(DateTime utc) { ConsecutiveSuccesses = 0; ConsecutiveFailures++; if (ConsecutiveFailures >= FailureThreshold) Status = MonitorStatus.Down; Touch(utc); }
    private void Touch(DateTime? utc = null) => UpdatedAtUtc = utc ?? DateTime.UtcNow;
}

public sealed record CheckResult(Guid Id, Guid MonitorId, DateTime StartedAtUtc, DateTime CompletedAtUtc, int? StatusCode, long DurationMs, bool IsSuccess, FailureReason FailureReason, string? FailureMessage, string? DestinationIp, DateTime? SslExpiresAtUtc)
{ public DateTime CheckedAtUtc => CompletedAtUtc; }

public sealed class Incident
{
    public Guid Id { get; init; } = Guid.NewGuid(); public Guid MonitorId { get; init; }
    public DateTime StartedAtUtc { get; init; } = DateTime.UtcNow; public DateTime? ResolvedAtUtc { get; private set; }
    public IncidentStatus Status { get; private set; } = IncidentStatus.Open; public FailureReason FailureReason { get; init; }
    public string? FailureMessage { get; init; } public int FailedCheckCount { get; private set; } = 1; public DateTime LastCheckedAtUtc { get; private set; }
    public TimeSpan? Duration => ResolvedAtUtc is null ? null : ResolvedAtUtc - StartedAtUtc;
    public void AddFailure(DateTime utc) { FailedCheckCount++; LastCheckedAtUtc = utc; }
    public void Acknowledge() { if (Status == IncidentStatus.Open) Status = IncidentStatus.Acknowledged; }
    public void Resolve(DateTime utc) { if (Status != IncidentStatus.Resolved) { ResolvedAtUtc = utc; LastCheckedAtUtc = utc; Status = IncidentStatus.Resolved; } }
}

public sealed class NotificationChannel
{ public Guid Id { get; init; } = Guid.NewGuid(); public Guid OwnerId { get; init; } public string Name { get; init; } = string.Empty; public NotificationChannelType Type { get; init; } public string Endpoint { get; init; } = string.Empty; public bool IsEnabled { get; private set; } = true; public void Disable() => IsEnabled = false; }
public sealed record NotificationDelivery(Guid Id, Guid ChannelId, Guid? IncidentId, DateTime AttemptedAtUtc, bool Succeeded, string? ErrorMessage);
public sealed class StatusPage { public Guid Id { get; init; } = Guid.NewGuid(); public Guid OwnerId { get; init; } public string Title { get; init; } = string.Empty; public string? Description { get; init; } public string PublicSlug { get; init; } = string.Empty; public bool IsEnabled { get; private set; } public List<Guid> MonitorIds { get; init; } = new(); public void Enable() => IsEnabled = true; public void Disable() => IsEnabled = false; }

public static class UptimeCalculator
{ public static double Percentage(IEnumerable<CheckResult> checks) { var completed = checks.ToArray(); return completed.Length == 0 ? 0 : Math.Round(completed.Count(x => x.IsSuccess) * 100d / completed.Length, 3); } }

public static class SsrfGuard
{
    public static Uri Validate(Uri uri)
    {
        if (!uri.IsAbsoluteUri || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) throw new ArgumentException("Only HTTP and HTTPS URLs are allowed.");
        if (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Loopback destinations are not allowed.");
        if (uri.Port is not (-1 or 80 or 443)) throw new ArgumentException("The destination port is not allowed.");
        if (System.Net.IPAddress.TryParse(uri.Host, out var ip) && IsPrivate(ip)) throw new ArgumentException("Private or reserved destinations are not allowed.");
        return uri;
    }
    private static bool IsPrivate(System.Net.IPAddress ip)
    { var b = ip.GetAddressBytes(); if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) return b[0] == 10 || b[0] == 127 || (b[0] == 169 && b[1] == 254) || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168) || b[0] == 0 || b[0] >= 224; return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || System.Net.IPAddress.IsLoopback(ip) || ip.Equals(System.Net.IPAddress.IPv6Any); }
}

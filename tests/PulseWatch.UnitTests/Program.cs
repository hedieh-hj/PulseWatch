using PulseWatch.Domain;
using DomainMonitor = PulseWatch.Domain.Monitor;

static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
static void AssertThrows(Action action, string message) { try { action(); } catch (ArgumentException) { return; } throw new Exception(message); }
var owner = Guid.NewGuid();
var monitor = new DomainMonitor(owner, "api", new Uri("https://example.com"));
monitor.Configure(60, 10, new[] { 200 }, null, 1000, true);
monitor.RecordFailure(DateTime.UtcNow); monitor.RecordFailure(DateTime.UtcNow); Assert(monitor.Status == MonitorStatus.Pending, "Monitor must not go down before threshold.");
monitor.RecordFailure(DateTime.UtcNow); Assert(monitor.Status == MonitorStatus.Down, "Monitor must go down at threshold.");
monitor.RecordSuccess(false, DateTime.UtcNow); monitor.RecordSuccess(false, DateTime.UtcNow); Assert(monitor.Status == MonitorStatus.Up, "Monitor must recover at threshold.");
AssertThrows(() => new DomainMonitor(owner, "private", new Uri("http://127.0.0.1")), "SSRF loopback was accepted.");
var checks = new[] { new CheckResult(Guid.NewGuid(), monitor.Id, DateTime.UtcNow, DateTime.UtcNow, 200, 10, true, FailureReason.None, null, null, null), new CheckResult(Guid.NewGuid(), monitor.Id, DateTime.UtcNow, DateTime.UtcNow, 500, 10, false, FailureReason.InvalidStatusCode, "bad", null, null) };
Assert(UptimeCalculator.Percentage(checks) == 50, "Uptime calculation is incorrect.");
Console.WriteLine("PulseWatch unit checks passed.");

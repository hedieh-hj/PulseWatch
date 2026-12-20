using PulseWatch.Domain;
using DomainMonitor = PulseWatch.Domain.Monitor;

namespace PulseWatch.Application;

public interface IClock { DateTime UtcNow { get; } }
public sealed class SystemClock : IClock { public DateTime UtcNow => DateTime.UtcNow; }
public interface IMonitorStore { IReadOnlyCollection<DomainMonitor> Monitors { get; } IReadOnlyCollection<CheckResult> Checks { get; } IReadOnlyCollection<Incident> Incidents { get; } void Add(DomainMonitor monitor); void Add(CheckResult result); void Add(Incident incident); }
public sealed class InMemoryMonitorStore : IMonitorStore
{ private readonly List<DomainMonitor> _monitors = new(); private readonly List<CheckResult> _checks = new(); private readonly List<Incident> _incidents = new(); public IReadOnlyCollection<DomainMonitor> Monitors => _monitors; public IReadOnlyCollection<CheckResult> Checks => _checks; public IReadOnlyCollection<Incident> Incidents => _incidents; public void Add(DomainMonitor x) => _monitors.Add(x); public void Add(CheckResult x) => _checks.Add(x); public void Add(Incident x) => _incidents.Add(x); }

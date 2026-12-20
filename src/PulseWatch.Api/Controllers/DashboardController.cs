using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PulseWatch.Application;
using PulseWatch.Domain;
using Microsoft.AspNetCore.RateLimiting;

namespace PulseWatch.Api.Controllers;
[ApiController, Authorize, EnableRateLimiting("api"), Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly IMonitorStore _store; public DashboardController(IMonitorStore store) => _store = store;
    [HttpGet]
    public IActionResult Get(CancellationToken _)
    { var monitors = _store.Monitors; var checks = _store.Checks; return Ok(new { total = monitors.Count, up = monitors.Count(x => x.Status == MonitorStatus.Up), down = monitors.Count(x => x.Status == MonitorStatus.Down), degraded = monitors.Count(x => x.Status == MonitorStatus.Degraded), paused = monitors.Count(x => x.Status == MonitorStatus.Paused), openIncidents = _store.Incidents.Count(x => x.Status != IncidentStatus.Resolved), averageResponseTimeMs = checks.Count == 0 ? 0 : Math.Round(checks.Average(x => x.DurationMs), 2), uptime = UptimeCalculator.Percentage(checks), latestChecks = checks.OrderByDescending(x => x.CheckedAtUtc).Take(20) }); }
}

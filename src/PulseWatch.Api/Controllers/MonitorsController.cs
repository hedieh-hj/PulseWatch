using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using PulseWatch.Api;
using PulseWatch.Application;
using PulseWatch.Domain;
using DomainMonitor = PulseWatch.Domain.Monitor;

namespace PulseWatch.Api.Controllers;

[ApiController, Authorize, EnableRateLimiting("api"), Route("api/monitors")]
public sealed class MonitorsController : ControllerBase
{
    private readonly IMonitorStore _store;
    private readonly MonitorCheckService _checks;
    public MonitorsController(IMonitorStore store, MonitorCheckService checks) { _store = store; _checks = checks; }

    [HttpGet]
    public IActionResult List([FromQuery] string? search, [FromQuery] MonitorStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    { page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100); var query = _store.Monitors.AsEnumerable(); if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || x.Url.ToString().Contains(search, StringComparison.OrdinalIgnoreCase)); if (status.HasValue) query = query.Where(x => x.Status == status); var items = query.Skip((page - 1) * pageSize).Take(pageSize); return Ok(new { page, pageSize, total = query.Count(), items }); }

    [HttpPost]
    public IActionResult Create(CreateMonitorRequest request)
    { if (!User.TryGetUserId(out var ownerId)) return Unauthorized(); try { var monitor = new DomainMonitor(ownerId, request.Name, new Uri(request.Url), request.HttpMethod); monitor.Configure(request.IntervalSeconds, request.TimeoutSeconds, request.ExpectedStatusCodes ?? new[] { 200 }, request.ExpectedResponseText, request.ResponseTimeThresholdMs, request.FollowRedirects, request.FailureThreshold, request.RecoveryThreshold); _store.Add(monitor); return Created($"/api/monitors/{monitor.Id}", monitor); } catch (ArgumentException ex) { return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["request"] = new[] { ex.Message } })); } }

    [HttpGet("{id:guid}")] public IActionResult Get(Guid id) => _store.Monitors.FirstOrDefault(x => x.Id == id) is { } monitor ? Ok(monitor) : NotFound();
    [HttpPost("{id:guid}/pause")] public IActionResult Pause(Guid id) { var monitor = _store.Monitors.FirstOrDefault(x => x.Id == id); if (monitor is null) return NotFound(); monitor.Pause(); _store.Save(monitor); return Ok(monitor); }
    [HttpPost("{id:guid}/resume")] public IActionResult Resume(Guid id) { var monitor = _store.Monitors.FirstOrDefault(x => x.Id == id); if (monitor is null) return NotFound(); monitor.Resume(); _store.Save(monitor); return Ok(monitor); }
    [HttpGet("{id:guid}/checks")] public IActionResult Checks(Guid id) => Ok(_store.Checks.Where(x => x.MonitorId == id).OrderByDescending(x => x.CheckedAtUtc).Take(100));
    [HttpGet("{id:guid}/uptime")] public IActionResult Uptime(Guid id) => Ok(new { monitorId = id, percentage = UptimeCalculator.Percentage(_store.Checks.Where(x => x.MonitorId == id)) });
    [HttpPost("{id:guid}/check-now")] public async Task<IActionResult> CheckNow(Guid id, CancellationToken token) { var monitor = _store.Monitors.FirstOrDefault(x => x.Id == id); return monitor is null ? NotFound() : Ok(await _checks.ExecuteAsync(monitor, token)); }
    [HttpGet("{id:guid}/ssl")] public async Task<IActionResult> Ssl(Guid id, [FromServices] SslCertificateChecker ssl, CancellationToken token) { var monitor = _store.Monitors.FirstOrDefault(x => x.Id == id); return monitor is null ? NotFound() : Ok(await ssl.CheckAsync(monitor.Url, token)); }
}

public sealed record CreateMonitorRequest(string Name, string Url, HttpMethodKind HttpMethod = HttpMethodKind.Get, int IntervalSeconds = 60, int TimeoutSeconds = 10, int[]? ExpectedStatusCodes = null, string? ExpectedResponseText = null, int? ResponseTimeThresholdMs = null, bool FollowRedirects = true, int FailureThreshold = 3, int RecoveryThreshold = 2);

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PulseWatch.Api;
using PulseWatch.Application;
using PulseWatch.Domain;

namespace PulseWatch.Api.Controllers;
[ApiController, Route("api/status-pages")]
public sealed class StatusPagesController : ControllerBase
{
    private readonly IStatusPageStore _pages; private readonly IMonitorStore _monitors;
    public StatusPagesController(IStatusPageStore pages, IMonitorStore monitors) { _pages = pages; _monitors = monitors; }
    [Authorize, HttpGet] public IActionResult List() => User.TryGetUserId(out var id) ? Ok(_pages.Pages.Where(x => x.OwnerId == id)) : Unauthorized();
    [Authorize, HttpPost] public IActionResult Create(CreateStatusPageRequest request) { if (!User.TryGetUserId(out var owner)) return Unauthorized(); var slug = string.IsNullOrWhiteSpace(request.PublicSlug) ? Guid.NewGuid().ToString("N") : request.PublicSlug.Trim().ToLowerInvariant(); if (_pages.Pages.Any(x => x.PublicSlug == slug)) return Conflict(new { error = "Public slug already exists." }); var page = new StatusPage { OwnerId = owner, Title = request.Title, Description = request.Description, PublicSlug = slug, MonitorIds = request.MonitorIds.Distinct().ToList() }; page.Enable(); _pages.Add(page); return Created($"/api/status-pages/{page.Id}", page); }
    [AllowAnonymous, HttpGet("public/{slug}")] public IActionResult Public(string slug) { var page = _pages.Pages.FirstOrDefault(x => x.IsEnabled && x.PublicSlug == slug); if (page is null) return NotFound(); var monitors = _monitors.Monitors.Where(x => page.MonitorIds.Contains(x.Id)).Select(x => new { x.Name, x.Status, x.UpdatedAtUtc }); var incidents = _monitors.Incidents.Where(x => page.MonitorIds.Contains(x.MonitorId) && x.Status != IncidentStatus.Resolved).Select(x => new { x.Id, x.MonitorId, x.Status, x.StartedAtUtc, x.FailureReason }); return Ok(new { page.Title, page.Description, page.PublicSlug, monitors, incidents, updatedAtUtc = DateTime.UtcNow }); }
}
public sealed record CreateStatusPageRequest(string Title, string? Description, string? PublicSlug, Guid[] MonitorIds);

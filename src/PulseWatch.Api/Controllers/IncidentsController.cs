using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PulseWatch.Application;
using PulseWatch.Domain;
using Microsoft.AspNetCore.RateLimiting;

namespace PulseWatch.Api.Controllers;
[ApiController, Authorize, EnableRateLimiting("api"), Route("api/incidents")]
public sealed class IncidentsController : ControllerBase
{
    private readonly IMonitorStore _store; public IncidentsController(IMonitorStore store) => _store = store;
    [HttpGet] public IActionResult List([FromQuery] IncidentStatus? status) => Ok(status is null ? _store.Incidents : _store.Incidents.Where(x => x.Status == status));
    [HttpPost("{id:guid}/acknowledge")] public IActionResult Acknowledge(Guid id) { var incident = _store.Incidents.FirstOrDefault(x => x.Id == id); if (incident is null) return NotFound(); incident.Acknowledge(); _store.Save(incident); return Ok(incident); }
}

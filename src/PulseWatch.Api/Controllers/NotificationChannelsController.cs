using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PulseWatch.Api;
using PulseWatch.Application;
using PulseWatch.Domain;
using Microsoft.AspNetCore.RateLimiting;

namespace PulseWatch.Api.Controllers;
[ApiController, Authorize, EnableRateLimiting("api"), Route("api/notification-channels")]
public sealed class NotificationChannelsController : ControllerBase
{
    private readonly INotificationStore _store; public NotificationChannelsController(INotificationStore store) => _store = store;
    [HttpGet] public IActionResult List() => User.TryGetUserId(out var id) ? Ok(_store.Channels.Where(x => x.OwnerId == id).Select(x => new { x.Id, x.Name, x.Type, x.IsEnabled, endpoint = x.Type == NotificationChannelType.Webhook ? "configured" : "configured" })) : Unauthorized();
    [HttpPost] public IActionResult Create(CreateChannelRequest request) { if (!User.TryGetUserId(out var id)) return Unauthorized(); if (request.Type == NotificationChannelType.Webhook) { if (!Uri.TryCreate(request.Endpoint, UriKind.Absolute, out var uri) || uri.Scheme != "https") return BadRequest(new { error = "Webhook endpoint must use HTTPS." }); } var channel = new NotificationChannel { OwnerId = id, Name = request.Name, Type = request.Type, Endpoint = request.Endpoint }; _store.Add(channel); return Created($"/api/notification-channels/{channel.Id}", new { channel.Id, channel.Name, channel.Type, channel.IsEnabled }); }
}
public sealed record CreateChannelRequest(string Name, NotificationChannelType Type, string Endpoint);

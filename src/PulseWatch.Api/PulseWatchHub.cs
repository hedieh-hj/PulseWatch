using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PulseWatch.Application;
using PulseWatch.Domain;
using DomainMonitor = PulseWatch.Domain.Monitor;

namespace PulseWatch.Api;
[Authorize]
public sealed class PulseWatchHub : Hub { }
public sealed class SignalRRealtimePublisher : IRealtimePublisher
{
    private readonly IHubContext<PulseWatchHub> _hub; public SignalRRealtimePublisher(IHubContext<PulseWatchHub> hub) => _hub = hub;
    public Task PublishMonitorChangedAsync(DomainMonitor monitor, CheckResult result, CancellationToken token) => _hub.Clients.All.SendAsync("monitor.changed", new { monitorId = monitor.Id, monitor.Status, result }, token);
}

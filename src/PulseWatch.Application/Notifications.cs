using PulseWatch.Domain;
using System.Net.Http.Json;

namespace PulseWatch.Application;
public interface INotificationStore { IReadOnlyCollection<NotificationChannel> Channels { get; } IReadOnlyCollection<NotificationDelivery> Deliveries { get; } void Add(NotificationChannel channel); void Add(NotificationDelivery delivery); }
public sealed class InMemoryNotificationStore : INotificationStore
{ private readonly List<NotificationChannel> _channels = new(); private readonly List<NotificationDelivery> _deliveries = new(); public IReadOnlyCollection<NotificationChannel> Channels => _channels; public IReadOnlyCollection<NotificationDelivery> Deliveries => _deliveries; public void Add(NotificationChannel x) => _channels.Add(x); public void Add(NotificationDelivery x) => _deliveries.Add(x); }
public sealed class WebhookNotificationSender
{
    private readonly INotificationStore _store; private readonly IHttpClientFactory _http; private readonly IClock _clock;
    public WebhookNotificationSender(INotificationStore store, IHttpClientFactory http, IClock clock) { _store = store; _http = http; _clock = clock; }
    public async Task SendAsync(NotificationChannel channel, string eventName, object payload, Guid? incidentId, CancellationToken token)
    { var success = false; string? error = null; try { if (channel.Type != NotificationChannelType.Webhook) throw new InvalidOperationException("Only webhook delivery is enabled in this adapter."); using var request = new HttpRequestMessage(HttpMethod.Post, channel.Endpoint) { Content = JsonContent.Create(new { @event = eventName, occurredAtUtc = _clock.UtcNow, data = payload }) }; using var response = await _http.CreateClient("monitor").SendAsync(request, token); success = response.IsSuccessStatusCode; if (!success) error = $"HTTP {(int)response.StatusCode}"; } catch (Exception ex) { error = ex.Message[..Math.Min(ex.Message.Length, 240)]; } _store.Add(new NotificationDelivery(Guid.NewGuid(), channel.Id, incidentId, _clock.UtcNow, success, error)); }
}

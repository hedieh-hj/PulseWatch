using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using PulseWatch.Domain;

namespace PulseWatch.Application;
public interface IStatusPageStore { IReadOnlyCollection<StatusPage> Pages { get; } void Add(StatusPage page); }
public sealed class InMemoryStatusPageStore : IStatusPageStore { private readonly List<StatusPage> _pages = new(); public IReadOnlyCollection<StatusPage> Pages => _pages; public void Add(StatusPage page) => _pages.Add(page); }
public sealed record SslCheckResult(bool IsHttps, bool IsValid, DateTime? ExpiresAtUtc, int? DaysRemaining, string? Subject, string? Error);
public sealed class SslCertificateChecker
{
    public async Task<SslCheckResult> CheckAsync(Uri url, CancellationToken token)
    {
        if (url.Scheme != Uri.UriSchemeHttps) return new(false, true, null, null, null, null);
        X509Certificate2? certificate = null; using var handler = new HttpClientHandler(); handler.ServerCertificateCustomValidationCallback = (_, cert, _, errors) => { if (cert is not null) certificate = new X509Certificate2(cert); return errors == SslPolicyErrors.None; };
        try { using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) }; using var request = new HttpRequestMessage(HttpMethod.Head, url); using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token); if (certificate is null) return new(true, false, null, null, null, "Certificate was not presented."); var expires = certificate.NotAfter.ToUniversalTime(); return new(true, true, expires, (int)Math.Floor((expires - DateTime.UtcNow).TotalDays), certificate.Subject, null); } catch (Exception ex) { return new(true, false, certificate?.NotAfter.ToUniversalTime(), certificate is null ? null : (int)Math.Floor((certificate.NotAfter.ToUniversalTime() - DateTime.UtcNow).TotalDays), certificate?.Subject, ex.Message[..Math.Min(240, ex.Message.Length)]); }
    }
}

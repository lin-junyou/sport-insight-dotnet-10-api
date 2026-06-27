namespace SportInsight.Service.Turnstile;

public interface ITurnstileService
{
    Task<bool> VerifyAsync(string token, string? remoteIp, CancellationToken ct = default);
}

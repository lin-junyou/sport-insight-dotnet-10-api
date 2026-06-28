using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace SportInsight.Service.Turnstile;

public class TurnstileService(HttpClient http, IOptions<TurnstileOptions> options)
    : ITurnstileService
{
    private readonly TurnstileOptions _opts = options.Value;

    public async Task<bool> VerifyAsync(
        string token,
        string? remoteIp,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        if (string.IsNullOrWhiteSpace(_opts.SecretKey))
            return false;

        var form = new List<KeyValuePair<string, string>>
        {
            new("secret", _opts.SecretKey),
            new("response", token),
        };
        if (!string.IsNullOrEmpty(remoteIp))
            form.Add(new("remoteip", remoteIp));

        using var resp = await http.PostAsync(
            "turnstile/v0/siteverify",
            new FormUrlEncodedContent(form),
            ct
        );
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<TurnstileResult>(ct);
        return result?.Success ?? false;
    }

    private sealed record TurnstileResult([property: JsonPropertyName("success")] bool Success);
}

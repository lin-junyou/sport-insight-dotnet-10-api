using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SportInsight.Service.Deploy;

public class DeployHookService(
    HttpClient http,
    IOptions<DeployHookOptions> options,
    ILogger<DeployHookService> logger
) : IDeployHookService
{
    private readonly DeployHookOptions _opts = options.Value;

    public async Task TriggerAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(_opts.Url))
            return;

        try
        {
            await http.PostAsync(_opts.Url, null, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Deploy hook POST failed; continuing without error.");
        }
    }
}

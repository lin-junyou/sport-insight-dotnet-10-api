using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SportInsight.Service.Deploy;

/// <summary>
/// Singleton that coalesces rapid deploy-hook triggers into a single HTTP POST.
/// Each call to <see cref="Schedule"/> resets the countdown; the hook is fired once,
/// <c>DebounceSeconds</c> after the last call.
/// </summary>
public sealed class DeployHookDebouncer : IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeployHookDebouncer> _logger;
    private readonly int _debounceMs;
    private readonly object _lock = new();
    private Timer? _timer;

    public DeployHookDebouncer(
        IServiceScopeFactory scopeFactory,
        IOptions<DeployHookOptions> options,
        ILogger<DeployHookDebouncer> logger
    )
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        var seconds = options.Value.DebounceSeconds > 0 ? options.Value.DebounceSeconds : 60;
        _debounceMs = seconds * 1000;
    }

    /// <summary>
    /// Schedules (or resets) the deploy-hook trigger. Thread-safe.
    /// </summary>
    public void Schedule()
    {
        lock (_lock)
        {
            if (_timer is null)
                _timer = new Timer(FireAsync, null, _debounceMs, Timeout.Infinite);
            else
                _timer.Change(_debounceMs, Timeout.Infinite);
        }
    }

    private async void FireAsync(object? _)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var svc = scope.ServiceProvider.GetRequiredService<IDeployHookService>();
            await svc.TriggerAsync();
            _logger.LogInformation("Deploy hook triggered by debouncer.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DeployHookDebouncer: deploy hook POST failed; swallowing error.");
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _timer?.Dispose();
            _timer = null;
        }
    }
}

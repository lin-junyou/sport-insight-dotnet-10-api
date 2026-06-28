namespace SportInsight.Service.Deploy;

public interface IDeployHookService
{
    Task TriggerAsync(CancellationToken ct = default);
}

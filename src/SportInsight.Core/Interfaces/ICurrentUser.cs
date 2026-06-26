namespace SportInsight.Core.Interfaces;

public interface ICurrentUser
{
    Guid? Id { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}

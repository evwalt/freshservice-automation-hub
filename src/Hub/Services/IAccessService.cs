namespace Hub;

public interface IAccessService
{
    Task<List<Agent>> Agents(CancellationToken ct = default);
    Task<List<Group>> Groups(CancellationToken ct = default);
}

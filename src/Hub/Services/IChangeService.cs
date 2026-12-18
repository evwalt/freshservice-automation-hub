namespace Hub;

public interface IChangeService
{
    Task<List<Change>> Changes(CancellationToken ct = default);
}

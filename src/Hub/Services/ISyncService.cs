namespace Hub;

public interface ISyncService
{
    Task Sync(CancellationToken ct = default);
}

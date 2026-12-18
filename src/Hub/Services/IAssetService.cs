namespace Hub;

public interface IAssetService
{
    Task<List<Asset>> Assets(CancellationToken ct = default);
}

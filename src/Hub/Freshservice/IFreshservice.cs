namespace Hub;

public interface IFreshservice
{
    Task<List<T>> List<T>(string resource, DateTime? since = null, CancellationToken ct = default);
    Task<T> Get<T>(string resource, string envelope, CancellationToken ct = default);
    Task<T> Write<T>(HttpMethod method, string resource, object body, string envelope, CancellationToken ct = default);
}

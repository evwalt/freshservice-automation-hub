using System.Net;

namespace Hub;

public sealed class FreshserviceException(HttpStatusCode status, string body) : Exception($"Freshservice returned {(int)status}: {body}")
{
    public HttpStatusCode Status { get; } = status;
}

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Hub;

// Basic authentication covers the pages, export links, and API with one credential. Requests fail when none is configured.
public sealed class OperatorAuthentication(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IConfiguration config)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Operator";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            || !"Basic".Equals(header.Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        var username = config["Operator:Username"];
        var password = config["Operator:Password"];
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            return Task.FromResult(AuthenticateResult.Fail("Operator credentials are not configured."));
        }
        byte[] supplied;
        try
        {
            supplied = Convert.FromBase64String(header.Parameter ?? "");
        }
        catch (FormatException)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid authorization header."));
        }
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(supplied),
            SHA256.HashData(Encoding.UTF8.GetBytes($"{username}:{password}"))))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid operator credentials."));
        }
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, username)], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Basic realm=\"Service desk automation\", charset=\"UTF-8\"";
        return base.HandleChallengeAsync(properties);
    }
}

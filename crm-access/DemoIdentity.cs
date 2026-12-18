using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

// Local authorization fixtures. Real deployments must use a trusted identity provider.
public sealed class DemoIdentity(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, IWebHostEnvironment environment)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!environment.IsDevelopment())
            return Task.FromResult(AuthenticateResult.NoResult());

        var fixture = Request.Headers["X-Demo-User"].ToString() switch
        {
            "north-agent" => new Agent("north", "alex", "agent"),
            "north-manager" => new Agent("north", "lee", "manager"),
            "south-agent" => new Agent("south", "alex", "agent"),
            _ => null
        };
        if (fixture is null)
            return Task.FromResult(AuthenticateResult.NoResult());

        Claim[] claims =
        [
            new("tenant", fixture.Tenant),
            new(ClaimTypes.NameIdentifier, fixture.Id),
            new(ClaimTypes.Role, fixture.Role)
        ];
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }

    private sealed record Agent(string Tenant, string Id, string Role);
}

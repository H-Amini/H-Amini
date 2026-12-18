using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

public sealed class ReadContact : AuthorizationHandler<ReadContact.Requirement, Contact>
{
    public sealed class Requirement : IAuthorizationRequirement { }
    public static readonly Requirement Rule = new();

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, Requirement requirement, Contact resource)
    {
        var user = context.User;
        var sameTenant = user.FindFirstValue("tenant") == resource.Tenant;
        var ownsRecord = user.FindFirstValue(ClaimTypes.NameIdentifier) == resource.Owner;

        if (sameTenant && (ownsRecord || user.IsInRole("manager")))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

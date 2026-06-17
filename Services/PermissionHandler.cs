using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace QosmicAccounts.Services;

/// <summary>
/// Authorization requirement that holds a permission key (e.g. "customers.view").
/// </summary>
public class PermissionRequirement : IAuthorizationRequirement
{
    public string PermissionKey { get; }
    public PermissionRequirement(string key) => PermissionKey = key;
}

/// <summary>
/// Handles PermissionRequirement.
/// - Admin role always succeeds (bypass).
/// - Otherwise checks for a "perm" claim matching the required permission key.
/// </summary>
public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        // Admin bypass — Admin role always has all permissions
        if (context.User.HasClaim(ClaimTypes.Role, "Admin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (context.User.HasClaim("perm", requirement.PermissionKey))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using QosmicAccounts.Data;

namespace QosmicAccounts.Services;

/// <summary>
/// Provides permission-checking utilities for use in controllers and views.
/// </summary>
public interface IPermissionService
{
    Task<List<string>> GetUserPermissionsAsync(Guid userId, Guid firmId);
    bool HasPermission(ClaimsPrincipal user, string permissionKey);
}

public class PermissionService : IPermissionService
{
    private readonly AppDbContext _db;

    public PermissionService(AppDbContext db) => _db = db;

    /// <summary>
    /// Returns all permission keys for a user based on their role.
    /// </summary>
    public async Task<List<string>> GetUserPermissionsAsync(Guid userId, Guid firmId)
    {
        var user = await _db.Users
            .Include(u => u.Role).ThenInclude(r => r!.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId && u.ParentFirmId == firmId);

        return user?.Role?.RolePermissions
            .Select(rp => rp.Permission.Key)
            .ToList() ?? new();
    }

    /// <summary>
    /// Checks if the currentClaimsPrincipal has a specific permission.
    /// Works with both role-based (ClaimTypes.Role) and permission-based (perm claim) approaches.
    /// </summary>
    public bool HasPermission(ClaimsPrincipal user, string permissionKey)
    {
        // 1. Check explicit permission claim (from JWT generated with perm claims)
        if (user.HasClaim("perm", permissionKey)) return true;

        // 2. Fallback: check if the user has a built-in role that maps to this permission
        // This handles the Admin bypass in case JWT was issued before the permission system
        var role = user.FindFirstValue(ClaimTypes.Role);
        if (role == "Admin") return true; // Admin always has everything

        return false;
    }
}
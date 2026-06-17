using System.ComponentModel.DataAnnotations;

namespace QosmicAccounts.Models.Entities;

/// <summary>
/// A named role that can be assigned to users. Each role has a set of permissions.
/// </summary>
public class Role
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Display name shown in the UI
    /// </summary>
    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Sort order in lists (lower = first)
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Whether this role can be edited/deleted (false for built-in system roles)
    /// </summary>
    public bool IsSystem { get; set; } = false;

    /// <summary>
    /// Whether this role is active (soft delete)
    /// </summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Permissions assigned to this role
    /// </summary>
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();

    /// <summary>
    /// Users with this role
    /// </summary>
    public ICollection<User> Users { get; set; } = new List<User>();
}
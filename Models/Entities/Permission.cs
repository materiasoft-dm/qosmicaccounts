using System.ComponentModel.DataAnnotations;

namespace QosmicAccounts.Models.Entities;

/// <summary>
/// A system permission (e.g. "customers.view", "invoices.create", "employees.manage")
/// </summary>
public class Permission
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Unique key such as "customers.view", "invoices.create"
    /// </summary>
    [Required, MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable name for display in UI
    /// </summary>
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Description for UI (e.g. "Create and manage customers")
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Category for grouping in the UI (e.g. "Customers", "Invoices", "Employees")
    /// </summary>
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Sort order within category
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Whether this permission can be assigned (false for system/locked permissions)
    /// </summary>
    public bool IsAssignable { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Roles that have this permission
    /// </summary>
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
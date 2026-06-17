namespace QosmicAccounts.Models.Entities;

/// <summary>
/// Join table: many-to-many relationship between Role and Permission.
/// </summary>
public class RolePermission
{
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public Guid PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;
}
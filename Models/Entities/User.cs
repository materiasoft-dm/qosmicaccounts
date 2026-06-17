using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QosmicAccounts.Models.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Role FK — replaces the old string Role property.
    /// Null when no role is assigned (deactivated users).
    /// </summary>
    public Guid? RoleId { get; set; }

    [ForeignKey(nameof(RoleId))]
    public Role? Role { get; set; }

    public Guid? ParentFirmId { get; set; }

    [ForeignKey(nameof(ParentFirmId))]
    public User? ParentFirm { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Link to Employee record (if this app user is also an employee)
    /// </summary>
    public Guid? EmployeeId { get; set; }

    [ForeignKey(nameof(EmployeeId))]
    public Employee? Employee { get; set; }

    /// <summary>
    /// Children (for sub-accounts)
    /// </summary>
    public ICollection<User> SubAccounts { get; set; } = new List<User>();

    /// <summary>
    /// Firm's clients
    /// </summary>
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();

    /// <summary>
    /// Firm's invoices
    /// </summary>
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    /// <summary>
    /// Firm's payments
    /// </summary>
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
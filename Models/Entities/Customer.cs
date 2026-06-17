using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QosmicAccounts.Models.Entities;

public class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public bool IsArchived { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Firm (parent)
    [Required]
    public Guid FirmId { get; set; }

    [ForeignKey(nameof(FirmId))]
    public User Firm { get; set; } = null!;

    // Assigned Agent
    public Guid? AgentId { get; set; }

    [ForeignKey(nameof(AgentId))]
    public Employee? Agent { get; set; }

    // Invoices
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    // Payments
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QosmicAccounts.Models.Entities;

public class Employee
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [Required, MaxLength(100)]
    public string Position { get; set; } = "Employee"; // CEO/GM, Secretary, HR, Employee

    [Required, MaxLength(100)]
    public string Department { get; set; } = "Operations";

    public Guid? ReportsToId { get; set; }

    [ForeignKey(nameof(ReportsToId))]
    public Employee? ReportsTo { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public DateTime HireDate { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Subordinates
    public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();
}
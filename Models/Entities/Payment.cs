using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QosmicAccounts.Models.Entities;

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid FirmId { get; set; }

    [ForeignKey(nameof(FirmId))]
    public User Firm { get; set; } = null!;

    public Guid? InvoiceId { get; set; }

    [ForeignKey(nameof(InvoiceId))]
    public Invoice? Invoice { get; set; }

    [Required]
    public Guid CustomerId { get; set; }

    [ForeignKey(nameof(CustomerId))]
    public Customer Customer { get; set; } = null!;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [Required, MaxLength(50)]
    public string PaymentMethod { get; set; } = "Cash"; // Cash, Check, Card, BankTransfer, Stripe

    [MaxLength(200)]
    public string? Reference { get; set; }

    [MaxLength(200)]
    public string? StripePaymentIntentId { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    public Guid RecordedByUserId { get; set; }

    [ForeignKey(nameof(RecordedByUserId))]
    public User RecordedBy { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
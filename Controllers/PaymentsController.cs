using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Models.Entities;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _payments;
    private readonly StripeService _stripe;

    public PaymentsController(PaymentService payments, StripeService stripe)
    {
        _payments = payments;
        _stripe = stripe;
    }

    private Guid FirmId => Guid.Parse(User.FindFirstValue("FirmId")!);
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Guid? AgentId { get { var v = User.FindFirstValue("EmployeeId"); return string.IsNullOrEmpty(v) ? null : Guid.Parse(v); } }
    private bool IsAgent => User.FindFirstValue(ClaimTypes.Role) == "Employee";

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] Guid? customerId = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] string? method = null)
    {
        var effectiveAgentId = IsAgent ? AgentId : null;
        var result = await _payments.GetAllAsync(FirmId, page, customerId, from, to, method, effectiveAgentId);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var payment = await _payments.GetByIdAsync(id, FirmId, AgentId);
        if (payment == null) return NotFound();
        return Ok(payment);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] PaymentCreateRequest req)
    {
        var payment = new Payment
        {
            FirmId = FirmId,
            CustomerId = req.CustomerId,
            InvoiceId = req.InvoiceId,
            Amount = req.Amount,
            PaymentMethod = req.PaymentMethod,
            Reference = req.Reference,
            Notes = req.Notes,
            RecordedByUserId = UserId
        };

        var created = await _payments.CreateAsync(payment);
        return Created($"/api/payments/{created.Id}", created);
    }

    [HttpPost("stripe/create-intent")]
    public async Task<IActionResult> CreateStripeIntent([FromBody] StripeIntentRequest req)
    {
        try
        {
            var result = await _stripe.CreatePaymentIntentAsync(req.Amount, req.Currency, req.InvoiceId, req.CustomerId, FirmId);
            return Ok(new { clientSecret = result.ClientSecret, paymentIntentId = result.PaymentIntentId });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("stripe/webhook")]
    public async Task<IActionResult> StripeWebhook()
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();
        var signature = Request.Headers["Stripe-Signature"].ToString();

        var ok = await _stripe.HandleWebhookAsync(payload, signature);
        return ok ? Ok() : BadRequest();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var ok = await _payments.DeleteAsync(id, FirmId);
        if (!ok) return NotFound();
        return NoContent();
    }
}

public record PaymentCreateRequest(Guid CustomerId, Guid? InvoiceId, decimal Amount, string PaymentMethod, string? Reference = null, string? Notes = null);
public record StripeIntentRequest(decimal Amount, string Currency, Guid InvoiceId, Guid CustomerId);
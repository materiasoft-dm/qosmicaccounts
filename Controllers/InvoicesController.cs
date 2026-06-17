using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Models.Entities;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly InvoiceService _invoices;
    private readonly CustomerService _customers;

    public InvoicesController(InvoiceService invoices, CustomerService customers)
    {
        _invoices = invoices;
        _customers = customers;
    }

    private Guid FirmId => Guid.Parse(User.FindFirstValue("FirmId")!);
    private Guid? AgentId { get { var v = User.FindFirstValue("EmployeeId"); return string.IsNullOrEmpty(v) ? null : Guid.Parse(v); } }
    private bool IsAgent => User.FindFirstValue(ClaimTypes.Role) == "Employee";

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] string? status = null,
        [FromQuery] Guid? customerId = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        var effectiveAgentId = IsAgent ? AgentId : null;
        var result = await _invoices.GetAllAsync(FirmId, page, status, customerId, from, to, effectiveAgentId);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var invoice = await _invoices.GetByIdAsync(id, FirmId, AgentId);
        if (invoice == null) return NotFound();
        return Ok(invoice);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] InvoiceCreateRequest req)
    {
        var invoice = new Invoice
        {
            FirmId = FirmId,
            CustomerId = req.CustomerId,
            Description = req.Description,
            Amount = req.Amount,
            DueDate = req.DueDate
        };

        var created = await _invoices.CreateAsync(invoice);
        return Created($"/api/invoices/{created.Id}", created);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] InvoiceUpdateRequest req)
    {
        var invoice = new Invoice { Id = id, Description = req.Description, Amount = req.Amount, DueDate = req.DueDate };
        var ok = await _invoices.UpdateAsync(invoice, FirmId);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] StatusUpdateRequest req)
    {
        var ok = await _invoices.UpdateStatusAsync(id, req.Status, FirmId);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpPost("{id}/send")]
    public async Task<IActionResult> Send(Guid id)
    {
        var ok = await _invoices.UpdateStatusAsync(id, "Sent", FirmId);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var ok = await _invoices.DeleteAsync(id, FirmId);
        if (!ok) return BadRequest("Cannot delete paid invoice.");
        return NoContent();
    }
}

public record InvoiceCreateRequest(Guid CustomerId, string Description, decimal Amount, DateTime DueDate);
public record InvoiceUpdateRequest(string Description, decimal Amount, DateTime DueDate);
public record StatusUpdateRequest(string Status);
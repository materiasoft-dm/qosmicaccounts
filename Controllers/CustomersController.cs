using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Models.Entities;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly CustomerService _customers;

    public CustomersController(CustomerService customers) => _customers = customers;

    private Guid FirmId => Guid.Parse(User.FindFirstValue("FirmId")!);
    private Guid? AgentId { get { var v = User.FindFirstValue("EmployeeId"); return string.IsNullOrEmpty(v) ? null : Guid.Parse(v); } }
    private string Role => User.FindFirstValue(ClaimTypes.Role)!;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] Guid? agentId = null)
    {
        // Agents can only see their own clients; others can filter by agent
        var effectiveAgentId = IsAgent() ? AgentId : agentId;
        var result = await _customers.GetAllAsync(FirmId, page, search, status, effectiveAgentId);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var customer = await _customers.GetByIdAsync(id, FirmId, AgentId);
        if (customer == null) return NotFound();
        return Ok(customer);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Customer model)
    {
        model.Id = Guid.NewGuid();
        model.FirmId = FirmId;
        model.CreatedAt = DateTime.UtcNow;
        // Agents auto-assigned to themselves
        if (IsAgent()) model.AgentId = AgentId;
        var created = await _customers.CreateAsync(model);
        return Created($"/api/customers/{created.Id}", created);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Accountant,HR")]
    public async Task<IActionResult> Update(Guid id, [FromBody] Customer model)
    {
        model.Id = id;
        var ok = await _customers.UpdateAsync(model, FirmId);
        if (!ok) return NotFound();
        return Ok();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Archive(Guid id)
    {
        var ok = await _customers.ArchiveAsync(id, FirmId);
        if (!ok) return NotFound();
        return NoContent();
    }

    private bool IsAgent() => Role == "Employee";
}
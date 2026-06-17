using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ReportService _reports;

    public ReportsController(ReportService reports) => _reports = reports;

    private Guid FirmId => Guid.Parse(User.FindFirstValue("FirmId")!);
    private Guid? AgentId { get { var v = User.FindFirstValue("EmployeeId"); return string.IsNullOrEmpty(v) ? null : Guid.Parse(v); } }
    private bool IsAgent => User.FindFirstValue(ClaimTypes.Role) == "Employee";

    [HttpGet("aging")]
    public async Task<IActionResult> Aging()
    {
        var data = await _reports.GetAgingReportAsync(FirmId, IsAgent ? AgentId : null);
        return Ok(data);
    }

    [HttpGet("revenue")]
    public async Task<IActionResult> Revenue([FromQuery] int year = 0)
    {
        if (year == 0) year = DateTime.UtcNow.Year;
        var data = await _reports.GetRevenueByMonthAsync(FirmId, year, IsAgent ? AgentId : null);
        return Ok(data);
    }

    [HttpGet("outstanding")]
    public async Task<IActionResult> Outstanding()
    {
        var data = await _reports.GetOutstandingInvoicesAsync(FirmId, IsAgent ? AgentId : null);
        return Ok(data);
    }
}
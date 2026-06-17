using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly ReportService _reports;

    public DashboardController(ReportService reports) => _reports = reports;

    private Guid FirmId => Guid.Parse(User.FindFirstValue("FirmId")!);
    private Guid? AgentId { get { var v = User.FindFirstValue("EmployeeId"); return string.IsNullOrEmpty(v) ? null : Guid.Parse(v); } }
    private bool IsAgent => User.FindFirstValue(ClaimTypes.Role) == "Employee";

    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var stats = await _reports.GetDashboardStatsAsync(FirmId, IsAgent ? AgentId : null);
        return Ok(stats);
    }

    [HttpGet("revenue/{year}")]
    public async Task<IActionResult> Revenue(int year)
    {
        var data = await _reports.GetRevenueByMonthAsync(FirmId, year, IsAgent ? AgentId : null);
        return Ok(data);
    }
}
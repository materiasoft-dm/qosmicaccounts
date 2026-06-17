using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize]
public class ReportsMvcController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Aging() => View();
    public IActionResult Revenue() => View();
    public IActionResult Outstanding() => View();
}
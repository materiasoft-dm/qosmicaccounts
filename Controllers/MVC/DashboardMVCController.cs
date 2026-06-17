using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize]
public class DashboardMvcController : Controller
{
    public IActionResult Index() => View();
}
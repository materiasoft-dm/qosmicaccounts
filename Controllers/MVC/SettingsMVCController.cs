using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize]
public class SettingsMvcController : Controller
{
    public IActionResult Index() => View();
}
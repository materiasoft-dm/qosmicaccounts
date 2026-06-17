using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize]
public class PaymentsMvcController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Create() => View();
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize]
public class InvoicesMvcController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Detail(Guid id) { ViewData["InvoiceId"] = id; return View(); }
    public IActionResult Create() => View();
}
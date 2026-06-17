using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize]
public class CustomersMvcController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Detail(Guid id) { ViewData["CustomerId"] = id; return View(); }
    public IActionResult Create() => View();
    public IActionResult Edit(Guid id) { ViewData["CustomerId"] = id; return View(); }
}
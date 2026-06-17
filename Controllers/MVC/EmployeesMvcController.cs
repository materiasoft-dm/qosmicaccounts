using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QosmicAccounts.Services;

namespace QosmicAccounts.Controllers.Mvc;

[Authorize(Roles = "Admin")]
public class EmployeesMvcController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Detail(Guid id) { ViewData["EmployeeId"] = id; return View(); }
    public IActionResult Create() => View();
    public IActionResult Edit(Guid id) { ViewData["EmployeeId"] = id; return View(); }
}
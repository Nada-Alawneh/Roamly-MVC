using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Route("adminDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("admin.html")]
    public IActionResult Admin() => View();

    [HttpGet("profile.html")]
    public IActionResult Profile() => View();
}

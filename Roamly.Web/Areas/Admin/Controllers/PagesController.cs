using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Admin.Controllers;

[Authorize(Roles = "Admin")]
[Area("Admin")]
[Route("adminDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("admin.html")]
    public IActionResult Admin() => LocalRedirect("/adminDashboard/account-reviews");

    [HttpGet("profile.html")]
    public IActionResult Profile() => LocalRedirect("/adminDashboard/account-reviews");
}

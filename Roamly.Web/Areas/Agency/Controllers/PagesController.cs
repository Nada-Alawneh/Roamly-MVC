using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Agency.Controllers;

[Area("Agency")]
[Route("agencyDashboard")]
public sealed class PagesController : Controller
{
    [Authorize(Roles = "Agency,Supplier")]
    [HttpGet("coordination.html")]
    public IActionResult Coordination() => LocalRedirect(User.IsInRole("Supplier")
        ? "/agencyDashboard/package-studio/supplier" : "/agencyDashboard/package-studio");

    [Authorize(Roles = "Agency")]
    [HttpGet("index.html")]
    public IActionResult Index() => LocalRedirect("/agencyDashboard/package-studio");

    [HttpGet("packages.html")]
    public IActionResult Packages() => LocalRedirect("/jordan/packages" + Request.QueryString);
}
